# Tarefas: Fundação e perfis

**Entrada**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)

**Testes**: pedidos pela constituição (XI, testes primeiro). Em cada história, os testes vêm antes
da implementação.

Formato: `- [ ] Tnnn [P] [USn] descrição com caminho`. `[P]` = pode rodar em paralelo.

## Fase 1: Preparação

- [x] T001 Criar `global.json` (SDK 10.0.100, `latestFeature`), `Directory.Build.props` (net10.0, nullable, avisos como erro, análise `latest-recommended`, pacotes centrais) e `Directory.Packages.props` com as versões do plano
- [x] T002 Criar `Backoffice.slnx` com `src/Backoffice.Bff.Dominio`, `src/Backoffice.Bff.Aplicacao`, `src/Backoffice.Bff.Infra`, `src/Backoffice.Bff.Api`, `tools/Backoffice.Dubles`, `tests/Backoffice.Bff.Dominio.Testes`, `tests/Backoffice.Bff.Testes`, respeitando as dependências do C4
- [x] T003 [P] Ajustar `.gitignore` (bin, obj, TestResults) e `.editorconfig` se preciso
- [x] T004 [P] Criar `tools/portoes-no-docker.sh` (restaurar, formatação, build `-warnaserror`, testes com cobertura, 100% de linhas e ramos em `Backoffice.Bff.Dominio`)

## Fase 2: Base (bloqueia as histórias)

- [x] T005 [P] Testes do domínio em `tests/Backoffice.Bff.Dominio.Testes/PerfisTestes.cs`: leitura sem maiúscula e sem espaço, desconhecido ignorado, união das classes (ADR-004, RN02)
- [x] T006 Domínio em `src/Backoffice.Bff.Dominio/`: `Perfil`, `Perfis.Ler`, `ClasseDeCampo`, `TabelaDeClasses.Liberadas` ("atendimento → cliente; configuracao → agregado, configuracao; engenharia → agregado, cliente, tecnico, corpo, configuracao"), `Acao` (`ver`, `fazer`, `alterar`), `Usuario`
- [x] T007 [P] Testes do leitor em `tests/Backoffice.Bff.Testes/Contrato/LeitorDoContratoTestes.cs`: lê as 67 operações, `x-perfis`, `x-sem-corte` e a classe do lado do `$ref`
- [x] T008 Modelo do contrato em `src/Backoffice.Bff.Aplicacao/Contrato/` (`Operacao`, `NoDeEsquema`, `Contrato`) e leitor em `src/Backoffice.Bff.Infra/Contrato/LeitorDoContrato.cs` (YamlDotNet → `JsonNode`; `openapi/bff.yaml` embutido)
- [x] T009 [P] Teste de contrato em `tests/Backoffice.Bff.Testes/Contrato/ExtensoesDoContratoTestes.cs`: toda operação com `x-perfis` válido; toda propriedade de resposta 2xx com `x-classe` válida (FR-017)

## Fase 3: História 2 — matriz por rota e por campo (P1)

**Teste independente**: rotas da tabela do Gherkin com perfil proibido → 403; corte de um resultado de busca.

- [x] T010 [P] [US2] Testes do cortador em `tests/Backoffice.Bff.Dominio.Testes/CortadorDeCamposTestes.cs`: classe liberada fica, proibida e sem classe saem, arrays e objetos aninhados, `null`, união
- [x] T011 [P] [US2] Teste gerado em `tests/Backoffice.Bff.Testes/Contrato/CortePorPerfilTestes.cs`: para toda operação × 3 perfis, exemplo completo do esquema cortado sem classe proibida (FR-018)
- [x] T012 [US2] `src/Backoffice.Bff.Aplicacao/Matriz/CortadorDeCampos.cs` e `GeradorDeExemplo.cs` (exemplo completo de um esquema, usado pelo teste e pelos dublês)
- [x] T013 [US2] `src/Backoffice.Bff.Api/Matriz/`: registrar toda operação do contrato no roteamento, filtro da matriz (401, 403) e resposta 501 para operação sem manipulador (FR-002, FR-003)

## Fase 4: História 3 — identidade e modo local (P1)

- [x] T014 [P] [US3] Testes de integração em `tests/Backoffice.Bff.Testes/Integracao/IdentidadeTestes.cs`: token válido, vencido, sem token, cabeçalho de teste fora do local (400), subida recusada com `Bff:Ambiente=homologacao`
- [x] T015 [US3] `src/Backoffice.Bff.Api/Identidade/`: opções `Bff:Ambiente`, `Bff:ModoLocal`, `Bff:Identidade:{Emissor,Publico,ChaveDeAssinatura}`; JWT (`sub`, `name`, `perfis`, 30 s de folga); leitor do modo local; guarda de subida (FR-007 a FR-010)

