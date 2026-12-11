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

// Every error code the server can send, so a new one cannot ship untranslated.
const serverErrorCodes = [
  'room.not_found',
  'room.not_host',
  'room.not_a_player',
  'room.invalid_player_token',
  'room.closed',
  'game.wrong_phase',
  'game.no_players',
  'game.nickname_invalid',
  'game.nickname_taken',
  'game.player_not_found',
  'game.option_out_of_range',
  'game.answer_too_late',
  'game.already_answered',
  'game.question_still_open',
  'quiz.not_found',
  'quiz.title_required',
  'quiz.title_too_long',
  'quiz.questions_required',
  'quiz.too_many_questions',
  'quiz.question_text_required',
  'quiz.question_text_too_long',
  'quiz.options_count',
  'quiz.option_required',
  'quiz.option_too_long',
  'quiz.correct_option_invalid',
  'quiz.time_limit_out_of_range',
]

describe('locales', () => {
  it('define the same keys in every language', () => {
    expect(keys(tr).sort()).toEqual(keys(en).sort())
  })

  it('translate every server error code', () => {
    const translated = keys(en)
    expect(serverErrorCodes.filter((code) => !translated.includes(`errors.${code}`))).toEqual([])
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
