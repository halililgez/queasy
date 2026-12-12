<script setup lang="ts">
import { computed } from 'vue'

const props = defineProps<{ remainingMs: number; totalSeconds: number; size?: number }>()

const radius = 44
const circumference = 2 * Math.PI * radius
const seconds = computed(() => Math.ceil(props.remainingMs / 1000))
const fraction = computed(() =>
  props.totalSeconds > 0 ? Math.min(1, props.remainingMs / (props.totalSeconds * 1000)) : 0,
)
const urgent = computed(() => seconds.value <= 5)
</script>

<template>
  <div
    class="relative grid place-items-center"
    :style="{ width: `${size ?? 120}px`, height: `${size ?? 120}px` }"
    role="timer"
    :aria-label="`${seconds}`"
  >
    <svg viewBox="0 0 100 100" class="absolute inset-0 -rotate-90" aria-hidden="true">
      <circle
        cx="50"
        cy="50"
        :r="radius"
        fill="none"
        stroke="currentColor"
        stroke-width="8"
        class="text-white/15"
      />
      <circle
        cx="50"
        cy="50"
        :r="radius"
        fill="none"
        stroke="currentColor"
        stroke-width="8"
        stroke-linecap="round"
        :stroke-dasharray="circumference"
        :stroke-dashoffset="circumference * (1 - fraction)"
        class="transition-[stroke-dashoffset] duration-100 ease-linear"
        :class="urgent ? 'text-opt-a' : 'text-opt-c'"
      />
    </svg>
    <span
      class="font-extrabold tabular-nums"
      :class="(size ?? 120) > 80 ? 'text-5xl' : 'text-2xl'"
      >{{ seconds }}</span
    >
  </div>
</template>
