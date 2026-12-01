# Especificação: Reativar fluxos do Coletor

> **Nota de 01/12/2026:** o perfil Configuração (`configuracao`) foi unificado na Engenharia ([ADR-011](../../docs/05-adr/ADR-011-configuracao-unificada-na-engenharia.md)). Esta spec guarda o texto da época; onde ela diz que a Configuração altera e a Engenharia só vê, hoje a Engenharia vê e altera, e o código `configuracao` é ignorado como perfil desconhecido.

**Branch**: `006-reativacao-de-fluxos` · **Criada**: 2026-11-28 · **Situação**: Rascunho

**Entrada**: a T31 (Fluxos com atenção) só lia. Falta a ação de operação: reativar fluxos em quarentena ou bloqueados,
por linha ou em lote, com motivo e auditoria.

**Origem**: RN35, RN36, RN47, Q07, T31, T53, C-06 e `reativacao-de-fluxos.feature` (nova; recorta os cenários de
reativação de `engenharia.feature`).

## Clarifications

### Session 2026-11-28

Respondidas pela opção recomendada, sem pausa, como o dono do produto pede no Spec Kit.

- Q: E "pausar" um fluxo? → A: O Coletor não tem pausa por fluxo (C-06 só reativa). Tirar da coleta é por transmissora:
  "Inativar" na T33 (`ativa = false`, spec 005). Nenhuma rota nova é pedida ao Coletor.
- Q: Os resultados do Coletor e os do contrato do BFF são diferentes. → A: O BFF traduz: `nao_reativavel` vira
  `nao_estava_parado`; `consentimento_revogado` e `consentimento_nao_autorizado` viram `consentimento_sem_validade`;
  `sem_resposta` (a conferência na transmissora não respondeu) entra no contrato do BFF com esse nome.
- Q: Como o motivo vai? → A: No corpo para o BFF (contrato) e em `X-Motivo`, codificado por percentual, para o Coletor.
- Q: Auditoria? → A: Um registro por pedido, com o tipo "operacao" (RN47), a chave `coletor.fluxos.reativacoes`, os
  fluxos pedidos (antes) e o resultado por fluxo (depois).
- Q: A lista mostra o `organisationId` na coluna da transmissora. → A: O BFF troca pelo nome do cadastro de
  transmissoras do Coletor (C-08); sem cadastro, fica o `organisationId`.

## Cenários de uso e testes *(obrigatório)*

### História 1 — Reativar um fluxo (P1)
Igor (Engenharia) reativa um fluxo em quarentena com motivo; o Coletor recebe com o usuário e o motivo, e a auditoria
registra a ação com o tipo "operacao".

### História 2 — Reativar em lote (P1)
Igor escolhe vários fluxos e vê o resultado de cada um: reativado, não estava parado, não encontrado.

### História 3 — Proteções (P1)
Sem motivo, 422 e nada vai ao Coletor. A Configuração não reativa (403). Coletor fora do ar, 503.

## Requisitos *(obrigatório)*
- **FR-001**: `POST /v1/coletor/fluxos/reativacoes` DEVE exigir de 1 a 500 fluxos e o motivo (10 a 1000) e chamar
  `POST /api/v1/fluxos/reativacoes` do Coletor com `X-Usuario`, `X-Perfil` e `X-Motivo`.
- **FR-002**: O resultado DEVE vir por fluxo, nos termos do contrato do BFF, com o `auditoriaId`.
- **FR-003**: Toda reativação que chegou ao Coletor DEVE gerar um registro de auditoria do tipo "operacao".
- **FR-004**: `GET /v1/coletor/fluxos` DEVE mostrar o nome cadastrado da transmissora.

## Critérios de sucesso
- **SC-001**: Os cenários de `reativacao-de-fluxos.feature` passam; domínio com 100%.
- **SC-002**: Contra o Coletor real, um fluxo em quarentena volta a ativo.
