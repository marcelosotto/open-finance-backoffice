# Especificação: Ocorrências do PCM no BFF (T22)

**Criada**: 2026-12-04 · **Fonte**: API P-06 do Validador PCM (spec 003 dele, contrato 0.4.0) · **Tela**: T22

## Requisitos
- **FR-001**: `GET /v1/pcm/ocorrencias` repassa ao Validador PCM os filtros presentes (severidade, nível, estado, validação, papel, organização, endpoint, dia, limite e cursor) e devolve a lista com o `ocorrenciaId` do contrato do BFF e o `organizacaoNome` do cadastro de transmissoras do Coletor.
- **FR-002**: `GET /v1/pcm/ocorrencias/{ocorrenciaId}` devolve a ocorrência com o histórico e o `ETag` do PCM, que é a versão do `If-Match` da transição (RN31).
- **FR-003**: `POST /v1/pcm/ocorrencias/{ocorrenciaId}/transicoes` confere o motivo (RN35) e o `If-Match` antes de chamar o PCM, manda o motivo em `X-Motivo`, devolve o `ETag` novo e registra a mudança na auditoria com o tipo "operacao" (RN47). `409`, `412` e `428` do PCM voltam iguais.
- **FR-004**: O contrato do BFF ganha os campos novos da ocorrência (nível, descrição, dias, alertas, histórico) e os filtros novos, todos da classe `tecnico`.

## Cenários
[ocorrencias-do-pcm.feature](../../docs/01-requisitos/gherkin/ocorrencias-do-pcm.feature).
