# Plano de implementação: Mudar um banco do Simulador

**Branch**: `004-alteracao-do-simulador` | **Data**: 2026-11-27 | **Spec**: [spec.md](spec.md)

## Contexto técnico
- C# / .NET 10; nenhuma dependência nova. MongoDB: coleção `auditoria` (só inserção; índice `{ em: -1 }` e
  `{ chave: 1, em: -1 }`).
- Simulador: `GET /admin/instituicoes/{endereco}`, `PATCH /admin/instituicoes/{endereco}`,
  `POST /admin/cenarios/anomalias/{banco}/{nome}/ligar|desligar`, com `x-sim-autor`.

## Constitution Check
| Princípio | Como o plano atende | Situação |
|---|---|---|
| IV. Regra no módulo | O Simulador valida perfil e anomalia; o BFF só confere motivo e versão | Ok |
| VII. Auditoria | Antes, depois, quem, quando, motivo e resultado; só inserção | Ok |
| XI. Testes primeiro | Gherkin novo e domínio 100% | Ok |
| XIII. Simplicidade | Sem dependência nova; versão por hash no BFF | Ok |

## Estrutura
```text
src/Backoffice.Bff.Dominio/Configuracao/   ItemDoSimulador (chave, versão, diferença), conferência do motivo
src/Backoffice.Bff.Infra/Mongo/            RepositorioDeAuditoria
src/Backoffice.Bff.Api/Rotas/              RotasDaConfiguracao (obter, alterar, auditoria)
tests/…/Aceitacao/ConfiguracaoPassos.cs    alteracao-do-simulador.feature
```

## Decisões
- **R1**: versão = `"` + 16 primeiros hexadecimais do SHA-256 do valor canônico + `"`.
- **R2**: o BFF relê o item no Simulador antes de mudar e depois de mudar (o depois da auditoria é o lido).
- **R3**: recusa do Simulador (4xx) vira 422 com a mensagem dele em `detail`; falha de rede ou 5xx, 503.
