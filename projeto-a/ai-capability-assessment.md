# AI Capability Assessment: Casa Veredas

**Para:** diretoria da Casa Veredas · **Autor:** Charles Pires Rodrigues · **Data:** 28/12/2026 · **Versão:** 1.0

> A Casa Veredas é uma empresa **fictícia**, criada para o Módulo 01. Volumes, salários e prazos dela são premissas. Preços de modelos, latências e contagens de tokens são reais, medidos ou consultados em dezembro de 2026.

## 1. Sumário executivo

**Recomendação: adotar IA, começando pela triagem automática de tickets do atendimento.** Um modelo de linguagem pequeno lê cada ticket, escolhe a categoria e o envia à fila certa. O que for urgente ou duvidoso continua com uma pessoa.

| | Valor |
|---|---|
| Decisão pedida agora | Aprovar **R$ 20.800** (POC de 30 dias e parecer jurídico) |
| Investimento total, se todas as fases forem aprovadas | R$ 78.000 |
| Retorno esperado (cenário base) | 413 horas de atendimento liberadas por mês; R$ 8.347/mês líquidos |
| Payback | 9 meses no cenário base; 6 no otimista; 22 no pessimista |
| Custo do modelo de IA | Cerca de R$ 43/mês, 1% do custo de operar a solução |

**O custo do modelo não decide este projeto.** O que decide é quantos tickets podem dispensar a triagem humana com erro aceitável, e isso só a POC responde. Abaixo de 23% de automação, a solução não paga a própria operação.

**Principais riscos:** (1) dados pessoais de clientes processados nos Estados Unidos, o que exige base contratual pela LGPD antes do piloto; (2) o limite de uso da conta atual, que não comporta o volume; (3) erros que o modelo comete com alta confiança declarada.

**O que não recomendamos agora:** chatbot autônomo para o cliente e decisão automática de crédito. O risco é alto e faltam dados para controlá-lo.

## 2. Contexto da empresa

| Aspecto | Situação |
|---|---|
| Setor | Varejo online de móveis e decoração, com entrega e montagem em todo o Brasil |
| Porte | 320 funcionários, 45 deles no atendimento; 6 mil produtos ativos |
| Volume | 30 mil tickets/mês por e-mail, formulário e WhatsApp; cerca de 3 vezes mais na Black Friday |
| Processo atual | Cada ticket é lido e encaminhado à mão, em 1,5 minuto: **750 horas/mês, R$ 22.500** |
| Dados disponíveis | 3 anos de tickets com categoria final no SQL Server; 400 artigos internos de atendimento |
| Maturidade técnica | Sistema de atendimento próprio em .NET e SQL Server; 6 desenvolvedores; CI ativo; nenhuma solução de IA em produção |

Dois pontos pesam na análise. O histórico rotulado permite medir a qualidade antes de investir mais. E o sistema de atendimento é próprio, então a integração é simples para a equipe e difícil para um produto de prateleira.

## 3. Inventário de casos de uso

| # | Processo | Dor | Volume | Dados | Tolerância a erro |
|---:|---|---|---|---|---|
| 1 | Triagem de tickets | 750 h/mês de leitura e encaminhamento | 30 mil/mês | Histórico rotulado | **Média**: ticket na fila errada é reencaminhado |
| 2 | Busca na base de conhecimento | Atendente demora a achar a política certa | 12 mil buscas/mês | 400 artigos, parte desatualizada | **Média**: atendente confere a fonte |
| 3 | Rascunho de respostas | Respostas repetitivas escritas do zero | 20 mil/mês | Respostas antigas, sem curadoria | **Média**: atendente revisa antes de enviar |
| 4 | Extração de notas de fornecedores | Digitação e divergências | 2 mil/mês | PDF e XML | **Baixa**: valor errado vira pagamento errado |
| 5 | Descrição de produtos | Cadastro lento de novidades | 250 itens/mês | Fichas técnicas | **Alta**: há revisão antes de publicar |
| 6 | Resumo de avaliações de clientes | Defeitos recorrentes percebidos tarde | 5 mil/mês | Textos completos | **Alta**: uso interno |
| 7 | Chatbot autônomo para o cliente | Espera fora do horário comercial | 15 mil conversas/mês | Depende dos casos 2 e 3 | **Baixa**: promessa errada obriga a loja |
| 8 | Previsão de demanda | Falta e sobra de estoque | 6 mil itens | Vendas de 4 anos | **Média**; é aprendizado de máquina clássico, não LLM |
| 9 | Análise de avarias por foto | Vistoria manual | 900/mês | Fotos sem rótulo | **Média**: há revisão humana |
| 10 | Decisão de crédito do crediário | Análise demorada | 1.500/mês | Dados financeiros sensíveis | **Muito baixa**: decisão regulada, com efeito sobre a pessoa |

