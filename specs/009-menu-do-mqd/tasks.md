# Tarefas: Menu MQD no BFF

- [x] T001 `docs/01-requisitos/gherkin/menu-do-mqd.feature`
- [x] T002 Contrato: rotas e schemas `/v1/mqd/*` com os nomes da API do MQD, `GET /v1/mqd/retornos-oficiais`, `If-Match` no reconhecimento
- [x] T003 [P] Testes em `tests/Backoffice.Bff.Dominio.Testes/Qualidade/PedidosDoMqdTestes.cs`
- [x] T004 `src/Backoffice.Bff.Dominio/Qualidade/PedidosDoMqd.cs`
- [x] T005 `ClienteDosModulos.EnviarConteudo` e `RotasDoMqd` (leituras, nomes, reconhecimento, retorno, reprocessamento, auditoria)
- [x] T006 [P] MQD falso e passos em `tests/Backoffice.Bff.Testes/Aceitacao/MenuDoMqdPassos.cs`
- [x] T007 Portões verdes, conferência contra o Validador MQD real, varredura e commit
