# Especificação: Metas, indicadores e investigação no BFF (T20, T23 e T25)

**Criada**: 2026-12-04 · **Fonte**: APIs P-03, P-04 e P-09 do Validador PCM (spec 011 dele, contrato 0.5.0) e M-04 do Validador MQD · **Telas**: T20, T23 e T25

## Requisitos
- **FR-001**: `GET /v1/pcm/indicadores` repassa `dia` (sem ele, o dia corrente em UTC), `organizacao` e `indicador` ao PCM e devolve os indicadores com o `organizacaoNome` do cadastro de transmissoras do Coletor.
- **FR-002**: `GET /v1/engenharia/chamadas/{fapiInteractionId}` junta as medições e as ocorrências do PCM com a validação do MQD (RN42). A medição ganha `errorCodes` e `consentId` tirados do `additionalInfo`; com a chamada nos dois papéis no MQD (409), vale a do papel de cliente. O item do lote, a resposta oficial, o pareamento e a contraparte saem nulos até o lote do fornecedor de Open Finance (PA25). Um módulo fora vira aviso; 404 quando nenhum conhece a chamada.
- **FR-003**: O item de configuração `pcm.metas` lê e muda as metas internas do PCM (`GET`/`PUT /api/v1/metas`) com `If-Match` e `X-Motivo`; o BFF confere o motivo e a forma do valor, o PCM confere a RN61, e toda tentativa que chega ao PCM vai para a auditoria (RN36). O erro do PCM volta no campo `valor.itens.{indicador}`.
- **FR-004**: O contrato do BFF troca os filtros de `listarIndicadoresPcm` pelos do PCM e o `IndicadorPcm` ganha `role`, `organizacaoNome` e `base`.

## Cenários
[metas-indicadores-e-investigacao.feature](../../docs/01-requisitos/gherkin/metas-indicadores-e-investigacao.feature).
