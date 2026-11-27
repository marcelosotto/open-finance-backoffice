# Telas do Atendimento

Perfis: `atendimento` e `engenharia` ([matriz](../01-requisitos/matriz-de-permissoes.md#menu-atendimento)). Nada técnico: sem JSON, sem status HTTP, sem nome de campo, sem identificador técnico ([PR06](../00-visao-geral/premissas.md#pr06)). Casos de uso: [UC02](../01-requisitos/casos-de-uso/README.md#uc02) a [UC04](../01-requisitos/casos-de-uso/README.md#uc04).

## <a id="t01"></a>T01 — Busca do cliente
**Para que serve (topo):** "Busque o cliente para ver o que aconteceu com o compartilhamento de dados com outros bancos. Use um dado por vez."

```
┌──────────────────────────────────────────────────────────────────────┐
│ Atendimento › Buscar cliente                                         │
│ Busque o cliente para ver o que aconteceu com o compartilhamento     │
│ de dados com outros bancos. Use um dado por vez.                     │
│                                                                      │
│  Buscar por:  (•) CPF ou CNPJ  ( ) Autorização  ( ) Protocolo  ( ) Conta │
│                                                                      │
│  CPF ou CNPJ  [ 123.456.789-09                ]                      │
│                                                                      │
│  Período      [ Últimos 30 dias  ▼ ]                                 │
│                                                                      │
│                                              [  Buscar  ]            │
│                                                                      │
│  ⓘ O número não fica guardado. Usamos uma versão protegida dele.     │
└──────────────────────────────────────────────────────────────────────┘
```

| Campo | Regra | Texto de erro |
|---|---|---|
| CPF ou CNPJ | Máscara automática; dígito conferido ([RN10](../01-requisitos/regras-de-negocio.md#rn10)) | "Confira o número digitado" |
| Autorização | Rótulo da tela para o `consentId` | "Confira o código da autorização" |
| Protocolo | Rótulo da tela para o `fapiInteractionId` | "Confira o protocolo. Ele tem 36 caracteres, com letras, números e hífens" |
| Conta | Banco (lista do cadastro de participantes), agência, número e dígito | "Confira a agência e a conta" |
| Período | Últimos 7, 30 (padrão) ou 90 dias ([RN11](../01-requisitos/regras-de-negocio.md#rn11)) | — |

**Comportamento:** o botão "Buscar" fica desligado até o critério ser válido. O campo de documento é do tipo senha para leitores de tela ("número protegido"), sem autocompletar do navegador. Depois da busca, o campo é limpo.

## <a id="t02"></a>T02 — Resultado do cliente
**Para que serve (topo):** "Veja como está cada banco e o que dizer ao cliente. Se não resolver, escale para a Engenharia."

```
┌──────────────────────────────────────────────────────────────────────────────┐
│ Atendimento › Cliente ***.456.789-**                     últimos 30 dias      │
│ Veja como está cada banco e o que dizer ao cliente.                          │
│                                                                              │
│  Situação geral:  ! Atenção                                                  │
│                                                                              │
│  DADOS QUE O CLIENTE TROUXE DE OUTROS BANCOS                                 │
│  ┌────────────────────────────────────────────────────────────────────────┐  │
│  │ Banco Alfa                                            ! Atenção        │  │
│  │   ✓ Conta               Tudo certo                                     │  │
│  │   ! Cartão de crédito   O Banco Alfa pediu para esperarmos um pouco    │  │
│  ├────────────────────────────────────────────────────────────────────────┤  │
│  │ Banco Beta                                            ✕ Problema       │  │
│  │   ✕ Conta               A autorização foi cancelada pelo cliente       │  │
│  └────────────────────────────────────────────────────────────────────────┘  │
│                                                                              │
│  DADOS QUE O CLIENTE LEVOU PARA OUTROS BANCOS                                │
│  ┌────────────────────────────────────────────────────────────────────────┐  │
│  │ Banco Gama                                            ✓ Tudo certo     │  │
│  │   ✓ Conta               Tudo certo                                     │  │
│  └────────────────────────────────────────────────────────────────────────┘  │
│                                                                              │
│  ┌ O QUE DIZER AO CLIENTE ───────────────────────────────────────── [Copiar]┐ │
│  │ O Banco Alfa está recebendo muitos pedidos e pediu um tempo. Os dados   │ │
│  │ de Cartão de crédito devem aparecer nas próximas horas, sem o cliente   │ │
│  │ precisar fazer nada. Vimos também algo em mais 1 banco.                 │ │
│  └─────────────────────────────────────────────────────────────────────────┘ │
│                                                                              │
│  O QUE ACONTECEU                                                             │
│   ! Ontem às 10:15, o Banco Alfa pediu para esperarmos um pouco, porque      │
│     recebeu pedidos demais ao mesmo tempo.                                   │
│   ✕ 21/11 às 18:40, o cliente cancelou a autorização de compartilhamento     │
│     dos dados com o Banco Beta.                                              │
│   ✓ 21/11, buscamos os dados de Conta no Banco Alfa 12 vezes e deu tudo      │
│     certo.                                                                   │
│   ✓ 20/11 às 14:02, o cliente autorizou o compartilhamento dos dados de      │
│     Cartão de crédito do Banco Alfa.                                         │
│                                                             [ Ver mais ]     │
│                                                                              │
│                           [ Nova busca ]   [ Escalar para Engenharia ]       │
└──────────────────────────────────────────────────────────────────────────────┘
```

| Bloco | Conteúdo | Regras |
|---|---|---|
| Cabeçalho | Critério mascarado e período | [RN13](../01-requisitos/regras-de-negocio.md#rn13) |
| Situação geral | Pior cor do caso; "Tudo certo, com informação faltando" quando há cinza | [RN19](../01-requisitos/regras-de-negocio.md#rn19) |
| Duas seções | "Trouxe de outros bancos" (`CLIENT`) e "Levou para outros bancos" (`SERVER`); uma seção sem dados não aparece | [RN18](../01-requisitos/regras-de-negocio.md#rn18) |
| Banco × produto | Ícone, palavra e a frase curta do motivo (a frase do pior fato, sem `{quando}`) | [RN19](../01-requisitos/regras-de-negocio.md#rn19), [RN22](../01-requisitos/regras-de-negocio.md#rn22) |
| O que dizer | Texto `OD-nn` com botão "Copiar" | [RN25](../01-requisitos/regras-de-negocio.md#rn25) |
| O que aconteceu | Até 50 frases, do mais novo para o mais antigo; "Ver mais" | [RN23](../01-requisitos/regras-de-negocio.md#rn23) |
| Botões | "Nova busca" e "Escalar para Engenharia" | [RN28](../01-requisitos/regras-de-negocio.md#rn28) |

**Estados:**
- **Nada encontrado:** "Não encontramos nada do Open Finance para este cliente nos últimos 30 dias." + texto OD-10 + botão "Buscar por outro dado".
- **Parcial:** faixa amarela "Parte das informações está indisponível agora. O que aparece abaixo pode estar incompleto." Itens afetados em cinza ([RN14](../01-requisitos/regras-de-negocio.md#rn14)).
- **Busca vencida:** "Esta busca venceu. Faça a busca de novo."

## <a id="t03"></a>T03 — Escalar para Engenharia
Janela sobre o resultado.

```
┌──────────────────────────────────────────────────────────────┐
│ Escalar para Engenharia                                      │
│ A Engenharia recebe o resumo deste caso e o que foi dito ao  │
│ cliente. Não escreva documento nem conta.                    │
│                                                              │
│ Observação (opcional, até 1.000 caracteres)                  │
│ ┌──────────────────────────────────────────────────────────┐ │
│ │ Cliente ligou duas vezes hoje.                           │ │
│ └──────────────────────────────────────────────────────────┘ │
│                                                              │
│                         [ Cancelar ]  [ Escalar ]            │
└──────────────────────────────────────────────────────────────┘
```

| Resultado | Texto |
|---|---|
| Escalado | "Caso {código} guardado. Copie o texto abaixo e cole no canal da equipe." + o texto pronto e o botão "Copiar" |
| Já escalado | "Este caso já foi escalado em {data}." + o mesmo código e o mesmo texto |
| Observação com documento | "Não escreva documento nem conta na observação" (embaixo do campo) |

O texto pronto tem o pior banco e produto, o semáforo, as frases, o que foi dito ao cliente, a observação, a hora e o código do caso. Não abre chamado ([RN28](../01-requisitos/regras-de-negocio.md#rn28)).

```
┌──────────────────────────────────────────────────────────────┐
│ Caso C-1024 guardado                                         │
│ Copie o texto abaixo e cole no canal da equipe.              │
│ ┌──────────────────────────────────────────────────────────┐ │
│ │ Open Finance · caso C-1024 · 23/11 09:40                  │ │
│ │ Cartão de crédito no Banco Alfa: amarelo.                 │ │
│ │ Ontem, o Banco Alfa pediu para esperarmos um pouco.       │ │
│ │ Dito ao cliente: os dados devem aparecer em algumas horas.│ │
│ │ Observação: Cliente ligou duas vezes hoje.                │ │
│ └──────────────────────────────────────────────────────────┘ │
│                                   [ Fechar ]  [ Copiar ]     │
└──────────────────────────────────────────────────────────────┘
```

Regras: [RN28](../01-requisitos/regras-de-negocio.md#rn28) a [RN30a](../01-requisitos/regras-de-negocio.md#rn30a).

## <a id="t04"></a>T04 — Meus chamados (removida)
**Removida em 2026-11-27** (sem chamado, decisão do usuário). Não há lista nem andamento de casos escalados.
