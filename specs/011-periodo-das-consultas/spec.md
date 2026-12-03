# Especificação: Período das consultas no BFF

**Branch**: `011-periodo-das-consultas` (o trabalho segue na branch atual do checkout) · **Criada**: 2026-12-03 · **Situação**: Implementada

**Entrada**: pedido do usuário: as telas do MQD cortam o tempo como o CloudWatch e o Dynatrace (últimos 5 min a 30 dias,
calendário, intervalo de data e hora), para uma massa de teste nova não se misturar com o passado. O MQD ganhou o
período nas instituições e no detalhe do erro e a série por minuto na spec 013 dele (`5fe0229`); o BFF confere e repassa.

**Origem**: T11, T12 e T13 ([menus-dos-modulos.md](../../docs/08-telas/menus-dos-modulos.md)), M-08 a M-10 e
`menu-do-mqd.feature`.

## Clarifications

### Session 2026-12-03

- Q: Quem resolve "últimos 15 minutos"? → A: O portal, com o relógio da tela; o BFF recebe sempre `de` e `ate` em data e
  hora, para o link e a auditoria dizerem o período exato.
- Q: O BFF confere o período? → A: Sim, antes de chamar o MQD: `de` e `ate` juntos, o fim depois do início e até 90 dias
  (a janela do MQD), com 422 e o campo.

## Requisitos
- **FR-001**: `GET /v1/mqd/instituicoes` DEVE aceitar `de` e `ate`, com prioridade sobre o `mes`.
- **FR-002**: `GET /v1/mqd/erros/{chave}` DEVE repassar `de` e `ate`.
- **FR-003**: `GET /v1/mqd/conformidade` DEVE aceitar `granularidade=minuto`.
- **FR-004**: A conformidade, as instituições, os erros e o erro DEVEM responder 422 a um período incompleto, invertido ou
  com mais de 90 dias, sem chamar o MQD.

## Critérios de sucesso
- **SC-001**: Os cenários do período em `menu-do-mqd.feature` passam; domínio com 100%.
