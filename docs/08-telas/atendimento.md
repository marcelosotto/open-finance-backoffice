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
│  ┌ Situação geral ─┐ ┌ Bancos ─────────┐ ┌ Dados atualizados até ─┐          │
│  │ ! Atenção       │ │ 2 trouxe, 1 levou│ │ 20/11/2026             │          │
│  └─────────────────┘ └─────────────────┘ └────────────────────────┘          │
│                                                                              │
│  DADOS QUE O CLIENTE TROUXE DE OUTROS BANCOS                                 │
│  ┌ Banco Alfa ───────────────────────────────────────────── ! Atenção ────┐  │
│  │ Produto            Última coleta    Dados até    Situação              │  │
│  │ Conta              Hoje às 07:00    23/11/2026   Em dia                │  │
│  │ Cartão de crédito  Hoje às 08:00    20/11/2026   Falhou 3 vezes seguidas│  │
│  │   O Banco Alfa estava com problema e não entregou os dados de Cartão   │  │
│  │   de crédito. Já são 3 falhas seguidas. A próxima tentativa é hoje às  │  │
│  │   09:30.                                                               │  │
│  │ Câmbio             —                —            Sem coleta            │  │
│  │ Investimentos      —                —            Sem coleta            │  │
│  └────────────────────────────────────────────────────────────────────────┘  │
│  ┌ Banco Beta ──────────────────────────────────────────── ✕ Problema ────┐  │
│  │ Conta              —                —            Com problema          │  │
│  │   A autorização com o Banco Beta foi cancelada pelo cliente.           │  │
│  └────────────────────────────────────────────────────────────────────────┘  │
│                                                                              │
│  DADOS QUE O CLIENTE LEVOU PARA OUTROS BANCOS                                │
│  ┌ Banco Gama ──────────────────────────────────────────── ✓ Tudo certo ──┐  │
│  │ Produto            Situação                                            │  │
│  │ Conta              Em dia                                              │  │
│  └────────────────────────────────────────────────────────────────────────┘  │
│                                                                              │
│  ┌ O QUE DIZER AO CLIENTE ───────────────────────────────────────── [Copiar]┐ │
│  │ A autorização para trazer os dados do Banco Beta não está mais valendo. │ │
│  │ Para voltar a ver esses dados, o cliente precisa fazer um novo          │ │
│  │ compartilhamento pelo app. Vimos também algo em mais 1 banco.           │ │
│  └─────────────────────────────────────────────────────────────────────────┘ │
│                                                                              │
│  O QUE ACONTECEU                                                             │
│   ! Hoje às 08:00, o Banco Alfa estava com problema e não entregou os dados  │
│     de Cartão de crédito. Já são 3 falhas seguidas. A próxima tentativa é    │
│     hoje às 09:30.                                                           │
│   ✕ 21/11 às 18:40, o cliente cancelou a autorização de compartilhamento     │
│     dos dados com o Banco Beta.                                              │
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
| Resumo | Três cartões: a situação geral, quantos bancos em cada seção e a menor data "Dados até" entre os produtos coletados | [RN19](../01-requisitos/regras-de-negocio.md#rn19) |
| Banco | Um bloco por banco, com a cor do banco no título e uma tabela dos produtos | [RN19](../01-requisitos/regras-de-negocio.md#rn19) |
| Tabela do banco | "Trouxe": Produto, Última coleta, Dados até e Situação. "Levou": Produto e Situação. A situação curta vem do BFF (`situacao`, [catálogo](catalogo-de-frases.md#situacao-curta)); a última coleta e os dados até vêm do resumo das coletas do produto (`coleta`), com "—" quando o Coletor não busca o produto. A cor só aparece no produto que não está verde | [RN19](../01-requisitos/regras-de-negocio.md#rn19), [RN24](../01-requisitos/regras-de-negocio.md#rn24) |
| Frase do problema | Só no produto que não está verde: a frase do motivo (o pior fato, sem `{quando}`), numa linha abaixo do produto. No verde, a tabela já diz tudo | [RN22](../01-requisitos/regras-de-negocio.md#rn22) |
| Sem coleta | O produto verde só autorizado, que o Coletor não busca (FR-02 e `coleta` nula), fica na tabela depois dos coletados, com "—" na última coleta e nos dados até e a situação "Sem coleta" em cinza, sem a cor do verde. O selo do banco avalia só os outros produtos; com todos sem coleta, o selo diz "Sem coleta" no lugar de "Tudo certo" | [RN19](../01-requisitos/regras-de-negocio.md#rn19) |
| Detalhe do recurso | Clicar no produto abre os recursos dele (`recursos`: o `resourceId`, o tipo e o status) e, em cada recurso, os fluxos com o nome, a última coleta, se deu certo e os dados até. O fluxo com `temPayload` abre o payload da última coleta (`GET /v1/atendimento/buscas/{buscaId}/registros?fluxoId=`), com a quantidade guardada (`total`) e a mostrada (`mostrados`), um registro por item, como veio do banco | [RN25a](../01-requisitos/regras-de-negocio.md#rn25a), [ADR-013](../05-adr/ADR-013-payload-da-ultima-coleta-na-busca.md) |
| O que dizer | Texto `OD-nn` com botão "Copiar" | [RN25](../01-requisitos/regras-de-negocio.md#rn25) |
| O que aconteceu | Até 50 frases, do mais novo para o mais antigo; "Ver mais" | [RN23](../01-requisitos/regras-de-negocio.md#rn23) |
| Botões | "Nova busca" e "Escalar para Engenharia" | [RN28](../01-requisitos/regras-de-negocio.md#rn28) |

**De onde vem cada frase ([catálogo](catalogo-de-frases.md#fontes)):**

| Fonte | O que mostra no banco × produto e em "O que aconteceu" |
|---|---|
| Coletor: consentimento | A autorização e os recursos: FR-01 a FR-10 |
| Coletor: estado do fluxo | Coleta parada ou atrasada: FR-08, FR-24, FR-25, FR-27 |
| Coletor: resultado da coleta | A última coleta de cada fluxo: quando foi, se deu certo, o erro, as falhas seguidas, a próxima tentativa e até quando os dados estão atualizados (FR-28, FR-29 e as frases de erro FR-08 a FR-21). Vem do Coletor enquanto o PCM não está ligado ([ADR-012](../05-adr/ADR-012-resultado-da-coleta-pelo-coletor.md)) |
| Validador PCM | Cada chamada medida: FR-11 a FR-22 e FR-40 a FR-43. A falha que o Coletor também trouxe no mesmo dia aparece uma vez só |
| Validador MQD | Dados com erro: FR-23 e FR-44 |

O resumo das coletas junta os fluxos do produto: a coleta mais recente, a menor data coberta, se todas deram certo, a maior sequência de falhas e a próxima tentativa mais cedo de um fluxo que falhou (sem tentativa na quarentena). Ele não muda a cor, que segue as frases.

Exemplo da frase da última coleta, no Banco Timeout: "✓ Conta — Buscamos as transações de Conta no Banco Timeout e deu tudo certo. Os dados estão atualizados até 01/12/2026." Com falha: "! Cartão de crédito — O Banco Beta estava com problema e não entregou os dados de Cartão de crédito. Já são 3 falhas seguidas. A próxima tentativa é hoje às 09:30."

O PCM e o MQD só entram na busca pelo que já mostravam. A base de transações do Coletor entra só no detalhe do recurso, pelo payload da última coleta de um fluxo da busca ([ADR-013](../05-adr/ADR-013-payload-da-ultima-coleta-na-busca.md)).

**Estados:**
- **Nada encontrado:** "Não encontramos nada do Open Finance para este cliente nos últimos 30 dias." + texto OD-10 + botão "Buscar por outro dado".
- **Parcial:** faixa amarela "Parte das informações está indisponível agora. O que aparece abaixo pode estar incompleto." Itens afetados em cinza ([RN14](../01-requisitos/regras-de-negocio.md#rn14)).
- **Busca vencida:** "Esta busca venceu. Faça a busca de novo."
- **Payload indisponível neste ambiente:** "O dado bruto não está disponível neste ambiente." (base de transações do Coletor desligada; em produção, até o jurídico responder a Q12 do Coletor). O resto do resultado continua na tela.
- **Fluxo sem registros:** o fluxo que não é de lista (saldos, limites, dados) vem com `temPayload` falso e não abre o payload; um fluxo de lista sem coleta guardada mostra a lista vazia.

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
