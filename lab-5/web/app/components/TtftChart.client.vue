<script setup lang="ts">
// Stretch do enunciado: gráfico de barras (vue-echarts) de TTFT por modelo.
// .client.vue → só renderiza no navegador (o ECharts precisa do DOM).
import { use } from 'echarts/core'
import { BarChart } from 'echarts/charts'
import { GridComponent, LegendComponent, TooltipComponent } from 'echarts/components'
import { SVGRenderer } from 'echarts/renderers'
import VChart from 'vue-echarts'

use([BarChart, GridComponent, LegendComponent, TooltipComponent, SVGRenderer])

const props = defineProps<{ rows: { modelName: string; p50TtftMs: number; p95TtftMs: number }[] }>()

// Paleta categórica padrão (slots 1 e 2, validados para daltonismo); texto sempre em cinza, nunca na cor da série.
const P50 = '#257de0'
const P95 = '#f47230'
const TEXT = '#666666'

const bar = (name: string, color: string, key: 'p50TtftMs' | 'p95TtftMs') => ({
  name,
  type: 'bar' as const,
  barMaxWidth: 28,
  barGap: '8%',                                         // ~2px de respiro entre barras vizinhas
  itemStyle: { color, borderRadius: [4, 4, 0, 0] },     // ponta arredondada, ancorada na base
  data: props.rows.map(r => Math.round(r[key])),
})

const option = computed(() => ({
  textStyle: { fontFamily: 'inherit', color: TEXT },
  legend: { top: 0, left: 0, icon: 'roundRect', itemWidth: 10, itemHeight: 10, textStyle: { color: TEXT } },
  tooltip: {
    trigger: 'axis',
    axisPointer: { type: 'shadow', shadowStyle: { color: 'rgba(0,0,0,0.04)' } },
    valueFormatter: (v: number) => `${v.toLocaleString('pt-BR')} ms`,
  },
  grid: { top: 40, right: 8, bottom: 8, left: 8, containLabel: true },
  xAxis: {
    type: 'category',
    data: props.rows.map(r => r.modelName),
    axisTick: { show: false },
    axisLine: { lineStyle: { color: '#d4d4d4' } },
    axisLabel: { color: TEXT },
  },
  yAxis: {
    type: 'value',
    axisLabel: { color: TEXT, formatter: (v: number) => v.toLocaleString('pt-BR') },
    splitLine: { lineStyle: { color: '#ececec' } },
  },
  series: [bar('TTFT p50', P50, 'p50TtftMs'), bar('TTFT p95', P95, 'p95TtftMs')],
}))
</script>

<template>
  <!-- vue-echarts 8 injeta CSS sem @layer (x-vue-echarts { height: 100% }), que vence as utilities do
       Tailwind v4 (@layer utilities). Por isso a altura fica no div pai, e o gráfico ocupa 100% dele. -->
  <div class="h-72 w-full">
    <VChart :option="option" autoresize role="img"
            aria-label="TTFT p50 e p95 por modelo, em milissegundos. Os valores estão na tabela abaixo." />
  </div>
</template>
