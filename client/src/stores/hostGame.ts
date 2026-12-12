import { defineStore } from 'pinia'
import { computed, ref } from 'vue'

import { errorCodeOf } from '@/api/errors'
import type {
  AnswerProgress,
  GameCancelReason,
  GameCreated,
  GamePhase,
  HostGameState,
  LeaderboardView,
  LobbyState,
  QuestionResult,
  QuestionView,
} from '@/api/types'
import { createConnection, type ConnectionStatus, type GameConnection } from '@/realtime/connection'
import { useAuthStore } from '@/stores/auth'

/** The host's big screen, kept in step with the server over the host hub. */
export const useHostGameStore = defineStore('hostGame', () => {
  const roomCode = ref<string | null>(null)
  const phase = ref<GamePhase | null>(null)
  const lobby = ref<LobbyState | null>(null)
  const question = ref<QuestionView | null>(null)
  const deadline = ref<number | null>(null)
  const progress = ref<AnswerProgress | null>(null)
  const result = ref<QuestionResult | null>(null)
  const leaderboard = ref<LeaderboardView | null>(null)
  const cancelReason = ref<GameCancelReason | null>(null)
  const status = ref<ConnectionStatus>('idle')
  const error = ref<string | null>(null)
  const busy = ref(false)

  let connection: GameConnection | null = null

  const players = computed(() => lobby.value?.players ?? [])
  const isLastQuestion = computed(
    () => question.value !== null && question.value.index + 1 === question.value.totalQuestions,
  )

  function showQuestion(view: QuestionView | null) {
    question.value = view
    deadline.value = view ? performance.now() + view.remainingMilliseconds : null
  }

  function applyState(state: HostGameState) {
    phase.value = state.phase
    lobby.value = state.lobby
    roomCode.value = state.lobby.roomCode
    if (state.question) showQuestion(state.question)
    else deadline.value = null
    progress.value = state.progress
    result.value = state.result
    leaderboard.value = state.leaderboard
  }

  async function connect() {
    const auth = useAuthStore()
    const current = createConnection('/hubs/host', () => auth.getAccessToken())
    connection = current

    current.on('LobbyUpdated', (value: LobbyState) => (lobby.value = value))
    current.on('QuestionStarted', (view: QuestionView) => {
      phase.value = 'Question'
      showQuestion(view)
      progress.value = { answered: 0, totalPlayers: players.value.length }
      result.value = null
    })
    current.on('AnswerProgressUpdated', (value: AnswerProgress) => (progress.value = value))
    current.on('QuestionClosed', (value: QuestionResult) => {
      phase.value = 'Reveal'
      deadline.value = null
      result.value = value
    })
    current.on('LeaderboardShown', (value: LeaderboardView) => {
      phase.value = 'Leaderboard'
      leaderboard.value = value
    })
    current.on('GameFinished', (value: LeaderboardView) => {
      phase.value = 'Finished'
      leaderboard.value = value
    })
    current.on('GameCancelled', (reason: GameCancelReason) => {
      phase.value = 'Cancelled'
      cancelReason.value = reason
      deadline.value = null
    })

    current.onreconnecting(() => {
      if (connection === current) status.value = 'reconnecting'
    })
    // The server only knows the new connection once the host claims the room again.
    current.onreconnected(() => void reclaim())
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

  async function run<T>(action: () => Promise<T>): Promise<T | undefined> {
    busy.value = true
    error.value = null
    try {
      return await action()
    } catch (cause) {
      error.value = errorCodeOf(cause)
      return undefined
    } finally {
      busy.value = false
    }
  }

  async function reclaim() {
    if (!roomCode.value) return
    const code = roomCode.value
    await run(async () => {
      applyState(await connection!.invoke<HostGameState>('RejoinGame', code))
      status.value = 'connected'
    })
  }

  /** Opens a new room for the quiz and returns its code. */
  async function create(quizId: string): Promise<string | undefined> {
    await close()
    return run(async () => {
      await ensureConnected()
      const created = await connection!.invoke<GameCreated>('CreateGame', quizId)
      // The room's own view of itself (quiz title, empty lobby) comes the same way as after a reconnect.
      applyState(await connection!.invoke<HostGameState>('RejoinGame', created.roomCode))
      return created.roomCode
    })
  }

  /** Reattaches to a room after a reload. */
  async function resume(code: string) {
    if (roomCode.value === code && status.value === 'connected') return
    roomCode.value = code
    await run(ensureConnected)
    if (status.value === 'connected') await reclaim()
  }

  const start = () => run(() => connection!.invoke('StartGame', roomCode.value))
  const next = () => run(() => connection!.invoke('Next', roomCode.value))
  const cancel = () => run(() => connection!.invoke('CancelGame', roomCode.value))

  function reset() {
    phase.value = null
    lobby.value = null
    showQuestion(null)
    progress.value = null
    result.value = null
    leaderboard.value = null
    cancelReason.value = null
    error.value = null
  }

  async function close() {
    await connection?.stop()
    connection = null
    status.value = 'idle'
    roomCode.value = null
    reset()
  }

  return {
    roomCode,
    phase,
    lobby,
    question,
    deadline,
    progress,
    result,
    leaderboard,
    cancelReason,
    status,
    error,
    busy,
    players,
    isLastQuestion,
    create,
    resume,
    start,
    next,
    cancel,
    close,
  }
})
