<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useNav, useSlideContext } from '@slidev/client'
const props = defineProps<{
  section: string
  heading: string
  gif: string
  gif2?: string
  alt: string
  take: string
  strong?: boolean
  accent?: string
}>()
// 単一GIF（clicks: 1）: 初期静止画 → 1クリック目で1回再生（クリックで何度でも再生し直し）→ 次へ
// 比較2本（gif + gif2, clicks: 2）: 初期静止画 → 1クリック目で前半GIF → 2クリック目で後半GIF（各段階でGIFクリックで再生し直し）→ 次へ
const { next, isPrintMode } = useNav()
const { $clicks } = useSlideContext()
const name1 = computed(() => props.gif.replace(/\.gif$/, ''))
const name2 = computed(() => (props.gif2 ? props.gif2.replace(/\.gif$/, '') : ''))
const hasTwo = computed(() => Boolean(props.gif2))
const stage = computed(() => {
  if (!hasTwo.value) return $clicks.value >= 1 ? 1 : 0
  if ($clicks.value >= 2) return 2
  if ($clicks.value >= 1) return 1
  return 0
})
const run = ref(0)
watch(stage, (s) => { if (s >= 1) run.value++ }, { immediate: true })
const src = computed(() => {
  if (isPrintMode.value) {
    return `/gif_last/${hasTwo.value ? name2.value : name1.value}.png`
  }
  if (stage.value === 0) return `/gif_still/${name1.value}.png`
  if (stage.value === 1) return `/gif_once/${props.gif}?r=${run.value}`
  return `/gif_once/${props.gif2}?r=${run.value}`
})
function onClick(e: MouseEvent) {
  e.stopPropagation()
  if (stage.value >= 1) {
    // 再生中・再生後の GIF を再度クリックすると、現在のパートを頭から再生し直す
    run.value++
  } else {
    next()
  }
}
</script>
<template>
  <div class="slidev-layout">
    <Stage :section="props.section" :accent="props.accent">
      <div class="inner">
        <div class="chip up"><i />{{ props.section }}</div>
        <h1 class="t up d1">{{ props.heading }}</h1>
        <div class="card gifcard up d2" style="align-self:center; margin-top: 20px; width: 900px; height: 450px; cursor: pointer;" @click="onClick" :title="stage >= 1 ? 'クリックで再生し直す' : 'クリックで再生'">
          <img :key="src" :src="src" :alt="props.alt">
          <div v-if="stage === 0 && !isPrintMode" class="play"><span /></div>
          <div v-if="stage >= 1 && !isPrintMode" class="replay" aria-hidden="true">↻</div>
          <div v-if="hasTwo && !isPrintMode" class="step-badge">{{ stage }} / 2</div>
        </div>
        <div class="take up d3" :class="{ strong: props.strong }" style="margin-top: 22px;">{{ props.take }}</div>
      </div>
    </Stage>
  </div>
</template>
<style scoped>
.play, .replay { position: absolute; right: 16px; bottom: 14px; width: 34px; height: 34px; border-radius: 50%; display: grid; place-items: center;
  background: rgba(255,255,255,.08); border: 1px solid rgba(255,255,255,.18); color: rgba(255,255,255,.72); font-size: 18px; font-weight: 700; transition: opacity .2s; }
.replay { opacity: .45; }
.gifcard:hover .replay { opacity: 1; }
.play span { width: 0; height: 0; margin-left: 3px; border-left: 11px solid rgba(255,255,255,.7); border-top: 7px solid transparent; border-bottom: 7px solid transparent; }
.step-badge { position: absolute; left: 16px; bottom: 14px; padding: 3px 10px; border-radius: 999px; font-size: 12px; font-weight: 700;
  color: rgba(255,255,255,.65); background: rgba(255,255,255,.06); border: 1px solid rgba(255,255,255,.12); }
@media print { .play, .replay, .step-badge { display: none; } }
</style>
