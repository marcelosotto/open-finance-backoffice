# Telas da Engenharia

Perfil: `engenharia` ([matriz](../01-requisitos/matriz-de-permissoes.md#detalhe-da-engenharia)). A Engenharia vê tudo do [Atendimento](atendimento.md) e, abaixo, o detalhe técnico. Casos de uso: [UC05](../01-requisitos/casos-de-uso/README.md#uc05), [UC06](../01-requisitos/casos-de-uso/README.md#uc06). Horários em UTC, com a indicação "UTC".

## <a id="t05"></a>T05 — Caso
Abre pelo código do caso: o menu Atendimento tem o campo "Abrir caso pelo código" (o código vem no texto que o atendente colou no canal da equipe). Mostra o [T02](atendimento.md#t02) inteiro, com uma faixa no topo: "Caso {código} escalado por {usuário} em {data}", e a observação do atendente. Abaixo, o [T06](#t06).

- Caso de outro perfil: 403 "Seu perfil não tem acesso a esta tela."
- Caso vencido ([RN30a](../01-requisitos/regras-de-negocio.md#rn30a)): "Este caso não está mais disponível. Faça a busca de novo."

## <a id="t06"></a>T06 — Chamadas da busca
**Para que serve (topo):** "Todas as chamadas desta busca, como a plataforma mediu. Clique numa linha para ver o detalhe."

```
┌───────────────────────────────────────────────────────────────────────────────────────────────────┐
│ Chamadas da busca                                    Filtros: [role ▼] [banco ▼] [produto ▼] [status ▼] │
│                                                                                                   │
│ timestamp (UTC)        role    banco       endpoint                                     status   │
│                        processTimespan  timeToFirstByte  outcome    errorCodes   MQD               │
│ ───────────────────────────────────────────────────────────────────────────────────────────────── │
│ 2026-11-22 13:15:02.114 CLIENT  Banco Alfa  /credit-cards-accounts/v2/accounts/{creditCardAccountId}/bills │
│                         429     212 ms           198 ms           response   TOO_MANY_REQUESTS  —  │
│   fapiInteractionId 8f2b6d1e-4c3a-4b8e-9f5d-2a1c7e9b0d34 · attempt 1 · statusOrigin counterparty   │
│ ───────────────────────────────────────────────────────────────────────────────────────────────── │
│ 2026-11-21 09:02:44.870 CLIENT  Banco Alfa  /accounts/v2/accounts/{accountId}/transactions        │
│                         200     1.840 ms         320 ms           response   —        ✕ inválida  │
│   fapiInteractionId 3c1d…  · attempt 1 · statusOrigin counterparty                                │
│ ───────────────────────────────────────────────────────────────────────────────────────────────── │
│ 2026-11-21 08:10:00.003 SERVER  Banco Gama  /accounts/v2/accounts/{accountId}/balances            │
│                         200     410 ms           95 ms            response   —        ✓ válida    │
└───────────────────────────────────────────────────────────────────────────────────────────────────┘
```

| Coluna | Campo | Origem |
|---|---|---|
| timestamp | `timestamp` | Validador PCM ([P-02](../01-requisitos/apis-necessarias-dos-modulos.md#p-02)) |
| role | `role` (`CLIENT` ou `SERVER`) | Validador PCM |
| banco | Nome do participante; `organisationId` no detalhe | Validador PCM ([P-08](../01-requisitos/apis-necessarias-dos-modulos.md#p-08)) |
| endpoint | `endpoint` (template) e `httpMethod` | Validador PCM |
| status | `statusCode` | Validador PCM |
| processTimespan, timeToFirstByte | ms ([F05](../00-visao-geral/referencias.md#f05)) | Validador PCM |
| outcome, statusOrigin, attempt | Campos próprios do contrato de envio | Validador PCM |
| errorCodes | `additionalInfo.errorCodes` | Validador PCM |
| MQD | `valid`, `invalid` ou `not_validated` e o motivo | Validador MQD ([M-03](../01-requisitos/apis-necessarias-dos-modulos.md#m-03)) |

- Vazio: "Nenhuma chamada medida nesta busca. Os dados do cliente podem ter vindo só de consentimento, sem chamada no período."
- Paginação de 100 linhas; exportar CSV sem pseudônimo.

## <a id="t07"></a>T07 — Detalhe da chamada
**Para que serve (topo):** "Tudo sobre uma chamada: o que medimos, o que foi reportado, o que a outra ponta deve reportar e o que o MQD achou."

```
┌──────────────────────────────────────────────────────────────────────────────────────┐
│ Chamada 3c1d9a70-5e2f-4d1b-8a6c-0f9e4b2d7c15                     [Corpo da resposta]  │
│                                                                                      │
│ MEDIÇÃO (Validador PCM)                                                              │
│  role CLIENT · GET /accounts/v2/accounts/{accountId}/transactions · statusCode 200   │
│  timestamp 2026-11-21 09:02:44.870 UTC · processTimespan 1.840 ms · timeToFirstByte 320 ms │
│  clientOrgId Instituição A · serverOrgId Banco Alfa · outcome response               │
│  additionalInfo { consentId: urn:bancoalfa:C1DD33123, errorCodes: — }                │
│                                                                                      │
│ AS DUAS PONTAS                                                    (estimativa)       │
│  ┌──────────────────────────────┬──────────────────────────────┬──────────────────┐  │
│  │ Instituição A mediu          │ Lote do fornecedor reportou  │ Banco Alfa deve  │  │
│  │                              │                              │ reportar         │  │
│  │ statusCode 200               │ statusCode 200               │ statusCode 200   │  │
│  │ endpoint …/transactions      │ endpoint …/transactions      │ igual            │  │
│  │                              │ PCM oficial: ACCEPTED        │                  │  │
│  └──────────────────────────────┴──────────────────────────────┴──────────────────┘  │
│  Previsão de pareamento: PAIRED (estimativa) · ocorrências ligadas: nenhuma          │
│                                                                                      │
│ QUALIDADE DO CONTEÚDO (Validador MQD)                     régua a1b2c3d4 · spec 2.4.2 │
│  resultado: invalid · 1 erro de schema                                               │
│  ┌────────┬──────────────────────────────┬─────────┬─────────────────────┬────────┐  │
│  │ origem │ campo                        │ tipo    │ esperado × recebido │ ocorr. │  │
│  │ schema │ data.transactionAmount.amount│ pattern │ ^\d{1,15}\.\d{2,4}$ │   37   │  │
│  │        │ ex.: /data/37/transactionAmount/amount │ × "1*****0"        │        │  │
│  └────────┴──────────────────────────────┴─────────┴─────────────────────┴────────┘  │
│                                                                                      │
│ INDICADORES DO MÊS                                                                   │
│  IC do Banco Alfa em Contas (CLIENT): 97,8% · Atenção  →  ver em MQD › Outras instituições │
└──────────────────────────────────────────────────────────────────────────────────────┘
```

| Bloco | Origem | Regras |
|---|---|---|
| Medição | Validador PCM, investigação ([P-03](../01-requisitos/apis-necessarias-dos-modulos.md#p-03)) | [RN41](../01-requisitos/regras-de-negocio.md#rn41) |
| As duas pontas | Validador PCM: medido, item do lote do fornecedor, resposta da PCM oficial, estimativa da contraparte, previsão de pareamento (`PAIRED`, `PAIRED_INCONSISTENT`, `UNPAIRED`, `SINGLE`), com o campo divergente destacado | [RN42](../01-requisitos/regras-de-negocio.md#rn42) |
| Qualidade do conteúdo | Validador MQD: origem da regra, campo, tipo oficial, palavra-chave, esperado × recebido mascarado, ocorrências, caminho de exemplo, régua ([M-04](../01-requisitos/apis-necessarias-dos-modulos.md#m-04)) | [RN42](../01-requisitos/regras-de-negocio.md#rn42) |
| Indicadores | Validador MQD (IC, IQD) e Validador PCM (indicadores do dia), com link para os menus | [RN48](../01-requisitos/regras-de-negocio.md#rn48) |

**Estados:** sem medição do PCM: "O Validador PCM não tem esta chamada." Sem validação do MQD: "Esta resposta não passou pelo Validador MQD (só respostas `GET` 2XX com corpo passam)." Sem lote do fornecedor: "O fornecedor ainda não enviou o lote com esta chamada."

## <a id="t08"></a>T08 — Corpo mascarado
Painel lateral aberto por "Corpo da resposta".

```
┌──────────────────────────────────────────────────────────────┐
│ Corpo da resposta (mascarado)        disponível até 28/11    │
│ ─────────────────────────────────────────────────────────── │
│ {                                                            │
│   "data": [                                                  │
│     { "transactionId": "T***********9",                      │
│       "transactionName": "P*****O",                          │
│       "transactionAmount": { "amount": "1*****0", ... } }    │
│   ],                                                         │
│   "meta": { "totalRecords": 0, "totalPages": 0 }             │
│ }                                                            │
│                                                              │
│ O campo com erro fica destacado.     [ Ver sem máscara ]     │
└──────────────────────────────────────────────────────────────┘
```

- A máscara é a do Validador MQD: string com o primeiro e o último caractere, número 0, booleano `false` ([RN43](../01-requisitos/regras-de-negocio.md#rn43)).
- Depois de 7 dias: "O corpo desta resposta não está mais disponível. Os erros continuam abaixo."

## <a id="t09"></a>T09 — Corpo bruto
**Desligado até o jurídico aprovar** ([Q03](../07-gerenciamento/perguntas.md#q03)). Com o acesso desligado, o botão "Ver sem máscara" mostra "Ver sem máscara está desligado até a aprovação do jurídico."

```
┌──────────────────────────────────────────────────────────────┐
│ Ver sem máscara                                              │
│ O corpo sem máscara tem dado pessoal do cliente. O acesso    │
│ vale por 15 minutos, só para esta chamada, e fica registrado.│
│                                                              │
│ Motivo (mínimo de 30 caracteres)                             │
│ ┌──────────────────────────────────────────────────────────┐ │
│ │ Banco Alfa diz que mandou o campo; conferir o valor exato│ │
│ └──────────────────────────────────────────────────────────┘ │
│ Código do caso ou incidente  [ C-1024   ]                    │
│                                                              │
│                          [ Cancelar ]  [ Registrar e ver ]   │
└──────────────────────────────────────────────────────────────┘

┌──────────────────────────────────────────────────────────────┐
│ ▓▓ Corpo bruto: dado pessoal. Acesso registrado ▓▓  14:52 ⏱  │
│ { "data": [ { "transactionName": "PIX RECEBIDO ...", ... } ] │
└──────────────────────────────────────────────────────────────┘
```

- O contador mostra o tempo que falta dos 15 minutos. Ao vencer, o corpo some da tela.
- Sem "copiar tudo" e sem download. O portal não guarda o corpo em cache nem no armazenamento do navegador ([RN45](../01-requisitos/regras-de-negocio.md#rn45)).
- Erros: ver a tabela de recusas em [sequência 04](../03-design/sequencia/04-ver-corpo-bruto.md#recusas).
