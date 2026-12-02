# ADRs

Um afastamento da regra oficial do Open Finance Brasil só existe com ADR ([PR01](../00-visao-geral/premissas.md#pr01)). Nenhuma ADR deste repositório se afasta de regra oficial: todas são decisões de produto e de arquitetura do back-office.

| ID | Título | Status |
|---|---|---|
| [001](ADR-001-bff-unico.md) | BFF único do back-office na frente dos módulos | Proposto |
| [002](ADR-002-telas-no-portal-interno.md) | Telas dentro do portal interno da instituição | Aceito (decisão do usuário); mudado em parte pelo 010 |
| [003](ADR-003-openapi-e-swagger-ui.md) | Contrato em OpenAPI 3.1, visto com Swagger UI | Aceito (decisão do usuário) |
| [004](ADR-004-perfis-e-matriz.md) | Três perfis e matriz aplicada no BFF, por rota e por campo | Proposto; perfis mudados pelo 011 |
| [005](ADR-005-pseudonimo-na-busca.md) | HMAC na busca pelo componente de pseudônimo do Coletor | Proposto (muda o ADR-006 do Coletor) |
| [006](ADR-006-stack-e-execucao-local.md) | .NET 10, MongoDB e execução 100% local | Proposto |
| [007](ADR-007-mudanca-com-segundo-aprovador.md) | Mudança de configuração por proposta, com segundo aprovador | **Rejeitado** (decisão do usuário: mudança direta e auditada) |
| [008](ADR-008-frases-do-atendimento-no-bff.md) | Frases do Atendimento geradas no BFF, de um catálogo versionado | Proposto |
| [009](ADR-009-gherkin-reqnroll.md) | Cenários Gherkin executados com Reqnroll | Proposto |
| [010](ADR-010-telas-proprias-em-react.md) | Telas próprias em React, no formato do portal interno | Proposto (pedido do usuário) |
| [011](ADR-011-configuracao-unificada-na-engenharia.md) | Configuração unificada na Engenharia: dois perfis | Aceito (pedido do produto) |
| [012](ADR-012-resultado-da-coleta-pelo-coletor.md) | Resultado da coleta pelo Coletor enquanto o PCM não está ligado | Aceito (decisão do usuário) |
| [013](ADR-013-payload-da-ultima-coleta-na-busca.md) | Payload da última coleta na busca do cliente | Aceito (decisão do dono do produto; pede a revisão da RN47 e do ADR-004 do Coletor) |

Modelo: [template](template.md).
