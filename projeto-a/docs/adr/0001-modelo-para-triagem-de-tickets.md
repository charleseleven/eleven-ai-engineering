# ADR 0001: Modelo para triagem de tickets

- **Status:** aceita para a POC
- **Data:** 2026-12-28

## Contexto

São 30 mil tickets/mês em 10 categorias, com pico de 3 vezes. A tolerância a erro é média, porque um ticket na fila errada é reencaminhado. Alvos: p95 < 2 s e até US$ 50/mês de API. O texto pode conter dados pessoais.

No teste com 20 tickets sintéticos, o gpt-oss-20b acertou 20 e o gpt-oss-120b acertou 19, ambos com p95 < 0,6 s. O único erro veio com confiança 95.

## Decisão

Usar **só o `gpt-oss-20b`**, via `IChatClient`, com temperatura 0, raciocínio baixo e saída em JSON Schema, com lista fechada de categorias e confiança inteira de 0 a 100. **Não** usar cascata para um modelo maior. A triagem humana recebe tickets urgentes, da categoria `outros`, de categorias ainda não liberadas e qualquer falha.

## Alternativas

| Alternativa | Prós | Contras |
|---|---|---|
| **Só gpt-oss-20b** (escolhida) | Mais simples; US$ 7,20/mês | Falhou no formato em 9 de 20 chamadas com o primeiro prompt; pode errar mais em tickets difíceis |
| Só gpt-oss-120b | Aceitou os dois formatos testados; pode ir melhor em casos ambíguos | US$ 14,01/mês; sem ganho de acerto medido; cobrou cerca do dobro da entrada em 10 de 20 chamadas, por causa não identificada |
| 20b, com 120b quando a confiança < 70 | Padrão comum para reduzir custo | Economiza menos de US$ 7/mês; a confiança não sinalizou o erro observado |
| Modelo local (llama3.2) | Dados não saem da empresa | 8 tokens/s sem GPU dedicada; acerto não medido |

## Consequências

- (+) Um só modelo para avaliar, monitorar e versionar.
- (+) Pesos abertos: dá para trocar de provedor ou hospedar internamente.
- (−) Dados processados nos EUA: exige mascaramento, retenção zero e cláusulas-padrão antes do piloto.
- (−) Exige limite de uso contratado, porque a conta atual permite só 100 chamadas/dia.
- (−) Toda troca de modelo ou prompt precisa passar pela avaliação de 500 tickets.

**Revisitar se** o gpt-oss-120b superar o 20b em 2 pontos ou mais na POC, o acerto ficar abaixo de 90%, o custo passar de US$ 50/mês ou o parecer jurídico vetar o provedor.
