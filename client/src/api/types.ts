// Mirrors the server's contracts (Queasy.Application). Dates arrive as ISO strings.

export type GamePhase = 'Lobby' | 'Question' | 'Reveal' | 'Leaderboard' | 'Finished' | 'Cancelled'
export type GameCancelReason = 'HostCancelled' | 'HostLeft' | 'Idle'

export interface QuestionInput {
  text: string
  options: string[]
  correctOptionIndex: number
  timeLimitSeconds: number
}

export interface QuizInput {
  title: string
  questions: QuestionInput[]
}

export interface QuizSummary {
  id: string
  title: string
  questionCount: number
  updatedAt: string
}

export interface QuizDetails extends QuizInput {
  id: string
  createdAt: string
  updatedAt: string
}

export interface PlayerInfo {
  id: string
  nickname: string
  isConnected: boolean
}

export interface LobbyState {
  roomCode: string
  quizTitle: string
  players: PlayerInfo[]
}

/** A running question. Never includes the correct option. */
export interface QuestionView {
  index: number
  totalQuestions: number
  text: string
  options: string[]
  timeLimitSeconds: number
  remainingMilliseconds: number
}

export interface AnswerProgress {
  answered: number
  totalPlayers: number
}

export interface QuestionResult {
  questionIndex: number
  correctOptionIndex: number
  distribution: number[]
}

export interface Standing {
  rank: number
  playerId: string
  nickname: string
  score: number
}

export interface LeaderboardView {
  standings: Standing[]
}

export interface PlayerResult {
  questionIndex: number
  correctOptionIndex: number
  chosenOptionIndex: number | null
  isCorrect: boolean
  points: number
  totalScore: number
  rank: number
  totalPlayers: number
}

export interface PlayerStanding {
  rank: number
  score: number
  totalPlayers: number
}

export interface PlayerFinalResult {
  standing: PlayerStanding
  podium: Standing[]
}

export interface GameCreated {
  roomCode: string
}

export interface PlayerJoined {
  playerId: string
  nickname: string
  playerToken: string
  quizTitle: string
}

export interface HostGameState {
  phase: GamePhase
  lobby: LobbyState
  question: QuestionView | null
  progress: AnswerProgress | null
  result: QuestionResult | null
  leaderboard: LeaderboardView | null
}

export interface PlayerGameState {
  phase: GamePhase
  playerId: string
  nickname: string
  quizTitle: string
  question: QuestionView | null
  hasAnswered: boolean
  lastResult: PlayerResult | null
  standing: PlayerStanding
  podium: Standing[] | null
}

export interface GameHistoryEntry {
  id: string
  quizTitle: string
  finishedAt: string
  playerCount: number
  podium: Standing[]
}

export interface AccessTokenResponse {
  tokenType: string
  accessToken: string
  expiresIn: number
  refreshToken: string
}
