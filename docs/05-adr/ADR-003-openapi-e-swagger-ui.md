# ADR-003: Contrato em OpenAPI 3.1, visto com Swagger UI

**Status:** Aceito (decisão do usuário)
**Data:** 2026-11-23

## Contexto
O time do portal precisa de um contrato estável para construir as telas, e o BFF precisa de um contrato de cada módulo. A plataforma decidiu OpenAPI 3.1 e Swagger UI no BFF e em cada módulo.

## Decisão
- O contrato do BFF fica em [`openapi/bff.yaml`](../../openapi/bff.yaml), em **OpenAPI 3.1** ([F13](../00-visao-geral/referencias.md#f13)), versionado neste repositório. O contrato é escrito primeiro, e o código segue o contrato.
- O BFF serve o contrato e o **Swagger UI** ([F14](../00-visao-geral/referencias.md#f14)) em `/swagger`. "Try it out" só no ambiente local; fora dele, o Swagger UI é só leitura.
- Duas extensões no contrato:
  - `x-perfis` em cada operação: os perfis que podem chamá-la;
  - `x-classe` em cada propriedade de resposta: `agregado`, `cliente`, `tecnico`, `corpo`, `corpo-bruto` ou `configuracao`.
  A matriz do BFF e os testes de corte por perfil são gerados dessas extensões ([ADR-004](ADR-004-perfis-e-matriz.md)).
- Erros em `application/problem+json` ([F15](../00-visao-geral/referencias.md#f15)), com a frase para a tela em `title`.
- Versão na URL (`/v1`). Campo novo e opcional não muda a versão; remover ou mudar sentido abre `/v2`, que convive com a `/v1` durante a transição.
- O CI faz lint do contrato e confere as respostas reais contra ele ([RNF09](../01-requisitos/requisitos.md#rnf09)).

## Alternativas consideradas
- **OpenAPI 3.0:** mais ferramentas antigas, mas sem JSON Schema 2020-12, que a 3.1 usa e que os módulos já usam no MQD.
- **GraphQL:** junta módulos bem, mas o portal e os módulos já trabalham com REST, e o corte por campo e por perfil ficaria em outro mecanismo.

## Consequências
- O time do portal gera o cliente HTTP do contrato.
- Toda rota nova precisa declarar `x-perfis`, e todo campo, `x-classe`. Sem isso, o CI falha.
- Os módulos publicam o OpenAPI deles ([T-01](../01-requisitos/apis-necessarias-dos-modulos.md#t-01)), e o BFF testa o adaptador contra ele.
