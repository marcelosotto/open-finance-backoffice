# Especificação: A própria instituição no ambiente local

**Branch**: `012-instituicao-propria-no-ambiente` (o trabalho segue na branch atual do checkout) · **Criada**: 2026-12-03 · **Situação**: Implementada

**Entrada**: pedido do usuário: a prévia do IQD (T10) vazia no ambiente local, porque só conta as respostas da própria instituição como transmissora (`SERVER`). Um dos bancos do Simulador passa a fazer esse papel, como em homologação um banco da coleta apontará para os endpoints de verdade.

**Origem**: spec 014 do Simulador (RN131, captura para o MQD), spec 014 do MQD (RN58, instituição própria fora da visão de cliente), T10 e T12, [execução local](../../docs/02-arquitetura/execucao-local.md).

## Clarifications

### Session 2026-12-03

- Q: Quem gera o `SERVER` no local? → A: O Simulador (decisão do usuário).
- Q: Onde a própria instituição sai da T12? → A: No MQD, por configuração (decisão do usuário).
- Q: Qual banco? → A: O Banco Estável, banco de perfil sem nome real; troca-se pelas variáveis `INSTITUICAO_PROPRIA` e `INSTITUICAO_PROPRIA_ORG`.

## Requisitos
- **FR-001**: O compose DEVE ligar `Simulador__Captura__*` para o banco escolhido, com o `mqd-ingestor` e o token de serviço local.
- **FR-002**: O compose DEVE passar `Mqd__Indicadores__InstituicaoPropria` com o `organisationId` desse banco aos três serviços do MQD.
- **FR-003**: Nada muda no BFF nem no contrato: a T10 e a T12 leem o que o MQD devolve.

## Critérios de sucesso
- **SC-001**: Com o perfil `coletor`, a T10 mostra o IC da própria instituição, e a T12 não mostra o Banco Estável.
