<script setup lang="ts">
import { computed, onMounted, ref, toRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink, useRouter } from 'vue-router'

import ConnectionBanner from '@/components/ConnectionBanner.vue'
import CountdownRing from '@/components/CountdownRing.vue'
import OptionTile from '@/components/OptionTile.vue'
import PodiumView from '@/components/PodiumView.vue'
import { useCountdown } from '@/composables/useCountdown'
import { focusHeading } from '@/composables/focusHeading'
import { useErrorText } from '@/composables/useErrorText'
import { usePlayerGameStore } from '@/stores/playerGame'

const props = defineProps<{ code: string }>()

const { t } = useI18n()
const errorText = useErrorText()
const router = useRouter()
const game = usePlayerGameStore()
const { remainingMs } = useCountdown(toRef(game, 'deadline'))

const checking = ref(true)
const missing = ref(false)

const outcome = computed(() => {
  const result = game.result
  if (!result) return null
  if (result.chosenOptionIndex === null) return 'noAnswer'
  return result.isCorrect ? 'correct' : 'wrong'
})

async function leave() {
  await game.leave()
  await router.push({ name: 'home' })
}

onMounted(async () => {
  // After a reload or a link: come back as the same player with the stored token.
  if (game.roomCode !== props.code || !game.isInGame) {
    missing.value = !(await game.rejoin(props.code))
  }
  checking.value = false
})
</script>

