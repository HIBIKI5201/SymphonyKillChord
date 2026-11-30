<script setup lang="ts">
import { computed } from 'vue'
import { useNav } from '@slidev/client'
const props = defineProps<{ section?: string, accent?: string, noFoot?: boolean }>()
const { currentPage, total } = useNav()
const pct = computed(() => `${(currentPage.value / total.value) * 100}%`)
</script>
<template>
  <div class="stage" :style="{ '--accent': props.accent || 'var(--red)' }">
    <slot />
    <div v-if="!props.noFoot" class="foot">
      <span class="beat" />
      <span>{{ props.section }}</span>
      <span class="bar"><b :style="{ width: pct }" /></span>
      <span>{{ currentPage }} / {{ total }}</span>
    </div>
  </div>
</template>
