import { describe, expect, it } from 'vitest'

import { ApiError, errorCodeOf, toApiError } from '@/api/errors'
import { hubError } from '@/test/fakeConnection'

const json = (status: number, body: unknown) =>
  new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/problem+json' },
  })

describe('toApiError', () => {
  it('reads the error code of a problem', async () => {
    const error = await toApiError(json(404, { title: 'Not Found', code: 'quiz.not_found' }))
    expect(error).toMatchObject({ status: 404, code: 'quiz.not_found' })
  })

  it('reads validation codes per field', async () => {
    const error = await toApiError(
      json(400, { errors: { title: ['…'] }, errorCodes: { title: ['quiz.title_required'] } }),
    )
    expect(error.code).toBe('validation')
    expect(error.fieldCodes).toEqual({ title: ['quiz.title_required'] })
  })

  it('turns Identity errors into auth codes', async () => {
    const error = await toApiError(
      json(400, { errors: { PasswordTooShort: ['…'], DuplicateUserName: ['…'] } }),
    )
    expect(Object.values(error.fieldCodes).flat()).toEqual([
      'auth.PasswordTooShort',
      'auth.DuplicateUserName',
    ])
  })

  it('treats an empty 401 as wrong credentials', async () => {
    expect((await toApiError(new Response(null, { status: 401 }))).code).toBe('auth.unauthorized')
  })
})

describe('errorCodeOf', () => {
  it('finds the code in a hub error', () => {
    expect(errorCodeOf(hubError('room.not_found'))).toBe('room.not_found')
  })

  it('passes API error codes through', () => {
    expect(errorCodeOf(new ApiError(404, 'quiz.not_found'))).toBe('quiz.not_found')
  })

  it('recognises network failures', () => {
    expect(errorCodeOf(new TypeError('Failed to fetch'))).toBe('network')
  })

  it('falls back to unknown', () => {
    expect(errorCodeOf('nope')).toBe('unknown')
  })
})
