# Insumo da constituição

Texto para usar no `/speckit-constitution`, depois de aprovar as premissas e as ADRs. A constituição em `.specify/memory/` só é gerada depois dessa aprovação.

1. **A documentação em `docs/` e o contrato em `openapi/bff.yaml` são a fonte da verdade.** Toda spec, plano e tarefa cita os IDs de origem (RN, UC, RF, RNF, ADR, PR, Q, T/M/P/C/S). O código não cria regra.
2. **Regra oficial por padrão.** Nomes, códigos e status vêm do Open Finance Brasil, com fonte e versão em [referências](../00-visao-geral/referencias.md). Desvio só com ADR ([PR01](../00-visao-geral/premissas.md#pr01)).
3. **Telas no portal, BFF como porta única.** Nada de front nem de login neste repositório; o portal só fala com o BFF ([PR02](../00-visao-geral/premissas.md#pr02), [PR03](../00-visao-geral/premissas.md#pr03)).
4. **A regra fica no módulo dono** ([PR04](../00-visao-geral/premissas.md#pr04)).
5. **Documento e conta só em HMAC**, calculado pelo componente de pseudônimo do Coletor, nunca em log, URL, banco ou texto para copiar ([PR05](../00-visao-geral/premissas.md#pr05)).
6. **Matriz por rota e por campo**, gerada do contrato; Atendimento sem técnico; a Configuração foi unificada na Engenharia ([ADR-011](../05-adr/ADR-011-configuracao-unificada-na-engenharia.md), [PR06](../00-visao-geral/premissas.md#pr06), [PR07](../00-visao-geral/premissas.md#pr07)).
7. **Toda mudança vale na hora e fica auditada**, com quem, quando, antes, depois e `X-Motivo`; não há segundo aprovador ([PR08](../00-visao-geral/premissas.md#pr08)).
8. **Corpo bruto só com justificativa, dentro dos 7 dias, desligado até o jurídico** ([PR09](../00-visao-geral/premissas.md#pr09)).
9. **Degradar sem esconder:** módulo fora vira aviso e cinza, nunca verde ([PR12](../00-visao-geral/premissas.md#pr12)).
10. **Anonimato:** nenhum nome, marca, sistema, domínio ou dado que identifique a instituição dona da plataforma; ela é "a instituição" ou "Instituição A"; as outras têm nomes fictícios; o fornecedor de Open Finance fica sem nome ([PR11](../00-visao-geral/premissas.md#pr11)).
11. **Testes primeiro (inegociável):** Gherkin aprovado antes da implementação, 100% no domínio, corte por perfil em toda rota, varredura de privacidade e de anonimato no CI.
12. **Roda 100% local:** `docker compose` com o Simulador no papel dos bancos e o perfil fixo de teste por cabeçalho; Testcontainers nos testes ([PR10](../00-visao-geral/premissas.md#pr10)).
13. **Simplicidade:** nenhuma dependência nova sem necessidade demonstrada; trocar um item da stack exige ADR.

**Aprovação:** o staff de engenharia aprova o que é técnico e as ADRs; conformidade e jurídico aprovam o regulatório e a LGPD.
