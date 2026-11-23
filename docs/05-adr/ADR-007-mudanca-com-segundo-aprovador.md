# ADR-007: Mudança de configuração por proposta, com segundo aprovador

**Status:** Rejeitado
**Data:** 2026-11-23

## Decisão do usuário (23/11/2026)
**Não haverá segundo aprovador** ([Q06](../07-gerenciamento/perguntas.md#q06)). A proposta abaixo fica só como histórico. Vale:
- toda mudança de configuração **vale na hora** e fica **auditada**: quem, quando, antes, depois e o `X-Motivo` ([RN35](../01-requisitos/regras-de-negocio.md#rn35), [RN36](../01-requisitos/regras-de-negocio.md#rn36));
- não há proposta, aprovação, recusa, cancelamento nem vencimento. As rotas de proposta e aprovação saem do contrato do BFF, e a tela "Aprovações" sai do portal;
- a concorrência continua protegida por `ETag` e `If-Match` ([RN31](../01-requisitos/regras-de-negocio.md#rn31));
- o BFF deixa de mandar `X-Aprovador` e `X-Proposta-Id` aos módulos. Nos contratos deles, esses cabeçalhos ficam opcionais e sem uso ([T-03](../01-requisitos/apis-necessarias-dos-modulos.md#t-03));
- o fluxo está na [sequência 03 — mudança auditada](../03-design/sequencia/03-mudanca-auditada.md).

## Contexto (da proposta rejeitada)
A Configuração altera endpoints e instituições, limites e metas, o Simulador e os destinos de alerta. Uma meta errada, uma antecedência curta ou uma cota alta mudam o que a plataforma avisa e quanto ela gasta da cota.

## O que tinha sido proposto
- Metas, prazos de alerta e cota viravam proposta, aprovada por outra pessoa com o perfil Configuração em até 7 dias.
- A proposta guardava a versão lida e só era aplicada sobre a mesma versão.
- O BFF mandava `X-Aprovador` e `X-Proposta-Id` aos módulos.

## Por que foi rejeitada
O usuário preferiu a mudança direta e auditada. Há menos atrito na operação, e ela não depende de duas pessoas disponíveis. A rastreabilidade fica com a auditoria imutável do BFF e com o histórico de cada módulo.

## Consequências
- Uma mudança errada vale na hora. As defesas são os limites conferidos pelo BFF e pelo módulo ([RN38](../01-requisitos/regras-de-negocio.md#rn38)), o antes e o depois na tela antes de salvar, o motivo obrigatório e a auditoria ([riscos](../07-gerenciamento/riscos.md), R07).
- O MER perde propostas e decisões ([modelo de dados](../04-dados/modelo-de-dados.md)).
