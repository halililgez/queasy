<script setup lang="ts">
import { useI18n } from 'vue-i18n'

import { setLocale, supportedLocales, type Locale } from '@/i18n'

defineProps<{ tone?: 'light' | 'dark' }>()

const { t, locale } = useI18n()
</script>

<template>
  <div role="group" :aria-label="t('language.label')" class="flex gap-1 text-sm font-semibold">
    <button
      v-for="code in supportedLocales"
      :key="code"
      type="button"
      :lang="code"
      :aria-pressed="locale === code"
      :title="t(`language.${code}`)"
      class="rounded-md px-2 py-1 uppercase transition-colors"
      :class="
        locale === code
          ? tone === 'dark'
            ? 'bg-white text-ink'
            : 'bg-ink text-white'
          : tone === 'dark'
            ? 'text-white/70 hover:text-white'
            : 'text-ink/60 hover:text-ink'
      "
      @click="setLocale(code as Locale)"
    >
      {{ code }}
    </button>
  </div>
</template>
