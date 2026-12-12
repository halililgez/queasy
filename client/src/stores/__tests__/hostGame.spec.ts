import { flushPromises } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import type { HostGameState, QuestionView } from '@/api/types'
import { createConnection } from '@/realtime/connection'
import { useHostGameStore } from '@/stores/hostGame'
import { FakeConnection, hubError } from '@/test/fakeConnection'

vi.mock('@/realtime/connection', () => ({ createConnection: vi.fn<() => unknown>() }))

const question = (index: number): QuestionView => ({
  index,
  totalQuestions: 2,
  text: `Question ${index + 1}`,
  options: ['A', 'B', 'C'],
  timeLimitSeconds: 20,
  remainingMilliseconds: 20_000,
})

const lobby = {
  roomCode: '123456',
  quizTitle: 'Science',
  players: [
    { id: 'p1', nickname: 'Ada', isConnected: true },
    { id: 'p2', nickname: 'Bob', isConnected: true },
  ],
}

let connection: FakeConnection

describe('host game store', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    connection = new FakeConnection()
    vi.mocked(createConnection).mockReturnValue(connection)
    connection.respond('CreateGame', () => ({ roomCode: '123456' }))
    connection.respond('RejoinGame', () => ({
      phase: 'Lobby',
      lobby: { ...lobby, players: [] },
      question: null,
      progress: null,
      result: null,
      leaderboard: null,
    }))
  })

  it('opens a room for a quiz', async () => {
    const store = useHostGameStore()

    expect(await store.create('quiz-1')).toBe('123456')
    expect(connection.invocations).toHaveBeenCalledWith('CreateGame', 'quiz-1')
    expect(store.phase).toBe('Lobby')
    expect(store.lobby?.quizTitle).toBe('Science')
  })

  it('reports a failure to open a room', async () => {
    connection.respond('CreateGame', () => {
      throw hubError('quiz.not_found')
    })
    const store = useHostGameStore()

    expect(await store.create('quiz-1')).toBeUndefined()
    expect(store.error).toBe('quiz.not_found')
  })

  it('runs the game as the server reports it', async () => {
    const store = useHostGameStore()
    await store.create('quiz-1')

    connection.emit('LobbyUpdated', lobby)
    expect(store.players.map((p) => p.nickname)).toEqual(['Ada', 'Bob'])

    await store.start()
    expect(connection.invocations).toHaveBeenCalledWith('StartGame', '123456')

    connection.emit('QuestionStarted', question(0))
    expect(store.phase).toBe('Question')
    expect(store.progress).toEqual({ answered: 0, totalPlayers: 2 })
    expect(store.isLastQuestion).toBe(false)

    connection.emit('AnswerProgressUpdated', { answered: 1, totalPlayers: 2 })
    expect(store.progress?.answered).toBe(1)

    connection.emit('QuestionClosed', {
      questionIndex: 0,
      correctOptionIndex: 2,
      distribution: [1, 0, 1],
    })
    expect(store.phase).toBe('Reveal')
    expect(store.result?.correctOptionIndex).toBe(2)

    await store.next()
    connection.emit('LeaderboardShown', { standings: [] })
    expect(store.phase).toBe('Leaderboard')

    connection.emit('QuestionStarted', question(1))
    expect(store.isLastQuestion).toBe(true)

    connection.emit('GameFinished', {
      standings: [{ rank: 1, playerId: 'p1', nickname: 'Ada', score: 900 }],
    })
    expect(store.phase).toBe('Finished')
    expect(store.leaderboard?.standings).toHaveLength(1)
  })

  it('redraws the screen from the server after a reload', async () => {
    const state: HostGameState = {
      phase: 'Reveal',
      lobby,
      question: question(0),
      progress: null,
      result: { questionIndex: 0, correctOptionIndex: 1, distribution: [0, 2, 0] },
      leaderboard: null,
    }
    connection.respond('RejoinGame', () => state)
    const store = useHostGameStore()

    await store.resume('123456')

    expect(connection.invocations).toHaveBeenCalledWith('RejoinGame', '123456')
    expect(store.phase).toBe('Reveal')
    expect(store.result?.distribution).toEqual([0, 2, 0])
    expect(store.players).toHaveLength(2)
  })

  it('claims the room again when the connection comes back', async () => {
    connection.respond('RejoinGame', () => ({
      phase: 'Lobby',
      lobby,
      question: null,
      progress: null,
      result: null,
      leaderboard: null,
    }))
    const store = useHostGameStore()
    await store.create('quiz-1')

    connection.dropAndReconnect()
    await flushPromises()

    expect(connection.invocations).toHaveBeenCalledWith('RejoinGame', '123456')
    expect(store.status).toBe('connected')
    expect(store.players).toHaveLength(2)
  })

  it('shows why the game ended', async () => {
    const store = useHostGameStore()
    await store.create('quiz-1')

    connection.emit('GameCancelled', 'HostCancelled')

    expect(store.phase).toBe('Cancelled')
    expect(store.cancelReason).toBe('HostCancelled')
  })
})
