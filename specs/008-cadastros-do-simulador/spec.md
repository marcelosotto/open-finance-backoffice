# Especificação: Cadastros do Simulador

> **Nota de 01/12/2026:** o perfil Configuração (`configuracao`) foi unificado na Engenharia ([ADR-011](../../docs/05-adr/ADR-011-configuracao-unificada-na-engenharia.md)). Esta spec guarda o texto da época; onde ela diz que a Configuração altera e a Engenharia só vê, hoje a Engenharia vê e altera, e o código `configuracao` é ignorado como perfil desconhecido.

**Branch**: `008-cadastros-do-simulador` · **Criada**: 2026-11-28 · **Situação**: Rascunho

**Entrada**: fechar as telas do Simulador que só mudavam o perfil e as anomalias: T40 (Bancos simulados: novo banco,
editar nome, público, produtos e a seção "avançado", inativar e reativar), T41 (Perfis de dados: ver, copiar, editar,
apagar e novo) e T42 (Regras de cenário: lista, nova, editar, apagar e o interruptor "Ligada"). O contrato do BFF já
tinha as operações genéricas de item e de coleção para `simulador.instituicoes`, `simulador.massa-perfis` e
`simulador.cenarios-regras`; faltava o adaptador.

**Origem**: RN31, RN35, RN36, RN38, RN40, T40, T41, T42, T53, S-01 e `cadastros-do-simulador.feature` (nova, à espera
de aprovação).

## Clarifications

### Session 2026-11-28

Respondidas pela opção recomendada, sem pausa, como o dono do produto pede no Spec Kit.

- Q: Rota nova no contrato ou as operações de item que já existem? → A: As que já existem: `obterItemDeConfiguracao`,
  `alterarItemDeConfiguracao`, `criarItemDeConfiguracao` e `removerItemDeConfiguracao`, com as chaves
  `simulador.instituicoes.{endereco}`, `simulador.massa-perfis.{nome}` e `simulador.cenarios-regras.{id}`. O contrato só
  ganha campos de leitura: `publico` e `produtos` no banco, `catalogoDeDefeitos` e `endpoints` nos cenários e a
  `origem` de cada perfil de dados.
- Q: A versão? → A: O Simulador não devolve ETag (T-04). A versão é o resumo do valor, calculado pelo BFF; a mudança
  confere `If-Match` contra o valor relido antes de mandar (412 se mudou).
- Q: "Inativar" no Simulador é `DELETE`, que apaga o banco sem clientes. → A: A tela chama de "Inativar" e avisa na
  confirmação: "Banco sem clientes é apagado; com clientes, fica inativo." O BFF devolve o resultado do Simulador
  (`apagada` ou `inativada`). "Reativar" é a mudança `situacao = ativa`.
- Q: O banco novo leva os limites? → A: Não. O cadastro do Simulador aceita nome, perfil, público e produtos; os
  limites (QCA, capacidade, limite operacional) mudam depois, em "Editar".
- Q: Os perfis de dados prontos? → A: O Simulador não marca; o BFF conhece os três prontos (cliente-comum,
  sem-movimento, alto-volume) e devolve a `origem`. Mudar um pronto responde 422 sem chamar o Simulador.
- Q: Os tipos de lançamento? → A: Os dez da T41, pelo código oficial de `transactionType` (PIX, TED, BOLETO, CARTAO,
  DEPOSITO, SAQUE, FOLHA_PAGAMENTO, TARIFA_SERVICOS_AVULSOS, RENDIMENTO_APLIC_FINANCEIRA, OUTROS).
- Q: O efeito da regra? → A: Os cinco tipos da T42 (status, indisponibilidade, latência, defeito de dado e falha de
  transporte). O `PUT` do Simulador troca a regra inteira: o BFF junta a regra atual com o que mudou. Se só o
  interruptor mudou, manda `ligar` ou `desligar`.
- Q: Os endpoints do alcance? → A: As operações implementadas de `GET /admin/catalogo`, com o `operationId` que o
  Simulador espera.

## Cenários de uso e testes *(obrigatório)*

### História 1 — Bancos (P1)
Caio cria um banco só com o nome, muda público, produtos e a capacidade, inativa e reativa, sempre com motivo.

### História 2 — Perfis de dados (P1)
Caio copia um perfil pronto, ajusta e salva com nome novo; muda e apaga os perfis criados.

### História 3 — Regras de cenário (P1)
Caio cria uma regra com alcance, efeito e período, liga e desliga pelo interruptor, edita e apaga.

## Requisitos *(obrigatório)*
- **FR-001**: Criar, mudar e remover DEVEM exigir `X-Motivo` (10 a 1000), levar `x-sim-autor` e ficar na auditoria,
  aplicados ou recusados.
- **FR-002**: O BFF DEVE conferir cedo os limites da tela (RN38) e responder 422 com o campo, sem chamar o Simulador.
- **FR-003**: A mudança DEVE conferir `If-Match` com a versão calculada do valor atual (412).
- **FR-004**: O banco DEVE receber só o que mudou (merge patch); a regra, o pedido inteiro.

## Critérios de sucesso
- **SC-001**: Os cenários de `cadastros-do-simulador.feature` e os anteriores passam; domínio com 100%.
- **SC-002**: Contra o Simulador de verdade, criar, mudar e apagar um banco, um perfil de dados e uma regra.
