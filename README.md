# Back-office da plataforma de Open Finance

Back-office comum da plataforma de consumo de Open Finance Brasil da instituição, nos papéis `CLIENT` (receptora) e `SERVER` (transmissora). O destino das telas é o **portal interno da instituição**, que já tem login, perfis, permissões e menu. Para ver a plataforma funcionando, as telas também são construídas em React no repositório `open-finance-portal`, no formato do portal e falando só com o BFF ([ADR-010](docs/05-adr/ADR-010-telas-proprias-em-react.md)). Este repositório documenta **o que cada perfil vê** e o **BFF do back-office**, a porta única do portal para as APIs de consulta e configuração dos módulos.

| Perfil | Código | O que faz |
|---|---|---|
| Atendimento (N1) | `atendimento` | Busca o cliente por CPF/CNPJ, consentimento, protocolo ou conta; vê o semáforo por banco e produto, a linha do tempo em frases e o que dizer ao cliente; escala para a Engenharia. Nada técnico |
| Engenharia | `engenharia` | Vê tudo do Atendimento e o detalhe técnico: a chamada, as regras do MQD e do PCM, o cruzamento das duas pontas, os painéis das outras instituições e o corpo da resposta (mascarado; bruto só com justificativa). Altera endpoints e instituições, limites e metas, o Simulador (bancos, perfis, cenários, massa, consentimentos e receptoras) e os destinos de alerta; toda mudança vale na hora e fica auditada (sem segundo aprovador). Faz as ações de operação. Até 01/12/2026, alterar era do perfil Configuração, unificado na Engenharia ([ADR-011](docs/05-adr/ADR-011-configuracao-unificada-na-engenharia.md)) |

## Situação
**Specs 001 (`fundacao-e-perfis`), 002 (`busca-do-atendimento`) e 003 (`situacao-e-coleta`) construídas, e a 004 (`alteracao-do-simulador`) num branch.** A 004 muda o perfil de comportamento e as anomalias de um banco simulado (`PUT /v1/configuracao/itens/simulador.instituicoes.{endereco}`, com `If-Match`, `X-Motivo` e auditoria em `GET /v1/configuracao/auditoria`). A situação da plataforma (`GET /v1/situacao`, T00) sai em cores e frases para os dois perfis, e a Engenharia vê o detalhe da coleta (`/v1/coletor/saude`, `/v1/coletor/fluxos`) e o Simulador (`/v1/simulador/bancos`, `/perfis`, `/cenarios`). A busca do Atendimento (`POST /v1/atendimento/buscas` e `GET /v1/atendimento/buscas/{buscaId}`) já responde: critério conferido, HMAC pelo componente de pseudônimo do Coletor, Coletor, PCM e MQD em paralelo com degradação, semáforo, linha do tempo e "o que dizer" pelo catálogo de frases. O BFF .NET 10 sobe no `docker compose` com o MongoDB dele, o Simulador e dublês dos módulos; lê `openapi/bff.yaml`, aplica a matriz por rota (`x-perfis`) e por campo (`x-classe`), responde `GET /v1/eu` e serve o Swagger UI em `/swagger`. O menu MQD (spec 009, T10 a T16) lê e age pelo Validador MQD de verdade: prévia do IQD, saúde, conformidade, outras instituições pelo nome do cadastro do Coletor, erros com a evidência por hora, alertas com reconhecimento por `If-Match` e motivo, retorno oficial como veio e reprocessamento, com as ações na auditoria do tipo "operacao". As demais rotas do contrato passam pela matriz e respondem 501 até a spec delas ([sequência de specs](docs/07-gerenciamento/sequencia-de-specs.md)). Para rodar: `bash tools/ambiente.sh up` (cinco projetos compose, um por escopo; [execução local](docs/02-arquitetura/execucao-local.md)); portões na máquina: `bash tools/portoes-no-docker.sh`. A documentação segue em **rascunho**, à espera de revisão. As [perguntas](docs/07-gerenciamento/perguntas.md) em aberto dependem do time de infra (identidade de serviço, produção), do time do portal (formato da identidade), do jurídico (corpo bruto e retenção) e dos módulos ([APIs necessárias](docs/01-requisitos/apis-necessarias-dos-modulos.md)).

## Módulos da plataforma
| Módulo | Papel | O que o BFF usa |
|---|---|---|
| Simulador | Faz o papel das outras instituições fora de produção | Bancos, perfis, cenários, massa de dados, consentimentos e receptoras |
| Coletor | Captura o tráfego, coleta ativamente e envia aos Validadores; dono da função do HMAC | Consentimentos, fluxos, saúde, cota, filtros, instituições da coleta |
| Validador MQD | Qualidade do conteúdo das respostas | Validações, erros, corpo mascarado e bruto, prévia do IQD, alertas, limiares |
| Validador PCM | Métricas, prazos, pareamento e ocorrências | Chamadas, investigação, indicadores, ocorrências, metas, participantes |
| **Back-office** | BFF, perfis, matriz, frases e auditoria (este repositório) | — |

Decidido para a plataforma: um ingestor por módulo, com Kafka compartilhado e tópicos por módulo; ClickHouse BYOC e MongoDB; documento do cliente só em HMAC; tudo 100% local com `docker compose`; três níveis de alerta; back-office comum.

