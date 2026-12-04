/** Error thrown for a failed API request, carrying the HTTP status (0 when the server was unreachable). */
export class ApiError extends Error {
  /** HTTP status code of the failed response. */
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

/** Message to show the user for a failed request. */
export function errorMessage(err: unknown, fallback = 'Something went wrong.') {
  return err instanceof ApiError ? err.message : fallback
}

/** Subset of the ASP.NET Core ProblemDetails response body used for error messages. */
interface ProblemDetails {
  /** Short summary of the problem. */
  title?: string
  /** Explanation specific to this occurrence of the problem. */
  detail?: string
  /** Validation messages keyed by field name. */
  errors?: Record<string, string[]>
}

/** Converts a failed response into an ApiError, using the problem details when present. */
async function toApiError(response: Response): Promise<ApiError> {
  let message = `Request failed (${response.status}).`
  try {
    const problem = (await response.json()) as ProblemDetails
    const validation = problem.errors ? Object.values(problem.errors).flat() : []
    message = problem.detail ?? (validation.length > 0 ? validation.join(' ') : (problem.title ?? message))
  } catch {

  }
  return new ApiError(response.status, message)
}

/** Sends a request to the API and returns the parsed response, throwing ApiError on failure. Pass a FormData body for uploads. */
export async function request<T>(
  method: 'GET' | 'POST' | 'PUT' | 'DELETE',
  path: string,
  options: { body?: unknown; form?: FormData; token?: string; text?: boolean } = {},
): Promise<T> {
  const headers: Record<string, string> = {}
  if (options.body !== undefined) headers['Content-Type'] = 'application/json'
  if (options.token) headers.Authorization = `Bearer ${options.token}`

  let response: Response
  try {
    response = await fetch(path, {
      method,
      headers,
      body: options.form ?? (options.body === undefined ? undefined : JSON.stringify(options.body)),
    })
  } catch {
    throw new ApiError(0, 'Unable to reach the server. Please try again.')
  }

  if (!response.ok) throw await toApiError(response)
  if (response.status === 204) return undefined as T
  return (options.text ? await response.text() : await response.json()) as T
}
