import { defineStore } from 'pinia'
import { computed, ref } from 'vue'

import { toApiError } from '@/api/errors'
import type { AccessTokenResponse } from '@/api/types'

interface Session {
  email: string
  accessToken: string
  refreshToken: string
  /** Epoch milliseconds. */
  expiresAt: number
}

const storageKey = 'queasy.session'
/** Refresh a little early so a token never expires on its way to the server. */
const refreshMarginMs = 30_000

function load(): Session | null {
  try {
    return JSON.parse(localStorage.getItem(storageKey) ?? 'null') as Session | null
  } catch {
    return null
  }
}

async function post(path: string, body: unknown) {
  const response = await fetch(path, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })
  if (!response.ok) throw await toApiError(response)
  return response
}

/** The host's session: bearer tokens from ASP.NET Core Identity, kept in localStorage. */
export const useAuthStore = defineStore('auth', () => {
  const session = ref<Session | null>(load())
  let refreshing: Promise<string | null> | null = null

  const isLoggedIn = computed(() => session.value !== null)
  const email = computed(() => session.value?.email ?? null)

  function save(value: Session | null) {
    session.value = value
    if (value) localStorage.setItem(storageKey, JSON.stringify(value))
    else localStorage.removeItem(storageKey)
  }

  function accept(email: string, tokens: AccessTokenResponse) {
    save({
      email,
      accessToken: tokens.accessToken,
      refreshToken: tokens.refreshToken,
      expiresAt: Date.now() + tokens.expiresIn * 1000,
    })
  }

  async function login(email: string, password: string) {
    const response = await post('/api/auth/login', { email, password })
    accept(email, (await response.json()) as AccessTokenResponse)
  }

  async function register(email: string, password: string) {
    await post('/api/auth/register', { email, password })
    await login(email, password)
  }

  function logout() {
    save(null)
  }

  /** Swaps the refresh token for new tokens. Concurrent callers share one request. */
  function refresh(): Promise<string | null> {
    const current = session.value
    if (!current) return Promise.resolve(null)

    refreshing ??= post('/api/auth/refresh', { refreshToken: current.refreshToken })
      .then(async (response) => {
        accept(current.email, (await response.json()) as AccessTokenResponse)
        return session.value!.accessToken
      })
      .catch(() => {
        logout()
        return null
      })
      .finally(() => {
        refreshing = null
      })

    return refreshing
  }

  /** A token that is valid for at least a little while, refreshing it first when needed. */
  async function getAccessToken(): Promise<string | null> {
    const current = session.value
    if (!current) return null
    if (current.expiresAt - Date.now() > refreshMarginMs) return current.accessToken
    return refresh()
  }

  return { isLoggedIn, email, login, register, logout, refresh, getAccessToken }
})
