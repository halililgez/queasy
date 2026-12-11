<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { RouterLink, RouterView, useRouter } from 'vue-router'

import AppWordmark from '@/components/AppWordmark.vue'
import LanguageSwitcher from '@/components/LanguageSwitcher.vue'
import { useAuthStore } from '@/stores/auth'

const { t } = useI18n()
const auth = useAuthStore()
const router = useRouter()

async function signOut() {
  auth.logout()
  await router.push({ name: 'login' })
}
</script>

<template>
  <div class="min-h-dvh bg-paper text-ink">
    <header class="border-b border-ink/10 bg-white">
      <nav class="mx-auto flex max-w-4xl flex-wrap items-center gap-x-6 gap-y-2 px-5 py-3">
        <RouterLink :to="{ name: 'quizzes' }" class="mr-2"><AppWordmark /></RouterLink>
        <RouterLink
          :to="{ name: 'quizzes' }"
          class="font-semibold text-ink/60 hover:text-ink"
          exact-active-class="!text-ink underline decoration-opt-b decoration-4 underline-offset-8"
          >{{ t('host.nav.quizzes') }}</RouterLink
        >
        <RouterLink
          :to="{ name: 'history' }"
          class="font-semibold text-ink/60 hover:text-ink"
          active-class="!text-ink underline decoration-opt-b decoration-4 underline-offset-8"
          >{{ t('host.nav.history') }}</RouterLink
        >
        <div class="ml-auto flex items-center gap-4">
          <LanguageSwitcher />
          <span class="hidden text-sm text-ink/60 sm:inline">{{ auth.email }}</span>
          <button
            type="button"
            class="text-sm font-semibold text-ink/70 hover:text-ink"
            @click="signOut"
          >
            {{ t('host.nav.signOut') }}
          </button>
        </div>
      </nav>
    </header>
    <main class="mx-auto max-w-4xl px-5 py-10">
      <RouterView />
    </main>
  </div>
</template>
