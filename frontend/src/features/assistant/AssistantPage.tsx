import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { currentLanguage } from '../../i18n'
import { useApiClient } from '../../shared/api/useApiClient'
import { FeatureUnavailableDialog } from '../../shared/ui/FeatureUnavailableDialog'
import type { VehicleStatus } from '../vehicles/types'
import './assistant.css'

interface AssistantVehicle {
  id: string
  make: string
  model: string
  year: number
  color: string | null
  mileage: number
  status: VehicleStatus
}

interface AssistantResponse {
  correlationId: string
  outcome: 'Search' | 'Clarification' | 'Unsupported'
  message: string
  vehicles: AssistantVehicle[]
  page: number
  pageSize: number
  totalCount: number
  sortBy?: string | null
  descending?: boolean
}

interface RecognitionResultEvent extends Event {
  results: ArrayLike<ArrayLike<{ transcript: string }>>
}

interface LocalRecognition extends EventTarget {
  processLocally: boolean
  lang: string
  interimResults: boolean
  continuous: boolean
  onresult: ((event: RecognitionResultEvent) => void) | null
  onerror: ((event: Event) => void) | null
  onend: (() => void) | null
  start(): void
  stop(): void
  abort(): void
}

interface RecognitionConstructor {
  new (): LocalRecognition
}

type SpeechWindow = Window & {
  SpeechRecognition?: RecognitionConstructor
  webkitSpeechRecognition?: RecognitionConstructor
}

function assistantLocale(): string {
  switch (currentLanguage()) {
    case 'fr':
      return 'fr-CA'
    case 'es':
      return 'es-ES'
    default:
      return 'en-US'
  }
}

