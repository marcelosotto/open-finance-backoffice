# Plano de implementação: Reativar fluxos do Coletor

**Branch**: `006-reativacao-de-fluxos` | **Data**: 2026-11-28 | **Spec**: [spec.md](spec.md)

## Contexto técnico
- C# / .NET 10; nenhuma dependência nova. A auditoria ganha o campo `Tipo` (padrão "configuracao").
- Coletor: `POST /api/v1/fluxos/reativacoes` (sem `If-Match`) e `GET /api/v1/transmissoras`.

## Constitution Check
| Princípio | Como o plano atende | Situação |
|---|---|---|
| IV. Regra no módulo | O Coletor decide o que reativa; o BFF só confere o pedido e traduz o resultado | Ok |
| VII. Auditoria | Um registro por pedido, tipo "operacao", com o antes e o depois | Ok |
| XI. Testes primeiro | Gherkin novo e domínio 100% | Ok |

## Estrutura
```text
src/Backoffice.Bff.Dominio/Coleta/ReativacaoDeFluxos.cs   conferência do pedido e tradução do resultado
src/Backoffice.Bff.Api/Rotas/RotasDaReativacao.cs         a rota
src/Backoffice.Bff.Api/Rotas/RotasDaColeta.cs             o nome da transmissora na lista dos fluxos
tests/…/Aceitacao/ReativacaoPassos.cs                     reativacao-de-fluxos.feature
```
