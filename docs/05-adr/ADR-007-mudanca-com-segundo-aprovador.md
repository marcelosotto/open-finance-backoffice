# ADR-007: Mudança de configuração por proposta, com segundo aprovador

**Status:** Proposto (o usuário não teve preferência; ver [Q06](../07-gerenciamento/perguntas.md#q06))
**Data:** 2026-11-23

## Contexto
A Configuração altera endpoints e instituições, limites e metas, o Simulador e os destinos de alerta. Uma meta interna errada, uma antecedência de alerta curta demais ou uma cota alta demais mudam o que a plataforma avisa e quanto ela gasta da cota da instituição. Os módulos já gravam histórico com autor, antes e depois, mas sem segundo aprovador.

## Decisão
- **Toda mudança é auditada**, no BFF e no módulo: quem, quando, antes, depois, motivo e resultado ([RN36](../01-requisitos/regras-de-negocio.md#rn36)).
- **Metas, prazos de alerta e cota pedem segundo aprovador** ([RN32](../01-requisitos/regras-de-negocio.md#rn32)): a mudança vira proposta, que outra pessoa com o perfil Configuração aprova em até 7 dias ([RN33](../01-requisitos/regras-de-negocio.md#rn33)).
- A proposta guarda a versão lida (`ETag`). Na aprovação, o BFF relê o item e só aplica sobre a mesma versão, com `If-Match` ([RN31](../01-requisitos/regras-de-negocio.md#rn31), [RN34](../01-requisitos/regras-de-negocio.md#rn34)).
- O BFF aplica com `X-Usuario` (quem propôs), `X-Aprovador`, `X-Motivo` e `X-Proposta-Id`, para o módulo também registrar a aprovação ([T-03](../01-requisitos/apis-necessarias-dos-modulos.md#t-03)).
- O mesmo caminho (`POST /v1/configuracao/propostas`) serve para todo item; o que não pede aprovação é aplicado na hora.

## Alternativas consideradas
- **Só auditoria, sem aprovação:** mais simples, mas uma pessoa sozinha poderia afrouxar uma meta ou subir a cota.
- **Aprovação em tudo:** ruído em mudanças de baixo risco (URL de banco simulado, destino de alerta) e risco de as pessoas aprovarem sem ler.
- **Aprovação em cada módulo:** quatro implementações do mesmo fluxo.

## Consequências
- O time de Configuração precisa ter pelo menos duas pessoas.
- Uma mudança urgente de meta espera a segunda pessoa. Se isso virar problema, entra uma "mudança de emergência" com aprovação depois, por ADR.
- Os módulos precisam de `ETag` e `If-Match` ([T-04](../01-requisitos/apis-necessarias-dos-modulos.md#t-04)).
