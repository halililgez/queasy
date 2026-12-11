/**
 * A failed API call. `code` is the server's stable error code (e.g. `quiz.not_found`),
 * which the UI translates; `fieldCodes` holds validation codes per field path.
 */
export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly code: string,
    readonly fieldCodes: Record<string, string[]> = {},
  ) {
    super(code)
    this.name = 'ApiError'
  }
}

export const networkErrorCode = 'network'
export const unknownErrorCode = 'unknown'

interface ProblemBody {
  code?: string
  errorCodes?: Record<string, string[]>
  errors?: Record<string, string[]>
}

/** Turns an error response into an ApiError, reading ProblemDetails when the body has one. */
export async function toApiError(response: Response): Promise<ApiError> {
  let body: ProblemBody = {}
  try {
    body = (await response.json()) as ProblemBody
  } catch {
    // Not JSON (e.g. an empty 401): fall back to the status.
  }

  if (body.errorCodes) {
    return new ApiError(response.status, 'validation', body.errorCodes)
  }

  // Identity endpoints report failures as { errors: { PasswordTooShort: [...] } }.
  if (body.errors) {
    return new ApiError(
      response.status,
      'validation',
      Object.fromEntries(Object.keys(body.errors).map((key) => [key, [`auth.${key}`]])),
    )
  }

  const fallback = response.status === 401 ? 'auth.unauthorized' : unknownErrorCode
  return new ApiError(response.status, body.code ?? fallback)
}

/** The error code of anything thrown by an API call or a hub invocation. */
export function errorCodeOf(error: unknown): string {
  if (error instanceof ApiError) return error.code
  if (error instanceof Error) {
    // SignalR puts the server's HubException message after "HubException: ".
    const hub = /HubException: ([a-z_]+\.[a-z_]+)/.exec(error.message)
    if (hub) return hub[1]!
    if (error.name === 'TypeError' || /connection|network|websocket/i.test(error.message)) {
      return networkErrorCode
    }
  }
  return unknownErrorCode
}
