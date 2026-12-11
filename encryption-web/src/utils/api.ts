type ErrorResponse = {
  error?: {
    errorCode?: string
    correlationId?: string
  }
}

export class ApiError extends Error {
  readonly status: number
  readonly code: string
  readonly correlationId?: string

  constructor(status: number, code: string, correlationId?: string) {
    super(code)
    this.name = 'ApiError'
    this.status = status
    this.code = code
    this.correlationId = correlationId
  }
}

export async function apiRequest<T>(
  path: string,
  options: RequestInit = {},
): Promise<T> {
  const baseUrl = import.meta.env.VITE_API_BASE_URL

  if (!baseUrl) {
    throw new Error('VITE_API_BASE_URL is not configured.')
  }

  const headers = new Headers(options.headers)
  headers.set('Accept', 'application/json')

  if (options.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json')
  }

  let response: Response

  try {
    response = await fetch(
      `${baseUrl.replace(/\/$/, '')}/${path.replace(/^\//, '')}`,
      { ...options, headers },
    )
  } catch (error) {
    if (error instanceof Error && error.name === 'AbortError') {
      throw error
    }

    throw new ApiError(0, 'NETWORK_ERROR')
  }

  if (!response.ok) {
    let payload: ErrorResponse | null = null

    try {
      payload = await response.json()
    } catch {
      // Bazı hata cevapları JSON gövdesi içermeyebilir.
    }

    const code = payload?.error?.errorCode
    const correlationId = payload?.error?.correlationId

    throw new ApiError(
      response.status,
      typeof code === 'string' ? code : `HTTP_${response.status}`,
      typeof correlationId === 'string' ? correlationId : undefined,
    )
  }

  if (response.status === 204) {
    return undefined as T
  }

  try {
    return await response.json() as T
  } catch {
    throw new ApiError(response.status, 'INVALID_RESPONSE')
  }
}

/** POST + JSON gövde; uçların çoğu bu biçimde. */
export function postJson<T>(path: string, body: unknown, signal?: AbortSignal): Promise<T> {
  return apiRequest<T>(path, { method: 'POST', body: JSON.stringify(body), signal })
}
