import { defineStore } from 'pinia'
import { computed, ref } from 'vue'

import { errorCodeOf } from '@/api/errors'
import type {
  GameCancelReason,
  GamePhase,
  PlayerFinalResult,
  PlayerGameState,
  PlayerJoined,
  PlayerResult,
  PlayerStanding,
  QuestionView,
  Standing,
} from '@/api/types'
import { createConnection, type ConnectionStatus, type GameConnection } from '@/realtime/connection'

const tokenKey = (roomCode: string) => `queasy.player.${roomCode}`

/** Everything on a player's phone, kept in step with the server over the player hub. */
export const usePlayerGameStore = defineStore('playerGame', () => {
  const roomCode = ref<string | null>(null)
  const nickname = ref('')
  const quizTitle = ref('')
  const phase = ref<GamePhase | null>(null)
  const question = ref<QuestionView | null>(null)
  /** `performance.now()` time when the current question closes, as far as this device can tell. */
  const deadline = ref<number | null>(null)
  const hasAnswered = ref(false)
  const chosenOption = ref<number | null>(null)
  const result = ref<PlayerResult | null>(null)
  const standing = ref<PlayerStanding | null>(null)
  const podium = ref<Standing[] | null>(null)
  const cancelReason = ref<GameCancelReason | null>(null)
  const hostConnected = ref(true)
  const status = ref<ConnectionStatus>('idle')
  const error = ref<string | null>(null)

  let connection: GameConnection | null = null

  const isInGame = computed(() => phase.value !== null)

  function showQuestion(view: QuestionView | null) {
    question.value = view
    deadline.value = view ? performance.now() + view.remainingMilliseconds : null
  }

  function applyState(state: PlayerGameState) {
    phase.value = state.phase
    nickname.value = state.nickname
    quizTitle.value = state.quizTitle
    showQuestion(state.question)
    hasAnswered.value = state.hasAnswered
    chosenOption.value = state.hasAnswered ? chosenOption.value : null
    result.value = state.lastResult
    standing.value = state.standing
    podium.value = state.podium
  }

  function forget() {
    if (roomCode.value) localStorage.removeItem(tokenKey(roomCode.value))
  }

  async function connect() {
    const current = createConnection('/hubs/player')
    connection = current

    current.on('QuestionStarted', (view: QuestionView) => {
      phase.value = 'Question'
      showQuestion(view)
      hasAnswered.value = false
      chosenOption.value = null
      result.value = null
    })
    current.on('QuestionClosed', (value: PlayerResult) => {
      phase.value = 'Reveal'
      deadline.value = null
      result.value = value
      standing.value = {
        rank: value.rank,
        score: value.totalScore,
        totalPlayers: value.totalPlayers,
      }
    })
    current.on('LeaderboardShown', (value: PlayerStanding) => {
      phase.value = 'Leaderboard'
      standing.value = value
    })
    current.on('GameFinished', (value: PlayerFinalResult) => {
      phase.value = 'Finished'
      standing.value = value.standing
      podium.value = value.podium
    })
    current.on('GameCancelled', (reason: GameCancelReason) => {
      phase.value = 'Cancelled'
      cancelReason.value = reason
      deadline.value = null
      forget()
    })
    current.on('HostConnectionChanged', (connected: boolean) => {
      hostConnected.value = connected
    })

    current.onreconnecting(() => {
      if (connection === current) status.value = 'reconnecting'
    })
    // A reconnected socket is a new connection to the server: claim the player again.
    current.onreconnected(() => void rejoinCurrent())
    current.onclose(() => {
      if (connection === current) status.value = 'disconnected'
    })

    status.value = 'connecting'
    await current.start()
    status.value = 'connected'
  }

  async function ensureConnected() {
    if (status.value === 'connected' || status.value === 'reconnecting') return
    try {
      await connect()
    } catch (cause) {
      status.value = 'disconnected'
      throw cause
    }
  }

  async function join(code: string, name: string) {
    error.value = null
    try {
      await ensureConnected()
      const joined = await connection!.invoke<PlayerJoined>('Join', code, name)
      localStorage.setItem(tokenKey(code), joined.playerToken)
      roomCode.value = code
      nickname.value = joined.nickname
      quizTitle.value = joined.quizTitle
      phase.value = 'Lobby'
      standing.value = null
      cancelReason.value = null
    } catch (cause) {
      error.value = errorCodeOf(cause)
      throw cause
    }
  }

  async function rejoinCurrent() {
    const code = roomCode.value
    const token = code ? localStorage.getItem(tokenKey(code)) : null
    if (!code || !token) return

    try {
      applyState(await connection!.invoke<PlayerGameState>('Rejoin', code, token))
      status.value = 'connected'
      error.value = null
    } catch (cause) {
      error.value = errorCodeOf(cause)
      // The game is gone (finished and cleaned up, or never existed): nothing to return to.
      if (error.value.startsWith('room.')) {
        forget()
        phase.value = null
      }
      status.value = 'connected'
    }
  }

  /** Returns to the game in `code` with the stored player token. False if there is none. */
  async function rejoin(code: string): Promise<boolean> {
    if (!localStorage.getItem(tokenKey(code))) return false

    roomCode.value = code
    error.value = null
    try {
      await ensureConnected()
    } catch (cause) {
      error.value = errorCodeOf(cause)
      return true
    }
    await rejoinCurrent()
    return phase.value !== null
  }

  async function answer(option: number) {
    if (phase.value !== 'Question' || hasAnswered.value) return

    // Shown at once; the server has the final say.
    hasAnswered.value = true
    chosenOption.value = option
    error.value = null
    try {
      await connection!.invoke('SubmitAnswer', roomCode.value, option)
    } catch (cause) {
      const code = errorCodeOf(cause)
      if (code !== 'game.already_answered') {
        hasAnswered.value = false
        chosenOption.value = null
      }
      error.value = code
    }
  }

  async function leave() {
    forget()
    await connection?.stop()
    connection = null
    roomCode.value = null
    phase.value = null
    status.value = 'idle'
  }

  return {
    roomCode,
    nickname,
    quizTitle,
    phase,
    question,
    deadline,
    hasAnswered,
    chosenOption,
    result,
    standing,
    podium,
    cancelReason,
    hostConnected,
    status,
    error,
    isInGame,
    join,
    rejoin,
    answer,
    leave,
  }
})
