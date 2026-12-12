<script setup lang="ts">
import { computed } from 'vue'

import { optionBackgrounds, optionLetters } from '@/components/options'

const props = defineProps<{
  index: number
  text: string
  /** After the reveal: whether this is the correct answer. */
  correct?: boolean | null
  /** The answer this player picked. */
  chosen?: boolean
  /** Fades the tile while another answer is in focus. */
  dim?: boolean
  size?: 'stage' | 'phone'
}>()

const letter = computed(() => optionLetters[props.index])
</script>

<template>
  <div
    class="relative flex items-center gap-4 rounded-2xl text-ink transition-[opacity,transform] duration-300"
    :class="[
      optionBackgrounds[index],
      size === 'stage'
        ? 'min-h-28 px-6 py-5 text-3xl font-semibold'
        : 'min-h-24 px-4 py-4 text-xl font-semibold',
      dim && 'opacity-30',
      chosen && 'ring-4 ring-white ring-offset-4 ring-offset-ink',
    ]"
  >
    <span
      class="grid size-11 shrink-0 place-items-center rounded-xl bg-ink/15 text-2xl font-extrabold"
      aria-hidden="true"
      >{{ letter }}</span
    >
    <span class="min-w-0 break-words">{{ text }}</span>
    <span
      v-if="correct"
      class="ml-auto grid size-10 shrink-0 place-items-center rounded-full bg-ink text-xl text-right"
      aria-hidden="true"
      >✓</span
    >
  </div>
</template>
