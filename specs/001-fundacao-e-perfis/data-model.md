# Modelo de dados: Fundação e perfis

> **Nota de 01/12/2026:** o perfil Configuração (`configuracao`) foi unificado na Engenharia ([ADR-011](../../docs/05-adr/ADR-011-configuracao-unificada-na-engenharia.md)). Esta spec guarda o texto da época; onde ela diz que a Configuração altera e a Engenharia só vê, hoje a Engenharia vê e altera, e o código `configuracao` é ignorado como perfil desconhecido.

Nada é gravado no MongoDB nesta spec. As entidades vivem em memória, lidas do contrato ou do pedido.

## Perfil (domínio)
- Valores: `atendimento`, `configuracao`, `engenharia`.
- Leitura: sem diferença de maiúscula e sem espaços; desconhecido é ignorado (RN02).

## Usuario (domínio)
| Campo | Tipo | Regra |
|---|---|---|
| Id | texto | `sub` do token ou `X-Usuario-Teste`; obrigatório |
| Nome | texto | `name` do token; no modo local, igual ao id |
| Perfis | conjunto de Perfil | só os reconhecidos; vazio → 403 |

## ClasseDeCampo (domínio)
`agregado`, `cliente`, `tecnico`, `corpo`, `corpo-bruto`, `configuracao`.

`TabelaDeClasses.Liberadas(perfis)` = união das classes de cada perfil (ADR-004, RN02).

## Acao (domínio)
`ver`, `fazer`, `alterar`.

## Operacao (aplicação, lida do contrato)
| Campo | Regra |
|---|---|
| Metodo, Rota | do `paths` |
| OperationId | único |
| Perfis | `x-perfis`; lista vazia = rota de infraestrutura, sem identidade |
| SemCorte | `x-sem-corte: true` |
| EsquemaDaResposta | esquema 2xx `application/json`, ou nenhum |

## NoDeEsquema (aplicação)
Árvore resolvida do esquema: `Classe` (do `x-classe`, a do lado do `$ref` vence a do alvo),
`Propriedades` (nome → NoDeEsquema), `Itens` (para `array`). `oneOf`/`anyOf`/`allOf` juntam as
propriedades das variantes.

## Tela (aplicação, catálogo)
| Campo | Exemplo |
|---|---|
| Codigo | `T01` |
| Nome | `Busca do cliente` |
| Menu | `atendimento` |
| Acoes | `ver` → [`obterBusca`]; `fazer` → [`buscarCliente`] |

## Menu (resposta de `/v1/eu`)
`codigo` (`atendimento`, `mqd`, `pcm`, `coletor`, `simulador`, `configuracao`), `nome` e as
`telas` com `acoes`. Ordem fixa: Atendimento, MQD, PCM, Coletor, Simulador, Configuração.
