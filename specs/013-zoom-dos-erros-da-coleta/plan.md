# Plano de implementação: Zoom dos erros da coleta no BFF

**Branch**: `013-zoom-dos-erros-da-coleta` | **Data**: 2026-12-03 | **Spec**: [spec.md](spec.md)

## Contexto técnico
- C# / .NET 10; nenhuma dependência nova. Coletor: API de operação 0.7.0 (spec 011 dele), `GET /api/v1/erros`,
  `GET /api/v1/erros/evolucao`, `GET /api/v1/fluxos/falha` e os filtros novos de `GET /api/v1/fluxos`.
- Nenhuma regra nova no domínio: o BFF confere os parâmetros, repassa e troca o id da transmissora pelo nome cadastrado.

## Constitution Check
| Princípio | Como o plano atende | Situação |
|---|---|---|
| VI. Matriz do contrato | `x-perfis` e `x-classe` em cada rota e campo novo; o corte tira o que o contrato não traz | Ok |
| IV. Regra no módulo | O Coletor conta os desfechos e guarda a última falha; o BFF não recalcula nada | Ok |
| XI. Testes primeiro | Gherkin novo; domínio continua com 100% | Ok |

## Estrutura
```text
openapi/bff.yaml                                       as três rotas, os filtros e campos da lista, ErrosDaColeta,
                                                       EvolucaoDosErros, UltimaFalhaDoFluxo, HorasDosErros1/24, PedidoIncompleto
src/Backoffice.Bff.Api/Rotas/RotasDaColeta.cs          os manipuladores, a janela de 1 a 48 h e os filtros novos
src/Backoffice.Bff.Api/Rotas/RotasDoContrato.cs        as operações novas
src/Backoffice.Bff.Api/Erros/Problemas.cs              o 400 de parâmetro obrigatório
src/Backoffice.Bff.Aplicacao/Menus/CatalogoDeTelas.cs  a T30 com os erros e a evolução (o zoom fica dentro dela)
dubles/contratos/coletor-operacao.yaml                 cópia do contrato 0.7.0 do Coletor
tests/…/Aceitacao/ZoomDosErrosPassos.cs                zoom-dos-erros.feature; Coletor falso com os erros e a falha
```
