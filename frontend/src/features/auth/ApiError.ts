export class ApiError extends Error {
  readonly status: number
  readonly detail: string

  constructor(status: number, detail: string) {
    super(detail)
    this.name = 'ApiError'
    this.status = status
    this.detail = detail
  }
}

// The API answers errors as Problem Details; fall back to a generic message.
export async function toApiError(response: Response): Promise<ApiError> {
  let detail = `La requête a échoué (HTTP ${response.status}).`

  try {
    const problem: unknown = await response.json()
    if (typeof problem === 'object' && problem !== null) {
      const { detail: problemDetail } = problem as { detail?: unknown }
      if (typeof problemDetail === 'string' && problemDetail.length > 0) {
        detail = problemDetail
      }
    }
  } catch {
    // The body is empty or not JSON: keep the generic message.
  }

  return new ApiError(response.status, detail)
}
