# C2 — Contêineres

Níveis: [C1 — Contexto](C1-contexto.md) · [C3 — Componentes](C3-componentes.md) · [C4 — Código](C4-codigo.md)

```mermaid
flowchart TB
  portal["<b>Portal interno da instituição</b><br/><small>telas e menu, login, perfis</small>"]

  subgraph bo["Back-office"]
    bff["<b>BFF</b><br/><small>.NET 10 · N instâncias sem estado<br/>OpenAPI 3.1 · /v1</small>"]
    sw["<b>Swagger UI</b><br/><small>lê openapi/bff.yaml<br/>Try it out só no local</small>"]
    mg[("<b>MongoDB do BFF</b><br/><small>buscas (24 h), casos, chamados,<br/>auditoria, acessos,<br/>justificativas, caixa de saída</small>")]
    wk["<b>Worker do BFF</b><br/><small>mesmo processo na v1<br/>reenvio de chamados, vencimento<br/>de acessos ao corpo bruto</small>"]
  end

  subgraph mods["Módulos (cada um no seu repositório)"]
    mqdapi["<b>API do Validador MQD</b><br/><small>validações, corpo, indicadores,<br/>erros, alertas, configuração</small>"]
    pcmapi["<b>API do Validador PCM</b><br/><small>chamadas, investigação, indicadores,<br/>ocorrências, metas, participantes</small>"]
    colapi["<b>API de operação do Coletor</b><br/><small>consentimentos, fluxos, saúde,<br/>configuração, transmissoras</small>"]
    simapi["<b>Administração do Simulador</b><br/><small>porta 8081 · bancos, perfis, cenários</small>"]
  end

  cofre[("<b>Cofre de segredos</b>")]
  cham["<b>Ferramenta de chamados</b>"]

  portal -->|"HTTPS · token do portal"| bff
  sw -.->|"local: X-Perfil-Teste"| bff
  bff --> mg
  wk --> mg
  bff -->|"HTTP · token de serviço ou mTLS<br/>X-Usuario, X-Correlation-Id"| mqdapi & pcmapi & colapi & simapi
  bff -->|"componente de pseudônimo"| cofre
  wk -->|"abre chamado"| cham
```

<!-- svg: 02-arquitetura--c4--C2-conteineres--1.svg --><sub>🔍 [Abrir o diagrama em tela cheia (SVG, com zoom)](../../diagramas/02-arquitetura--c4--C2-conteineres--1.svg)</sub>

| Contêiner | Por quê |
|---|---|
| BFF | Uma porta só para o portal, com a matriz aplicada em rota e campo ([ADR-001](../../05-adr/ADR-001-bff-unico.md), [ADR-004](../../05-adr/ADR-004-perfis-e-matriz.md)). Sem sessão em memória, para escalar ([RNF06](../../01-requisitos/requisitos.md#rnf06)) |
| Swagger UI | Leitura do contrato e teste local com o perfil fixo ([ADR-003](../../05-adr/ADR-003-openapi-e-swagger-ui.md)) |
| MongoDB do BFF | Estado com transação: auditoria imutável, buscas com TTL, caixa de saída dos chamados. A plataforma já usa MongoDB ([ADR-006](../../05-adr/ADR-006-stack-e-execucao-local.md)) |
| Worker do BFF | Reenvio de chamados (caixa de saída) e vencimento de acessos ao corpo bruto (15 min). Na primeira versão, é um serviço em segundo plano no mesmo processo, com trava por documento para rodar uma vez só |
| APIs dos módulos | Cada módulo é dono dos dados e das regras dele. O BFF só lê e encaminha ([APIs necessárias](../../01-requisitos/apis-necessarias-dos-modulos.md)) |

**Notas:**
- O BFF não usa ClickHouse nem Kafka: ele nunca lê o dado do módulo direto do banco ou do log. O corpo bruto vem pela API do Validador MQD ([M-06](../../01-requisitos/apis-necessarias-dos-modulos.md#m-06)).
- Não há Redis na primeira versão. O limite de buscas por usuário ([RN17](../../01-requisitos/regras-de-negocio.md#rn17)) usa um contador com TTL no MongoDB. Se o volume pedir, o Redis da plataforma entra por ADR.
- Onde o BFF roda em produção e os serviços de apoio (cofre, métricas, logs, tracing, incidentes) dependem do time de infra ([Q12](../../07-gerenciamento/perguntas.md#q12)).
- No ambiente local, tudo sobe com `docker compose` ([execução local](../execucao-local.md)).
