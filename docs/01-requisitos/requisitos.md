# Requisitos

Relacionados: [regras de negócio](regras-de-negocio.md) · [casos de uso](casos-de-uso/README.md) · [matriz](matriz-de-permissoes.md) · [estratégia de testes](../06-testes/estrategia-de-testes.md)

**Situação:** rascunho.

## Funcionais
| ID | Requisito | Regras | Casos de uso |
|---|---|---|---|
| <a id="rf01"></a>RF01 | O BFF identifica o usuário e o perfil pelo token do portal interno da instituição e devolve os menus e as ações liberados. | [RN01](regras-de-negocio.md#rn01) a [RN04](regras-de-negocio.md#rn04) | [UC01](casos-de-uso/README.md#uc01) |
| <a id="rf02"></a>RF02 | O Atendimento busca o cliente por CPF, CNPJ, ID do consentimento, protocolo (`fapiInteractionId`) ou conta, com o documento e a conta transformados em HMAC na hora. | [RN10](regras-de-negocio.md#rn10) a [RN17](regras-de-negocio.md#rn17) | [UC02](casos-de-uso/README.md#uc02) |
| <a id="rf03"></a>RF03 | O resultado mostra o semáforo por banco e produto, a linha do tempo em frases e o texto "o que dizer ao cliente". Em cada produto, os recursos e os fluxos, e o payload guardado da última coleta de um fluxo de lista ([RN25a](regras-de-negocio.md#rn25a)). | [RN18](regras-de-negocio.md#rn18) a [RN27](regras-de-negocio.md#rn27) | [UC03](casos-de-uso/README.md#uc03) |
| <a id="rf04"></a>RF04 | "Escalar para Engenharia" guarda o caso e devolve o código e um texto pronto para copiar, um caso por busca. Sem chamado. | [RN28](regras-de-negocio.md#rn28) a [RN30a](regras-de-negocio.md#rn30a) | [UC04](casos-de-uso/README.md#uc04) |
| <a id="rf05"></a>RF05 | A Engenharia vê a lista técnica das chamadas, o detalhe de cada uma, as regras do MQD e do PCM e o cruzamento das duas pontas. | [RN41](regras-de-negocio.md#rn41), [RN42](regras-de-negocio.md#rn42) | [UC05](casos-de-uso/README.md#uc05) |
| <a id="rf06"></a>RF06 | A Engenharia vê o corpo mascarado e, com justificativa e dentro dos 7 dias, o corpo bruto. | [RN43](regras-de-negocio.md#rn43) a [RN45](regras-de-negocio.md#rn45) | [UC06](casos-de-uso/README.md#uc06) |
| <a id="rf07"></a>RF07 | A Engenharia muda endpoints e instituições, limites e metas, o Simulador (bancos, perfis, cenários, massa, consentimentos e receptoras) e os destinos de alerta. A mudança vale na hora e fica auditada. | [RN31](regras-de-negocio.md#rn31), [RN32](regras-de-negocio.md#rn32), [RN35](regras-de-negocio.md#rn35) a [RN40a](regras-de-negocio.md#rn40a) | [UC07](casos-de-uso/README.md#uc07) |
| <a id="rf08"></a>RF08 | ~~Segundo aprovador.~~ Removido em 23/11/2026 ([Q06](../07-gerenciamento/perguntas.md#q06)). | — | — |
| <a id="rf09"></a>RF09 | A Engenharia consulta a auditoria de configuração. | [RN36](regras-de-negocio.md#rn36), [RN46](regras-de-negocio.md#rn46) | [UC09](casos-de-uso/README.md#uc09) |
| <a id="rf10"></a>RF10 | Os menus MQD, PCM, Coletor e Simulador mostram as telas de cada módulo pelo BFF, com as ações de operação da Engenharia. | [RN47](regras-de-negocio.md#rn47), [RN48](regras-de-negocio.md#rn48), [RN50](regras-de-negocio.md#rn50) a [RN52](regras-de-negocio.md#rn52) | [UC10](casos-de-uso/README.md#uc10) |
| <a id="rf11"></a>RF11 | O contrato do BFF está em OpenAPI 3.1, versionado em [`openapi/bff.yaml`](../../openapi/bff.yaml), e é servido com Swagger UI. | — | [UC11](casos-de-uso/README.md#uc11) |

## Não funcionais
| ID | Requisito | Como medir |
|---|---|---|
| <a id="rnf01"></a>RNF01 | **Tempo de resposta:** a busca do Atendimento responde em até 4 s no p95, com até 3 s por módulo em paralelo ([RN14](regras-de-negocio.md#rn14)). As demais telas, em até 2 s no p95. | Teste de carga (k6) contra os dublês dos módulos |
| <a id="rnf02"></a>RNF02 | **Privacidade:** nenhum CPF, CNPJ ou conta em claro em log, trace, métrica, banco, URL ou texto para copiar. | Teste de varredura nos logs e no MongoDB do BFF em todo cenário Gherkin ([estratégia de testes](../06-testes/estrategia-de-testes.md)) |
| <a id="rnf03"></a>RNF03 | **Corte por perfil:** nenhuma resposta para o Atendimento traz campo das classes `tecnico`, `corpo` ou `configuracao`. | Teste de contrato por perfil, gerado do `x-classe` do OpenAPI |
| <a id="rnf04"></a>RNF04 | **Auditoria completa:** 100% das mudanças têm registro com quem, quando, antes, depois e motivo, e o registro não pode ser alterado. | Teste de integração; índice só de inserção no MongoDB |
| <a id="rnf05"></a>RNF05 | **Disponibilidade:** o BFF responde mesmo com um módulo fora, com aviso ([PR12](../00-visao-geral/premissas.md#pr12)). | Teste com o dublê do módulo desligado |
| <a id="rnf06"></a>RNF06 | **Escala:** o BFF não guarda sessão em memória; várias instâncias atrás do balanceador. | Teste com duas instâncias no `docker compose` |
| <a id="rnf07"></a>RNF07 | **Observabilidade:** `X-Correlation-Id` em todo pedido e repassado aos módulos; métricas por rota, perfil e módulo; nada de dado de cliente nas métricas. | Revisão do OpenTelemetry e teste de varredura |
| <a id="rnf08"></a>RNF08 | **Roda 100% local:** `docker compose up` sobe o BFF, o MongoDB dele, o Swagger UI e os módulos (ou os dublês deles), com o Simulador no papel dos bancos e o perfil fixo de teste por cabeçalho ([execução local](../02-arquitetura/execucao-local.md)). Os testes de integração usam Testcontainers. | CI sobe o compose e roda os cenários Gherkin |
| <a id="rnf09"></a>RNF09 | **Contrato:** o OpenAPI do BFF é validado no CI (lint) e as respostas reais são conferidas contra ele. | Lint do OpenAPI e teste de contrato |
| <a id="rnf10"></a>RNF10 | **Acessibilidade e linguagem:** os textos do Atendimento seguem linguagem simples, frases curtas e sem jargão. O semáforo nunca depende só da cor: tem ícone e palavra. | Revisão do catálogo de frases; checklist de acessibilidade do portal |
| <a id="rnf11"></a>RNF11 | **Segurança:** o modo local nunca sobe fora do ambiente `local` ([RN05](regras-de-negocio.md#rn05)); o corpo bruto sai com `Cache-Control: no-store` ([RN45](regras-de-negocio.md#rn45)). | Teste de inicialização e de cabeçalhos |
