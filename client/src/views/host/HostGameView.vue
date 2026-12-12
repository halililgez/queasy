<script setup lang="ts">
import { computed, onMounted, toRef } from 'vue'
import { useI18n } from 'vue-i18n'
import { RouterLink } from 'vue-router'

import ConnectionBanner from '@/components/ConnectionBanner.vue'
import CountdownRing from '@/components/CountdownRing.vue'
import LanguageSwitcher from '@/components/LanguageSwitcher.vue'
import OptionTile from '@/components/OptionTile.vue'
import PodiumView from '@/components/PodiumView.vue'
import StandingsList from '@/components/StandingsList.vue'
import { optionBackgrounds, optionLetters } from '@/components/options'
import { useCountdown } from '@/composables/useCountdown'
import { focusHeading } from '@/composables/focusHeading'
import { useErrorText } from '@/composables/useErrorText'
import { useHostGameStore } from '@/stores/hostGame'

const props = defineProps<{ code: string }>()

const { t } = useI18n()
const errorText = useErrorText()
const game = useHostGameStore()
const { remainingMs } = useCountdown(toRef(game, 'deadline'))

const joinHost = window.location.host
const codeDigits = computed(() => [...props.code])
const maxVotes = computed(() => Math.max(1, ...(game.result?.distribution ?? [])))

const nextLabel = computed(() => {
  if (game.phase === 'Reveal') return t('host.game.showLeaderboard')
  return game.isLastQuestion ? t('host.game.showResults') : t('host.game.nextQuestion')
})

function end() {
  if (confirm(t('host.game.confirmEnd'))) void game.cancel()
}

onMounted(() => game.resume(props.code))
</script>

