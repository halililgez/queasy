<script setup lang="ts">
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink, useRoute, useRouter } from 'vue-router'

import { ApiError, errorCodeOf } from '@/api/errors'
import AppWordmark from '@/components/AppWordmark.vue'
import LanguageSwitcher from '@/components/LanguageSwitcher.vue'
import { useErrorText } from '@/composables/useErrorText'
import { useAuthStore } from '@/stores/auth'

const props = defineProps<{ mode: 'login' | 'register' }>()

const { t } = useI18n()
const errorText = useErrorText()
const auth = useAuthStore()
const route = useRoute()
const router = useRouter()

const email = ref('')
const password = ref('')
const busy = ref(false)
const errors = ref<string[]>([])

const isRegister = computed(() => props.mode === 'register')

async function submit() {
  busy.value = true
  errors.value = []
  try {
    if (isRegister.value) await auth.register(email.value, password.value)
    else await auth.login(email.value, password.value)

    const redirect = typeof route.query.redirect === 'string' ? route.query.redirect : null
    await router.push(redirect?.startsWith('/') ? redirect : { name: 'quizzes' })
  } catch (error) {
    errors.value =
      error instanceof ApiError && Object.keys(error.fieldCodes).length > 0
        ? Object.values(error.fieldCodes).flat()
        : [errorCodeOf(error)]
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <main class="flex min-h-dvh flex-col bg-paper text-ink">
    <header class="flex items-center justify-between px-5 py-4">
      <RouterLink :to="{ name: 'home' }"><AppWordmark /></RouterLink>
      <LanguageSwitcher />
    </header>

    <div class="flex flex-1 items-start justify-center px-5 pt-[8vh]">
      <form class="flex w-full max-w-sm flex-col gap-5" novalidate @submit.prevent="submit">
        <h1 class="text-3xl font-extrabold">
          {{ isRegister ? t('host.auth.registerTitle') : t('host.auth.loginTitle') }}
        </h1>

        <label class="flex flex-col gap-1.5 font-semibold">
          {{ t('host.auth.email') }}
          <input
            v-model.trim="email"
            type="email"
            autocomplete="email"
            required
            class="rounded-xl border-2 border-ink/15 bg-white px-4 py-3 font-normal focus:border-ink focus:outline-none"
          />
        </label>

        <label class="flex flex-col gap-1.5 font-semibold">
          {{ t('host.auth.password') }}
          <input
            v-model="password"
            type="password"
            :autocomplete="isRegister ? 'new-password' : 'current-password'"
            required
            aria-describedby="password-hint"
            class="rounded-xl border-2 border-ink/15 bg-white px-4 py-3 font-normal focus:border-ink focus:outline-none"
          />
          <span v-if="isRegister" id="password-hint" class="text-sm font-normal text-ink/60">
            {{ t('host.auth.passwordHint') }}
          </span>
        </label>

        <ul
          v-if="errors.length"
          role="alert"
          class="flex flex-col gap-1 rounded-xl bg-opt-a/15 px-4 py-3 text-sm"
        >
          <li v-for="code in errors" :key="code">{{ errorText(code) }}</li>
        </ul>

        <button
          type="submit"
          :disabled="busy || !email || !password"
          class="rounded-xl bg-ink px-5 py-3 text-lg font-bold text-white disabled:opacity-40"
        >
          {{ isRegister ? t('host.auth.register') : t('host.auth.login') }}
        </button>

        <RouterLink
          :to="{ name: isRegister ? 'login' : 'register', query: route.query }"
          class="text-center font-semibold underline decoration-opt-b decoration-2 underline-offset-4"
        >
          {{ isRegister ? t('host.auth.toLogin') : t('host.auth.toRegister') }}
        </RouterLink>
        <RouterLink :to="{ name: 'home' }" class="text-center text-sm text-ink/60 hover:text-ink">
          {{ t('host.auth.play') }}
        </RouterLink>
      </form>
    </div>
  </main>
</template>
