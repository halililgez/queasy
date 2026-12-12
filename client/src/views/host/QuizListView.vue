<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink, useRouter } from 'vue-router'

import { errorCodeOf } from '@/api/errors'
import { quizzesApi } from '@/api/quizzes'
import type { QuizSummary } from '@/api/types'
import { useErrorText } from '@/composables/useErrorText'
import { useHostGameStore } from '@/stores/hostGame'

const { t, d } = useI18n()
const errorText = useErrorText()
const router = useRouter()
const game = useHostGameStore()

const quizzes = ref<QuizSummary[] | null>(null)
const error = ref<string | null>(null)
const starting = ref<string | null>(null)

async function load() {
  error.value = null
  try {
    quizzes.value = await quizzesApi.list()
  } catch (cause) {
    error.value = errorCodeOf(cause)
  }
}

async function start(quiz: QuizSummary) {
  starting.value = quiz.id
  const code = await game.create(quiz.id)
  starting.value = null
  if (code) await router.push({ name: 'host-game', params: { code } })
  else error.value = game.error
}

async function remove(quiz: QuizSummary) {
  if (!confirm(t('host.quizzes.confirmDelete', { title: quiz.title }))) return
  try {
    await quizzesApi.remove(quiz.id)
    quizzes.value = quizzes.value?.filter((q) => q.id !== quiz.id) ?? null
  } catch (cause) {
    error.value = errorCodeOf(cause)
  }
}

onMounted(load)
</script>

<template>
  <section class="flex flex-col gap-8">
    <div class="flex flex-wrap items-center justify-between gap-4">
      <h1 class="text-4xl font-extrabold">{{ t('host.quizzes.title') }}</h1>
      <RouterLink
        :to="{ name: 'quiz-new' }"
        class="rounded-xl bg-ink px-5 py-3 font-bold text-white"
      >
        {{ t('host.quizzes.create') }}
      </RouterLink>
    </div>

    <p v-if="error" role="alert" class="flex items-center gap-4 rounded-xl bg-opt-a/15 px-4 py-3">
      {{ errorText(error) }}
      <button v-if="!quizzes" type="button" class="font-bold underline" @click="load">
        {{ t('common.retry') }}
      </button>
    </p>

    <p v-if="!quizzes && !error" class="text-ink/60">{{ t('common.loading') }}</p>

    <div v-else-if="quizzes?.length === 0" class="flex max-w-md flex-col items-start gap-5">
      <p class="text-lg text-ink/70">{{ t('host.quizzes.empty') }}</p>
      <RouterLink
        :to="{ name: 'quiz-new' }"
        class="rounded-xl bg-opt-b px-5 py-3 font-bold text-ink"
      >
        {{ t('host.quizzes.createFirst') }}
      </RouterLink>
    </div>

    <ul v-else-if="quizzes" class="flex flex-col divide-y divide-ink/10 border-y border-ink/10">
      <li
        v-for="quiz in quizzes"
        :key="quiz.id"
        class="flex flex-wrap items-center gap-x-6 gap-y-3 py-5"
      >
        <div class="min-w-0 flex-1">
          <RouterLink
            :to="{ name: 'quiz-edit', params: { id: quiz.id } }"
            class="block truncate text-xl font-bold hover:underline"
            >{{ quiz.title }}</RouterLink
          >
          <p class="text-sm text-ink/60">
            {{ t('common.questions', quiz.questionCount) }},
            {{ t('host.quizzes.updated', { date: d(new Date(quiz.updatedAt), 'short') }) }}
          </p>
        </div>
        <div class="flex items-center gap-2">
          <button
            type="button"
            class="rounded-lg px-3 py-2 font-semibold text-ink/60 hover:text-opt-a"
            @click="remove(quiz)"
          >
            {{ t('common.delete') }}
          </button>
          <RouterLink
            :to="{ name: 'quiz-edit', params: { id: quiz.id } }"
            class="rounded-lg border-2 border-ink/15 px-4 py-2 font-semibold hover:border-ink"
            >{{ t('host.quizzes.edit') }}</RouterLink
          >
          <button
            type="button"
            :disabled="starting !== null"
            class="rounded-lg bg-opt-b px-4 py-2 font-bold text-ink disabled:opacity-50"
            @click="start(quiz)"
          >
            {{ starting === quiz.id ? t('host.quizzes.starting') : t('host.quizzes.start') }}
          </button>
        </div>
      </li>
    </ul>
  </section>
</template>
