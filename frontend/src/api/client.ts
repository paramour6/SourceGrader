export class ApiError extends Error {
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

interface ProblemDetails {
  title?: string
  detail?: string
  errors?: Record<string, string[]>
}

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

export async function request<T>(
  method: 'GET' | 'POST' | 'PUT' | 'DELETE',
  path: string,
  options: { body?: unknown; token?: string } = {},
): Promise<T> {
  const headers: Record<string, string> = {}
  if (options.body !== undefined) headers['Content-Type'] = 'application/json'
  if (options.token) headers.Authorization = `Bearer ${options.token}`

  let response: Response
  try {
    response = await fetch(path, {
      method,
      headers,
      body: options.body === undefined ? undefined : JSON.stringify(options.body),
    })
  } catch {
    throw new ApiError(0, 'Unable to reach the server. Please try again.')
  }

  if (!response.ok) throw await toApiError(response)
  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}
