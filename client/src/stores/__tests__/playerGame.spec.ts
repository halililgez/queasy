import { flushPromises } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import type { PlayerGameState, PlayerResult, QuestionView } from '@/api/types'
import { createConnection } from '@/realtime/connection'
import { usePlayerGameStore } from '@/stores/playerGame'
import { FakeConnection, hubError } from '@/test/fakeConnection'

vi.mock('@/realtime/connection', () => ({ createConnection: vi.fn<() => unknown>() }))

const question: QuestionView = {
  index: 0,
  totalQuestions: 2,
  text: 'Largest planet?',
  options: ['Jupiter', 'Mars'],
  timeLimitSeconds: 20,
  remainingMilliseconds: 19_000,
}

const result: PlayerResult = {
  questionIndex: 0,
  correctOptionIndex: 0,
  chosenOptionIndex: 0,
  isCorrect: true,
  points: 950,
  totalScore: 950,
  rank: 1,
  totalPlayers: 3,
}

let connection: FakeConnection

function joinedStore() {
  connection.respond('Join', () => ({
    playerId: 'p1',
    nickname: 'Ada',
    playerToken: 'secret',
    quizTitle: 'Science',
  }))
  const store = usePlayerGameStore()
  return store.join('123456', 'Ada').then(() => store)
}

describe('player game store', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    localStorage.clear()
    connection = new FakeConnection()
    vi.mocked(createConnection).mockReturnValue(connection)
  })

  it('joins a room and keeps the player token for later', async () => {
    const store = await joinedStore()

    expect(connection.invocations).toHaveBeenCalledWith('Join', '123456', 'Ada')
    expect(store.phase).toBe('Lobby')
    expect(store.quizTitle).toBe('Science')
    expect(localStorage.getItem('queasy.player.123456')).toBe('secret')
  })

  it('reports why joining failed', async () => {
    connection.respond('Join', () => {
      throw hubError('game.nickname_taken')
    })
    const store = usePlayerGameStore()

    await expect(store.join('123456', 'Ada')).rejects.toThrow('game.nickname_taken')
    expect(store.error).toBe('game.nickname_taken')
    expect(store.phase).toBeNull()
  })

  it('follows the game from question to result', async () => {
    const store = await joinedStore()

    connection.emit('QuestionStarted', question)
    expect(store.phase).toBe('Question')
    expect(store.question?.text).toBe('Largest planet?')
    expect(store.deadline).not.toBeNull()

    await store.answer(0)
    expect(connection.invocations).toHaveBeenCalledWith('SubmitAnswer', '123456', 0)
    expect(store.hasAnswered).toBe(true)
    expect(store.chosenOption).toBe(0)

    connection.emit('QuestionClosed', result)
    expect(store.phase).toBe('Reveal')
    expect(store.result?.points).toBe(950)
    expect(store.standing).toEqual({ rank: 1, score: 950, totalPlayers: 3 })
    expect(store.deadline).toBeNull()
  })

  it('answers a question only once', async () => {
    const store = await joinedStore()
    connection.emit('QuestionStarted', question)

    await store.answer(1)
    await store.answer(0)

    expect(
      connection.invocations.mock.calls.filter(([method]) => method === 'SubmitAnswer'),
    ).toHaveLength(1)
    expect(store.chosenOption).toBe(1)
  })

  it('lets the player try again when the server rejects the answer', async () => {
    const store = await joinedStore()
    connection.emit('QuestionStarted', question)
    connection.respond('SubmitAnswer', () => {
      throw hubError('game.answer_too_late')
    })

    await store.answer(0)

    expect(store.error).toBe('game.answer_too_late')
    expect(store.hasAnswered).toBe(false)
    expect(store.chosenOption).toBeNull()
  })

  it('claims the same player again after the connection comes back', async () => {
    const store = await joinedStore()
    const state: PlayerGameState = {
      phase: 'Question',
      playerId: 'p1',
      nickname: 'Ada',
      quizTitle: 'Science',
      question,
      hasAnswered: true,
      lastResult: null,
      standing: { rank: 1, score: 0, totalPlayers: 3 },
      podium: null,
    }
    connection.respond('Rejoin', () => state)

    connection.dropAndReconnect()
    await flushPromises()

    expect(connection.invocations).toHaveBeenCalledWith('Rejoin', '123456', 'secret')
    expect(store.phase).toBe('Question')
    expect(store.hasAnswered).toBe(true)
    expect(store.status).toBe('connected')
  })

  it('returns to a game after a page reload with the stored token', async () => {
    localStorage.setItem('queasy.player.123456', 'secret')
    connection.respond('Rejoin', () => ({
      phase: 'Lobby',
      playerId: 'p1',
      nickname: 'Ada',
      quizTitle: 'Science',
      question: null,
      hasAnswered: false,
      lastResult: null,
      standing: { rank: 1, score: 0, totalPlayers: 1 },
      podium: null,
    }))
    const store = usePlayerGameStore()

    expect(await store.rejoin('123456')).toBe(true)
    expect(store.nickname).toBe('Ada')
    expect(store.phase).toBe('Lobby')
  })

  it('has nothing to return to without a token, or when the room is gone', async () => {
    const store = usePlayerGameStore()
    expect(await store.rejoin('123456')).toBe(false)

    localStorage.setItem('queasy.player.123456', 'secret')
    connection.respond('Rejoin', () => {
      throw hubError('room.not_found')
    })
    expect(await store.rejoin('123456')).toBe(false)
    expect(localStorage.getItem('queasy.player.123456')).toBeNull()
  })

  it('forgets the game when the host cancels it', async () => {
    const store = await joinedStore()

    connection.emit('HostConnectionChanged', false)
    expect(store.hostConnected).toBe(false)

    connection.emit('GameCancelled', 'HostLeft')
    expect(store.phase).toBe('Cancelled')
    expect(store.cancelReason).toBe('HostLeft')
    expect(localStorage.getItem('queasy.player.123456')).toBeNull()
  })

  it('shows the final standing and podium', async () => {
    const store = await joinedStore()
    const podium = [{ rank: 1, playerId: 'p1', nickname: 'Ada', score: 1900 }]

    connection.emit('GameFinished', { standing: { rank: 1, score: 1900, totalPlayers: 3 }, podium })

    expect(store.phase).toBe('Finished')
    expect(store.podium).toEqual(podium)
  })
})