## Por onde começar
| Preciso… | Onde encontrar |
|---|---|
| Entender o objetivo e o escopo | [Termo de abertura](docs/00-visao-geral/termo-de-abertura.md) · [Premissas](docs/00-visao-geral/premissas.md) · [Personas](docs/00-visao-geral/personas.md) |
| Ver as fontes oficiais | [Referências](docs/00-visao-geral/referencias.md) |
| Ler as regras | [Regras de negócio](docs/01-requisitos/regras-de-negocio.md) · [Requisitos](docs/01-requisitos/requisitos.md) · [Glossário](docs/01-requisitos/glossario.md) |
| Saber quem vê o quê | [Matriz perfil × tela × ação](docs/01-requisitos/matriz-de-permissoes.md) |
| Ver as telas | [Telas no portal](docs/08-telas/README.md) · [Atendimento](docs/08-telas/atendimento.md) · [Engenharia](docs/08-telas/engenharia.md) · [Configuração](docs/08-telas/configuracao.md) · [Menus dos módulos](docs/08-telas/menus-dos-modulos.md) · [Catálogo de frases](docs/08-telas/catalogo-de-frases.md) · [Estados comuns](docs/08-telas/estados-comuns.md) |
| Ler o contrato do BFF | [`openapi/bff.yaml`](openapi/bff.yaml) (OpenAPI 3.1, Swagger UI no local) |
| Saber o que pedir a cada módulo | [APIs necessárias dos módulos](docs/01-requisitos/apis-necessarias-dos-modulos.md) |
| Discutir os casos de uso | [Casos de uso](docs/01-requisitos/casos-de-uso/README.md) · Gherkin: [atendimento](docs/01-requisitos/gherkin/atendimento.feature), [configuração](docs/01-requisitos/gherkin/configuracao.feature), [engenharia](docs/01-requisitos/gherkin/engenharia.feature), [perfis e matriz](docs/01-requisitos/gherkin/perfis-e-matriz.feature), [privacidade](docs/01-requisitos/gherkin/privacidade.feature) |
| Entender a arquitetura | [C1](docs/02-arquitetura/c4/C1-contexto.md) · [C2](docs/02-arquitetura/c4/C2-conteineres.md) · [C3](docs/02-arquitetura/c4/C3-componentes.md) · [C4](docs/02-arquitetura/c4/C4-codigo.md) · [Execução local](docs/02-arquitetura/execucao-local.md) |
| Ver os fluxos | [Sequências](docs/03-design/sequencia/README.md): [busca do Atendimento](docs/03-design/sequencia/01-busca-do-atendimento.md), [escalar](docs/03-design/sequencia/02-escalar-para-engenharia.md), [mudança auditada](docs/03-design/sequencia/03-mudanca-auditada.md), [ver corpo bruto](docs/03-design/sequencia/04-ver-corpo-bruto.md) · [Domínio](docs/03-design/classes/modelo-de-dominio.md) |
| Ver os dados | [Modelo de dados (MER)](docs/04-dados/modelo-de-dados.md): auditoria, casos, justificativas de acesso ao corpo |
| Ver as decisões | [ADRs](docs/05-adr/README.md) |
| Testar | [Estratégia de testes](docs/06-testes/estrategia-de-testes.md) |
| Ver riscos, specs e o que falta decidir | [Riscos](docs/07-gerenciamento/riscos.md) · [Sequência de specs](docs/07-gerenciamento/sequencia-de-specs.md) · [Insumo da constituição](docs/07-gerenciamento/insumo-da-constituicao.md) · [Perguntas](docs/07-gerenciamento/perguntas.md) |

## Estrutura
```
docs/
  00-visao-geral/          Termo de abertura, premissas, personas, referências
  01-requisitos/           Regras, requisitos, matriz de permissões, APIs necessárias dos módulos,
                           casos de uso, Gherkin por perfil, glossário
  02-arquitetura/          C4 (C1 a C4) e execução local
  03-design/               Modelo de domínio e diagramas de sequência
  04-dados/                Modelo de dados (MER)
  05-adr/                  Architecture Decision Records
  06-testes/               Estratégia de testes
  07-gerenciamento/        Perguntas, riscos, sequência de specs, insumo da constituição
  08-telas/                O que cada perfil vê no portal interno: wireframes, textos, estados
openapi/
  bff.yaml                 Contrato do BFF em OpenAPI 3.1
```

## Fluxo de trabalho
1. Discutir e aprovar a documentação em `docs/` e o contrato em `openapi/`, caso de uso por caso de uso.
2. Repassar a cada módulo os pedidos de [APIs necessárias](docs/01-requisitos/apis-necessarias-dos-modulos.md).
3. Gerar a constituição pelo [insumo](docs/07-gerenciamento/insumo-da-constituicao.md) e rodar o Spec Kit na ordem da [sequência de specs](docs/07-gerenciamento/sequencia-de-specs.md): `/speckit-specify` → `/speckit-clarify` → `/speckit-plan` → `/speckit-tasks` → `/speckit-analyze` → `/speckit-implement`.

Para ler como site: `pip install mkdocs-material` e `mkdocs serve`.