<template>
  <main class="flex min-h-dvh flex-col bg-ink text-white">
    <ConnectionBanner
      :status="game.status"
      :reconnecting="t('host.game.reconnecting')"
      :disconnected="t('host.game.disconnected')"
      :retry-label="t('common.retry')"
      @retry="game.resume(code)"
    />

    <header class="flex items-center gap-6 px-8 py-5 text-lg">
      <span v-if="game.lobby?.quizTitle" class="truncate font-semibold text-white/70">{{
        game.lobby.quizTitle
      }}</span>
      <span
        v-if="
          game.question &&
          (game.phase === 'Question' || game.phase === 'Reveal' || game.phase === 'Leaderboard')
        "
        class="font-semibold text-white/70 tabular-nums"
      >
        {{
          t('host.game.question', {
            n: game.question.index + 1,
            total: game.question.totalQuestions,
          })
        }}
      </span>
      <div class="ml-auto flex items-center gap-4">
        <LanguageSwitcher tone="dark" />
        <button
          v-if="game.phase && game.phase !== 'Finished' && game.phase !== 'Cancelled'"
          type="button"
          class="rounded-lg px-3 py-1.5 text-base font-semibold text-white/60 hover:text-white"
          @click="end"
        >
          {{ t('host.game.endGame') }}
        </button>
      </div>
    </header>

    <Transition name="screen" mode="out-in" @after-enter="focusHeading">
      <!-- Lobby: the room code is the thing everyone in the room has to read. -->
      <section
        v-if="game.phase === 'Lobby'"
        class="flex flex-1 flex-col items-center gap-10 px-8 pb-10"
      >
        <div class="flex flex-col items-center gap-4">
          <p class="text-2xl text-white/80">{{ t('host.game.joinAt', { host: joinHost }) }}</p>
          <p class="sr-only">{{ t('host.game.roomCode') }}: {{ code }}</p>
          <div class="flex gap-2 sm:gap-3" aria-hidden="true">
            <span
              v-for="(digit, i) in codeDigits"
              :key="i"
              class="grid h-28 w-20 place-items-center rounded-2xl text-7xl font-extrabold text-ink sm:h-36 sm:w-24 sm:text-8xl"
              :class="optionBackgrounds[i % 4]"
              >{{ digit }}</span
            >
          </div>
        </div>

        <div class="flex w-full max-w-5xl flex-1 flex-col items-center gap-5">
          <p class="text-xl font-semibold" aria-live="polite">
            {{
              game.players.length
                ? t('common.players', game.players.length)
                : t('host.game.waiting')
            }}
          </p>
          <ul class="flex flex-wrap justify-center gap-3">
            <li
              v-for="player in game.players"
              :key="player.id"
              class="pop rounded-full bg-white px-5 py-2 text-2xl font-bold text-ink"
              :class="!player.isConnected && 'opacity-40'"
            >
              {{ player.nickname }}
              <span v-if="!player.isConnected" class="text-base font-normal"
                >({{ t('host.game.offline') }})</span
              >
            </li>
          </ul>
        </div>

        <button
          type="button"
          :disabled="game.players.length === 0 || game.busy"
          class="rounded-2xl bg-white px-10 py-4 text-2xl font-extrabold text-ink disabled:opacity-30"
          @click="game.start()"
        >
          {{ t('host.game.start') }}
        </button>
      </section>

      <!-- Question and reveal share the layout: the reveal fills in what the question left open. -->
      <section
        v-else-if="(game.phase === 'Question' || game.phase === 'Reveal') && game.question"
        class="flex flex-1 flex-col gap-8 px-8 pb-8"
      >
        <div class="flex items-start gap-8">
          <h1 class="flex-1 text-4xl leading-tight font-bold text-balance sm:text-5xl">
            {{ game.question.text }}
          </h1>
          <CountdownRing
            v-if="game.phase === 'Question'"
            :remaining-ms="remainingMs"
            :total-seconds="game.question.timeLimitSeconds"
            :size="128"
          />
        </div>

        <div class="grid flex-1 content-center gap-4 sm:grid-cols-2">
          <div v-for="(option, i) in game.question.options" :key="i" class="flex flex-col gap-2">
            <OptionTile
              :index="i"
              :text="option"
              size="stage"
              :correct="game.phase === 'Reveal' && game.result?.correctOptionIndex === i"
              :dim="game.phase === 'Reveal' && game.result?.correctOptionIndex !== i"
            />
            <div v-if="game.phase === 'Reveal' && game.result" class="flex items-center gap-3">
              <div class="h-4 flex-1 overflow-hidden rounded-full bg-white/10">
                <div
                  class="grow-bar h-full rounded-full"
                  :class="optionBackgrounds[i]"
                  :style="{ width: `${(100 * (game.result.distribution[i] ?? 0)) / maxVotes}%` }"
                />
              </div>
              <span class="w-10 text-right text-2xl font-bold tabular-nums">{{
                game.result.distribution[i] ?? 0
              }}</span>
              <span class="sr-only">{{
                t('host.game.answersFor', {
                  n: game.result.distribution[i] ?? 0,
                  option: optionLetters[i],
                })
              }}</span>
            </div>
          </div>
        </div>

        <footer class="flex items-center justify-between gap-4 text-2xl">
          <p
            v-if="game.phase === 'Question' && game.progress"
            aria-live="polite"
            class="font-semibold tabular-nums"
          >
            {{
              t('host.game.answered', {
                answered: game.progress.answered,
                total: game.progress.totalPlayers,
              })
            }}
          </p>
          <button
            v-if="game.phase === 'Reveal'"
            type="button"
            :disabled="game.busy"
            class="ml-auto rounded-2xl bg-white px-8 py-4 font-extrabold text-ink disabled:opacity-30"
            @click="game.next()"
          >
            {{ nextLabel }}
          </button>
        </footer>
      </section>

      <section
        v-else-if="game.phase === 'Leaderboard' && game.leaderboard"
        class="flex flex-1 flex-col gap-8 px-8 pb-8"
      >
        <h1 class="text-5xl font-extrabold">{{ t('host.game.leaderboard') }}</h1>
        <div class="mx-auto w-full max-w-3xl flex-1">
          <StandingsList :standings="game.leaderboard.standings" />
        </div>
        <button
          type="button"
          :disabled="game.busy"
          class="self-end rounded-2xl bg-white px-8 py-4 text-2xl font-extrabold text-ink disabled:opacity-30"
          @click="game.next()"
        >
          {{ nextLabel }}
        </button>
      </section>

      <section
        v-else-if="game.phase === 'Finished' && game.leaderboard"
        class="flex flex-1 flex-col items-center gap-12 px-8 pb-10"
      >
        <h1 class="text-5xl font-extrabold">{{ t('host.game.finished') }}</h1>
        <div class="w-full max-w-4xl"><PodiumView :standings="game.leaderboard.standings" /></div>
        <div v-if="game.leaderboard.standings.length > 3" class="w-full max-w-3xl">
          <StandingsList :standings="game.leaderboard.standings.slice(3)" :limit="7" />
        </div>
        <RouterLink
          :to="{ name: 'quizzes' }"
          class="rounded-2xl bg-white px-8 py-4 text-xl font-extrabold text-ink"
        >
          {{ t('host.game.backToQuizzes') }}
        </RouterLink>
      </section>

      <section
        v-else-if="game.phase === 'Cancelled'"
        class="flex flex-1 flex-col items-center justify-center gap-6 px-8"
      >
        <h1 class="text-5xl font-extrabold">{{ t('cancelled.title') }}</h1>
        <p class="text-2xl text-white/80">
          {{ t(`cancelled.${game.cancelReason ?? 'HostCancelled'}`) }}
        </p>
        <RouterLink
          :to="{ name: 'quizzes' }"
          class="rounded-2xl bg-white px-8 py-4 text-xl font-extrabold text-ink"
        >
          {{ t('host.game.backToQuizzes') }}
        </RouterLink>
      </section>

      <section
        v-else-if="game.error"
        class="flex flex-1 flex-col items-center justify-center gap-6 px-8"
      >
        <p class="text-2xl">{{ errorText(game.error) }}</p>
        <RouterLink
          :to="{ name: 'quizzes' }"
          class="rounded-2xl bg-white px-8 py-4 text-xl font-extrabold text-ink"
        >
          {{ t('host.game.backToQuizzes') }}
        </RouterLink>
      </section>

      <p v-else class="flex flex-1 items-center justify-center text-2xl text-white/60">
        {{ t('common.loading') }}
      </p>
    </Transition>

    <p
      v-if="game.error && game.phase"
      role="alert"
      class="fixed inset-x-0 bottom-0 bg-opt-a px-6 py-3 text-center text-lg font-semibold text-ink"
    >
      {{ errorText(game.error) }}
    </p>
  </main>
</template>

<style scoped>
.pop {
  animation: pop 320ms cubic-bezier(0.3, 1.6, 0.5, 1) both;
}

@keyframes pop {
  from {
    scale: 0.6;
    opacity: 0;
  }
}

.grow-bar {
  animation: grow 700ms cubic-bezier(0.2, 0.8, 0.2, 1) both;
  transform-origin: left;
}

@keyframes grow {
  from {
    transform: scaleX(0);
  }
}
</style>
