<script setup lang="ts">
const baseURL = useRuntimeConfig().public.apiBase
const { data: models, error, refresh } = await useFetch<Model[]>('/api/models', { baseURL })

const empty = () => ({
  provider: '',
  modelName: '',
  inputPricePer1M: '' as number | '',
  cachedInputPricePer1M: '' as number | '',
  outputPricePer1M: '' as number | '',
  contextWindow: '' as number | '',
  isLocal: false,
})
const form = reactive(empty())
const message = ref('')
const failed = ref(false)
const saving = ref(false)

async function save() {
  saving.value = true
  message.value = ''
  try {
    await $fetch('/api/models', {
      baseURL,
      method: 'POST',
      body: { ...form, cachedInputPricePer1M: orNull(form.cachedInputPricePer1M), contextWindow: orNull(form.contextWindow) },
    })
    message.value = `Modelo "${form.modelName}" cadastrado.`
    failed.value = false
    Object.assign(form, empty())
    await refresh()
  }
  catch (e) {
    failed.value = true
    message.value = apiError(e)
  }
  finally { saving.value = false }
}
</script>

<template>
  <h1 class="text-2xl font-bold">Modelos e preços</h1>

  <section class="card overflow-x-auto">
    <p v-if="error" role="alert" class="text-red-700">{{ apiError(error) }}</p>
    <table v-else class="w-full text-sm tabular-nums">
      <caption class="pb-3 text-left text-slate-600">Preços em US$ por 1 milhão de tokens.</caption>
      <thead class="border-b border-slate-300 text-slate-600">
        <tr>
          <th class="th">Modelo</th>
          <th class="th !text-right">Entrada</th>
          <th class="th !text-right">Entrada em cache</th>
          <th class="th !text-right">Saída</th>
          <th class="th !text-right">Janela de contexto</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="m in models" :key="m.modelId" class="border-b border-slate-200 last:border-0">
          <td class="td">
            <span class="font-medium">{{ m.modelName }}</span>
            <span class="block text-xs text-slate-600">{{ m.provider }}<template v-if="m.isLocal"> · local</template></span>
          </td>
          <td class="td text-right">{{ num(m.inputPricePer1M, 2, 4) }}</td>
          <td class="td text-right">{{ m.cachedInputPricePer1M === null ? 'sem desconto' : num(m.cachedInputPricePer1M, 2, 4) }}</td>
          <td class="td text-right">{{ num(m.outputPricePer1M, 2, 4) }}</td>
          <td class="td text-right">{{ m.contextWindow === null ? 'não informada' : num(m.contextWindow) }}</td>
        </tr>
      </tbody>
    </table>
  </section>

  <form class="card space-y-4" @submit.prevent="save">
    <h2 class="text-lg font-semibold">Novo modelo</h2>
    <div class="grid gap-4 sm:grid-cols-2">
      <label class="label">Provedor
        <input v-model="form.provider" required maxlength="50" class="field">
      </label>
      <label class="label">Nome do modelo
        <input v-model="form.modelName" required maxlength="100" class="field">
      </label>
    </div>
    <div class="grid items-end gap-4 sm:grid-cols-4">
      <label class="label">Entrada (US$/1M)
        <input v-model.number="form.inputPricePer1M" type="number" required min="0" max="999999" step="0.0001" class="field">
      </label>
      <label class="label">Em cache (opcional)
        <input v-model.number="form.cachedInputPricePer1M" type="number" min="0" max="999999" step="0.0001" class="field">
      </label>
      <label class="label">Saída (US$/1M)
        <input v-model.number="form.outputPricePer1M" type="number" required min="0" max="999999" step="0.0001" class="field">
      </label>
      <label class="label">Contexto (opcional)
        <input v-model.number="form.contextWindow" type="number" min="1" max="2147483647" class="field">
      </label>
    </div>
    <label class="flex items-center gap-2 text-sm">
      <input v-model="form.isLocal" type="checkbox" class="size-4"> Roda em máquina própria (local)
    </label>
    <button class="btn" :disabled="saving">Cadastrar modelo</button>
    <p role="status" class="text-sm" :class="failed ? 'text-red-700' : 'text-green-800'">{{ message }}</p>
  </form>
</template>
