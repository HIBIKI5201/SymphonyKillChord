<script setup lang="ts">
const props = defineProps<{ section: string, no: string, head: string, sub: string, accent?: string }>()
</script>
<template>
  <div class="slidev-layout">
    <Stage :section="props.section" :accent="props.accent">
      <div class="sec">
        <div class="no up">{{ props.no }}</div>
        <div class="wave up d1"><span v-for="i in 24" :key="i" :style="{ animationDelay: `${(i % 4) * 0.25}s`, height: `${14 + ((i * 37) % 30)}px` }" /></div>
        <div class="head up d2">{{ props.head }}</div>
        <div class="sub up d3">{{ props.sub }}</div>
      </div>
    </Stage>
  </div>
</template>
<style scoped>
.sec { position: absolute; left: 96px; right: 96px; top: 150px; }
.no { font-size: 150px; font-weight: 700; line-height: 1; letter-spacing: -.02em;
  background: linear-gradient(135deg, var(--accent), color-mix(in srgb, var(--accent) 40%, #fff)); -webkit-background-clip: text; background-clip: text; color: transparent;
  filter: drop-shadow(0 10px 40px color-mix(in srgb, var(--accent) 45%, transparent)); }
.wave { display: flex; align-items: flex-end; gap: 6px; height: 46px; margin: 26px 0 30px; }
.wave span { width: 6px; border-radius: 3px; background: color-mix(in srgb, var(--accent) 70%, transparent); animation: bar 1s ease-out infinite; transform-origin: bottom; }
@keyframes bar { 0% { transform: scaleY(1); } 50% { transform: scaleY(.35); } 100% { transform: scaleY(1); } }
@media print { .wave span { animation: none; } }
.head { font-size: 60px; font-weight: 700; }
.sub { margin-top: 16px; font-size: 26px; color: var(--muted); }
</style>