## 4. Priorização

Notas de 1 a 5. Impacto considera horas, receita e efeito no cliente. Viabilidade considera dados, integração, tolerância a erro e risco. O corte entre alto e baixo é a nota 4.

| | Viabilidade alta (4 ou 5) | Viabilidade baixa (1 a 3) |
|---|---|---|
| **Impacto alto (4 ou 5)** | **Fazer primeiro:** 1. Triagem (4, 5) · 2. Busca na base (4, 4) | **Investir com POC:** 3. Rascunho de respostas (4, 3) · 7. Chatbot (5, 2) · 8. Previsão de demanda (4, 2) · 10. Crédito (4, 1) |
| **Impacto baixo (1 a 3)** | **Fazer se for barato:** 4. Notas (3, 4) · 5. Descrições (3, 5) · 6. Avaliações (2, 5) | **Evitar:** 9. Avarias por foto (3, 2) |

*Entre parênteses: impacto, viabilidade.*

**Os três escolhidos, nesta ordem:**

1. **Triagem de tickets.** Maior volume, histórico rotulado para medir a qualidade e erro reversível.
2. **Busca na base de conhecimento.** Quem usa é o atendente, que confere a fonte citada. Exige antes uma limpeza dos artigos.
3. **Rascunho de respostas.** Fica à frente de outros casos de viabilidade 3 ou menor porque reaproveita os dois anteriores: a categoria define o tipo de resposta e a busca fornece o conteúdo.

O caso 5 tem nota boa, mas ferramentas prontas o resolvem sem projeto. O caso 10 fica fora: a LGPD (art. 20) dá ao cliente direito à revisão de decisões automatizadas, e o benefício não compensa esse risco como primeiro projeto.

## 5. Análise técnica do caso nº 1: triagem

### 5.1 Arquitetura

É um problema de **classificação com saída estruturada**. Não precisa de RAG, porque as dez categorias cabem no prompt, nem de agente, porque há uma única decisão e nenhuma ação a executar.

```text
Ticket novo → API .NET → mascara CPF, e-mail, telefone e cartão
                              │
                              ▼
              gpt-oss-20b (JSON com categoria, urgente, confiança)
                              │
       ┌──────────────────────┴───────────────────────┐
       ▼                                              ▼
 Categoria liberada, não urgente          Urgente, "outros", categoria não liberada,
 → fila certa, sem triagem humana         JSON inválido, API fora do ar ou sem cota
                                          → triagem humana, como hoje
       └──────────────► SQL Server: resultado, tokens, latência, correções
```

Três escolhas de projeto:

- **A liberação é por categoria.** Uma categoria só dispensa a triagem humana depois de atingir a meta de precisão nos dados reais.
- **Falha volta ao processo atual.** Se a IA parar, o ticket segue para uma pessoa. O atendimento não para.
- **O sistema usa a interface `IChatClient`.** O modelo é de pesos abertos e pode ser contratado em outro provedor ou hospedado internamente sem reescrever a aplicação.

### 5.2 Modelo recomendado

Medimos dois modelos com o prompt real de triagem e 20 tickets **sintéticos**, um deles com tentativa de manipulação do prompt ([dados completos](evidencias/medicao-triagem-v2.md)):

| Modelo | Acertos | Resposta p50 | Resposta p95 | Tokens entrada / saída |
|---|---:|---:|---:|---:|
| **gpt-oss-20b** (Groq) | 20 de 20 | 349 ms | 568 ms | 536 / 47 |
| gpt-oss-120b (Groq) | 19 de 20 | 441 ms | 530 ms | 818 / 65 |

**Recomendamos o gpt-oss-20b para a POC.** Os tickets do teste são claros e poucos, então a diferença de um acerto não mostra qual é melhor. Sem evidência de ganho no modelo maior, vale o mais simples e barato. A POC compara os dois com 500 tickets reais.

O teste trouxe dois achados que mudaram o projeto:

- **A confiança declarada pelo modelo não serve como filtro.** O único erro veio com confiança 95, e nenhuma resposta ficou abaixo de 70. Por isso a liberação é por categoria, e não pela confiança.
- **O formato pedido afeta a confiabilidade.** Na [primeira rodada](evidencias/medicao-triagem-v1.md), 9 das 20 respostas do gpt-oss-20b foram rejeitadas porque a confiança decimal veio como texto. Com um número inteiro de 0 a 100, nenhuma falhou.

### 5.3 Custo mensal

Custo = tickets × (tokens de entrada × preço de entrada + tokens de saída × preço de saída) ÷ 1 milhão. Usamos 30 mil tickets, **1.200 tokens de entrada e 100 de saída**, com folga sobre o medido porque tickets reais são mais longos, e câmbio de R$ 6,00.

