# ADR-011: Configuração unificada na Engenharia

**Status:** Aceito (pedido do produto)
**Data:** 2026-12-01

## Contexto
O [ADR-004](ADR-004-perfis-e-matriz.md) criou três perfis: Atendimento, Configuração e Engenharia. A Configuração alterava endpoints, instituições, metas, cota, alertas e o Simulador, sem ver dado de cliente; a Engenharia via a mesma configuração, sem alterar. Na prática, os dois perfis tinham telas quase iguais (MQD, PCM, Coletor, Simulador e Configuração), e a diferença entre "vê" e "vê e altera" confundia quem pedia acesso e quem o concedia no portal.

## Decisão
- O back-office passa a ter **dois perfis**: Atendimento (`atendimento`) e Engenharia (`engenharia`).
- Tudo o que a Configuração podia passa a ser da Engenharia: as operações (`x-perfis`), as telas e o `alterar` delas, e a classe de campo `configuracao`.
- O código `configuracao` deixa de ser perfil: no token ou em `X-Perfil-Teste`, é ignorado como qualquer código desconhecido ([RN02](../01-requisitos/regras-de-negocio.md#rn02)). Quem só tinha `configuracao` recebe 403 até o portal lhe dar `engenharia`.
- Continuam com o mesmo nome a **classe** de campo `configuracao`, o **menu** Configuração (T50, T51, T53) e as rotas `/v1/configuracao/...`: só o perfil some.
- Nas escritas, o BFF envia aos módulos `X-Perfil: engenharia` (ou `atendimento`), o mais amplo do usuário.

| Classe | `atendimento` | `engenharia` |
|---|---|---|
| `agregado` | — | Ver |
| `cliente` | Ver | Ver |
| `tecnico` | — | Ver |
| `corpo` | — | Ver |
| `corpo-bruto` | — | Com justificativa |
| `configuracao` | — | Ver, alterar |

## Alternativas consideradas
- **Manter os três perfis e só renomear as telas:** não resolve a confusão; as telas continuariam iguais para dois perfis.
- **Manter `configuracao` como apelido de `engenharia`:** daria à antiga Configuração o dado de cliente e o técnico sem decisão explícita do portal. Ignorar o código obriga a conceder `engenharia` de forma consciente.

## Consequências
- Quem configura a plataforma passa a ver o dado de cliente e o técnico que a Engenharia já via. A separação "quem altera não vê cliente" deixa de existir; a auditoria de toda mudança ([RN36](../01-requisitos/regras-de-negocio.md#rn36)) continua.
- O portal precisa trocar `configuracao` por `engenharia` nos usuários que tinham só a Configuração.
- Os contratos dos módulos ainda aceitam `configuracao` em `X-Perfil`; o BFF só deixa de enviá-lo.
- Muda o [ADR-004](ADR-004-perfis-e-matriz.md) na lista de perfis e na tabela de classes.
