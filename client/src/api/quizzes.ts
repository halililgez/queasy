import { api } from '@/api/http'
import type { GameHistoryEntry, QuizDetails, QuizInput, QuizSummary } from '@/api/types'

export const quizzesApi = {
  list: () => api<QuizSummary[]>('/api/quizzes'),
  get: (id: string) => api<QuizDetails>(`/api/quizzes/${id}`),
  create: (quiz: QuizInput) => api<QuizDetails>('/api/quizzes', { method: 'POST', body: quiz }),
  update: (id: string, quiz: QuizInput) =>
    api<QuizDetails>(`/api/quizzes/${id}`, { method: 'PUT', body: quiz }),
  remove: (id: string) => api<void>(`/api/quizzes/${id}`, { method: 'DELETE' }),
}

export const gamesApi = {
  history: () => api<GameHistoryEntry[]>('/api/games'),
}
