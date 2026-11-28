# Plano de implementação: Cadastros do Simulador

**Branch**: `008-cadastros-do-simulador` | **Data**: 2026-11-28 | **Spec**: [spec.md](spec.md)

## Contexto técnico
- C# / .NET 10; nenhuma dependência nova. Administração do Simulador: `/admin/instituicoes` (POST, PATCH, DELETE,
  `reativar`), `/admin/massa/perfis` (GET, PUT, DELETE), `/admin/cenarios/regras` (CRUD, `ligar`, `desligar`),
  `/admin/cenarios/defeitos` e `/admin/catalogo`.

## Constitution Check
| Princípio | Como o plano atende | Situação |
|---|---|---|
| IV. Regra no módulo | O BFF confere cedo os limites da tela; quem decide é o Simulador | Ok |
| VII. Auditoria | Toda escrita que chegou ao Simulador, com antes, depois e motivo | Ok |
| XI. Testes primeiro | Gherkin novo e domínio 100% | Ok |
| XIII. Simplicidade | Sem rota nova: as operações de item e de coleção do contrato | Ok |

## Estrutura
```text
src/Backoffice.Bff.Dominio/Configuracao/CadastroDoSimulador.cs   chaves, versão, limites e o que mandar
src/Backoffice.Bff.Api/Rotas/RotasDosCadastrosDoSimulador.cs     perfis de dados, regras e criar/remover banco
src/Backoffice.Bff.Api/Rotas/RotasDaConfiguracao.cs              o banco inteiro (público, produtos, limites, reativar)
src/Backoffice.Bff.Api/Rotas/RotasDaColeta.cs                    listas com público, produtos, origem, defeitos e endpoints
tests/…/Aceitacao/CadastrosDoSimuladorPassos.cs                  cadastros-do-simulador.feature
tests/…/Infra/ModulosFalsos.cs                                   bancos, perfis de dados e regras com estado
```
