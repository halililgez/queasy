import { createPinia, setActivePinia } from 'pinia'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { api } from '@/api/http'
import { useAuthStore } from '@/stores/auth'

const tokens = (access: string, expiresIn = 3600) => ({
  tokenType: 'Bearer',
  accessToken: access,
  expiresIn,
  refreshToken: `refresh-${access}`,
})

const ok = (body: unknown) => new Response(JSON.stringify(body), { status: 200 })

describe('auth store', () => {
  const fetchMock = vi.fn<typeof fetch>()

  beforeEach(() => {
    setActivePinia(createPinia())
    localStorage.clear()
    fetchMock.mockReset()
    vi.stubGlobal('fetch', fetchMock)
  })

  afterEach(() => vi.unstubAllGlobals())

  it('logs in and keeps the session across reloads', async () => {
    fetchMock.mockResolvedValueOnce(ok(tokens('a1')))

    await useAuthStore().login('host@queasy.test', 'pw')

    setActivePinia(createPinia())
    const reloaded = useAuthStore()
    expect(reloaded.isLoggedIn).toBe(true)
    expect(reloaded.email).toBe('host@queasy.test')
    expect(await reloaded.getAccessToken()).toBe('a1')
  })

  it('refreshes a token that is about to expire, once for concurrent callers', async () => {
    fetchMock.mockResolvedValueOnce(ok(tokens('old', 10))).mockResolvedValueOnce(ok(tokens('new')))
    const auth = useAuthStore()
    await auth.login('host@queasy.test', 'pw')

    const [first, second] = await Promise.all([auth.getAccessToken(), auth.getAccessToken()])

    expect([first, second]).toEqual(['new', 'new'])
    expect(fetchMock).toHaveBeenCalledTimes(2)
    expect(fetchMock.mock.calls[1]![0]).toBe('/api/auth/refresh')
  })

  it('signs out when the refresh token is rejected', async () => {
    fetchMock
      .mockResolvedValueOnce(ok(tokens('old', 10)))
      .mockResolvedValueOnce(new Response(null, { status: 401 }))
    const auth = useAuthStore()
    await auth.login('host@queasy.test', 'pw')

    expect(await auth.getAccessToken()).toBeNull()
    expect(auth.isLoggedIn).toBe(false)
  })

  it('sends the bearer token and retries once after a 401', async () => {
    fetchMock
      .mockResolvedValueOnce(ok(tokens('a1')))
      .mockResolvedValueOnce(new Response(null, { status: 401 }))
      .mockResolvedValueOnce(ok(tokens('a2')))
      .mockResolvedValueOnce(ok([{ id: 'q1' }]))
    await useAuthStore().login('host@queasy.test', 'pw')

    const quizzes = await api<{ id: string }[]>('/api/quizzes')

    expect(quizzes).toEqual([{ id: 'q1' }])
    const authHeaders = fetchMock.mock.calls
      .filter(([url]) => url === '/api/quizzes')
      .map(([, init]) => (init!.headers as Record<string, string>).Authorization)
    expect(authHeaders).toEqual(['Bearer a1', 'Bearer a2'])
  })
})
