# Plano de implementação: Menu MQD no BFF

**Branch**: `009-menu-do-mqd` | **Data**: 2026-12-03 | **Spec**: [spec.md](spec.md)

## Contexto técnico
- C# / .NET 10; nenhuma dependência nova. `ClienteDosModulos` ganha o envio de um conteúdo qualquer (multipart).
- Validador MQD: a API da spec 010 dele (`openapi/validador-mqd.yaml`); Coletor: `GET /api/v1/transmissoras` para os nomes.

## Constitution Check
| Princípio | Como o plano atende | Situação |
|---|---|---|
| IV. Regra no módulo | O MQD calcula e decide; o BFF só confere os limites da tela e repassa | Ok |
| VII. Auditoria | Um registro por ação, tipo "operacao", com o antes e o depois | Ok |
| XI. Testes primeiro | Gherkin novo e domínio 100% | Ok |

## Estrutura
```text
openapi/bff.yaml                                       rotas e schemas do MQD com os nomes da API do módulo
src/Backoffice.Bff.Dominio/Qualidade/PedidosDoMqd.cs   conferência dos filtros e dos pedidos
src/Backoffice.Bff.Api/Rotas/RotasDoMqd.cs             as leituras, as ações e a auditoria
src/Backoffice.Bff.Infra/Modulos/ClienteDosModulos.cs  EnviarConteudo (multipart)
tests/…/Aceitacao/MenuDoMqdPassos.cs                   menu-do-mqd.feature
tests/…/Infra/ModulosFalsos.cs                         o MQD falso: leituras, If-Match, arquivo e reprocessamento
```
