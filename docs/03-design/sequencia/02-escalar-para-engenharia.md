# 02 — Escalar para Engenharia

Casos de uso: [UC04](../../01-requisitos/casos-de-uso/README.md#uc04), [UC05](../../01-requisitos/casos-de-uso/README.md#uc05). Regras: [RN28](../../01-requisitos/regras-de-negocio.md#rn28) a [RN30a](../../01-requisitos/regras-de-negocio.md#rn30a). Sem chamado: o atendente copia o texto e cola no canal que a equipe já usa (mudado em 2026-11-27, decisão do usuário).

```mermaid
sequenceDiagram
  autonumber
  actor B as Bruna (atendimento)
  participant P as Portal
  participant BFF as BFF
  participant DB as MongoDB do BFF
  actor I as Igor (engenharia)

  B->>P: clica em "Escalar para Engenharia" e escreve a observação
  P->>BFF: POST /v1/atendimento/buscas/{buscaId}/escalacoes<br/>{ observacao }
  BFF->>BFF: confere perfil e observação sem documento nem conta (RN29)
  BFF->>DB: já existe caso para esta busca?
  alt já escalado
    DB-->>BFF: caso existente
    BFF-->>P: 200 { codigoDoCaso, textoParaCopiar, jaEscalado: true }
  else novo
    BFF->>DB: cria o caso (copia os pseudônimos, gera o código,<br/>guarda o texto para copiar)
    BFF-->>P: 201 { codigoDoCaso, textoParaCopiar }
  end
  B->>B: copia o texto e cola no canal da equipe
  I->>P: "Abrir caso pelo código": C-1024
  P->>BFF: GET /v1/engenharia/casos/{codigo}
  BFF->>BFF: perfil engenharia? (RN03)
  BFF-->>P: mesmo resultado do Atendimento + campos técnicos
```

<!-- svg: 03-design--sequencia--02-escalar-para-engenharia--1.svg --><sub>🔍 [Abrir o diagrama em tela cheia (SVG, com zoom)](../../diagramas/03-design--sequencia--02-escalar-para-engenharia--1.svg)</sub>

## O que vai no texto para copiar
| Campo | Exemplo | Origem |
|---|---|---|
| Título | "Open Finance · caso C-1024 · 23/11 09:40" | Código do caso e hora |
| Pior banco e produto | "Cartão de crédito no Banco Alfa: amarelo" | [RN19](../../01-requisitos/regras-de-negocio.md#rn19) |
| Resumo | Semáforo de cada banco e produto | [RN19](../../01-requisitos/regras-de-negocio.md#rn19) |
| Linha do tempo | Até 20 frases, do mais novo para o mais antigo | [RN22](../../01-requisitos/regras-de-negocio.md#rn22) |
| Dito ao cliente | O texto "o que dizer" mostrado a Bruna | [RN25](../../01-requisitos/regras-de-negocio.md#rn25) |
| Observação | Texto livre de Bruna, já conferido | [RN29](../../01-requisitos/regras-de-negocio.md#rn29) |
| Quem escalou | Usuário do portal | [RN36](../../01-requisitos/regras-de-negocio.md#rn36) |

**Nunca vai:** CPF, CNPJ, conta, pseudônimo, `consentId`, `fapiInteractionId` ou qualquer identificador técnico ([RN28](../../01-requisitos/regras-de-negocio.md#rn28)).
