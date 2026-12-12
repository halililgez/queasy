<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink } from 'vue-router'

import { errorCodeOf } from '@/api/errors'
import { gamesApi } from '@/api/quizzes'
import type { GameHistoryEntry } from '@/api/types'
import { useErrorText } from '@/composables/useErrorText'

const { t, d } = useI18n()
const errorText = useErrorText()

const games = ref<GameHistoryEntry[] | null>(null)
const error = ref<string | null>(null)

async function load() {
  error.value = null
  try {
    games.value = await gamesApi.history()
  } catch (cause) {
    error.value = errorCodeOf(cause)
  }
}

onMounted(load)
</script>

<template>
  <section class="flex flex-col gap-8">
    <h1 class="text-4xl font-extrabold">{{ t('host.history.title') }}</h1>

    <p v-if="error" role="alert" class="flex items-center gap-4 rounded-xl bg-opt-a/15 px-4 py-3">
      {{ errorText(error) }}
      <button type="button" class="font-bold underline" @click="load">
        {{ t('common.retry') }}
      </button>
    </p>
    <p v-else-if="!games" class="text-ink/60">{{ t('common.loading') }}</p>
    <div v-else-if="games.length === 0" class="flex flex-col items-start gap-5">
      <p class="text-lg text-ink/70">{{ t('host.history.empty') }}</p>
      <RouterLink
        :to="{ name: 'quizzes' }"
        class="rounded-xl border-2 border-ink/15 px-5 py-3 font-bold hover:border-ink"
      >
        {{ t('host.history.toQuizzes') }}
      </RouterLink>
    </div>

    <ul v-else class="flex flex-col divide-y divide-ink/10 border-y border-ink/10">
      <li
        v-for="game in games"
        :key="game.id"
        class="flex flex-wrap items-baseline gap-x-6 gap-y-2 py-5"
      >
        <div class="min-w-0 flex-1">
          <p class="truncate text-xl font-bold">{{ game.quizTitle }}</p>
          <p class="text-sm text-ink/60">
            <time :datetime="game.finishedAt">{{ d(new Date(game.finishedAt), 'long') }}</time>,
            {{ t('host.history.players', game.playerCount) }}
          </p>
        </div>
        <ol class="flex flex-wrap gap-2 text-sm">
          <li
            v-for="(entry, i) in game.podium"
            :key="entry.playerId"
            class="rounded-full px-3 py-1 font-semibold"
            :class="['bg-opt-c', 'bg-opt-b', 'bg-opt-d'][i]"
          >
            {{ entry.rank }}. {{ entry.nickname }}
            <span class="tabular-nums opacity-70">{{ entry.score }}</span>
          </li>
        </ol>
      </li>
    </ul>
  </section>
</template>
