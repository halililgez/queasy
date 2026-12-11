import { createI18n } from 'vue-i18n'

import en from './locales/en'
import tr from './locales/tr'

export type MessageSchema = typeof en

export const supportedLocales = ['en', 'tr'] as const
export type Locale = (typeof supportedLocales)[number]

const storageKey = 'queasy.locale'

function isLocale(value: string | null): value is Locale {
  return supportedLocales.includes(value as Locale)
}

/** Stored choice first, then the browser language, then English. */
export function detectLocale(
  storage: Pick<Storage, 'getItem'> = localStorage,
  languages: readonly string[] = navigator.languages,
): Locale {
  const stored = storage.getItem(storageKey)
  if (isLocale(stored)) return stored

  const browser = languages
    .map((language) => language.split('-')[0]!.toLowerCase())
    .find((language) => isLocale(language))

  return (browser as Locale | undefined) ?? 'en'
}

export const i18n = createI18n<[MessageSchema], Locale, false>({
  legacy: false,
  locale: detectLocale(),
  fallbackLocale: 'en',
  messages: { en, tr },
  datetimeFormats: {
    en: {
      short: { dateStyle: 'medium' },
      long: { dateStyle: 'medium', timeStyle: 'short' },
    },
    tr: {
      short: { dateStyle: 'medium' },
      long: { dateStyle: 'medium', timeStyle: 'short' },
    },
  },
})

export function setLocale(locale: Locale) {
  i18n.global.locale.value = locale
  localStorage.setItem(storageKey, locale)
  document.documentElement.lang = locale
}
