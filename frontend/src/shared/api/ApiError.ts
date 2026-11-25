import i18n from '../../i18n'
export class ApiError extends Error {
  readonly status: number
  readonly detail: string
  readonly title?: string
  readonly errors?: Record<string, string[]>

  constructor(
    status: number,
    detail: string,
    extras: { title?: string; errors?: Record<string, string[]> } = {},
  ) {
    super(detail)
    this.name = 'ApiError'
    this.status = status
    this.detail = detail
    this.title = extras.title
    this.errors = extras.errors
  }
}

// The API answers errors as Problem Details; fall back to a generic message.
export async function toApiError(response: Response): Promise<ApiError> {
  let detail = i18n.t('requestFailed', { status: response.status })
  let title: string | undefined
  let errors: Record<string, string[]> | undefined

  try {
    const problem: unknown = await response.json()
    if (typeof problem === 'object' && problem !== null) {
      const body = problem as Record<string, unknown>
      if (typeof body.detail === 'string' && body.detail.length > 0) {
        detail = body.detail
      }
      if (typeof body.title === 'string') {
        title = body.title
      }
      if (typeof body.errors === 'object' && body.errors !== null) {
        errors = body.errors as Record<string, string[]>
      }
    }
  } catch {
    // The body is empty or not JSON: keep the generic message.
  }

  return new ApiError(response.status, detail, { title, errors })
}
