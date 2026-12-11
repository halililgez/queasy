<script setup lang="ts">
import { useI18n } from 'vue-i18n'

import { setLocale, supportedLocales, type Locale } from '@/i18n'

const { t, locale } = useI18n()

function onChange(event: Event) {
  setLocale((event.target as HTMLSelectElement).value as Locale)
}
</script>

<template>
  <label class="flex items-center gap-2 text-sm">
    <span class="sr-only">{{ t('language.label') }}</span>
    <select
      :value="locale"
      class="rounded-md border border-slate-300 bg-white px-2 py-1"
      @change="onChange"
    >
      <option v-for="code in supportedLocales" :key="code" :value="code">
        {{ t(`language.${code}`) }}
      </option>
    </select>
  </label>
</template>
