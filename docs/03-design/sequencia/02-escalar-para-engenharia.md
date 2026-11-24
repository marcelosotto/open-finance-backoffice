# 02 — Escalar para Engenharia

Casos de uso: [UC04](../../01-requisitos/casos-de-uso/README.md#uc04), [UC05](../../01-requisitos/casos-de-uso/README.md#uc05). Regras: [RN28](../../01-requisitos/regras-de-negocio.md#rn28) a [RN30a](../../01-requisitos/regras-de-negocio.md#rn30a).

```mermaid
sequenceDiagram
  autonumber
  actor B as Bruna (atendimento)
  participant P as Portal interno
  participant BFF as BFF
  participant DB as MongoDB do BFF
  participant W as Worker do BFF
  participant F as Ferramenta de chamados
  actor I as Igor (engenharia)

  B->>P: clica em "Escalar para Engenharia" e escreve a observação
  P->>BFF: POST /v1/atendimento/buscas/{buscaId}/escalacoes<br/>Idempotency-Key + { observacao }
  BFF->>BFF: confere perfil e observação sem documento nem conta (RN29)
  BFF->>DB: já existe chamado aberto para esta busca?
  alt já escalado
    DB-->>BFF: chamado existente
    BFF-->>P: 200 { chamado, jaEscalado: true }
  else novo
    BFF->>DB: transação: cria o caso (copia os pseudônimos),<br/>o chamado PENDENTE_DE_ENVIO e o item na caixa de saída
    BFF-->>P: 202 { chamado: PENDENTE_DE_ENVIO, casoId }
    W->>DB: pega o item da caixa de saída
    W->>F: abre o chamado: título, semáforo, frases,<br/>texto dito ao cliente, observação, link do caso
    alt aceito
      F-->>W: número do chamado
      W->>DB: chamado ABERTO com o número
    else ferramenta fora do ar
      W->>DB: agenda nova tentativa (até 24 h)
    end
  end
  P->>BFF: GET /v1/atendimento/chamados
  BFF-->>P: situação e número
  I->>P: abre o link do caso no chamado
  P->>BFF: GET /v1/engenharia/casos/{casoId}
  BFF->>BFF: perfil engenharia? (RN03)
  BFF-->>P: mesmo resultado do Atendimento + campos técnicos
```

<!-- svg: 03-design--sequencia--02-escalar-para-engenharia--1.svg --><sub>🔍 [Abrir o diagrama em tela cheia (SVG, com zoom)](../../diagramas/03-design--sequencia--02-escalar-para-engenharia--1.svg)</sub>

## O que vai no chamado
| Campo | Exemplo | Origem |
|---|---|---|
| Título | "Open Finance: Cartão de crédito no Banco Alfa (amarelo)" | Pior banco × produto |
| Resumo | Semáforo de cada banco e produto | [RN19](../../01-requisitos/regras-de-negocio.md#rn19) |
| Linha do tempo | Até 20 frases, do mais novo para o mais antigo | [RN22](../../01-requisitos/regras-de-negocio.md#rn22) |
| Dito ao cliente | O texto "o que dizer" mostrado a Bruna | [RN25](../../01-requisitos/regras-de-negocio.md#rn25) |
| Observação | Texto livre de Bruna, já conferido | [RN29](../../01-requisitos/regras-de-negocio.md#rn29) |
| Link do caso | Endereço do caso no portal interno | [RN30a](../../01-requisitos/regras-de-negocio.md#rn30a) |
| Quem escalou | Usuário do portal | [RN36](../../01-requisitos/regras-de-negocio.md#rn36) |

**Nunca vai:** CPF, CNPJ, conta, pseudônimo, `consentId`, `fapiInteractionId` ou qualquer identificador técnico ([RN28](../../01-requisitos/regras-de-negocio.md#rn28)).
