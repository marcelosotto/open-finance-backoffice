# Plano de implementação: Zoom da instituição no BFF

**Branch**: `010-zoom-da-instituicao` | **Data**: 2026-12-03 | **Spec**: [spec.md](spec.md)

## Estrutura
```text
openapi/bff.yaml                                       agrupar, de, ate, ordem, contraparte nos alertas, LimiaresMqd, CorpoMascarado
src/Backoffice.Bff.Dominio/Qualidade/PedidosDoMqd.cs   agrupamentos e ordens dos erros
src/Backoffice.Bff.Api/Rotas/RotasDoMqd.cs             os filtros novos e o corpo mascarado
dubles/contratos/validador-mqd.yaml                    cópia do contrato do MQD em d8f35a4
```
