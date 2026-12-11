<script setup lang="ts">
import { useI18n } from 'vue-i18n'

const { t } = useI18n()
</script>

<template>
  <main class="flex min-h-dvh flex-col items-center justify-center gap-2 p-6 text-center">
    <h1 class="text-4xl font-bold">{{ t('app.name') }}</h1>
    <p class="text-slate-600">{{ t('app.tagline') }}</p>
  </main>
</template>
