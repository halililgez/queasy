<script setup lang="ts">
import { computed } from 'vue'

import type { Standing } from '@/api/types'

const props = defineProps<{ standings: Standing[]; compact?: boolean }>()

// Classic podium order: second, first, third. Ties share a step's height.
const steps = computed(() => {
  const top = props.standings.filter((s) => s.rank <= 3).slice(0, 3)
  const order =
    top.length === 3 ? [top[1]!, top[0]!, top[2]!] : top.length === 2 ? [top[1]!, top[0]!] : top
  return order.map((standing) => ({
    standing,
    height: { 1: 'h-56', 2: 'h-40', 3: 'h-28' }[standing.rank] ?? 'h-28',
    compactHeight: { 1: 'h-28', 2: 'h-20', 3: 'h-14' }[standing.rank] ?? 'h-14',
    tone: { 1: 'bg-opt-c', 2: 'bg-opt-b', 3: 'bg-opt-d' }[standing.rank] ?? 'bg-opt-d',
  }))
})
</script>

<template>
  <ol class="flex items-end justify-center gap-3 sm:gap-6">
    <li
      v-for="step in steps"
      :key="step.standing.playerId"
      class="flex w-1/3 max-w-60 flex-col items-center gap-3"
    >
      <span class="w-full truncate text-center font-bold" :class="compact ? 'text-lg' : 'text-3xl'">
        {{ step.standing.nickname }}
      </span>
      <span class="tabular-nums text-white/70" :class="compact ? 'text-base' : 'text-2xl'">
        {{ step.standing.score }}
      </span>
      <div
        class="grid w-full place-items-start justify-center rounded-t-2xl pt-4 font-extrabold text-ink"
        :class="[step.tone, compact ? `text-3xl ${step.compactHeight}` : `text-6xl ${step.height}`]"
      >
        {{ step.standing.rank }}
      </div>
    </li>
  </ol>
</template>
