# Especificação: Massa, consentimentos e receptoras do Simulador

> **Nota de 01/12/2026:** o perfil Configuração (`configuracao`) foi unificado na Engenharia ([ADR-011](../../docs/05-adr/ADR-011-configuracao-unificada-na-engenharia.md)). Esta spec guarda o texto da época; onde ela diz que a Configuração altera e a Engenharia só vê, hoje a Engenharia vê e altera, e o código `configuracao` é ignorado como perfil desconhecido.

**Branch**: `007-massa-consentimentos-receptoras` · **Criada**: 2026-11-28 · **Situação**: Rascunho

**Entrada**: as três telas do Simulador que ainda respondiam 501: T43 (Massa de dados), T44 (Consentimentos) e T45
(Receptoras). O contrato do BFF já tinha as 23 operações; faltava o adaptador.

**Origem**: RN35, RN36, RN40, RN40a, PR05, T43, T44, T45, T53, S-01, S-07, S-08 e
`simulador-massa-e-consentimentos.feature` (nova, à espera de aprovação).

## Clarifications

### Session 2026-11-28

Respondidas pela opção recomendada, sem pausa, como o dono do produto pede no Spec Kit.

- Q: O BFF interpreta a massa? → A: Não. A massa é fictícia (RN40a) e o contrato usa `ObjetoDoSimulador`: o BFF passa
  o pedido e a resposta da administração do Simulador, com o autor em `x-sim-autor`. Listas viram `{ "itens": [...] }`.
- Q: As credenciais de teste das receptoras? → A: A administração do Simulador devolve `usuario` e `senha` também na
  lista e no detalhe. O BFF tira as duas da lista e do detalhe e só as deixa na resposta da criação, com
  `Cache-Control: no-store`; a auditoria nunca as guarda (S-08).
- Q: A T44 pede uma lista de consentimentos, e a administração do Simulador não tem rota que liste todos. → A: A T44
  mostra os consentimentos de um cliente fictício, lidos pelo detalhe do cliente (`consultarClientesDoSimulador`, já
  no contrato). Nenhuma rota nova é pedida ao Simulador.
- Q: A prévia da limpeza ("Ver o que será apagado") pede motivo? → A: Não. Sem `confirmar`, o Simulador só conta; o
  BFF não pede motivo nem audita. Com `confirmar`, é escrita como as outras.
- Q: O que vai para a auditoria? → A: Toda escrita que chegou ao Simulador, aplicada ou recusada, com a chave
  `simulador.{recurso}[.{id}]`, o pedido e o resultado sem credenciais, o motivo e a mensagem do Simulador na recusa.
- Q: Erros? → A: 404 do Simulador, 404; 409, 409 com a mensagem dele; 400 e 422, 422 "O Simulador recusou o pedido."
  com a mensagem em `detail`; 5xx ou rede, 503 sem auditoria.

## Cenários de uso e testes *(obrigatório)*

### História 1 — Massa (P1)
Caio cria lotes, clientes avulsos, produtos, distribuições, o mundo virtual, ajustes e limpezas, sempre com motivo;
a Engenharia vê o resumo, os clientes e os lotes.

### História 2 — Consentimentos (P1)
Caio vê os consentimentos de um cliente fictício, cria, revoga (pelo cliente ou pelo banco), aprova ou recusa a alçada
e muda o estado de um recurso.

### História 3 — Receptoras (P1)
Caio cadastra uma receptora e vê as credenciais de teste uma vez; a lista nunca as mostra.

## Requisitos *(obrigatório)*
- **FR-001**: As 23 operações do Simulador no contrato DEVEM chamar a rota da administração do Simulador indicada em
  `x-rota-no-modulo`, com `x-sim-autor`.
- **FR-002**: Toda escrita DEVE exigir `X-Motivo` (10 a 1000), exceto a prévia da limpeza, e ficar na auditoria.
- **FR-003**: O documento fictício DEVE ir do portal ao BFF no corpo; só o adaptador o põe no caminho (PR05, S-07).
- **FR-004**: As credenciais de teste DEVEM sair só na resposta da criação da receptora, sem cache, e nunca na lista,
  no detalhe nem na auditoria.

## Critérios de sucesso
- **SC-001**: Os cenários de `simulador-massa-e-consentimentos.feature` passam; domínio com 100%.
- **SC-002**: Contra o Simulador de verdade, as leituras da T43 a T45 respondem e a lista das receptoras vem sem
  credenciais.
