import { useI18n } from 'vue-i18n'

/** Translates a server error code (`room.not_found`, `auth.PasswordTooShort`, …) for display. */
export function useErrorText() {
  const { t, te } = useI18n()
  return (code: string | null | undefined) => {
    if (!code) return ''
    const key = `errors.${code}`
    return te(key) ? t(key) : t('errors.unknown')
  }
}
