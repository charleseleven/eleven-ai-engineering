<template>
  <div class="min-h-screen bg-slate-50 text-slate-900">
    <header class="border-b border-slate-200 bg-white">
      <nav class="mx-auto flex max-w-5xl items-center gap-6 px-6 py-4 text-sm">
        <span class="font-bold">LLM Cost Calculator</span>
        <NuxtLink to="/" class="text-slate-600 hover:text-slate-900" exact-active-class="font-medium !text-blue-700">Comparar</NuxtLink>
        <NuxtLink to="/models" class="text-slate-600 hover:text-slate-900" exact-active-class="font-medium !text-blue-700">Modelos</NuxtLink>
      </nav>
    </header>
    <main class="mx-auto max-w-5xl space-y-6 px-6 py-8">
      <NuxtPage />
    </main>
  </div>
</template>
