<script setup lang="ts">
import { watchEffect } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterView, useRoute } from 'vue-router'

const { t } = useI18n()
const route = useRoute()

// The tab names the page, so screen reader users hear where a navigation took them.
watchEffect(() => {
  const app = t('app.name')
  document.title = route.meta.title ? `${t(route.meta.title)} – ${app}` : app
})
</script>

<template>
  <RouterView />
</template>
