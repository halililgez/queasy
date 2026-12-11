import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { effectScope, nextTick, ref } from 'vue'

import { useCountdown } from '@/composables/useCountdown'

describe('useCountdown', () => {
  let now = 0
  const clock = () => now

  beforeEach(() => {
    vi.useFakeTimers()
    now = 1_000
  })

  afterEach(() => vi.useRealTimers())

  function advance(ms: number) {
    now += ms
    vi.advanceTimersByTime(ms)
  }

  it('counts down to the deadline and stops at zero', () => {
    const deadline = ref<number | null>(now + 3_000)
    const scope = effectScope()
    const { seconds, remainingMs } = scope.run(() => useCountdown(deadline, clock))!

    expect(seconds.value).toBe(3)
    advance(1_200)
    expect(seconds.value).toBe(2)
    advance(5_000)
    expect(seconds.value).toBe(0)
    expect(remainingMs.value).toBe(0)

    scope.stop()
  })

  it('starts over when a new deadline arrives and is idle without one', async () => {
    const deadline = ref<number | null>(null)
    const scope = effectScope()
    const { seconds } = scope.run(() => useCountdown(deadline, clock))!
    expect(seconds.value).toBe(0)

    deadline.value = now + 10_000
    await nextTick()
    advance(500)
    expect(seconds.value).toBe(10)

    scope.stop()
    expect(vi.getTimerCount()).toBe(0)
  })
})