function AssistantSearchPage() {
  const { t } = useTranslation()
  const client = useApiClient()
  const [question, setQuestion] = useState('')
  const [response, setResponse] = useState<AssistantResponse | null>(null)
  const [error, setError] = useState('')
  const [sortBy, setSortBy] = useState<string | null>(null)
  const [descending, setDescending] = useState(false)
  const [recording, setRecording] = useState(false)
  const [voiceDraftAvailable, setVoiceDraftAvailable] = useState(false)
  const [searching, setSearching] = useState(false)
  const [voiceNotice, setVoiceNotice] = useState('')
  const [localVoices, setLocalVoices] = useState<SpeechSynthesisVoice[]>([])
  const [speaking, setSpeaking] = useState(false)
  const [playbackPaused, setPlaybackPaused] = useState(false)
  const recognitionRef = useRef<LocalRecognition | null>(null)
  const recordingTimeoutRef = useRef<number | null>(null)

  useEffect(() => {
    const updateVoices = () =>
      setLocalVoices(window.speechSynthesis?.getVoices().filter((voice) => voice.localService) ?? [])
    updateVoices()
    window.speechSynthesis?.addEventListener('voiceschanged', updateVoices)
    return () => {
      window.speechSynthesis?.removeEventListener('voiceschanged', updateVoices)
      window.speechSynthesis?.cancel()
      recognitionRef.current?.abort()
      if (recordingTimeoutRef.current !== null) {
        window.clearTimeout(recordingTimeoutRef.current)
      }
    }
  }, [])

  const stopRecognition = () => {
    recognitionRef.current?.stop()
    if (recordingTimeoutRef.current !== null) {
      window.clearTimeout(recordingTimeoutRef.current)
      recordingTimeoutRef.current = null
    }
  }

  const startRecognition = () => {
    const speechWindow = window as SpeechWindow
    const Recognition = speechWindow.SpeechRecognition ?? speechWindow.webkitSpeechRecognition
    if (!Recognition) {
      setVoiceNotice(t('assistant.localSpeechUnavailable'))
      return
    }

    let recognition: LocalRecognition
    try {
      recognition = new Recognition()
      if (!('processLocally' in recognition)) {
        setVoiceNotice(t('assistant.localSpeechUnavailable'))
        return
      }
      recognition.processLocally = true
      recognition.lang = assistantLocale()
      recognition.interimResults = true
      recognition.continuous = true
      recognition.onresult = (event) => {
        const transcript = Array.from(event.results)
          .map((result) => result[0]?.transcript ?? '')
          .join(' ')
        setQuestion(transcript)
        setVoiceDraftAvailable(true)
      }
      recognition.onerror = () => {
        setRecording(false)
        setVoiceNotice(t('assistant.localSpeechUnavailable'))
      }
      recognition.onend = () => {
        setRecording(false)
        recognitionRef.current = null
      }
      recognition.start()
    } catch {
      setVoiceNotice(t('assistant.localSpeechUnavailable'))
      setRecording(false)
      return
    }

    recognitionRef.current = recognition
    setRecording(true)
    setVoiceNotice(t('assistant.reviewTranscript'))
    recordingTimeoutRef.current = window.setTimeout(stopRecognition, 30_000)
  }

  const runSearch = async (
    targetPage: number,
    targetSortBy: string | null,
    targetDescending: boolean,
  ) => {
    if (!question.trim()) {
      return
    }
    setError('')
    setResponse(null)
    setSearching(true)
    try {
      const body: {
        question: string
        page: number
        pageSize: number
        sortBy?: string
        descending?: boolean
      } = {
        question: question.trim(),
        page: targetPage,
        pageSize: response?.pageSize ?? 20,
      }
      if (targetSortBy) {
        body.sortBy = targetSortBy
        body.descending = targetDescending
      }
      const nextResponse = await client.post<AssistantResponse>('/assistant/search', { body })
      setResponse(nextResponse)
      setSortBy(nextResponse.sortBy ?? targetSortBy)
      setDescending(nextResponse.descending ?? targetDescending)
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : t('assistant.requestFailed'))
    } finally {
      setSearching(false)
    }
  }

  const submitQuestion = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    void runSearch(1, sortBy, descending)
  }

  const changeSort = (field: string) => {
    const nextDescending = sortBy === field ? !descending : false
    setSortBy(field)
    setDescending(nextDescending)
    void runSearch(1, field, nextDescending)
  }

  const speakAnswer = () => {
    const synthesis = window.speechSynthesis
    const voice = localVoices.find((candidate) =>
      candidate.lang.toLowerCase().startsWith(currentLanguage()),
    ) ?? localVoices[0]
    if (!synthesis || !voice) {
      return
    }
    synthesis.cancel()
    const utterance = new SpeechSynthesisUtterance(response?.message ?? '')
    utterance.voice = voice
    utterance.onend = () => {
      setSpeaking(false)
      setPlaybackPaused(false)
    }
    utterance.onerror = () => {
      setSpeaking(false)
      setPlaybackPaused(false)
    }
    setSpeaking(true)
    setPlaybackPaused(false)
    synthesis.speak(utterance)
  }

  const togglePlayback = () => {
    if (playbackPaused) {
      window.speechSynthesis?.resume()
      setPlaybackPaused(false)
    } else {
      window.speechSynthesis?.pause()
      setPlaybackPaused(true)
    }
  }

  const stopPlayback = () => {
    window.speechSynthesis?.cancel()
    setSpeaking(false)
    setPlaybackPaused(false)
  }

  return (
    <div className="assistant-page">
      <nav aria-label={t('breadcrumb')} className="breadcrumb">
        <Link to="/dashboard">{t('nav.dashboard')}</Link>
        <span aria-hidden="true">›</span>
        <span aria-current="page">{t('nav.assistant')}</span>
      </nav>
      <header className="assistant-heading">
        <h1>{t('assistant.title')}</h1>
        <p>{t('assistant.subtitle')}</p>
      </header>

      <form className="assistant-form" onSubmit={(event) => void submitQuestion(event)}>
        <label htmlFor="assistant-question">{t('assistant.questionLabel')}</label>
        <textarea
          id="assistant-question"
          maxLength={1000}
          onChange={(event) => setQuestion(event.target.value)}
          placeholder={t('assistant.questionPlaceholder')}
          rows={4}
          value={question}
        />
        <div className="assistant-controls">
          {!recording ? (
            <button className="assistant-secondary" onClick={startRecognition} type="button">
              {t('assistant.startRecording')}
            </button>
          ) : (
            <>
              <span aria-live="polite" className="assistant-recording">
                <span aria-hidden="true" /> {t('assistant.recording')}
              </span>
              <button className="assistant-secondary" onClick={stopRecognition} type="button">
                {t('assistant.stopRecording')}
              </button>
              <button
                className="assistant-secondary"
                onClick={() => {
                  recognitionRef.current?.abort()
                  recognitionRef.current = null
                  setRecording(false)
                  setQuestion('')
                  setVoiceNotice('')
                  if (recordingTimeoutRef.current !== null) {
                    window.clearTimeout(recordingTimeoutRef.current)
                    recordingTimeoutRef.current = null
                  }
                }}
                type="button"
              >
                {t('assistant.cancelRecording')}
              </button>
            </>
          )}
          {voiceDraftAvailable && !recording ? (
            <button
              className="assistant-secondary"
              onClick={() => {
                setQuestion('')
                setVoiceDraftAvailable(false)
                setVoiceNotice('')
              }}
              type="button"
            >
              {t('assistant.discardTranscript')}
            </button>
          ) : null}
          <button className="assistant-primary" disabled={!question.trim() || recording || searching} type="submit">
            {searching ? t('loading') : t('assistant.search')}
          </button>
        </div>
        <p className="assistant-note">{t('assistant.voicePrivacy')}</p>
        {voiceNotice ? <p aria-live="polite" className="assistant-note">{voiceNotice}</p> : null}
      </form>

      {error ? <p aria-live="assertive" className="assistant-error">{error}</p> : null}
      {response ? (
        <section aria-labelledby="assistant-answer-title" className="assistant-answer">
          <div className="assistant-answer-heading">
            <div>
              <h2 id="assistant-answer-title">{t('assistant.answerTitle')}</h2>
            </div>
            {speaking ? (
              <>
                <button className="assistant-secondary" onClick={togglePlayback} type="button">
                  {playbackPaused ? t('assistant.resumePlayback') : t('assistant.pausePlayback')}
                </button>
                <button className="assistant-secondary" onClick={stopPlayback} type="button">
                  {t('assistant.stopPlayback')}
                </button>
              </>
            ) : (
              <button
                className="assistant-secondary"
                disabled={!localVoices.length}
                onClick={speakAnswer}
                type="button"
              >
                {t('assistant.playAnswer')}
              </button>
            )}
          </div>
          <p className="assistant-answer-message">{response.message}</p>
          {!localVoices.length ? (
            <p className="assistant-note">{t('assistant.localVoiceUnavailable')}</p>
          ) : null}
          <p className="assistant-count">
            {t('assistant.resultCount', { count: response.totalCount })}
          </p>
          {response.totalCount > 0 ? (
            <div className="assistant-pagination" aria-live="polite">
              <span>
                {t('assistant.paginationStatus', {
                  page: response.page,
                  totalPages: Math.max(1, Math.ceil(response.totalCount / response.pageSize)),
                })}
              </span>
              <button
                className="assistant-secondary"
                disabled={response.page <= 1 || searching}
                onClick={() => void runSearch(response.page - 1, sortBy, descending)}
                type="button"
              >
                {t('assistant.previousPage')}
              </button>
              <button
                className="assistant-secondary"
                disabled={response.page >= Math.ceil(response.totalCount / response.pageSize) || searching}
                onClick={() => void runSearch(response.page + 1, sortBy, descending)}
                type="button"
              >
                {t('assistant.nextPage')}
              </button>
            </div>
          ) : null}
          {response.vehicles.length ? (
            <div className="assistant-table-wrap">
              <table className="assistant-table">
                <thead>
                  <tr>
                    <th aria-sort={sortBy === 'make' ? (descending ? 'descending' : 'ascending') : 'none'}>
                      <button className="assistant-sort-button" onClick={() => changeSort('make')} type="button">
                        {t('assistant.vehicle')}
                        {sortBy === 'make' ? <span aria-hidden="true">{descending ? ' ↓' : ' ↑'}</span> : null}
                      </button>
                    </th>
                    <th aria-sort={sortBy === 'year' ? (descending ? 'descending' : 'ascending') : 'none'}>
                      <button className="assistant-sort-button" onClick={() => changeSort('year')} type="button">
                        {t('assistant.year')}
                        {sortBy === 'year' ? <span aria-hidden="true">{descending ? ' ↓' : ' ↑'}</span> : null}
                      </button>
                    </th>
                    <th>{t('assistant.color')}</th>
                    <th aria-sort={sortBy === 'mileage' ? (descending ? 'descending' : 'ascending') : 'none'}>
                      <button className="assistant-sort-button" onClick={() => changeSort('mileage')} type="button">
                        {t('assistant.mileage')}
                        {sortBy === 'mileage' ? <span aria-hidden="true">{descending ? ' ↓' : ' ↑'}</span> : null}
                      </button>
                    </th>
                    <th aria-sort={sortBy === 'status' ? (descending ? 'descending' : 'ascending') : 'none'}>
                      <button className="assistant-sort-button" onClick={() => changeSort('status')} type="button">
                        {t('assistant.status')}
                        {sortBy === 'status' ? <span aria-hidden="true">{descending ? ' ↓' : ' ↑'}</span> : null}
                      </button>
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {response.vehicles.map((vehicle) => (
                    <tr key={vehicle.id}>
                      <td><Link to={`/vehicles/${vehicle.id}`}>{vehicle.make} {vehicle.model}</Link></td>
                      <td>{vehicle.year}</td>
                      <td>{vehicle.color ?? '—'}</td>
                      <td>{vehicle.mileage.toLocaleString()}</td>
                      <td>{t(`assistant.statusValue.${vehicle.status}`)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ) : null}
          <small>{t('assistant.correlation', { id: response.correlationId })}</small>
        </section>
      ) : null}
    </div>
  )
}

function AssistantUnavailablePage() {
  const navigate = useNavigate()

  return (
    <FeatureUnavailableDialog
      feature="assistant"
      onClose={() => navigate('/vehicles', { replace: true })}
    />
  )
}

export default function AssistantPage() {
  if (import.meta.env.VITE_AI_FEATURES_ENABLED === 'false') {
    return <AssistantUnavailablePage />
  }

  return <AssistantSearchPage />
}
