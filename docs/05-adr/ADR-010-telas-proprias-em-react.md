# ADR-010: Telas próprias em React, no formato do portal interno

**Status:** Proposto (pedido do usuário)
**Data:** 2026-11-27
**Muda:** [ADR-002](ADR-002-telas-no-portal-interno.md), em parte

## Contexto
O [ADR-002](ADR-002-telas-no-portal-interno.md) deixou as telas para o time do portal interno, e este projeto só descreveria o que cada perfil vê. Sem tela de verdade, ninguém consegue ver a plataforma funcionando: o atendente não vê se a coleta está de pé, e a engenharia não vê o Simulador mudar de comportamento quando a configuração muda. A descrição em texto e o protótipo estático não mostram dado real.

## Decisão
- Construímos as telas num repositório próprio, `open-finance-portal`, em **React com TypeScript**.
- O visual segue o do portal interno: menu escuro à esquerda, que abre e fecha; barra clara no topo, com o nome do produto; menu superior; conteúdo em fundo claro. Os componentes são próprios e genéricos, sem o nome nem o pacote do design system corporativo. Quando as telas forem para o portal, o time do portal troca os componentes pelos oficiais; as telas, os textos e as chamadas ao BFF continuam os mesmos.
- O portal próprio **só fala com o BFF** ([PR03](../00-visao-geral/premissas.md#pr03)). Nenhuma tela chama um módulo direto.
- No local não há login: um seletor no topo escolhe o perfil (Atendimento, Engenharia, Configuração), e o portal manda o perfil fixo de teste ao BFF ([execução local](../02-arquitetura/execucao-local.md#perfil-fixo-de-teste)).
- Os perfis, a matriz, as frases e as regras de tela continuam as deste repositório ([matriz](../01-requisitos/matriz-de-permissoes.md), [telas](../08-telas/README.md)). O portal próprio só desenha o que o BFF devolve.
- O destino final continua o portal interno: login, sessão e cadastro de usuários seguem com ele.

## Alternativas consideradas
- **Manter só a descrição e o protótipo estático:** não mostra dado real nem o efeito de uma mudança.
- **Usar o front próprio do Simulador:** cobre só o Simulador e não segue os perfis.
- **Construir direto dentro do portal interno:** depende de outro time e do acesso ao design system corporativo, que este projeto não tem.

## Consequências
- Um repositório a mais para manter, com testes de componente e de ponta a ponta contra o BFF.
- O `docker compose` do back-office ganha o serviço `portal`.
- O BFF passa a ter um cliente real desde a primeira spec, e o contrato [bff.yaml](../../openapi/bff.yaml) é testado por ele.
- A passagem para o portal interno exige trocar os componentes, mas não as telas nem o BFF.
