# Telas no portal interno

As telas do back-office ficam **dentro do portal interno da instituição**, que já tem login, perfis, permissões e o menu à esquerda com as telas à direita ([ADR-002](../05-adr/ADR-002-telas-no-portal-interno.md)). Aqui está **o que cada perfil vê**: telas, campos, textos, wireframes, estados vazios e de erro. O time do portal constrói com o design system corporativo (React) e a biblioteca de componentes corporativa. Os dados vêm só do BFF ([contrato](../../openapi/bff.yaml)).

Relacionados: [matriz de permissões](../01-requisitos/matriz-de-permissoes.md) · [regras de negócio](../01-requisitos/regras-de-negocio.md) · [catálogo de frases](catalogo-de-frases.md) · [estados comuns](estados-comuns.md)

## Menu à esquerda, por perfil
```
 Atendimento            Configuração           Engenharia
 ┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
 │ Atendimento     │    │ MQD             │    │ Atendimento     │
 │  · Buscar       │    │  · Prévia IQD   │    │  · Buscar       │
 │                 │    │  · Conformidade │    │  · Abrir caso   │
 │                 │    │  · Configuração │    │ MQD (tudo)      │
 │                 │    │ PCM             │    │ PCM (tudo)      │
 │                 │    │  · Visão geral  │    │ Coletor (tudo)  │
 │                 │    │  · Prazo de hoje│    │ Simulador (ver) │
 │                 │    │  · Regras/metas │    │ Configuração    │
 │                 │    │ Coletor         │    │  (só ver)       │
 │                 │    │  · Saúde        │    │                 │
 │                 │    │  · Configuração │    │                 │
 │                 │    │  · Instituições │    │                 │
 │                 │    │ Simulador       │    │                 │
 │                 │    │  · Bancos       │    │                 │
 │                 │    │  · Massa        │    │                 │
 │                 │    │  · Cenários     │    │                 │
 │                 │    │  · Perfis       │    │                 │
 │                 │    │  · Receptoras   │    │                 │
 │                 │    │ Configuração    │    │                 │
 │                 │    │  · Alertas      │    │                 │
 │                 │    │  · Semáforo     │    │                 │
 │                 │    │  · Auditoria    │    │                 │
 └─────────────────┘    └─────────────────┘    └─────────────────┘
```
Acima de tudo, para os três perfis, fica **Situação da plataforma** ([T00](situacao-da-plataforma.md#t00)), a tela de entrada. O portal monta este menu a partir de `GET /v1/eu` ([RN04](../01-requisitos/regras-de-negocio.md#rn04)). Quem tem mais de um perfil vê a união dos menus ([RN02](../01-requisitos/regras-de-negocio.md#rn02)). O menu Simulador só aparece onde o Simulador existe ([RN40](../01-requisitos/regras-de-negocio.md#rn40)).

## Índice das telas
| ID | Tela | Perfis | Documento |
|---|---|---|---|
| T00 | Situação da plataforma: a primeira tela de todos, com cada módulo de pé ou não, em frase | Atendimento, Engenharia, Configuração | [situacao-da-plataforma.md](situacao-da-plataforma.md) |
| T01–T03 | Busca, resultado do cliente e escalar (a T04 "Meus chamados" saiu: sem chamado) | Atendimento, Engenharia | [atendimento.md](atendimento.md) |
| T05–T09 | Caso, chamadas da busca, detalhe da chamada, corpo mascarado e bruto | Engenharia | [engenharia.md](engenharia.md) |
| T10–T16, T20–T24, T26, T30, T31, T34 | Menus MQD, PCM e Coletor (leitura e operação) | Engenharia; painéis agregados também Configuração | [menus-dos-modulos.md](menus-dos-modulos.md) |
| T17, T25, T32, T33, T40–T45, T50, T51, T53 | Configuração dos módulos, Simulador (bancos, perfis, cenários, massa, consentimentos e receptoras), alertas, semáforo e auditoria | Configuração; Engenharia só vê | [configuracao.md](configuracao.md) |

## Regras de tela que valem para todas
- No topo, duas ou três linhas dizem para que a tela serve ([RN51](../01-requisitos/regras-de-negocio.md#rn51)).
- Logo abaixo, o botão "Sobre esta tela", fechado por padrão, abre a explicação: para que serve, quando usar, quem vê e altera, como usar e o que cada termo significa. O [protótipo navegável](../../prototipo/index.html) traz o texto de cada tela e o "Guia das telas", em Ajuda.
- Telas de configuração abrem em leitura, com o botão "Editar"; telas de cadastro têm lista, "+ Novo", ações por linha e painel lateral ([padrões](configuracao.md#padrao-de-cadastro)).
- Todo número estimado leva a etiqueta "estimativa", e todo resultado de janela aberta, "provisório".
- O semáforo nunca depende só da cor: tem ícone e palavra ("Tudo certo", "Atenção", "Problema", "Sem informação") ([RNF10](../01-requisitos/requisitos.md#rnf10)).
- Data e hora no horário de Brasília nas telas do Atendimento; nas telas técnicas, UTC com a indicação "UTC".
- Os estados de carregando, vazio, erro, sem permissão e módulo indisponível seguem [estados comuns](estados-comuns.md).
- Nenhuma tela tem campo que aceite certificado, segredo ou documento em claro, além da busca do Atendimento.
