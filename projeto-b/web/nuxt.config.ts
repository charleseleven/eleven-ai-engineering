import tailwindcss from '@tailwindcss/vite'

export default defineNuxtConfig({
  compatibilityDate: '2026-12-01',
  devServer: { port: 3010 },   // 3000 é do Lab 5
  css: ['~/assets/css/main.css'],
  vite: { plugins: [tailwindcss()] },
  app: { head: { htmlAttrs: { lang: 'pt-BR' }, title: 'LLM Cost Calculator' } },
  runtimeConfig: {
    public: {
      apiBase: 'http://localhost:5090',   // sobrescreva com NUXT_PUBLIC_API_BASE
    },
  },
})
