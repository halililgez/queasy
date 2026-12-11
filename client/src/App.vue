<script setup lang="ts">
import { RouterView } from 'vue-router'

import LanguageSwitcher from '@/components/LanguageSwitcher.vue'
</script>

<template>
  <div class="min-h-dvh bg-slate-50 text-slate-900">
    <header class="absolute right-4 top-4">
      <LanguageSwitcher />
    </header>
    <RouterView />
  </div>
</template>
