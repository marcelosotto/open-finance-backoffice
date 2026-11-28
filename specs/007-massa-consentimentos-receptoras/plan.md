# Plano de implementação: Massa, consentimentos e receptoras do Simulador

**Branch**: `007-massa-consentimentos-receptoras` | **Data**: 2026-11-28 | **Spec**: [spec.md](spec.md)

## Contexto técnico
- C# / .NET 10; nenhuma dependência nova. Administração do Simulador (`/admin/massa/*`, `/admin/consentimentos/*`,
  `/admin/recursos/*`, `/admin/receptoras*`, `/admin/clientes/{documento}/produtos`).

## Constitution Check
| Princípio | Como o plano atende | Situação |
|---|---|---|
| IV. Regra no módulo | O Simulador valida a massa; o BFF só passa, confere o motivo e audita | Ok |
| VII. Auditoria | Toda escrita que chegou ao Simulador, sem credenciais | Ok |
| XI. Testes primeiro | Gherkin novo e domínio 100% | Ok |
| XIII. Simplicidade | Uma tabela de passagens no lugar de 23 rotas escritas à mão | Ok |

## Estrutura
```text
src/Backoffice.Bff.Dominio/Configuracao/PassagemDoSimulador.cs   sem credenciais, lista como objeto, mensagem da recusa
src/Backoffice.Bff.Api/Rotas/RotasDoSimulador.cs                 a tabela de passagens e a leitura da massa
tests/…/Aceitacao/SimuladorMassaPassos.cs                        simulador-massa-e-consentimentos.feature
tests/…/Infra/ModulosFalsos.cs                                   respostas fixas do Simulador por método e caminho
```
