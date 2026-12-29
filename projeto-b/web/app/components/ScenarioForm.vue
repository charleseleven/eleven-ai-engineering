<script setup lang="ts">
const emit = defineEmits<{ created: [scenario: Scenario] }>()
const baseURL = useRuntimeConfig().public.apiBase

const empty = () => ({
  name: '',
  requestsPerMonth: '' as number | '',
  avgInputTokens: '' as number | '',
  avgOutputTokens: '' as number | '',
  cachePct: 0 as number | '',
})
const form = reactive(empty())
const message = ref('')
const failed = ref(false)
const saving = ref(false)

const sample = ref('')
const estimate = ref<{ tokens: number, words: number } | null>(null)
const estimateError = ref('')
watch(sample, () => { estimate.value = null })   // o resultado é do texto anterior

async function count() {
  estimateError.value = ''
  try {
    estimate.value = await $fetch('/api/tokens/estimate', { baseURL, method: 'POST', body: { text: sample.value } })
  }
  catch (e) { estimateError.value = apiError(e) }
}

async function save() {
  saving.value = true
  message.value = ''
  try {
    const created = await $fetch<Scenario>('/api/scenarios', { baseURL, method: 'POST', body: { ...form, cachePct: form.cachePct || 0 } })
    emit('created', created)
    Object.assign(form, empty())
    failed.value = false
    message.value = `Cenário "${created.name}" cadastrado.`
  }
  catch (e) {
    failed.value = true
    message.value = apiError(e)
  }
  finally { saving.value = false }
}
</script>

<template>
  <section class="card grid gap-8 md:grid-cols-2">
    <form class="space-y-4" @submit.prevent="save">
      <h2 class="text-lg font-semibold">Novo cenário</h2>
      <label class="label">Nome
        <input v-model="form.name" required maxlength="100" class="field">
      </label>
      <div class="grid grid-cols-2 gap-4">
        <label class="label">Requisições/mês
          <input v-model.number="form.requestsPerMonth" type="number" required min="1" max="1000000000" class="field">
        </label>
        <label class="label">Entrada em cache (%)
          <input v-model.number="form.cachePct" type="number" min="0" max="100" step="0.01" class="field">
        </label>
        <label class="label">Tokens de entrada
          <input v-model.number="form.avgInputTokens" type="number" required min="0" max="10000000" class="field">
        </label>
        <label class="label">Tokens de saída
          <input v-model.number="form.avgOutputTokens" type="number" required min="0" max="10000000" class="field">
        </label>
      </div>
      <button class="btn" :disabled="saving">Cadastrar cenário</button>
      <p role="status" class="text-sm" :class="failed ? 'text-red-700' : 'text-green-800'">{{ message }}</p>
    </form>

    <div class="space-y-4">
      <h2 class="text-lg font-semibold">Quantos tokens tem o meu texto?</h2>
      <label class="label">Texto de exemplo
        <textarea v-model="sample" rows="6" maxlength="200000" class="field" placeholder="Cole um prompt ou uma resposta típica" />
      </label>
      <button type="button" class="btn" :disabled="!sample.trim()" @click="count">Contar tokens</button>
      <p v-if="estimateError" role="alert" class="text-sm text-red-700">{{ estimateError }}</p>
      <div v-if="estimate" class="space-y-2 text-sm" role="status">
        <p><strong>{{ num(estimate.tokens) }} tokens</strong> em {{ num(estimate.words) }} palavras.</p>
        <p class="flex flex-wrap gap-4">
          <button type="button" class="font-medium text-blue-700 underline" @click="form.avgInputTokens = estimate.tokens">Usar como entrada</button>
          <button type="button" class="font-medium text-blue-700 underline" @click="form.avgOutputTokens = estimate.tokens">Usar como saída</button>
        </p>
      </div>
      <p class="text-xs text-slate-600">Usa o o200k_base: exato para gpt-oss, aproximado para modelos com outro tokenizador.</p>
    </div>
  </section>
</template>
