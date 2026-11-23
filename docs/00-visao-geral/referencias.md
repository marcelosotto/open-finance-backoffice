# Referências

Toda regra derivada da regulação cita uma fonte desta página. As datas de leitura são de 23/11/2026. Antes de aprovar uma regra, conferir se a versão citada ainda é a vigente ([PR01](premissas.md#pr01)).

## <a id="ordem-das-fontes"></a>Ordem das fontes
1. Normas do Banco Central e do Conselho Monetário Nacional.
2. Especificações OpenAPI oficiais das APIs do Open Finance Brasil, fixadas por commit.
3. Páginas oficiais da documentação do Open Finance Brasil (manuais, regras da PCM e do MQD).
4. Documentação dos módulos da plataforma (Simulador, Coletor, Validador MQD, Validador PCM).
5. Decisões deste projeto, registradas em ADR.

Quando duas fontes se contradizem, vale a de número menor. Um afastamento consciente vira ADR.

## Open Finance Brasil e Banco Central
| ID | Fonte | Versão | Usada em |
|---|---|---|---|
| <a id="f01"></a>F01 | API Consents — `consents` ([swagger oficial](https://github.com/OpenBanking-Brasil/openapi/tree/main/swagger-apis/consents)), a mesma versão fixada pelo Simulador no repositório `open-finance-specs` | 3.3.1, commit `7bdb9c1a6c4c265d7aabcdbc662f94c61718135e` | Status do consentimento (`AWAITING_AUTHORISATION`, `AUTHORISED`, `REJECTED`), `rejectedBy` (`USER`, `ASPSP`, `TPP`) e `rejectionReason.code` (`CONSENT_EXPIRED`, `CUSTOMER_MANUALLY_REJECTED`, `CUSTOMER_MANUALLY_REVOKED`, `CONSENT_MAX_DATE_REACHED`, `CONSENT_TECHNICAL_ISSUE`, `INTERNAL_SECURITY_REASON`) nas frases do Atendimento ([RN22](../01-requisitos/regras-de-negocio.md#rn22)) |
| <a id="f02"></a>F02 | API Resources — `resources` ([swagger oficial](https://github.com/OpenBanking-Brasil/openapi/tree/main/swagger-apis/resources)) | 3.1.0, mesmo commit | Status do recurso (`AVAILABLE`, `UNAVAILABLE`, `TEMPORARILY_UNAVAILABLE`, `PENDING_AUTHORISATION`) |
| <a id="f03"></a>F03 | API Accounts — `accounts` ([swagger oficial](https://github.com/OpenBanking-Brasil/openapi/tree/main/swagger-apis/accounts)) | 2.5.1, mesmo commit | Campos `compeCode`, `branchCode`, `number` e `checkDigit`, base do HMAC da conta ([RN12](../01-requisitos/regras-de-negocio.md#rn12)) |
| <a id="f04"></a>F04 | PCM — [Reporte](https://openfinancebrasil.atlassian.net/wiki/spaces/OF/pages/37879861/Reporte) e [Documentação da API](https://openfinancebrasil.atlassian.net/wiki/spaces/OF/pages/1062109185) | Reporte v56; API v3.9.3 (página v14) | Nomes oficiais do registro de chamada: `fapiInteractionId`, `endpoint`, `statusCode`, `httpMethod`, `timestamp`, `processTimespan`, `clientOrgId`, `serverOrgId`, `clientSSId`, `endpointUriPrefix`, `role`, `correlationId`, `additionalInfo` |
| <a id="f05"></a>F05 | [Release Notes do Open Finance Brasil](https://openfinancebrasil.atlassian.net/wiki/spaces/OF/pages/1118306305) | Release 2026D, de 17/11/2026 (página v31) | Definição vigente de `processTimespan`: no `CLIENT`, até o último byte recebido. A medida até o primeiro byte fica em `timeToFirstByte`, campo próprio da plataforma |
| <a id="f06"></a>F06 | [Limites de tráfego](https://openfinancebrasil.atlassian.net/wiki/spaces/OF/pages/17989722) e [Limites operacionais](https://openfinancebrasil.atlassian.net/wiki/spaces/OF/pages/17924220) | v10 e v5, de 13/06/2025 | 429 (`TOO_MANY_REQUESTS`), 529 (`SITE_IS_OVERLOADED`) e 423 (`LOCKED`) por limite mensal, nas frases do Atendimento |
| <a id="f07"></a>F07 | [Referência de endpoints: frequência, SLA, timeout, TPM, TPS e limite](https://openfinancebrasil.atlassian.net/wiki/spaces/OF/pages/17957025) | v27, de 28/10/2026 | Timeout de 15 s, registrado como 408 pela plataforma |
| <a id="f08"></a>F08 | [Cabeçalhos HTTP](https://openfinancebrasil.atlassian.net/wiki/spaces/OF/pages/17377351) | v3, de 25/09/2025 | `x-fapi-interaction-id` como protocolo da chamada, usado na busca ([RN10](../01-requisitos/regras-de-negocio.md#rn10)) |
| <a id="f09"></a>F09 | [Índice de Qualidade dos Dados (IQD)](https://openfinancebrasil.atlassian.net/wiki/spaces/OF/pages/498500234) | v4, de 10/07/2026 | IC, IR, FC, IQF, IQD e o limiar de 0,95, mostrados pela Engenharia como vêm do Validador MQD |
| <a id="f10"></a>F10 | [IN BCB nº 706, de 29/01/2026](https://www.bcb.gov.br/estabilidadefinanceira/exibenormativo?tipo=Instru%C3%A7%C3%A3o%20Normativa%20BCB&numero=706) — Manual de Monitoramento v3.0 | Em vigor desde 02/02/2026 | Prazos de reporte (95% até 08:00 de D+1, 99% em 7 dias) e metas de pareamento, mostrados como vêm do Validador PCM |
| <a id="f11"></a>F11 | [Resolução Conjunta nº 1/2020, texto consolidado](https://normativos.bcb.gov.br/Lists/Normativos/Attachments/51028/Res_Conj_0001_v10_L.pdf) | Arquivo v10 | Guarda de registros e rastreabilidade das ações, base da auditoria |

## LGPD
| ID | Fonte | Versão | Usada em |
|---|---|---|---|
| <a id="f12"></a>F12 | [Lei nº 13.709/2018 (LGPD)](https://www.planalto.gov.br/ccivil_03/_ato2015-2018/2018/lei/l13709.htm) | Texto compilado | Art. 6º (necessidade e segurança): Configuração sem dado de cliente e Atendimento sem detalhe técnico. Art. 13, § 4º (pseudonimização): documento e conta só em HMAC. Art. 37 (registro das operações): auditoria de busca e de acesso ao corpo bruto. Art. 46 (segurança): corpo bruto restrito |

## Técnicas
| ID | Fonte | Versão | Usada em |
|---|---|---|---|
| <a id="f13"></a>F13 | [OpenAPI Specification](https://spec.openapis.org/oas/v3.1.0) | 3.1.0 | Contrato do BFF ([ADR-003](../05-adr/ADR-003-openapi-e-swagger-ui.md)) |
| <a id="f14"></a>F14 | [Swagger UI](https://github.com/swagger-api/swagger-ui) | Linha 5 (suporta OpenAPI 3.1) | Leitura do contrato e teste local com perfil fixo |
| <a id="f15"></a>F15 | [RFC 9457 — Problem Details for HTTP APIs](https://www.rfc-editor.org/rfc/rfc9457) | 2023 | Formato de erro do BFF (`application/problem+json`) |
| <a id="f16"></a>F16 | [RFC 9110 — HTTP Semantics](https://www.rfc-editor.org/rfc/rfc9110), §13 (pedidos condicionais) | 2022 | `ETag`, `If-Match` e 412 nas mudanças de configuração ([RN31](../01-requisitos/regras-de-negocio.md#rn31)) |
| <a id="f17"></a>F17 | [RFC 2104 — HMAC](https://www.rfc-editor.org/rfc/rfc2104) e [FIPS 180-4 — SHA-256](https://csrc.nist.gov/pubs/fips/180-4/upd1/final) | 1997 e 2015 | HMAC-SHA256 do documento e da conta |

## Documentação dos módulos
Lida em 23/11/2026, só para entender. Este repositório não altera os módulos; o que o BFF precisa deles está em [APIs necessárias dos módulos](../01-requisitos/apis-necessarias-dos-modulos.md).

| ID | Repositório | Commit lido | O que o BFF usa |
|---|---|---|---|
| <a id="m01"></a>M01 | `open-finance-simulator` | `8048e91` | API de administração (porta 8081): instituições, perfis de comportamento, perfis de massa, cenários, anomalias e histórico, com o autor em `x-sim-autor` |
| <a id="m02"></a>M02 | `open-finance-coletor` | `097077f`; resposta ao BFF em `34658d4` (`openapi/coletor-operacao.yaml`, `api-de-operacao.md`, contrato de envio 0.5.0, ADR-009) | Contrato de envio 0.4.0, modelo de dados (consentimentos, recursos, fluxos, auditoria, configuração), API de operação e o guia de operação do menu Coletor (`docs/08-operacao/README.md`) |
| <a id="m03"></a>M03 | `open-finance-mqd` | `d387bd8`; resposta ao BFF em `6e03070` (`openapi/validador-mqd.yaml`, ADR-009) | Contrato de entrada, modelo de dados (`validacoes`, `erros_validacao`, `amostras`, agregados), regras RN44, RN55, RN65 a RN69, RN80 e RN81 |
| <a id="m04"></a>M04 | `open-finance-pcm` | `2e29b38`; resposta ao BFF em `30ca249` (`openapi/validador-pcm.yaml`, ADR-008) | Contrato de entrada, modelo de dados (`eventos_medicao`, ocorrências, metas, canais de alerta), telas UI01 a UI09, regras RN23, RN61, RN70 a RN74 e RN80 |
