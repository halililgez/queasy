import { ApiError, networkErrorCode, toApiError } from '@/api/errors'
import { useAuthStore } from '@/stores/auth'

/**
 * Calls the host API with the bearer token. A 401 gets one refresh-and-retry;
 * if that fails too the session is over and the error goes to the caller.
 */
export async function api<T>(
  path: string,
  init: { method?: string; body?: unknown } = {},
): Promise<T> {
  const auth = useAuthStore()

  const send = async (token: string | null) => {
    try {
      return await fetch(path, {
        method: init.method ?? 'GET',
        headers: {
          ...(init.body === undefined ? {} : { 'Content-Type': 'application/json' }),
          ...(token ? { Authorization: `Bearer ${token}` } : {}),
        },
        body: init.body === undefined ? undefined : JSON.stringify(init.body),
      })
    } catch {
      throw new ApiError(0, networkErrorCode)
    }
  }

  let response = await send(await auth.getAccessToken())
  if (response.status === 401 && auth.isLoggedIn) {
    const token = await auth.refresh()
    if (token) response = await send(token)
  }

  if (!response.ok) throw await toApiError(response)
  if (response.status === 204) return undefined as T

  const text = await response.text()
  return (text ? JSON.parse(text) : undefined) as T
}
