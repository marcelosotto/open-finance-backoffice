# ADR-002: Telas dentro do portal interno da instituição

**Status:** Aceito (decisão do usuário); mudado em parte pelo [ADR-010](ADR-010-telas-proprias-em-react.md): as telas também são construídas por nós em React, no formato do portal
**Data:** 2026-11-23

## Contexto
Os módulos previam um back-office comum com "login único" e os menus MQD, PCM e Coletor, com o guia de front-end ainda a definir. A instituição já tem um portal interno com login, perfis, permissões e menu à esquerda com as telas à direita, construído com o design system corporativo (React) e a biblioteca de componentes corporativa.

## Decisão
- As telas do back-office ficam **dentro do portal interno da instituição**.
- **Não há front-end nem login a desenvolver** neste projeto ([PR02](../00-visao-geral/premissas.md#pr02)).
- Este repositório documenta o que cada perfil vê: telas, campos, textos, wireframes, estados vazios e de erro ([telas](../08-telas/README.md)). O time do portal constrói as telas a partir disso, com o design system corporativo (React) e a biblioteca de componentes corporativa.
- Os perfis `atendimento`, `configuracao` e `engenharia` são cadastrados no portal, que os envia ao BFF em cada pedido. Desde o [ADR-011](ADR-011-configuracao-unificada-na-engenharia.md), são só `atendimento` e `engenharia`.

## Alternativas consideradas
- **Front próprio do back-office (como o do Simulador):** daria liberdade de tela, mas criaria outro login, outro cadastro de perfis e outro front a manter, fora do padrão da empresa.
- **Telas dentro de cada módulo:** quatro fronts, quatro logins e nenhuma tela que junte o cliente para o Atendimento.

## Consequências
- Login, sessão, cadastro de usuários e atribuição de perfis são responsabilidade do portal.
- A qualidade da tela depende do time do portal. Os wireframes e os textos precisam ser precisos, e as frases saem prontas do BFF.
- No ambiente local não há portal: o Swagger UI do BFF com o perfil fixo de teste faz esse papel ([ADR-003](ADR-003-openapi-e-swagger-ui.md)).
- O menu Simulador do portal cobre tudo: bancos, perfis, cenários, massa de dados, consentimentos e receptoras. O back-office próprio do Simulador fica só para o desenvolvimento local ([Q13](../07-gerenciamento/perguntas.md#q13), [RN40a](../01-requisitos/regras-de-negocio.md#rn40a)).
