# Plano de implementação: Fundação e perfis

**Branch**: `001-fundacao-e-perfis` | **Data**: 2026-11-27 | **Spec**: [spec.md](spec.md)

**Entrada**: especificação em `specs/001-fundacao-e-perfis/spec.md`

## Resumo

Primeira solução .NET 10 do back-office: o BFF lê `openapi/bff.yaml` ao subir, expõe toda operação
do contrato, aplica a matriz por rota (`x-perfis`) e por campo (`x-classe`) e responde
`GET /v1/eu` com os menus calculados da matriz. A identidade vem do JWT do portal ou, só no modo
local, dos cabeçalhos de teste. Erros em `problem+json`, log redigido, `X-Correlation-Id`, Swagger
UI e saúde com MongoDB. O `docker compose` sobe o BFF, o MongoDB dele, o Simulador (montado do
repositório vizinho) e, no perfil `dubles`, dublês dos três módulos servidos de cópias dos
contratos deles. Testes: xUnit (domínio e aplicação), contrato, corte gerado por rota × perfil,
integração com Testcontainers (MongoDB) e Reqnroll para `perfis-e-matriz.feature`.

## Contexto técnico

**Linguagem/versão**: C# / .NET 10 (SDK 10.0.100, `rollForward: latestFeature`), como os módulos.

**Dependências principais**: ASP.NET Core 10; `Microsoft.AspNetCore.Authentication.JwtBearer`
(token do portal); `MongoDB.Driver` 3.13.0; `YamlDotNet` (ler o contrato);
`Swashbuckle.AspNetCore.SwaggerUI` 9.0.6 (só a interface, servindo o YAML do repositório). Ver
[research.md](research.md).

**Armazenamento**: MongoDB 8.0 (`mongo-bff`). Nesta spec só a saúde usa; buscas, casos e auditoria
entram nas specs 002 a 005.

**Testes**: xUnit v3 3.2.2, Reqnroll.xunit.v3 3.3.4, Testcontainers.MongoDb 4.16.0,
Microsoft.AspNetCore.Mvc.Testing 10.0.14, coverlet.collector 10.1.0 — as mesmas versões do Coletor
e do Simulador.

**Plataforma**: contêiner Linux (`mcr.microsoft.com/dotnet/aspnet:10.0`); portões num contêiner do
SDK na máquina (o App Control do Windows bloqueia o build direto).

**Tipo de projeto**: serviço web (BFF) com dublês de apoio.

**Metas de desempenho**: `GET /v1/eu` abaixo de 2 s no p95 (RNF01, "demais telas"); a matriz é
calculada uma vez ao subir.

**Restrições**: modo local só com ambiente `local` (RN05); nada de documento, conta ou token no log
(PR05); sem estado de sessão em memória (RNF06).

**Escala**: 67 operações no contrato, 3 perfis, 6 classes.

## Constitution Check

| Princípio | Como o plano atende | Situação |
|---|---|---|
| I. Fonte da verdade | Matriz e menus lidos de `openapi/bff.yaml`; mudanças do contrato (`x-sem-corte`, ações) registradas na spec | Ok |
| II. Regra oficial | Nenhum nome oficial novo; `problem+json` pela RFC 9457 (F15) | Ok |
| III. Portal e BFF | Sem front nem login; Swagger UI é ferramenta de teste | Ok |
| IV. Regra no módulo | Nenhuma regra de módulo; os dublês só devolvem exemplos | Ok |
| V. HMAC | Nenhum documento entra nesta spec; redação de log desde já | Ok |
| VI. Matriz do contrato | `x-perfis`/`x-classe` lidos ao subir; teste de contrato e corte gerado | Ok |
| VII. Auditoria | Sem mudança de configuração nesta spec | N/A |
| VIII. Corpo bruto | Sem rota de corpo implementada; `corpo-bruto` não é liberado a ninguém pelo corte comum | Ok |
| IX. Degradar | `/saude/pronto` responde 503 sem MongoDB | Ok |
| X. Anonimato | Nomes fictícios; o Simulador sobe com a receptora "Instituição A"; varredura antes do commit | Ok |
| XI. Testes primeiro | Gherkin já aprovado; tarefas de teste antes da implementação; 100% no domínio | Ok |
| XII. 100% local | `docker compose` + Testcontainers | Ok |
| XIII. Simplicidade | Duas dependências novas justificadas em [research.md](research.md) (YamlDotNet e JwtBearer) | Ok, justificado |

Reavaliado depois do desenho: sem violação.

## Estrutura do projeto

### Documentação (desta feature)

```text
specs/001-fundacao-e-perfis/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── matriz-e-identidade.md
│   └── dubles.md
├── checklists/requirements.md
└── tasks.md
```

### Código-fonte (raiz do repositório)

```text
Backoffice.slnx
global.json · Directory.Build.props · Directory.Packages.props · Dockerfile · docker-compose.yml
src/
├── Backoffice.Bff.Dominio/        Perfil, Perfis (união), ClasseDeCampo, TabelaDeClasses, Usuario,
│                                  Acao, RedatorDeTexto
├── Backoffice.Bff.Aplicacao/      Contrato (Operacao, esquemas), CortadorDeCampos, CatalogoDeTelas,
│                                  MontadorDeMenus
├── Backoffice.Bff.Infra/          LeitorDoContrato (YAML → modelo), saúde do MongoDB
└── Backoffice.Bff.Api/            Program, identidade (JWT e modo local), filtro da matriz,
                                   problem+json, X-Correlation-Id, formatador de log redigido,
                                   Swagger UI, /v1/eu, /saude/*
tools/
├── Backoffice.Dubles/             servidor dublê de módulo, montado de um contrato OpenAPI
└── portoes-no-docker.sh           portões na máquina
dubles/contratos/                  cópias dos contratos do Coletor, do Validador MQD e do PCM
tests/
├── Backoffice.Bff.Dominio.Testes/ domínio e aplicação (xUnit, 100% no domínio)
└── Backoffice.Bff.Testes/         contrato, corte gerado, integração (Testcontainers) e aceitação
                                   (Reqnroll, perfis-e-matriz.feature vinculada de docs/)
```

**Decisão de estrutura**: os quatro projetos do [C4](../../docs/02-arquitetura/c4/C4-codigo.md),
com a regra de dependência dele. A `feature` de aceitação é vinculada de `docs/01-requisitos/gherkin/`,
sem cópia, para que mudar um texto quebre o teste de propósito (ADR-009).

## Rastreabilidade

| Peça | Origem |
|---|---|
| Matriz por rota e campo | RN02, RN03, ADR-003, ADR-004, FR-001 a FR-005 |
| `GET /v1/eu` e menus | RN04, RN50, RN40, FR-006 |
| Identidade e modo local | RN01, RN05, RNF11, Q02, FR-007 a FR-010 |
| `problem+json` | ADR-003, F15, estados comuns, FR-011 |
| Swagger UI | ADR-003, UC11, FR-012 |
| Log e correlação | PR05, RNF02, RNF07, FR-013, FR-014 |
| Saúde e compose | RNF08, execução local, FR-015, FR-016 |
| Testes | RNF03, RNF09, ADR-009, estratégia de testes, FR-017 a FR-019 |

## Acompanhamento de complexidade

| Item | Por que é preciso | Alternativa mais simples recusada porque |
|---|---|---|
| Servidor dublê próprio | O ambiente local precisa dos três módulos antes de eles existirem em imagem | Um mock de terceiros (Prism) é outra imagem e não garante o OpenAPI 3.1 com `type: [x, 'null']` |
