<script setup lang="ts">
import type { ConnectionStatus } from '@/realtime/connection'

defineProps<{
  status: ConnectionStatus
  reconnecting: string
  disconnected: string
  retryLabel: string
}>()
defineEmits<{ retry: [] }>()
</script>

<template>
  <div
    v-if="status === 'reconnecting' || status === 'disconnected'"
    role="status"
    class="fixed inset-x-0 top-0 z-20 flex items-center justify-center gap-4 bg-opt-c px-4 py-2 text-center font-semibold text-ink"
  >
    <span>{{ status === 'reconnecting' ? reconnecting : disconnected }}</span>
    <button
      v-if="status === 'disconnected'"
      type="button"
      class="rounded-lg bg-ink px-3 py-1 text-white"
      @click="$emit('retry')"
    >
      {{ retryLabel }}
    </button>
  </div>
</template>