<template>
  <main
    class="flex min-h-dvh flex-col transition-colors duration-500"
    :class="
      game.phase === 'Reveal' && outcome === 'correct'
        ? 'bg-right text-ink'
        : game.phase === 'Reveal' && outcome !== null
          ? 'bg-wrong text-ink'
          : 'bg-ink text-white'
    "
  >
    <ConnectionBanner
      :status="game.status"
      :reconnecting="t('player.reconnecting')"
      :disconnected="t('player.disconnected')"
      :retry-label="t('common.retry')"
      @retry="game.rejoin(code)"
    />
    <p
      v-if="
        !game.hostConnected && game.phase && game.phase !== 'Finished' && game.phase !== 'Cancelled'
      "
      role="status"
      class="bg-white/10 px-4 py-2 text-center text-sm"
    >
      {{ t('player.hostAway') }}
    </p>

    <header
      v-if="game.phase"
      class="flex items-center gap-3 px-5 py-4 text-sm font-semibold opacity-80"
    >
      <span class="truncate">{{ game.nickname }}</span>
      <span v-if="game.standing" class="ml-auto tabular-nums"
        >{{ t('player.score') }}: {{ game.standing.score }}</span
      >
    </header>

    <Transition name="screen" mode="out-in" @after-enter="focusHeading">
      <p v-if="checking" class="flex flex-1 items-center justify-center text-white/60">
        {{ t('common.loading') }}
      </p>

      <section
        v-else-if="missing || !game.phase"
        class="flex flex-1 flex-col items-center justify-center gap-6 px-6 text-center"
      >
        <p class="text-xl">{{ game.error ? errorText(game.error) : t('player.noGame') }}</p>
        <RouterLink
          :to="{ name: 'home', query: { code } }"
          class="rounded-2xl bg-opt-c px-6 py-3 font-bold text-ink"
        >
          {{ t('common.backHome') }}
        </RouterLink>
      </section>

      <section
        v-else-if="game.phase === 'Lobby'"
        class="flex flex-1 flex-col items-center justify-center gap-4 px-6 text-center"
      >
        <p class="text-lg text-white/70">{{ game.quizTitle }}</p>
        <h1 class="text-4xl font-extrabold">{{ t('player.youAre', { name: game.nickname }) }}</h1>
        <p class="max-w-xs text-lg text-white/80">{{ t('player.waitingToStart') }}</p>
      </section>

      <section
        v-else-if="game.phase === 'Question' && game.question"
        class="flex flex-1 flex-col gap-5 px-4 pb-5"
      >
        <div class="flex items-center gap-4">
          <div class="min-w-0 flex-1">
            <p class="text-sm text-white/60">
              {{
                t('player.question', {
                  n: game.question.index + 1,
                  total: game.question.totalQuestions,
                })
              }}
            </p>
            <h1 class="text-xl leading-snug font-bold">{{ game.question.text }}</h1>
          </div>
          <CountdownRing
            :remaining-ms="remainingMs"
            :total-seconds="game.question.timeLimitSeconds"
            :size="64"
          />
        </div>

        <div
          class="grid flex-1 auto-rows-fr gap-3"
          :class="game.question.options.length > 2 && 'grid-cols-2'"
        >
          <button
            v-for="(option, i) in game.question.options"
            :key="i"
            type="button"
            :disabled="game.hasAnswered"
            :aria-pressed="game.chosenOption === i"
            class="flex text-left disabled:cursor-default [&>*]:flex-1"
            @click="game.answer(i)"
          >
            <OptionTile
              :index="i"
              :text="option"
              size="phone"
              :chosen="game.chosenOption === i"
              :dim="game.hasAnswered && game.chosenOption !== i"
            />
          </button>
        </div>

        <p v-if="game.hasAnswered" role="status" class="text-center text-lg font-semibold">
          {{ t('player.answered') }}
          <span class="block text-base font-normal text-white/60">{{
            t('player.answeredHint')
          }}</span>
        </p>
        <p
          v-if="game.error"
          role="alert"
          class="rounded-xl bg-opt-a px-4 py-2 text-center font-semibold text-ink"
        >
          {{ errorText(game.error) }}
        </p>
      </section>

      <section
        v-else-if="game.phase === 'Reveal' && game.result"
        class="flex flex-1 flex-col items-center justify-center gap-3 px-6 text-center"
        aria-live="assertive"
      >
        <h1 class="text-6xl font-extrabold">{{ t(`player.${outcome}`) }}</h1>
        <p v-if="game.result.points > 0" class="text-4xl font-extrabold tabular-nums">
          {{ t('player.gained', { n: game.result.points }) }}
        </p>
        <p class="mt-6 text-xl font-semibold">
          {{ t('player.rank', { rank: game.result.rank, total: game.result.totalPlayers }) }}
        </p>
      </section>

      <section
        v-else-if="game.phase === 'Leaderboard' && game.standing"
        class="flex flex-1 flex-col items-center justify-center gap-3 px-6 text-center"
      >
        <p class="text-8xl font-extrabold tabular-nums">#{{ game.standing.rank }}</p>
        <p class="text-xl">
          {{ t('player.rank', { rank: game.standing.rank, total: game.standing.totalPlayers }) }}
        </p>
        <p class="text-lg text-white/70 tabular-nums">
          {{ t('common.points', game.standing.score) }}
        </p>
      </section>

      <section
        v-else-if="game.phase === 'Finished' && game.standing"
        class="flex flex-1 flex-col items-center gap-10 px-5 pt-8 pb-10 text-center"
      >
        <div>
          <p class="text-8xl font-extrabold tabular-nums">#{{ game.standing.rank }}</p>
          <p class="text-xl">
            {{
              t('player.finalRank', { rank: game.standing.rank, total: game.standing.totalPlayers })
            }}
          </p>
          <p class="text-lg text-white/70 tabular-nums">
            {{ t('common.points', game.standing.score) }}
          </p>
        </div>
        <div v-if="game.podium?.length" class="w-full max-w-sm">
          <h2 class="sr-only">{{ t('player.podium') }}</h2>
          <PodiumView :standings="game.podium" compact />
        </div>
        <button
          type="button"
          class="mt-auto rounded-2xl bg-white px-6 py-3 font-bold text-ink"
          @click="leave"
        >
          {{ t('player.leave') }}
        </button>
      </section>

      <section
        v-else-if="game.phase === 'Cancelled'"
        class="flex flex-1 flex-col items-center justify-center gap-5 px-6 text-center"
      >
        <h1 class="text-4xl font-extrabold">{{ t('cancelled.title') }}</h1>
        <p class="text-lg text-white/80">
          {{ t(`cancelled.${game.cancelReason ?? 'HostCancelled'}`) }}
        </p>
        <button
          type="button"
          class="rounded-2xl bg-opt-c px-6 py-3 font-bold text-ink"
          @click="leave"
        >
          {{ t('common.backHome') }}
        </button>
      </section>
    </Transition>
  </main>
</template>