| Modelo | Preço por 1M (entrada / saída) | Mês normal | Mês com volume 3x |
|---|---:|---:|---:|
| **gpt-oss-20b** | US$ 0,17 / US$ 0,36 | **US$ 7,20** (R$ 43) | US$ 21,60 |
| gpt-oss-120b | US$ 0,33 / US$ 0,71 | US$ 14,01 (R$ 84) | US$ 42,03 |

Cálculo do primeiro: 30.000 × (1.200 × 0,17 + 100 × 0,36) ÷ 1.000.000 = US$ 7,20. Não descontamos cache. Como a diferença entre os modelos é de cerca de R$ 41/mês, a escolha deve seguir a qualidade medida.

### 5.4 Latência esperada

A meta é p95 abaixo de 2 segundos, com folga: a triagem ocorre em segundo plano e ninguém espera na tela.

- **Groq:** p95 de 0,5 a 0,6 s no teste de triagem. O Lab 4 mostrou o risco: ao que tudo indica, foi o limite de uso da conta que elevou o p95 do primeiro token para 3,7 s.
- **Modelo local (llama3.2, sem GPU dedicada):** no Lab 4 gerou 8 tokens/s. Só os 100 tokens de saída levariam cerca de 12 s. Não atende à meta no hardware testado.

**A conta atual não suporta a produção.** Ela permite 10 requisições por minuto e 100 por dia; a operação precisa de cerca de 1.000 por dia, e 3.000 no pico. Contratar um limite maior é condição para o piloto.

### 5.5 Retorno

| Cenário | Tickets sem triagem humana | Erro de encaminhamento | Horas líquidas/mês | Ganho líquido/mês | Payback |
|---|---:|---:|---:|---:|---:|
| Pessimista | 50% | 12% | 255 | R$ 3.607 | 21,6 meses |
| **Base** | **70%** | **8%** | **413** | **R$ 8.347** | **9,3 meses** |
| Otimista | 85% | 5% | 553 | R$ 12.532 | 6,2 meses |

O cálculo usa R$ 30 por hora de atendimento, 4 minutos para corrigir cada erro e R$ 4.000/mês de operação (avaliação, monitoramento e infraestrutura), mais o custo do modelo. O payback conta a partir da operação plena. Ele é conservador em um ponto: todo erro da IA conta como custo, sem descontar os erros que a triagem humana já comete.

**São horas liberadas, não corte automático de despesa.** O ganho só aparece no caixa se a empresa usar essas horas para absorver crescimento, reduzir horas extras ou contratar menos na Black Friday.

## 6. Build × buy

| Critério | Comprar (ex.: Zendesk com Copilot) | Construir | Favorece |
|---|---|---|---|
| Diferencial competitivo | Triagem é commodity | Pouco diferencial por si só | Comprar |
| Dados sensíveis | Todo o atendimento migra para o fornecedor | Só o texto mascarado sai | Construir |
| Integração | Exige trocar o sistema de atendimento | Uma chamada no sistema atual | Construir |
| Prazo | Rápido para quem já usa a plataforma; aqui há migração | POC em 30 dias | Construir |
| Equipe | Dispensa engenharia de IA | Equipe .NET, sem experiência em IA | Comprar |
| Custo recorrente | Cerca de R$ 13.500/mês só do adicional de IA, para 45 atendentes | R$ 4.043/mês | Construir |

**Recomendação: construir**, porque a empresa já tem o sistema de atendimento e a integração é pequena. O adicional de IA sozinho custaria mais que os R$ 12.390 de ganho bruto mensal do cenário base. O preço usado, US$ 50 por atendente/mês, vem de fontes de terceiros e precisa de cotação. O adicional também inclui recursos que este projeto não cobre.

**A decisão se inverte** se a empresa resolver trocar o sistema de atendimento por outro motivo. Nesse caso, a triagem deve vir com a plataforma nova.

## 7. Matriz de risco

Score = probabilidade × impacto, de 1 a 5 cada. **Score 15 ou maior exige mitigação concluída antes do piloto.**

