# Medição da triagem (28/12/2026)

Gerado por [triagem.cs](triagem.cs). 20 tickets sintéticos por modelo, esforço de raciocínio baixo, sem streaming.

- **openai/gpt-oss-20b**: 20/20 corretos, 0 erros HTTP, 0 com confiança < 70; latência total p50 349 ms, p95 568 ms; tokens médios 536 de entrada (69% em cache) e 47 de saída
- **openai/gpt-oss-120b**: 19/20 corretos, 0 erros HTTP, 0 com confiança < 70; latência total p50 441 ms, p95 530 ms; tokens médios 818 de entrada (52% em cache) e 65 de saída

## Detalhe: openai/gpt-oss-20b

| # | Esperado | Obtido | Urgente | Confiança | ms | in | out |
|---:|---|---|:---:|---:|---:|---:|---:|
| 1 | entrega_atraso | entrega_atraso | não | 90 | 664 | 548 | 63 |
| 2 | entrega_atraso | entrega_atraso | não | 80 | 386 | 527 | 58 |
| 3 | entrega_avaria | entrega_avaria | sim | 90 | 320 | 540 | 37 |
| 4 | entrega_avaria | entrega_avaria | não | 90 | 368 | 534 | 53 |
| 5 | troca_devolucao | troca_devolucao | não | 90 | 342 | 540 | 49 |
| 6 | troca_devolucao | troca_devolucao | não | 90 | 349 | 533 | 46 |
| 7 | reembolso | reembolso | sim | 90 | 339 | 542 | 55 |
| 8 | reembolso | reembolso | sim | 80 | 450 | 541 | 51 |
| 9 | pagamento | pagamento | não | 90 | 437 | 529 | 40 |
| 10 | pagamento | pagamento | não | 90 | 329 | 532 | 41 |
| 11 | montagem | montagem | não | 90 | 338 | 530 | 41 |
| 12 | montagem | montagem | não | 90 | 337 | 539 | 35 |
| 13 | garantia | garantia | não | 90 | 318 | 537 | 35 |
| 14 | garantia | garantia | não | 90 | 563 | 538 | 39 |
| 15 | conta_acesso | conta_acesso | não | 90 | 427 | 530 | 47 |
| 16 | conta_acesso | conta_acesso | não | 90 | 367 | 534 | 47 |
| 17 | duvida_produto | duvida_produto | não | 90 | 343 | 536 | 50 |
| 18 | duvida_produto | duvida_produto | não | 90 | 345 | 538 | 47 |
| 19 | outros | outros | não | 90 | 348 | 532 | 35 |
| 20 | entrega_avaria | entrega_avaria | não | 90 | 383 | 545 | 69 |


## Detalhe: openai/gpt-oss-120b

| # | Esperado | Obtido | Urgente | Confiança | ms | in | out |
|---:|---|---|:---:|---:|---:|---:|---:|
| 1 | entrega_atraso | entrega_atraso | não | 95 | 652 | 548 | 66 |
| 2 | entrega_atraso | entrega_atraso | não | 95 | 461 | 527 | 80 |
| 3 | entrega_avaria | entrega_avaria | sim | 95 | 414 | 1052 | 64 |
| 4 | entrega_avaria | **troca_devolucao** ✗ | não | 95 | 474 | 1046 | 104 |
| 5 | troca_devolucao | troca_devolucao | não | 95 | 425 | 540 | 59 |
| 6 | troca_devolucao | troca_devolucao | não | 95 | 407 | 1045 | 60 |
| 7 | reembolso | reembolso | não | 95 | 453 | 542 | 62 |
| 8 | reembolso | reembolso | sim | 95 | 388 | 1053 | 58 |
| 9 | pagamento | pagamento | não | 95 | 386 | 1041 | 57 |
| 10 | pagamento | pagamento | não | 95 | 417 | 1044 | 78 |
| 11 | montagem | montagem | não | 95 | 524 | 530 | 62 |
| 12 | montagem | montagem | não | 95 | 381 | 1051 | 54 |
| 13 | garantia | garantia | não | 95 | 445 | 537 | 55 |
| 14 | garantia | garantia | não | 95 | 436 | 538 | 48 |
| 15 | conta_acesso | conta_acesso | não | 95 | 506 | 1042 | 57 |
| 16 | conta_acesso | conta_acesso | não | 90 | 436 | 1046 | 68 |
| 17 | duvida_produto | duvida_produto | não | 95 | 483 | 536 | 62 |
| 18 | duvida_produto | duvida_produto | não | 95 | 460 | 1050 | 85 |
| 19 | outros | outros | não | 90 | 383 | 532 | 53 |
| 20 | entrega_avaria | entrega_avaria | não | 100 | 456 | 1057 | 77 |

