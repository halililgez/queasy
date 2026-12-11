<script setup lang="ts">
// "Queasy": each letter sits a little off balance. On the start screen the letters
// sway once on load (the only motion there), then settle.
defineProps<{ size?: 'md' | 'xl'; animate?: boolean }>()

const letters = [...'Queasy'].map((letter, i) => ({ letter, tilt: [-6, 4, -3, 6, -4, 3][i]! }))
</script>

<template>
  <span
    class="inline-flex font-extrabold tracking-tight"
    :class="size === 'xl' ? 'text-7xl sm:text-8xl' : 'text-2xl'"
    aria-label="Queasy"
    role="img"
  >
    <span
      v-for="(l, i) in letters"
      :key="i"
      aria-hidden="true"
      class="inline-block"
      :class="animate && 'wobble'"
      :style="{ '--tilt': `${l.tilt}deg`, rotate: `${l.tilt}deg`, animationDelay: `${i * 70}ms` }"
      >{{ l.letter }}</span
    >
  </span>
</template>

<style scoped>
.wobble {
  animation: wobble 900ms cubic-bezier(0.3, 1.6, 0.5, 1) both;
}

@keyframes wobble {
  0% {
    rotate: 0deg;
    translate: 0 0.3em;
    opacity: 0;
  }
  60% {
    rotate: calc(var(--tilt) * -1.5);
    opacity: 1;
  }
  100% {
    rotate: var(--tilt);
    translate: 0 0;
  }
}
</style>
