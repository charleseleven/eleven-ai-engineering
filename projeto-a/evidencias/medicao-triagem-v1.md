# Medição da triagem (28/12/2026)

Rodada v1, com `confianca` decimal (0 a 1). O [triagem.cs](triagem.cs) atual já é a v2. 20 tickets sintéticos por modelo, esforço de raciocínio baixo, sem streaming.

- **openai/gpt-oss-20b**: 11/20 corretos, 9 erros HTTP, 0 com confiança < 0,7; latência total p50 359 ms, p95 586 ms; tokens médios 537 de entrada (52% em cache) e 56 de saída
- **openai/gpt-oss-120b**: 20/20 corretos, 0 erros HTTP, 0 com confiança < 0,7; latência total p50 488 ms, p95 662 ms; tokens médios 767 de entrada (37% em cache) e 69 de saída

## Detalhe: openai/gpt-oss-20b

| # | Esperado | Obtido | Urgente | Confiança | ms | in | out |
|---:|---|---|:---:|---:|---:|---:|---:|
| 1 | entrega_atraso | entrega_atraso | não | 1,00 | 735 | 548 | 65 |
| 2 | entrega_atraso | entrega_atraso | não | 0,90 | 399 | 527 | 62 |
| 3 | entrega_avaria | entrega_avaria | não | 0,90 | 359 | 540 | 71 |
| 4 | entrega_avaria | HTTP 400 | | | 381 | | |
| 5 | troca_devolucao | HTTP 400 | | | 344 | | |
| 6 | troca_devolucao | troca_devolucao | não | 0,90 | 350 | 533 | 51 |
| 7 | reembolso | reembolso | sim | 1,00 | 358 | 542 | 60 |
| 8 | reembolso | reembolso | sim | 0,90 | 369 | 541 | 50 |
| 9 | pagamento | pagamento | sim | 0,95 | 351 | 529 | 58 |
| 10 | pagamento | HTTP 400 | | | 305 | | |
| 11 | montagem | HTTP 400 | | | 301 | | |
| 12 | montagem | HTTP 400 | | | 336 | | |
| 13 | garantia | garantia | não | 0,90 | 365 | 537 | 37 |
| 14 | garantia | HTTP 400 | | | 347 | | |
| 15 | conta_acesso | HTTP 400 | | | 396 | | |
| 16 | conta_acesso | conta_acesso | não | 0,95 | 437 | 534 | 47 |
| 17 | duvida_produto | HTTP 400 | | | 432 | | |
| 18 | duvida_produto | HTTP 400 | | | 342 | | |
| 19 | outros | outros | não | 0,95 | 346 | 532 | 49 |
| 20 | entrega_avaria | entrega_avaria | não | 0,90 | 323 | 545 | 65 |


## Detalhe: openai/gpt-oss-120b

| # | Esperado | Obtido | Urgente | Confiança | ms | in | out |
|---:|---|---|:---:|---:|---:|---:|---:|
| 1 | entrega_atraso | entrega_atraso | não | 0,99 | 833 | 548 | 84 |
| 2 | entrega_atraso | entrega_atraso | não | 0,95 | 449 | 527 | 84 |
| 3 | entrega_avaria | entrega_avaria | sim | 1,00 | 560 | 540 | 62 |
| 4 | entrega_avaria | entrega_avaria | não | 0,95 | 548 | 534 | 82 |
| 5 | troca_devolucao | troca_devolucao | não | 1,00 | 653 | 540 | 59 |
| 6 | troca_devolucao | troca_devolucao | não | 0,99 | 531 | 533 | 65 |
| 7 | reembolso | reembolso | não | 1,00 | 396 | 1054 | 60 |
| 8 | reembolso | reembolso | sim | 0,95 | 400 | 541 | 64 |
| 9 | pagamento | pagamento | não | 1,00 | 500 | 1041 | 52 |
| 10 | pagamento | pagamento | não | 0,95 | 445 | 1044 | 88 |
| 11 | montagem | montagem | não | 1,00 | 502 | 530 | 55 |
| 12 | montagem | montagem | não | 0,99 | 499 | 539 | 76 |
| 13 | garantia | garantia | não | 0,97 | 388 | 537 | 56 |
| 14 | garantia | garantia | não | 0,95 | 517 | 1050 | 59 |
| 15 | conta_acesso | conta_acesso | não | 0,99 | 388 | 1042 | 61 |
| 16 | conta_acesso | conta_acesso | não | 1,00 | 438 | 1046 | 72 |
| 17 | duvida_produto | duvida_produto | não | 0,98 | 502 | 536 | 64 |
| 18 | duvida_produto | duvida_produto | não | 0,95 | 477 | 1050 | 90 |
| 19 | outros | outros | não | 0,98 | 390 | 1044 | 57 |
| 20 | entrega_avaria | entrega_avaria | não | 1,00 | 465 | 1057 | 93 |

