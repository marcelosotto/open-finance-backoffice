# Especificação: Zoom da instituição no BFF

**Branch**: `010-zoom-da-instituicao` (o trabalho segue na branch atual do checkout) · **Criada**: 2026-12-03 · **Situação**: Implementada

**Entrada**: o detalhe de uma instituição a partir de Outras instituições (T12), para quem investiga por que a nota de um
banco está ruim: onde cai, desde quando, por qual erro e com qual evidência. O MQD ganhou os filtros na spec 012 dele
(`d8f35a4`); o BFF repassa e liga o corpo mascarado, que já estava no contrato.

**Origem**: T12, T13, T14 e T08 ([menus-dos-modulos.md](../../docs/08-telas/menus-dos-modulos.md),
[engenharia.md](../../docs/08-telas/engenharia.md)), M-05, M-08 a M-11, RN43, RN48 e `menu-do-mqd.feature`.

## Clarifications

### Session 2026-12-03

Respondidas pela opção recomendada, sem pausa.

- Q: Uma rota nova para o zoom? → A: Não. O zoom é a T12 com o banco escolhido; ele usa a conformidade (`agrupar`,
  `contraparte`), os erros (`contraparte`, `de`, `ate`, `ordem=impacto`), os alertas (`contraparte`) e o corpo mascarado.
- Q: A evidência para levar ao banco? → A: Montada no portal com o erro, os `fapiInteractionId` e o corpo mascarado. A
  exportação de evidência do MQD é a da transmissora, com tickets.

## Requisitos
- **FR-001**: `GET /v1/mqd/conformidade` DEVE aceitar `agrupar` (`familia` ou `endpoint`, que vai ao MQD como `family` ou
  `endpoint`) e devolver os `limiares`; `GET /v1/mqd/instituicoes` também devolve os `limiares`.
- **FR-002**: `GET /v1/mqd/erros` DEVE repassar `de`, `ate` e `ordem`; `GET /v1/mqd/alertas`, a `contraparte`.
- **FR-003**: `GET /v1/engenharia/chamadas/{fapiInteractionId}/corpo` DEVE repassar o corpo mascarado do MQD, com o papel
  opcional, `Cache-Control: no-store`, 404, 409 (papel ambíguo) e 410 (fora da retenção).

## Critérios de sucesso
- **SC-001**: Os cenários do zoom em `menu-do-mqd.feature` passam; domínio com 100%.
