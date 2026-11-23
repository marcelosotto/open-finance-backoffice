# ADR-006: .NET 10, MongoDB e execução 100% local

**Status:** Proposto
**Data:** 2026-11-23

## Contexto
Os módulos usam .NET 10, MongoDB para estado e ClickHouse BYOC para volume, com Kafka compartilhado e tópicos por módulo. A plataforma inteira precisa rodar 100% local com `docker compose`, com o Simulador no papel dos outros bancos. O BFF não tem volume analítico: guarda buscas curtas, casos, chamados, propostas, auditoria e acessos.

## Decisão
- BFF em **.NET 10**, como os módulos.
- Estado no **MongoDB**, que a plataforma já opera: auditoria só de inserção, transação para chamado e caixa de saída, justificativa e acesso; TTL para buscas e contadores ([modelo de dados](../04-dados/modelo-de-dados.md)).
- **Sem ClickHouse e sem Kafka** no BFF: ele não lê banco nem log de módulo; tudo passa pelas APIs.
- **Sem Redis** na primeira versão; o limite de buscas usa contador com TTL no MongoDB.
- **100% local** com `docker compose`: BFF, MongoDB, Simulador e os módulos (ou dublês gerados do OpenAPI deles), com o perfil fixo de teste por cabeçalho ([execução local](../02-arquitetura/execucao-local.md)). Testes de integração com Testcontainers.
- Observabilidade com OpenTelemetry e redação de log ([RNF07](../01-requisitos/requisitos.md#rnf07)).

## Alternativas consideradas
- **Node.js (perto do front):** o portal é React, mas o BFF reaproveita o componente de pseudônimo do Coletor ([ADR-005](ADR-005-pseudonimo-na-busca.md)), que nasce em .NET, e a stack da plataforma é .NET.
- **Banco relacional para a auditoria:** bom para imutabilidade, mas seria mais um banco a operar.

## Consequências
- Onde o BFF roda em produção, a identidade de serviço e os serviços de apoio dependem do time de infra ([Q09](../07-gerenciamento/perguntas.md#q09), [Q12](../07-gerenciamento/perguntas.md#q12)).
- A imutabilidade da auditoria depende de permissão no MongoDB (só inserção para o usuário da aplicação) e de teste.
