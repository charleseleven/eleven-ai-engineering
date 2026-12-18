<script setup lang="ts">
// Campos do enunciado (modelName, avgTtftMs, avgTps, avgCostUsd) + provider, runs e p50/p95 de TTFT.
type Row = {
  provider: string
  modelName: string
  runs: number
  avgTtftMs: number
  p50TtftMs: number
  p95TtftMs: number
  avgTps: number
  avgCostUsd: number
}

const { data: rows, pending, error } = await useFetch<Row[]>('/api/bench/summary', {
  baseURL: useRuntimeConfig().public.apiBase,
})

useHead({ title: 'Model Bench' })

const ms = (v: number) => `${Math.round(v).toLocaleString('pt-BR')} ms`
const num = (v: number, d: number) =>
  v.toLocaleString('pt-BR', { minimumFractionDigits: d, maximumFractionDigits: d })
</script>

<template>
  <main class="mx-auto max-w-4xl p-8 text-slate-900">
    <h1 class="mb-1 text-2xl font-bold">Model Bench</h1>
    <p class="mb-6 text-sm text-slate-500">
      Dados do Lab 4 (<code>dbo.LlmCalls</code>, cenário <code>explicacao-curta</code>, sem cold start).
    </p>

    <p v-if="pending" class="text-slate-500">Carregando…</p>
    <p v-else-if="error" class="text-red-600">Erro ao carregar: {{ error.message }}</p>
    <p v-else-if="!rows?.length" class="text-slate-500">Nenhuma medição. Rode o Lab 4 primeiro.</p>

    <template v-else>
      <section class="mb-8 rounded-lg p-4 shadow">
        <h2 class="mb-2 font-semibold">Tempo até o 1º token (ms)</h2>
        <TtftChart :rows="rows" />
      </section>

      <table class="w-full overflow-hidden rounded-lg text-left shadow">
        <thead class="bg-slate-800 text-white">
          <tr>
            <th class="p-3">Modelo</th>
            <th class="p-3 text-right">Runs</th>
            <th class="p-3 text-right">TTFT médio</th>
            <th class="p-3 text-right">TTFT p50</th>
            <th class="p-3 text-right">TTFT p95</th>
            <th class="p-3 text-right">Tokens/s</th>
            <th class="p-3 text-right">Custo médio</th>
          </tr>
        </thead>
        <tbody class="tabular-nums">
          <tr v-for="r in rows" :key="`${r.provider}/${r.modelName}`" class="border-b border-slate-200 odd:bg-slate-50">
            <td class="p-3 font-medium">
              {{ r.modelName }} <span class="text-xs font-normal text-slate-500">{{ r.provider }}</span>
            </td>
            <td class="p-3 text-right">{{ r.runs }}</td>
            <td class="p-3 text-right">{{ ms(r.avgTtftMs) }}</td>
            <td class="p-3 text-right">{{ ms(r.p50TtftMs) }}</td>
            <td class="p-3 text-right">{{ ms(r.p95TtftMs) }}</td>
            <td class="p-3 text-right">{{ num(r.avgTps, 1) }}</td>
            <td class="p-3 text-right">US$ {{ num(r.avgCostUsd, 6) }}</td>
          </tr>
        </tbody>
      </table>
      <p class="mt-3 text-xs text-slate-500">
        A média do TTFT puxa para cima com uma única chamada lenta; o p50 mostra o caso típico e o p95, a cauda.
      </p>
    </template>
  </main>
</template>
