import { HubConnectionState } from '@microsoft/signalr'
import { vi } from 'vitest'

import type { GameConnection } from '@/realtime/connection'

/**
 * Stands in for a SignalR connection: tests answer invocations with `respond`
 * and push server messages with `emit`.
 */
export class FakeConnection implements GameConnection {
  state = HubConnectionState.Disconnected
  private readonly handlers = new Map<string, (...args: never[]) => void>()
  private readonly responses = new Map<string, (...args: unknown[]) => unknown>()
  private reconnecting?: (error?: Error) => void
  private reconnected?: (connectionId?: string) => void
  private closed?: (error?: Error) => void

  /** Every hub method the store called, with its arguments. */
  readonly invocations = vi.fn<(method: string, ...args: unknown[]) => Promise<unknown>>(
    async (method, ...args) => {
      const respond = this.responses.get(method)
      return respond ? await respond(...args) : undefined
    },
  )

  invoke<T>(method: string, ...args: unknown[]): Promise<T> {
    return this.invocations(method, ...args) as Promise<T>
  }

  async start() {
    this.state = HubConnectionState.Connected
  }

  async stop() {
    this.state = HubConnectionState.Disconnected
    this.closed?.()
  }

  on(method: string, handler: (...args: never[]) => void) {
    this.handlers.set(method, handler)
  }

  onreconnecting(callback: (error?: Error) => void) {
    this.reconnecting = callback
  }

  onreconnected(callback: (connectionId?: string) => void) {
    this.reconnected = callback
  }

  onclose(callback: (error?: Error) => void) {
    this.closed = callback
  }

  /** Answers every later call to `method` with the result of `respond` (or throws what it throws). */
  respond(method: string, respond: (...args: unknown[]) => unknown) {
    this.responses.set(method, respond)
  }

  /** A message from the server. */
  emit(method: string, ...args: unknown[]) {
    const handler = this.handlers.get(method)
    if (!handler) throw new Error(`No handler for ${method}`)
    ;(handler as (...args: unknown[]) => void)(...args)
  }

  dropAndReconnect() {
    this.reconnecting?.()
    this.reconnected?.('new-connection')
  }
}

/** What SignalR throws when the hub method throws HubException(code). */
export const hubError = (code: string) =>
  new Error(`An unexpected error occurred invoking 'X' on the server. HubException: ${code}`)