| Risco | P × I | Mitigação | Responsável | Métrica |
|---|---:|---|---|---|
| **Falta de cota ou queda do provedor** | 4 × 4 = **16** | Contratar limite para o pico; fila com nova tentativa; retorno à triagem humana | Líder técnico | Chamadas recusadas < 0,5% |
| **Vazamento de dados pessoais** | 3 × 5 = **15** | Mascarar antes do envio; ativar retenção zero; cláusulas-padrão da ANPD no contrato; parecer do DPO | DPO | Zero dado pessoal na amostra mensal de 200 envios |
| Classificação errada com alta confiança | 4 × 3 = 12 | Liberação por categoria; auditoria semanal de 200 tickets | Gestor do atendimento | Erro de encaminhamento ≤ 8% |
| Dependência de fornecedor | 4 × 3 = 12 | Modelo de pesos abertos; `IChatClient`; avaliação pronta para testar outro provedor | Líder técnico | Troca testada a cada 6 meses |
| Prompt injection | 3 × 2 = 6 | Lista fechada de categorias; modelo sem ferramentas nem acesso a dados | Líder técnico | Casos de ataque na avaliação: 100% corretos |
| Viés contra regionalismos ou escrita informal | 2 × 3 = 6 | Avaliação separada por região e estilo de escrita | Gestor do atendimento | Diferença de acerto ≤ 5 pontos |
| Não determinismo | 3 × 2 = 6 | Temperatura 0; formato validado; testes tolerantes a variação | Líder técnico | Mesma categoria em ≥ 98% das repetições |
| Custo imprevisível | 2 × 2 = 4 | Limite de tokens por ticket; alerta de gasto | Líder técnico | Gasto ≤ US$ 50/mês |

**Sobre os dados pessoais.** O Groq informa que, por padrão, não retém o conteúdo das chamadas. Pode, porém, guardar registros por até 30 dias para investigar falhas ou abuso, em servidores nos EUA, e oferece a opção de retenção zero. Mesmo sem retenção, o envio é transferência internacional de dados. A Resolução CD/ANPD nº 19/2024 define as cláusulas-padrão, e o prazo de adaptação terminou em agosto de 2025. O texto livre pode escapar do mascaramento, por isso ele não substitui o contrato.

**Sobre a dependência.** O risco é concreto: em dezembro de 2026, a entrada do gpt-oss-20b passou de US$ 0,075 para US$ 0,17 por milhão de tokens.

**Regulação em andamento.** O PL 2338/2023, marco legal da IA, teve urgência aprovada na Câmara em dezembro de 2026. O DPO deve acompanhar a votação e revisar esta matriz se ele virar lei.

## 8. Roadmap

Cada fase só começa se a anterior cumprir seus critérios.

| | Onda 1: POC | Onda 2: piloto | Onda 3: escala |
|---|---|---|---|
| **Prazo** | 30 dias | 90 dias | A partir do 5º mês |
| **Investimento** | R$ 15.600 + R$ 5.200 (jurídico) | R$ 41.600 | R$ 15.600 |
| **O que acontece** | Avaliação com 500 tickets históricos anonimizados e revisados por duas pessoas. Compara os dois modelos. Nada muda no atendimento | 4 semanas em paralelo, sem encaminhar. Depois, liberação gradual por categoria, até 30% do volume | Todas as categorias aprovadas; preparo para a Black Friday; início do caso 2 |
| **Critério de sucesso** | Acerto ≥ 90%; precisão ≥ 92% em categorias que somem ≥ 50% do volume; p95 < 2 s | Erro ≤ 8%; recusas < 0,5%; riscos 15+ mitigados antes do início | ≥ 70% sem triagem humana; ≥ 400 h liberadas/mês |
| **Quando parar** | Acerto < 80%, ou menos de 23% do volume em categorias aprovadas | Erro > 12% por 2 semanas, ou incidente com dados pessoais | Ganho líquido negativo por 3 meses |

A amostra de 500 tickets dá margem de erro de cerca de 2,5 pontos percentuais no acerto geral. Por categoria a margem é maior, e o piloto em paralelo serve para confirmá-la. A POC também mede o acerto da triagem humana atual, que hoje ninguém conhece.

**Próximos passos:** (1) a diretoria aprova os R$ 20.800; (2) o gestor do atendimento indica duas pessoas para revisar os 500 tickets; (3) o DPO inicia o parecer sobre a transferência internacional.

### Fontes e evidências

- Cálculos financeiros: [custos.cs](evidencias/custos.cs). Medições: [triagem v2](evidencias/medicao-triagem-v2.md), [triagem v1](evidencias/medicao-triagem-v1.md) e Lab 4 deste repositório.
- Preços, consultados em 28/12/2026: Groq, [gpt-oss-20b](https://console.groq.com/docs/model/openai/gpt-oss-20b) e [gpt-oss-120b](https://console.groq.com/docs/model/openai/gpt-oss-120b). Preço anterior: Lab 4.
- [Limites de uso](https://console.groq.com/docs/rate-limits) e [tratamento de dados](https://console.groq.com/docs/your-data) do Groq.
- [Resolução CD/ANPD nº 19/2024](https://www.in.gov.br/en/web/dou/-/resolucao-cd/anpd-n-19-de-23-de-agosto-de-2024-580095396) e [notícia sobre o PL 2338/2023](https://mobiletime.com.br/noticias/16/12/2026/camara-urgencia-votar-ia).
- Zendesk Copilot: [comparativo de preços da eesel](https://www.eesel.ai/blog/zendesk-ai-copilot-add-on-pricing) (fonte de terceiros).
