# Tarefas: Situação da plataforma e detalhe da coleta

**Entrada**: [plan.md](plan.md), [spec.md](spec.md). Testes antes da implementação (constituição XI).

## Fase 1: Documentos e contrato
- [x] T001 `docs/01-requisitos/gherkin/situacao-e-coleta.feature` e a seção "Situação da plataforma" do catálogo de frases
- [x] T002 Contrato: `GET /v1/situacao` com `SituacaoDaPlataforma` (`x-sem-corte`), alertas e mais números em `SaudeDoColetor`, `anomaliasLigadas` em `BancoSimulado`
- [x] T003 Marca dos cenários de escalar trocada para `@escalar-para-engenharia`; nota da numeração em `sequencia-de-specs.md`

## Fase 2: Domínio
- [x] T004 [P] Testes em `tests/Backoffice.Bff.Dominio.Testes/Situacao/SituacaoTestes.cs`
- [x] T005 `src/Backoffice.Bff.Dominio/Situacao/Situacao.cs` (entradas, catálogo ST/SD, montador)

## Fase 3: Histórias 1 a 3 — T00 (P1, P2)
- [x] T006 [P] [US1] Passos de `situacao-e-coleta.feature` em `tests/Backoffice.Bff.Testes/Aceitacao/SituacaoPassos.cs`, com o Coletor e o Simulador falsos
- [x] T007 [US1] `src/Backoffice.Bff.Infra/Modulos/ClienteDosModulos.cs` (envio comum) e a busca usando-o
- [x] T008 [US1] Porta e caso de uso em `src/Backoffice.Bff.Aplicacao/Situacao/`, adaptador em `src/Backoffice.Bff.Infra/Modulos/SaudeHttp.cs`
- [x] T009 [US1] Rota `obterSituacaoDaPlataforma` em `src/Backoffice.Bff.Api/Rotas/RotasDaColeta.cs`

## Fase 4: História 4 — detalhe da coleta e Simulador (P2)
- [x] T010 [US4] Rotas `obterSaudeDoColetor`, `listarFluxosComAtencao`, `listarBancosSimulados`, `listarPerfisDoSimulador`, `listarCenariosDoSimulador` em `src/Backoffice.Bff.Api/Rotas/RotasDaColeta.cs`

## Fase 5: Ambiente e acabamento
- [x] T011 Dublê do Coletor com saúde, alertas e fluxos (`dubles/respostas/coletor.json`)
- [x] T012 Portões verdes (`tools/portoes-no-docker.sh`)
- [x] T013 Compose: abrir a T00 e a T30 de verdade
- [x] T014 README e varredura de anonimato; commit
