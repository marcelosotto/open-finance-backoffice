# Plano de implementação: Desempenho das transmissoras no BFF (T27)

**Data**: 2026-12-04 · **Spec**: [spec.md](spec.md)

## Estrutura
```text
openapi/bff.yaml                                    seis rotas /v1/pcm/desempenho/* e os esquemas DesempenhoPcm*
src/Backoffice.Bff.Api/Rotas/RotasDoPcm.cs          o repasse ao Validador PCM, com o nome do banco do cadastro do Coletor
src/Backoffice.Bff.Api/Rotas/RotasDoContrato.cs     as operações do PCM no mapa do contrato
src/Backoffice.Bff.Aplicacao/Menus/CatalogoDeTelas.cs  a T27 no menu PCM
dubles/contratos/validador-pcm.yaml                 a cópia do contrato 0.3.0 do PCM
```
Mesmo desenho do menu MQD (spec 009): o BFF não recalcula nada; quem confere os parâmetros é o módulo.
