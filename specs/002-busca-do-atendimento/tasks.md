# Tarefas: Busca do Atendimento

**Entrada**: [plan.md](plan.md), [spec.md](spec.md). Testes antes da implementação (constituição XI).

## Fase 1: Preparação
- [x] T001 `nuget.config` com o feed local `pacotes/` e o pacote `OpenFinance.Coletor.Pseudonimo` em `Directory.Packages.props`; `Microsoft.Extensions.TimeProvider.Testing` para os testes
- [x] T002 Contrato `openapi/bff.yaml`: `compeCode` na conta da `NovaBusca`
- [x] T003 Marcar `@ignore @spec-003` nos cenários de escalar de `atendimento.feature` e `privacidade.feature`

## Fase 2: Domínio (base)
- [x] T004 [P] Testes em `tests/Backoffice.Bff.Dominio.Testes/Busca/CriteriosEFrasesTestes.cs` (CPF, CNPJ alfanumérico, `consentId`, UUID, conta, máscaras)
- [x] T005 [P] `src/Backoffice.Bff.Dominio/Busca/Criterios.cs` (conferência e máscara)
- [x] T006 [P] Testes de `Quando`, produtos e catálogo em `tests/Backoffice.Bff.Dominio.Testes/Busca/CriteriosEFrasesTestes.cs`
- [x] T007 `src/Backoffice.Bff.Dominio/Busca/Frases.cs` (Quando, Produtos, CatalogoDeFrases)

## Fase 3: História 2 — semáforo e frases (P1)
- [x] T008 [P] [US2] Testes de `MontadorDoResultado` em `tests/Backoffice.Bff.Dominio.Testes/Busca/ResultadoTestes.cs` (RN18 a RN25, cinza com módulo faltando)
- [x] T009 [US2] `src/Backoffice.Bff.Dominio/Busca/Resultado.cs` (fatos, semáforo e MontadorDoResultado)

## Fase 4: História 1 e 3 — busca, pseudônimo e degradação (P1)
- [x] T010 [P] [US1] Passos Reqnroll de `atendimento.feature` em `tests/Backoffice.Bff.Testes/Aceitacao/AtendimentoPassos.cs`, com módulos falsos no `HttpMessageHandler`
- [x] T011 [US1] Portas e caso de uso em `src/Backoffice.Bff.Aplicacao/Busca/`
- [x] T012 [US1] Adaptadores em `src/Backoffice.Bff.Infra/Modulos/` e pseudonimizador em `src/Backoffice.Bff.Infra/Pseudonimo/`
- [x] T013 [US1] Repositórios em `src/Backoffice.Bff.Infra/Mongo/` (buscas com TTL, acessos só inserção, limite)
- [x] T014 [US1] Rotas `buscarCliente` e `obterBusca` em `src/Backoffice.Bff.Api/Rotas/`, problemas 422, 429 e 404

## Fase 5: História 4 — reabrir e privacidade (P2)
- [x] T015 [P] [US4] Passos de `privacidade.feature` em `tests/Backoffice.Bff.Testes/Aceitacao/AtendimentoPassos.cs` e varredura em `ContextoDaBusca.cs` do log e do MongoDB depois de cada cenário
- [x] T016 [US4] Relógio por `TimeProvider`; busca vencida pelo `expiraEm`

## Fase 6: Dublês e ambiente
- [x] T017 Dublês com respostas por arquivo e tempo relativo (`tools/Backoffice.Dubles`, `dubles/respostas/`)
- [x] T018 `docker-compose.yml`: chave falsa `local-1`, token de serviço local e as respostas dos dublês

## Fase 7: Acabamento
- [x] T019 Portões verdes (`tools/portoes-no-docker.sh`)
- [x] T020 Subir o compose e buscar um CPF pelo Swagger UI
- [x] T021 Documentação (README, perguntas, APIs necessárias: `compeCode` no P-08)
- [x] T022 Varredura de anonimato e commit

## Dependências
Fase 1 → 2 → 3 → 4 → 5; 6 depois da 4. T010 e T015 escritos antes de T011 a T016.
