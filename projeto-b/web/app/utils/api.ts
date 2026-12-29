// Tudo em app/utils é importado automaticamente pelo Nuxt.
export type Model = {
  modelId: number
  provider: string
  modelName: string
  inputPricePer1M: number
  cachedInputPricePer1M: number | null
  outputPricePer1M: number
  contextWindow: number | null
  isLocal: boolean
}

export type Scenario = {
  scenarioId: number
  name: string
  requestsPerMonth: number
  avgInputTokens: number
  avgOutputTokens: number
  cachePct: number
}

export type Comparison = {
  scenario: Scenario
  volume: number
  cachePct: number
  requestsPerMonth: number
  rows: {
    modelId: number
    provider: string
    modelName: string
    isLocal: boolean
    monthlyCostUsd: number
    costPerRequestUsd: number
    fitsContext: boolean | null
    latency: { runs: number, avgTtftMs: number, p50TtftMs: number, avgTotalMs: number } | null
  }[]
}

export const num = (v: number, min = 0, max = min) =>
  v.toLocaleString('pt-BR', { minimumFractionDigits: min, maximumFractionDigits: max })

/** US$ com 2 casas. Um custo pequeno, mas não nulo, nunca aparece como "0,00". */
export const usd = (v: number) => v > 0 && v < 0.01 ? '< US$ 0,01' : `US$ ${num(v, 2)}`

/** Campo numérico vazio vira '' no v-model.number; a API espera null. */
export const orNull = (v: number | string | null) => typeof v === 'number' ? v : null

/** Mensagem legível de um erro da API (ProblemDetails). */
export function apiError(e: unknown): string {
  const data = (e as { data?: { errors?: Record<string, string[]>, detail?: string } }).data
  if (data?.errors) return Object.values(data.errors).flat().join(' ')
  return data?.detail ?? 'Não foi possível falar com a API. Ela está rodando?'
}
