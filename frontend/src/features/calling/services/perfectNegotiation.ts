export type NegotiationResult =
  | 'applied'
  | 'ignored'
  | 'closed'
  | 'stale'
  | 'replayed'

const MAX_OFFER_ATTEMPTS = 5

interface NegotiationDescription {
  type: 'offer' | 'answer'
  sdp: string
  negotiationId: string
  screenStreamId?: string | null
}

export interface PerfectNegotiationOptions {
  connection: RTCPeerConnection
  polite: boolean
  getScreenStreamId?: () => string | null

  sendDescription: (
    description: NegotiationDescription,
  ) => Promise<void>
}

export class PerfectNegotiation {
  private readonly connection: RTCPeerConnection
  private readonly polite: boolean
  private readonly getScreenStreamId: PerfectNegotiationOptions['getScreenStreamId']

  private readonly sendDescription: PerfectNegotiationOptions['sendDescription']

  private makingOffer = false
  private ignoreOffer = false
  private isSettingRemoteAnswerPending = false
  private disposed = false
  private pendingOffer: NegotiationDescription | null = null
  private offerAttempts = 0
  private cachedAnswer: NegotiationDescription | null = null
  private handledOffers = new Set<string>()

  constructor(options: PerfectNegotiationOptions) {
    this.connection = options.connection
    this.polite = options.polite
    this.getScreenStreamId = options.getScreenStreamId
    this.sendDescription = options.sendDescription
  }

  get hasPendingOffer(): boolean {
    return this.pendingOffer !== null
  }

  get isIgnoringOffer(): boolean {
    return this.ignoreOffer
  }

  private isClosed(): boolean {
    return (
      this.disposed ||
      this.connection.signalingState === 'closed'
    )
  }

  // Create a local offer.

  async negotiate(): Promise<boolean> {
    if (
      this.isClosed() ||
      this.makingOffer ||
      this.connection.signalingState !== 'stable'
    ) {
      return false
    }

    try {
      this.makingOffer = true

      await this.connection.setLocalDescription()

      if (this.isClosed()) {
        return false
      }

      const description =
        this.connection.localDescription

      if (
        !description ||
        description.type !== 'offer'
      ) {
        return false
      }

      this.pendingOffer = {
        type: description.type,
        sdp: description.sdp,
        negotiationId: crypto.randomUUID(),
        screenStreamId: this.getScreenStreamId?.(),
      }
      this.offerAttempts = 0
      await this.retryOffer()

      return true
    } finally {
      this.makingOffer = false
    }
  }

  async retryOffer(expired = false): Promise<boolean> {
    if (!this.pendingOffer || this.isClosed()) {
      return false
    }

    if (this.offerAttempts >= MAX_OFFER_ATTEMPTS || expired) {
      await this.connection.setLocalDescription({ type: 'rollback' })
      this.pendingOffer = null
      this.ignoreOffer = false
      return true
    }

    this.offerAttempts++
    await this.sendDescription(this.pendingOffer)
    return false
  }

  // Receive an offer or an answer.

  async receiveDescription(
    description: NegotiationDescription,
  ): Promise<NegotiationResult> {
    if (this.isClosed()) {
      return 'closed'
    }

    if (
      description.type !== 'offer' &&
      description.type !== 'answer'
    ) {
      throw new Error('Invalid SDP description type.')
    }

    if (!description.sdp) {
      throw new Error('Missing SDP description.')
    }

    const { negotiationId, type, sdp } = description

    if (!negotiationId) {
      return 'stale'
    }

    if (
      type === 'answer' &&
      negotiationId !== this.pendingOffer?.negotiationId
    ) {
      return 'stale'
    }

    if (type === 'offer' && this.handledOffers.has(negotiationId)) {
      if (negotiationId !== this.cachedAnswer?.negotiationId) {
        return 'stale'
      }

      await this.sendDescription(this.cachedAnswer)
      return 'replayed'
    }

    const readyForOffer =
      !this.makingOffer &&
      (
        this.connection.signalingState === 'stable' ||
        this.isSettingRemoteAnswerPending
      )

    const offerCollision =
      description.type === 'offer' &&
      !readyForOffer

    this.ignoreOffer =
      !this.polite && offerCollision

    if (this.ignoreOffer) {
      this.handledOffers.add(negotiationId)
      return 'ignored'
    }

    if (
      description.type === 'answer' &&
      this.connection.signalingState !==
        'have-local-offer'
    ) {
      return 'ignored'
    }

    this.isSettingRemoteAnswerPending =
      description.type === 'answer'

    try {
      await this.connection.setRemoteDescription({ type, sdp })
    } finally {
      this.isSettingRemoteAnswerPending = false
    }

    if (this.isClosed()) {
      return 'closed'
    }

    this.pendingOffer = null

    // Answer the accepted remote offer.

    if (description.type === 'offer') {
      await this.connection.setLocalDescription()

      if (this.isClosed()) {
        return 'closed'
      }

      const answer =
        this.connection.localDescription

      if (!answer || answer.type !== 'answer') {
        throw new Error('Missing local SDP answer.')
      }

      this.cachedAnswer = {
        type: answer.type,
        sdp: answer.sdp,
        negotiationId,
        screenStreamId: this.getScreenStreamId?.(),
      }
      this.handledOffers.add(negotiationId)
      await this.sendDescription(this.cachedAnswer)
    } else {
      this.cachedAnswer = null
    }

    return 'applied'
  }

  // Release negotiation state.

  dispose(): void {
    this.disposed = true
    this.ignoreOffer = false
    this.makingOffer = false
    this.isSettingRemoteAnswerPending = false
    this.pendingOffer = null
    this.cachedAnswer = null
    this.handledOffers.clear()
  }
}
