import {
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
  type IRetryPolicy,
} from '@microsoft/signalr'

/** The part of a SignalR HubConnection the game stores use; tests supply a fake. */
export interface GameConnection {
  readonly state: HubConnectionState
  start(): Promise<void>
  stop(): Promise<void>
  invoke<T = unknown>(method: string, ...args: unknown[]): Promise<T>
  on(method: string, handler: (...args: never[]) => void): void
  onreconnecting(callback: (error?: Error) => void): void
  onreconnected(callback: (connectionId?: string) => void): void
  onclose(callback: (error?: Error) => void): void
}

/**
 * Keeps trying for as long as the page is open, backing off to every 10 seconds:
 * a phone that wakes up after minutes should still find its way back.
 */
const keepTrying: IRetryPolicy = {
  nextRetryDelayInMilliseconds: ({ previousRetryCount }) =>
    [0, 1000, 2000, 5000][previousRetryCount] ?? 10_000,
}

export function createConnection(
  path: '/hubs/host' | '/hubs/player',
  accessToken?: () => Promise<string | null>,
): GameConnection {
  return new HubConnectionBuilder()
    .withUrl(
      path,
      accessToken ? { accessTokenFactory: async () => (await accessToken()) ?? '' } : {},
    )
    .withAutomaticReconnect(keepTrying)
    .configureLogging(import.meta.env.DEV ? LogLevel.Information : LogLevel.Warning)
    .build() as unknown as GameConnection
}

export type ConnectionStatus = 'idle' | 'connecting' | 'connected' | 'reconnecting' | 'disconnected'
