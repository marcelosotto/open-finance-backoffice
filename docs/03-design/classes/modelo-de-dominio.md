# Modelo de domínio

Relacionados: [C4 — Código](../../02-arquitetura/c4/C4-codigo.md) (diagrama de classes e estados) · [modelo de dados](../../04-dados/modelo-de-dados.md) · [glossário](../../01-requisitos/glossario.md)

O domínio do BFF é pequeno: o dado de Open Finance pertence aos módulos. O BFF é dono só do que está abaixo.

## Agregados e invariantes
| Agregado | O que guarda | Invariantes | Regras |
|---|---|---|---|
| **Usuário** | Identidade e perfis vindos do portal, só durante o pedido | Nunca é gravado como cadastro: o portal é a fonte | [RN01](../../01-requisitos/regras-de-negocio.md#rn01), [RN02](../../01-requisitos/regras-de-negocio.md#rn02) |
| **Busca** | Critério mascarado, pseudônimos ou identificador, quem buscou | Nunca tem o valor em claro. Vence em 24 h | [RN13](../../01-requisitos/regras-de-negocio.md#rn13), [RN15](../../01-requisitos/regras-de-negocio.md#rn15) |
| **Resultado do cliente** | Semáforo, linha do tempo, "o que dizer", avisos | Calculado a cada leitura a partir dos módulos; não é gravado. A cor nunca é verde com módulo faltando | [RN14](../../01-requisitos/regras-de-negocio.md#rn14), [RN19](../../01-requisitos/regras-de-negocio.md#rn19) |
| **Caso** | Cópia dos pseudônimos da busca escalada, quem escalou | Abre só para a Engenharia | [RN30a](../../01-requisitos/regras-de-negocio.md#rn30a) |
| **Chamado** | Situação, número na ferramenta, tentativas | Um aberto por caso. Texto sem dado do cliente | [RN28](../../01-requisitos/regras-de-negocio.md#rn28) a [RN30](../../01-requisitos/regras-de-negocio.md#rn30) |
| **Proposta** | Item, versão base, antes, depois, motivo, quem propôs, decisões | Quem aprova é outra pessoa. Só é aplicada sobre a mesma versão base. Vence em 7 dias | [RN33](../../01-requisitos/regras-de-negocio.md#rn33), [RN34](../../01-requisitos/regras-de-negocio.md#rn34) |
| **Registro de auditoria** | Mudança aplicada ou recusada | Só inserção | [RN36](../../01-requisitos/regras-de-negocio.md#rn36) |
| **Registro de acesso** | Busca, abertura de caso e leitura de corpo bruto | Só inserção. Sem valor em claro | [RN16](../../01-requisitos/regras-de-negocio.md#rn16) |
| **Acesso ao corpo bruto** | Justificativa, usuário, `fapiInteractionId`, validade | Um usuário, uma chamada, 15 minutos, chamada com menos de 7 dias | [RN44](../../01-requisitos/regras-de-negocio.md#rn44) |

## Catálogos versionados (código, não banco)
| Catálogo | Conteúdo | Quem muda |
|---|---|---|
| Itens de configuração | Chave, módulo dono, rota no módulo, se pede segundo aprovador, limites conferidos pelo BFF | Engenharia, por mudança de código ([RN32](../../01-requisitos/regras-de-negocio.md#rn32)) |
| Frases | Código `FR-nn`, fato de origem, texto e versão | Engenharia, por mudança de código com revisão ([RN27](../../01-requisitos/regras-de-negocio.md#rn27), [catálogo](../../08-telas/catalogo-de-frases.md)) |
| Produtos | Família da API → nome simples | Engenharia ([produtos](../../01-requisitos/regras-de-negocio.md#produtos)) |
| Matriz | Rota → perfis; campo → classe | Gerada do `x-perfis` e do `x-classe` do OpenAPI ([ADR-004](../../05-adr/ADR-004-perfis-e-matriz.md)) |
