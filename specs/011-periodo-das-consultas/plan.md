# Plano de implementação: Período das consultas no BFF

**Branch**: `011-periodo-das-consultas` | **Data**: 2026-12-03 | **Spec**: [spec.md](spec.md)

## Estrutura
```text
openapi/bff.yaml                                       de e ate nas instituições e no erro, granularidade minuto
src/Backoffice.Bff.Dominio/Qualidade/PedidosDoMqd.cs   ConferirPeriodo e a granularidade minuto
src/Backoffice.Bff.Api/Rotas/RotasDoMqd.cs             a conferência e o repasse do período
dubles/contratos/validador-mqd.yaml                    cópia do contrato do MQD em 5fe0229
```
