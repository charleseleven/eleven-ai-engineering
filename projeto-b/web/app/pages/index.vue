<script setup lang="ts">
const baseURL = useRuntimeConfig().public.apiBase

const { data: scenarios, error: scenariosError, refresh } = await useFetch<Scenario[]>('/api/scenarios', { baseURL })

const scenarioId = ref(scenarios.value?.[0]?.scenarioId)
const volume = ref(1)
const cacheInput = ref<number | ''>('')

// Só vale um número entre 0 e 100; enquanto o campo estiver vazio ou inválido, usa o % do cenário.
const cache = computed(() =>
  typeof cacheInput.value === 'number' && cacheInput.value >= 0 && cacheInput.value <= 100 ? cacheInput.value : undefined)

const enabled = computed(() => scenarioId.value !== undefined)
const url = () => `/api/scenarios/${scenarioId.value ?? 0}/compare`
const [{ data, error }, { data: base }] = await Promise.all([
  useFetch<Comparison>(url, { baseURL, query: { volume, cache }, immediate: enabled.value, key: 'compare' }),
  useFetch<Comparison>(url, { baseURL, query: { volume }, immediate: enabled.value, key: 'compare-base' }),
])

const whatIf = computed(() => cache.value !== undefined && cache.value !== data.value?.scenario.cachePct)
const saving = (modelId: number, cost: number) =>
  (base.value?.rows.find(r => r.modelId === modelId)?.monthlyCostUsd ?? cost) - cost

const csvUrl = computed(() => {
  const q = new URLSearchParams({ volume: String(volume.value), format: 'csv' })
  if (cache.value !== undefined) q.set('cache', String(cache.value))
  return `${baseURL}${url()}?${q}`
})

async function onCreated(s: Scenario) {
  await refresh()
  cacheInput.value = ''
  scenarioId.value = s.scenarioId
}
</script>

<template>
  <h1 class="text-2xl font-bold">Quanto custa este caso de uso por mês?</h1>

  <p v-if="scenariosError" role="alert" class="text-red-700">{{ apiError(scenariosError) }}</p>

  <section v-else class="card space-y-5">
    <div class="grid gap-4 sm:grid-cols-[1fr_auto_10rem]">
      <label class="label">Cenário
        <select v-model="scenarioId" class="field">
          <option v-for="s in scenarios" :key="s.scenarioId" :value="s.scenarioId">{{ s.name }}</option>
        </select>
      </label>
      <fieldset>
        <legend class="label">Crescimento</legend>
        <div class="mt-1 flex rounded-md border border-slate-300">
          <label v-for="v in [1, 2, 5]" :key="v"
                 class="cursor-pointer px-4 py-2 text-sm first:rounded-l-md last:rounded-r-md has-checked:bg-slate-800 has-checked:text-white has-focus-visible:outline-2 has-focus-visible:outline-blue-600">
            <input v-model="volume" type="radio" name="volume" :value="v" class="sr-only">×{{ v }}
          </label>
        </div>
      </fieldset>
      <label class="label">E se o cache fosse (%)
        <input v-model.number="cacheInput" type="number" min="0" max="100" class="field"
               :placeholder="data ? num(data.scenario.cachePct, 0, 2) : ''">
      </label>
    </div>

    <p v-if="error" role="alert" class="text-red-700">{{ apiError(error) }}</p>
    <p v-else-if="!data" class="text-slate-600">Cadastre um cenário abaixo para comparar.</p>

    <template v-else>
      <p class="text-sm text-slate-600">
        {{ num(data.requestsPerMonth) }} requisições/mês, com {{ num(data.scenario.avgInputTokens) }} tokens de entrada
        ({{ num(data.cachePct, 0, 2) }}% em cache) e {{ num(data.scenario.avgOutputTokens) }} de saída cada.
      </p>

      <div class="overflow-x-auto">
        <table class="w-full text-sm tabular-nums">
          <thead class="border-b border-slate-300 text-slate-600">
            <tr>
              <th class="th">Modelo</th>
              <th class="th !text-right">Custo/mês</th>
              <th v-if="whatIf" class="th !text-right">Economia</th>
              <th class="th !text-right">Por 1.000 req.</th>
              <th class="th !text-right">1º token (média)</th>
              <th class="th !text-right">1º token (p50)</th>
              <th class="th !text-right">Resposta (média)</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="r in data.rows" :key="r.modelId" class="border-b border-slate-200 last:border-0">
              <td class="td">
                <span class="font-medium">{{ r.modelName }}</span>
                <span class="block text-xs text-slate-600">
                  {{ r.provider }}<template v-if="r.isLocal"> · local, sem contar hardware e energia</template>
                </span>
                <span v-if="r.fitsContext === false" class="block text-xs font-medium text-red-700">Não cabe na janela de contexto</span>
              </td>
              <td class="td text-right text-base font-semibold whitespace-nowrap">{{ usd(r.monthlyCostUsd) }}</td>
              <td v-if="whatIf" class="td text-right whitespace-nowrap">{{ usd(saving(r.modelId, r.monthlyCostUsd)) }}</td>
              <td class="td text-right whitespace-nowrap">{{ usd(r.costPerRequestUsd * 1000) }}</td>
              <template v-if="r.latency">
                <td class="td text-right whitespace-nowrap">{{ num(r.latency.avgTtftMs) }} ms</td>
                <td class="td text-right whitespace-nowrap">{{ num(r.latency.p50TtftMs) }} ms</td>
                <td class="td text-right whitespace-nowrap">{{ num(r.latency.avgTotalMs) }} ms</td>
              </template>
              <td v-else colspan="3" class="td text-right text-slate-500">sem medição</td>
            </tr>
          </tbody>
        </table>
      </div>

      <div class="flex flex-wrap items-center justify-between gap-4">
        <p class="max-w-xl text-xs text-slate-600">
          A latência vem do Model Bench (Lab 4), medida com um prompt curto. Cenários com mais tokens respondem mais devagar.
        </p>
        <a :href="csvUrl" class="btn">Exportar CSV</a>
      </div>
    </template>
  </section>

  <ScenarioForm @created="onCreated" />
</template>
