# ADR-001: BFF único do back-office na frente dos módulos

**Status:** Proposto
**Data:** 2026-11-23

## Contexto
Cada módulo da plataforma (Validador MQD, Validador PCM, Coletor, Simulador) tem uma API de consulta e de configuração e planejava um menu próprio no back-office comum. As telas ficam no portal interno da instituição ([ADR-002](ADR-002-telas-no-portal-interno.md)). Três perfis veem coisas muito diferentes do mesmo dado: o Atendimento não pode ver nada técnico, e a Configuração não pode ver dado de cliente ([matriz](../01-requisitos/matriz-de-permissoes.md)). A busca do Atendimento junta três módulos numa tela só, em frases.

## Decisão
- Um **BFF único** do back-office, na frente das APIs de consulta e configuração dos quatro módulos.
- O portal **só fala com o BFF** ([PR03](../00-visao-geral/premissas.md#pr03)). Os módulos só aceitam o BFF (e as ferramentas deles) ([T-02](../01-requisitos/apis-necessarias-dos-modulos.md#t-02)).
- O BFF recebe a identidade e o perfil do portal, aplica a matriz ([ADR-004](ADR-004-perfis-e-matriz.md)), junta os módulos e traduz para a tela. As frases do Atendimento saem do BFF ([ADR-008](ADR-008-frases-do-atendimento-no-bff.md)).
- O BFF é dono só de perfis, frases, semáforo do cliente, aprovações, chamados, justificativas e auditoria. Regra de módulo fica no módulo ([PR04](../00-visao-geral/premissas.md#pr04)).

## Alternativas consideradas
- **O portal chama cada módulo direto:** cada módulo teria de conhecer os perfis do portal e cortar campo por perfil; a busca do Atendimento juntaria três respostas no front; o portal precisaria de credencial para quatro APIs. Muita regra espalhada e um ponto de vazamento por módulo.
- **Um BFF por menu (MQD, PCM, Coletor):** menos acoplamento entre times, mas a busca do Atendimento e a auditoria comum precisariam de um quarto serviço de qualquer forma, e a matriz seria repetida.
- **Gateway de API com regras de autorização:** resolve rota × perfil, mas não junta módulos, não gera frase e não corta campo por classe com facilidade.

## Consequências
- Um lugar só para aplicar a matriz, auditar e mascarar.
- O BFF vira dependência de todas as telas: precisa escalar sem estado e degradar quando um módulo cai ([RNF05](../01-requisitos/requisitos.md#rnf05), [RNF06](../01-requisitos/requisitos.md#rnf06)).
- Cada mudança de API de módulo pede ajuste no adaptador do BFF. O contrato de cada módulo em OpenAPI ([T-01](../01-requisitos/apis-necessarias-dos-modulos.md#t-01)) e o teste de contrato reduzem esse custo.
- Os módulos deixam de planejar front próprio: os "menus" deles viram telas do portal servidas pelo BFF.
