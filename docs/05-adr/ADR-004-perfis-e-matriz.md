# ADR-004: Três perfis e matriz aplicada no BFF, por rota e por campo

**Status:** Proposto; os perfis e a tabela de classes foram mudados pelo [ADR-011](ADR-011-configuracao-unificada-na-engenharia.md) (dois perfis: a Configuração foi unificada na Engenharia)
**Data:** 2026-11-23

## Contexto
Os perfis foram decididos: Atendimento (N1), Configuração e Engenharia, com os códigos `atendimento`, `configuracao` e `engenharia`. A Engenharia vê tudo do Atendimento e mais o técnico. A Configuração é separada: altera e não vê dado de cliente. A Engenharia vê a configuração, sem alterar. O portal já tem perfis e permissões, mas não conhece o dado dos módulos.

## Decisão
- O portal autentica e envia ao BFF a identidade e os perfis num **token assinado** ([RN01](../01-requisitos/regras-de-negocio.md#rn01)). O formato depende do portal ([Q02](../07-gerenciamento/perguntas.md#q02)).
- O BFF aplica a [matriz](../01-requisitos/matriz-de-permissoes.md) em dois níveis ([RN03](../01-requisitos/regras-de-negocio.md#rn03)):
  - **rota:** `x-perfis` no OpenAPI; fora da lista, 403;
  - **campo:** `x-classe` no OpenAPI; o BFF corta da resposta o que o perfil não vê, mesmo que a tela não mostre.
- `GET /v1/eu` devolve os menus e as ações liberados, e o portal monta o menu com eles ([RN04](../01-requisitos/regras-de-negocio.md#rn04)).
- Perfis combinados recebem a **união** das permissões, em rota e em campo ([RN02](../01-requisitos/regras-de-negocio.md#rn02), decisão do usuário em [Q05](../07-gerenciamento/perguntas.md#q05)).
- No ambiente local, o perfil vem dos cabeçalhos `X-Perfil-Teste` e `X-Usuario-Teste`; fora dele, esses cabeçalhos são recusados ([RN05](../01-requisitos/regras-de-negocio.md#rn05)).

| Classe | `atendimento` | `configuracao` | `engenharia` |
|---|---|---|---|
| `agregado` | — | Ver | Ver |
| `cliente` | Ver | — | Ver |
| `tecnico` | — | — | Ver |
| `corpo` | — | — | Ver |
| `corpo-bruto` | — | — | Com justificativa |
| `configuracao` | — | Ver, alterar | Ver |

## Alternativas consideradas
- **Matriz só no portal (esconder a tela):** o dado continuaria indo na resposta e ficaria visível nas ferramentas do navegador.
- **Matriz em cada módulo:** quatro implementações da mesma tabela, e a resposta juntada da busca ainda precisaria de corte no BFF.
- **Perfis hierárquicos (Engenharia herda de Configuração):** contradiz a decisão: a Engenharia vê a configuração, mas não altera.

## Consequências
- O corte por campo é testado por perfil em todo contrato ([RNF03](../01-requisitos/requisitos.md#rnf03)).
- Criar um perfil novo é mudar o contrato e a matriz, com ADR.
- O portal precisa enviar os perfis no token e não pode decidir permissão sozinho.
