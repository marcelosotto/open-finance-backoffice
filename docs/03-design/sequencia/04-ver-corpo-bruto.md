# 04 — Ver corpo bruto

Caso de uso: [UC06](../../01-requisitos/casos-de-uso/README.md#uc06). Regras: [RN43](../../01-requisitos/regras-de-negocio.md#rn43) a [RN45](../../01-requisitos/regras-de-negocio.md#rn45). Pedidos ao Validador MQD: [M-02](../../01-requisitos/apis-necessarias-dos-modulos.md#m-02), [M-05](../../01-requisitos/apis-necessarias-dos-modulos.md#m-05), [M-06](../../01-requisitos/apis-necessarias-dos-modulos.md#m-06).

> **Pendente do jurídico** ([Q03](../../07-gerenciamento/perguntas.md#q03)). Há duas chaves desligadas até a aprovação: `Bff__CorpoBruto__Habilitado=false` no BFF (o passo 8 responde 403) e a chave de implantação do Validador MQD (a chamada do passo 12 responde 403, e o BFF devolve o mesmo 403). A frase é "Ver sem máscara está desligado até a aprovação do jurídico".

```mermaid
sequenceDiagram
  autonumber
  actor I as Igor (engenharia)
  participant P as Portal interno
  participant BFF as BFF
  participant DB as MongoDB do BFF
  participant MQD as Validador MQD

  I->>P: abre "Corpo da resposta" no detalhe da chamada
  P->>BFF: GET /v1/engenharia/chamadas/{fapiInteractionId}/corpo
  BFF->>MQD: GET /api/v1/respostas/{fapiInteractionId}/corpo
  MQD-->>BFF: corpo mascarado (ou 410 depois de 7 dias)
  BFF-->>P: corpo mascarado, disponivelAte
  I->>P: "Ver sem máscara": motivo + código do caso ou incidente
  P->>BFF: POST /v1/engenharia/chamadas/{fapiInteractionId}/acessos-ao-corpo-bruto<br/>{ motivo, referencia }
  BFF->>BFF: acesso ligado? perfil engenharia? motivo ≥ 30 caracteres?<br/>referência informada? chamada com menos de 7 dias? (RN44)
  BFF->>DB: grava a justificativa e o acesso (vale 15 min, só Igor, só este fapiInteractionId)
  BFF-->>P: 201 { acessoId, expiraEm }
  P->>BFF: GET /v1/engenharia/acessos-ao-corpo-bruto/{acessoId}/corpo
  BFF->>DB: acesso válido, do mesmo usuário e não vencido?
  BFF->>MQD: POST /api/v1/respostas/{fapiInteractionId}/corpo-bruto<br/>X-Perfil: engenharia, X-Usuario: igor, X-Motivo<br/>{ acessoId, justificativa, chamado: referencia }
  MQD->>MQD: lê do log pela posição gravada (M-02) e registra o acesso no histórico
  MQD-->>BFF: corpo bruto (Cache-Control: no-store)
  BFF->>DB: registra a leitura (quem, quando, acessoId), sem o corpo
  BFF-->>P: corpo bruto, Cache-Control: no-store (RN45)
  P-->>I: corpo com a faixa "Corpo bruto: dado pessoal. Acesso registrado"
```

<!-- svg: 03-design--sequencia--04-ver-corpo-bruto--1.svg --><sub>🔍 [Abrir o diagrama em tela cheia (SVG, com zoom)](../../diagramas/03-design--sequencia--04-ver-corpo-bruto--1.svg)</sub>

## Recusas
| Condição | Resposta | Frase |
|---|---|---|
| Acesso desligado | 403 | "Ver sem máscara está desligado até a aprovação do jurídico." |
| Motivo curto | 422 | "Escreva um motivo com pelo menos 30 caracteres." |
| Sem código do caso nem incidente | 422 | "Informe o código do caso ou o número do incidente." |
| Chamada com 7 dias ou mais | 410 | "O corpo desta resposta não está mais disponível." |
| Acesso vencido ou de outro usuário | 410 ou 403 | "Seu acesso venceu. Registre um novo motivo." |
