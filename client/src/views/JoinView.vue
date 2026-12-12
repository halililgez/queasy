<script setup lang="ts">
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink, useRoute, useRouter } from 'vue-router'

import AppWordmark from '@/components/AppWordmark.vue'
import LanguageSwitcher from '@/components/LanguageSwitcher.vue'
import { useErrorText } from '@/composables/useErrorText'
import { usePlayerGameStore } from '@/stores/playerGame'

const { t } = useI18n()
const errorText = useErrorText()
const route = useRoute()
const router = useRouter()
const game = usePlayerGameStore()

const initialCode = typeof route.query.code === 'string' ? route.query.code : ''
const code = ref(initialCode.replace(/\D/g, '').slice(0, 6))
const nickname = ref('')
const busy = ref(false)

const canJoin = computed(
  () => code.value.length === 6 && nickname.value.trim().length >= 2 && !busy.value,
)

function onCodeInput(event: Event) {
  code.value = (event.target as HTMLInputElement).value.replace(/\D/g, '').slice(0, 6)
}

async function join() {
  busy.value = true
  try {
    await game.join(code.value, nickname.value.trim())
    await router.push({ name: 'play', params: { code: code.value } })
  } catch {
    // The store holds the error code; it is shown below the form.
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <main class="flex min-h-dvh flex-col bg-ink text-white">
    <header class="flex justify-end px-5 py-4">
      <LanguageSwitcher tone="dark" />
    </header>

    <div class="flex flex-1 flex-col items-center px-5 pt-[6vh] pb-10">
      <h1 class="mb-3"><AppWordmark size="xl" animate /></h1>
      <p class="mb-12 text-lg text-white/70">{{ t('app.tagline') }}</p>

      <form class="flex w-full max-w-sm flex-col gap-5" novalidate @submit.prevent="join">
        <h2 class="text-2xl font-bold">{{ t('join.title') }}</h2>

        <label class="flex flex-col gap-2 font-semibold">
          {{ t('join.code') }}
          <input
            :value="code"
            inputmode="numeric"
            autocomplete="off"
            maxlength="6"
            placeholder="000000"
            aria-describedby="code-hint"
            class="rounded-2xl bg-white px-5 py-4 text-center text-4xl font-extrabold tracking-[0.3em] text-ink tabular-nums placeholder:text-ink/20"
            @input="onCodeInput"
          />
          <span id="code-hint" class="text-sm font-normal text-white/60">{{ t('join.lead') }}</span>
        </label>

        <label class="flex flex-col gap-2 font-semibold">
          {{ t('join.nickname') }}
          <input
            v-model="nickname"
            maxlength="16"
            autocomplete="nickname"
            aria-describedby="nickname-hint"
            class="rounded-2xl bg-white px-5 py-4 text-2xl font-bold text-ink"
          />
          <span id="nickname-hint" class="text-sm font-normal text-white/60">{{
            t('join.nicknameHint')
          }}</span>
        </label>

        <p
          v-if="game.error"
          role="alert"
          class="rounded-xl bg-opt-a px-4 py-3 font-semibold text-ink"
        >
          {{ errorText(game.error) }}
        </p>

        <button
          type="submit"
          :disabled="!canJoin"
          class="rounded-2xl bg-opt-c px-5 py-4 text-2xl font-extrabold text-ink disabled:opacity-40"
        >
          {{ busy ? t('join.joining') : t('join.submit') }}
        </button>
      </form>

      <RouterLink
        :to="{ name: 'quizzes' }"
        class="mt-auto pt-12 font-semibold text-white/70 hover:text-white"
      >
        {{ t('join.host') }}
      </RouterLink>
    </div>
  </main>
</template>
