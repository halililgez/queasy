import { describe, expect, it } from 'vitest'

import { detectLocale } from '../index'
import en from '../locales/en'
import tr from '../locales/tr'

function keys(messages: object, prefix = ''): string[] {
  return Object.entries(messages).flatMap(([key, value]) =>
    typeof value === 'object' && value !== null
      ? keys(value, `${prefix}${key}.`)
      : [`${prefix}${key}`],
  )
}

const storage = (value: string | null) => ({ getItem: () => value })

describe('locales', () => {
  it('define the same keys in every language', () => {
    expect(keys(tr).sort()).toEqual(keys(en).sort())
  })
})

describe('detectLocale', () => {
  it('prefers the stored choice', () => {
    expect(detectLocale(storage('tr'), ['en-US'])).toBe('tr')
  })

  it('falls back to the first supported browser language', () => {
    expect(detectLocale(storage(null), ['de-DE', 'tr-TR', 'en'])).toBe('tr')
  })

  it('ignores an unsupported stored value', () => {
    expect(detectLocale(storage('xx'), ['en-GB'])).toBe('en')
  })

  it('defaults to English', () => {
    expect(detectLocale(storage(null), ['de-DE'])).toBe('en')
  })
})
