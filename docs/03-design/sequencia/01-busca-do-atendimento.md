# 01 — Busca do Atendimento

Casos de uso: [UC02](../../01-requisitos/casos-de-uso/README.md#uc02), [UC03](../../01-requisitos/casos-de-uso/README.md#uc03). Regras: [RN10](../../01-requisitos/regras-de-negocio.md#rn10) a [RN27](../../01-requisitos/regras-de-negocio.md#rn27). Pedidos aos módulos: [M-03](../../01-requisitos/apis-necessarias-dos-modulos.md#m-03), [P-02](../../01-requisitos/apis-necessarias-dos-modulos.md#p-02), [P-08](../../01-requisitos/apis-necessarias-dos-modulos.md#p-08), [C-04](../../01-requisitos/apis-necessarias-dos-modulos.md#c-04).

```mermaid
sequenceDiagram
  autonumber
  actor B as Bruna (atendimento)
  participant P as Portal interno
  participant BFF as BFF
  participant PS as Pseudonimizador<br/>(componente do Coletor)
  participant COL as Coletor
  participant PCM as Validador PCM
  participant MQD as Validador MQD
  participant DB as MongoDB do BFF

  B->>P: escolhe "CPF" e digita o número
  P->>BFF: POST /v1/atendimento/buscas<br/>{ tipo: "cpf", valor: "..." } + token
  BFF->>BFF: confere token, perfil e matriz (RN01, RN03)
  BFF->>BFF: confere formato e dígito (RN10)
  BFF->>PS: normaliza e calcula HMAC com cada versão válida da chave
  PS-->>BFF: documentHashes [{hash, hmacKeyVersion}]
  BFF->>BFF: descarta o valor em claro (RN13)
  par em paralelo, até 3 s cada (RN14)
    BFF->>COL: POST /api/v1/consentimentos/consultas { documentHashes }
    COL-->>BFF: consentimentos, recursos e fluxos
  and
    BFF->>PCM: POST /api/v1/chamadas/consultas { documentHashes, de, ate }
    PCM-->>BFF: chamadas (role, statusCode, outcome, ...)
  and
    BFF->>MQD: POST /api/v1/validacoes/consultas { documentHashes, de, ate }
    MQD-->>BFF: validações (family, apiVersion, clientOrgId, serverOrgId, resultado)<br/>ou 422 criterio-indisponivel
  end
  BFF->>PCM: GET /api/v1/participantes (com cache)
  PCM-->>BFF: nomes dos bancos (RN26)
  BFF->>BFF: semáforo por banco × produto (RN18 a RN21)
  BFF->>BFF: linha do tempo e "o que dizer" pelo catálogo (RN22 a RN25)
  BFF->>DB: grava a busca (24 h, só pseudônimos) e o registro de acesso (RN15, RN16)
  BFF->>BFF: corta campos que o perfil não vê (RN03)
  BFF-->>P: 200 { buscaId, critério mascarado, itens, linha do tempo, o que dizer, avisos }
  P-->>B: semáforo, frases e texto pronto
```

<!-- svg: 03-design--sequencia--01-busca-do-atendimento--1.svg --><sub>🔍 [Abrir o diagrama em tela cheia (SVG, com zoom)](../../diagramas/03-design--sequencia--01-busca-do-atendimento--1.svg)</sub>

## Variações
- **Busca por consentimento:** o passo do pseudônimo não existe. O BFF chama o Coletor com `consentId`, e o PCM e o MQD também com `consentId` ([M-01](../../01-requisitos/apis-necessarias-dos-modulos.md#m-01), [P-01](../../01-requisitos/apis-necessarias-dos-modulos.md#p-01)).
- **Busca por protocolo:** o BFF chama o PCM e o MQD com o `fapiInteractionId`. Do resultado, tira o `consentId` (em `additionalInfo`) e completa com o Coletor.
- **Busca por conta:** o pseudonimizador calcula o `accountHash` sobre `conta|{compeCode}|{branchCode}|{number}|{checkDigit}`. Só a família Contas tem `accountHash`, então o resultado mostra só o produto Conta ([C-01](../../01-requisitos/apis-necessarias-dos-modulos.md#c-01)).
- **MQD sem pseudônimo gravado:** enquanto a chave de implantação do Validador MQD estiver desligada, a consulta por pseudônimo responde 422 `criterio-indisponivel`. O BFF trata como módulo sem informação: aviso e cinza no que dependia do MQD ([M-01](../../01-requisitos/apis-necessarias-dos-modulos.md#m-01)).
- **`role` no MQD:** o BFF não manda `role` na busca do Atendimento. Se o MQD responder 409 por pedido ambíguo, o BFF repete com `role=CLIENT` e `role=SERVER`.
- **Um critério por consulta:** o PCM e o MQD aceitam um critério só e janela de até 90 dias; fora disso, 422 ([P-02](../../01-requisitos/apis-necessarias-dos-modulos.md#p-02)).
- **Fora do ambiente local:** o cálculo do HMAC depende de o time de segurança liberar a chave ao BFF ([Q19](../../07-gerenciamento/perguntas.md#q19)).
- **Módulo fora do ar ou lento:** o ramo do `par` termina por tempo; a resposta sai com `avisos` e os produtos dependentes ficam cinza ([RN14](../../01-requisitos/regras-de-negocio.md#rn14)).
- **Perfil Engenharia:** a mesma sequência; o corte do passo 19 deixa os campos `tecnico`. A lista técnica sai em `GET /v1/engenharia/buscas/{buscaId}/chamadas`, sem consultar de novo o documento.
