import tailwindcss from '@tailwindcss/vite'

// Nuxt 4: o código da aplicação fica em app/ (páginas em app/pages/).
// Tailwind v4: plugin do Vite + @import "tailwindcss" no CSS (sem tailwind.config).
export default defineNuxtConfig({
  compatibilityDate: '2026-12-01',
  devtools: { enabled: true },
  css: ['~/assets/css/main.css'],
  vite: { plugins: [tailwindcss()] },
  runtimeConfig: {
    public: {
      // Sobrescreva com NUXT_PUBLIC_API_BASE=http://...
      apiBase: 'http://localhost:5080',
    },
  },
})
