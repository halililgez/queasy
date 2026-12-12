import { computed, onScopeDispose, ref, watch, type Ref } from 'vue'

/**
 * Seconds left until `deadline`, a `performance.now()` timestamp. The server sends how many
 * milliseconds remain; the store turns that into a local deadline when the message arrives,
 * so the device's wall clock never matters. The server still decides when time is up.
 */
export function useCountdown(
  deadline: Ref<number | null>,
  now: () => number = () => performance.now(),
) {
  const current = ref(now())
  let timer: ReturnType<typeof setInterval> | undefined

  const remainingMs = computed(() =>
    deadline.value === null ? 0 : Math.max(0, deadline.value - current.value),
  )
  const seconds = computed(() => Math.ceil(remainingMs.value / 1000))

  function stop() {
    clearInterval(timer)
    timer = undefined
  }

  watch(
    deadline,
    (value) => {
      stop()
      current.value = now()
      if (value === null) return
      timer = setInterval(() => {
        current.value = now()
        if (current.value >= value) stop()
      }, 100)
    },
    { immediate: true },
  )

  onScopeDispose(stop)

  return { remainingMs, seconds }
}
