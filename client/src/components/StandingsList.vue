<script setup lang="ts">
import { useI18n } from 'vue-i18n'

import type { Standing } from '@/api/types'

defineProps<{ standings: Standing[]; limit?: number }>()

const { t } = useI18n()
</script>

<template>
  <ol class="flex flex-col gap-3">
    <li
      v-for="entry in standings.slice(0, limit ?? 5)"
      :key="entry.playerId"
      class="flex items-center gap-5 rounded-2xl bg-ink-soft px-6 py-4 text-3xl"
    >
      <span class="w-12 font-extrabold tabular-nums text-white/60">{{ entry.rank }}</span>
      <span class="min-w-0 flex-1 truncate font-semibold">{{ entry.nickname }}</span>
      <span class="font-extrabold tabular-nums">{{ entry.score }}</span>
      <span class="sr-only">{{ t('common.points', entry.score) }}</span>
    </li>
  </ol>
</template>