## Fase 5: História 1 — `GET /v1/eu` e menus (P1)

- [x] T016 [P] [US1] Testes em `tests/Backoffice.Bff.Dominio.Testes/MontadorDeMenusTestes.cs`: menus por perfil, união, Simulador só configurado, toda `operationId` do catálogo existe no contrato
- [x] T017 [US1] `src/Backoffice.Bff.Aplicacao/Menus/CatalogoDeTelas.cs` (T01–T53 da matriz; T05–T09 no menu Atendimento) e `MontadorDeMenus.cs`
- [x] T018 [US1] Manipulador de `GET /v1/eu` em `src/Backoffice.Bff.Api/Rotas/RotaEu.cs` (usuário, perfis, `modoLocal`, menus; `x-sem-corte`)
- [x] T019 [US1] Aceitação Reqnroll em `tests/Backoffice.Bff.Testes/Aceitacao/` com `perfis-e-matriz.feature` vinculada de `docs/01-requisitos/gherkin/` e os passos de todos os cenários (FR-019)

## Fase 6: História 5 — erros e log (P2)

- [x] T020 [P] [US5] Testes em `tests/Backoffice.Bff.Dominio.Testes/RedatorDeTextoTestes.cs` (CPF, CNPJ numérico e alfanumérico formatado, 14 dígitos, `Bearer`)
- [x] T021 [P] [US5] Testes em `tests/Backoffice.Bff.Testes/Integracao/ErrosELogTestes.cs`: formato `problem+json` de 400/401/403/404/500/501, `X-Correlation-Id` gerado e devolvido, log sem CPF
- [x] T022 [US5] `src/Backoffice.Bff.Dominio/Privacidade/RedatorDeTexto.cs`
- [x] T023 [US5] `src/Backoffice.Bff.Api/Erros/` (fábrica de problemas, manipulador de exceção, 404) e `src/Backoffice.Bff.Api/Observabilidade/` (correlação, formatador de console redigido)

## Fase 7: História 4 — Swagger UI, saúde e compose (P2)

- [x] T024 [P] [US4] Testes em `tests/Backoffice.Bff.Testes/Integracao/SaudeESwaggerTestes.cs`: `/saude/pronto` 200 com MongoDB (Testcontainers) e 503 sem; `/swagger` e `/openapi/bff.yaml`; "Try it out" só no local
- [x] T025 [US4] Saúde em `src/Backoffice.Bff.Infra/Mongo/SaudeDoMongo.cs` e rotas `/saude/*`; Swagger UI em `src/Backoffice.Bff.Api/Program.cs`
- [x] T026 [P] [US4] Dublê em `tools/Backoffice.Dubles/` e contratos copiados em `dubles/contratos/` com `README.md` de origem; teste em `tests/Backoffice.Bff.Testes/Dubles/DubleTestes.cs`
- [x] T027 [US4] `Dockerfile`, `tools/Backoffice.Dubles/Dockerfile` e `docker-compose.yml` (bff, mongo-bff, simulador com mongo e redis, perfil `dubles`)

## Fase 8: Acabamento

- [x] T028 Rodar `tools/portoes-no-docker.sh` até ficar verde
- [x] T029 Subir o compose e seguir o [quickstart](quickstart.md)
- [x] T030 Atualizar `README.md` (situação) e `docs/02-arquitetura/execucao-local.md` com o que foi construído
- [x] T031 Varrer anonimato no diff, nos nomes de arquivo e na mensagem; commitar no branch

## Dependências

- Fase 1 → Fase 2 → Fases 3 a 7. A Fase 3 (matriz) vem antes da 4 e da 5, porque o filtro usa a identidade e o `/v1/eu` usa a matriz; na prática, 3 → 4 → 5, e 6 e 7 podem correr em paralelo depois da 4.
- A aceitação (T019) precisa das Fases 3 a 5.

## Paralelo

- T005, T007 e T009 juntos; T010 e T011 juntos; T020, T021 e T024 juntos; T026 em paralelo com a Fase 6.

## Estratégia

MVP: Fases 1 a 5 (matriz, identidade e `/v1/eu`), validado pelos cenários do Gherkin. Depois, erros e log, e por fim o compose e o Swagger UI.
