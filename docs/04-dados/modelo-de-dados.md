# Modelo de dados

Relacionados: [modelo de domínio](../03-design/classes/modelo-de-dominio.md) · [ADR-006](../05-adr/ADR-006-stack-e-execucao-local.md) · [regras de retenção](../01-requisitos/regras-de-negocio.md#rn60)

Proposta. O BFF guarda só o que é dele, no **MongoDB**: auditoria de mudanças e de operação, casos escalados, justificativas de acesso ao corpo, registro de acessos e o que sustenta esses fluxos. Não há proposta nem aprovação: toda mudança vale na hora e fica auditada ([Q06](../07-gerenciamento/perguntas.md#q06)). O dado de Open Finance (chamadas, validações, consentimentos) continua nos módulos e **não** é copiado.

## MER

```mermaid
erDiagram
  BUSCA ||--o| CASO : "vira, ao escalar"
  BUSCA ||--o{ REGISTRO_DE_ACESSO : "gera"
  CASO ||--o{ REGISTRO_DE_ACESSO : "gera"
  JUSTIFICATIVA_DE_ACESSO ||--|| ACESSO_AO_CORPO : "libera"
  ACESSO_AO_CORPO ||--o{ LEITURA_DO_CORPO : "registra"
  CASO o|--o{ JUSTIFICATIVA_DE_ACESSO : "pode citar"

  BUSCA {
    string buscaId PK
    string usuario
    string tipoDeCriterio "cpf, cnpj, consentimento, protocolo, conta"
    string criterioMascarado
    json pseudonimos "hash e hmacKeyVersion; vazio para consentimento e protocolo"
    string consentId "só na busca por consentimento"
    string fapiInteractionId "só na busca por protocolo"
    datetime de
    datetime ate
    datetime criadaEm
    datetime expiraEm "TTL 24 h"
  }
  CASO {
    string casoId PK
    string codigo UK "curto, vai no texto para copiar"
    string buscaId FK
    json pseudonimos "cópia da busca"
    string criterioMascarado
    string escaladoPor
    string observacao
    string textoParaCopiar "sem dado do cliente"
    string versaoDoCatalogoDeFrases
    datetime escaladoEm
    datetime guardarAte "90 dias após escalar"
  }
  REGISTRO_DE_ACESSO {
    string id PK
    string usuario
    string perfil
    string tipo "busca, abertura_de_caso, corpo_bruto"
    string tipoDeCriterio
    json pseudonimos
    string buscaId
    string casoId
    string fapiInteractionId "só em corpo_bruto"
    int resultados
    datetime em
  }
  REGISTRO_DE_AUDITORIA {
    string id PK
    string tipo "configuracao ou operacao"
    string usuario
    string perfil
    datetime em
    string modulo
    string chave "ex.: pcm.metas, coletor.transmissoras.{organisationId}, simulador.massa.lotes"
    string operacao "alterar, criar, remover, acao"
    json antes
    json depois "sem segredo nem credencial de teste"
    string motivo "X-Motivo"
    string resultado "aplicada, recusada_pelo_modulo"
    json resultadoPorItem "ex.: reativação por fluxoId"
    string versaoAnterior "ETag lido"
    string versaoNova "ETag devolvido"
    string correlationId
  }
  JUSTIFICATIVA_DE_ACESSO {
    string justificativaId PK
    string usuario
    string fapiInteractionId
    string motivo
    string referencia "código do caso ou incidente"
    string casoId FK
    datetime em
  }
  ACESSO_AO_CORPO {
    string acessoId PK
    string justificativaId FK
    string usuario
    string fapiInteractionId
    datetime liberadoEm
    datetime expiraEm "15 min"
  }
  LEITURA_DO_CORPO {
    string acessoId FK
    datetime em
    string resultado "lido, expirado_no_modulo, negado"
  }
```

<!-- svg: 04-dados--modelo-de-dados--1.svg --><sub>🔍 [Abrir o diagrama em tela cheia (SVG, com zoom)](../diagramas/04-dados--modelo-de-dados--1.svg)</sub>

## Coleções
| Coleção | Índices e observações | Retenção ([RN60](../01-requisitos/regras-de-negocio.md#rn60), pendente do jurídico) |
|---|---|---|
| `buscas` | `{ buscaId: 1 }` único; TTL em `expiraEm` | 24 horas |
| `casos` | `{ casoId: 1 }` único; `{ buscaId: 1 }`; `{ codigo: 1 }` único; TTL em `guardarAte` | Até 90 dias depois de escalar |
| `registros_de_acesso` | `{ em: -1 }`, `{ usuario: 1, em: -1 }`; só inserção. Auditoria interna: não há tela nem exportação de "quem viu este cliente" ([Q14](../07-gerenciamento/perguntas.md#q14)) | 5 anos, pendente do jurídico |
| `auditoria` | `{ em: -1 }`, `{ modulo: 1, chave: 1, em: -1 }`, `{ usuario: 1, em: -1 }`, `{ tipo: 1, em: -1 }`; só inserção, sem permissão de update ou delete para o usuário da aplicação | 5 anos |
| `justificativas_de_acesso`, `acessos_ao_corpo`, `leituras_do_corpo` | `{ acessoId: 1 }` único; `{ usuario: 1, em: -1 }`; `{ fapiInteractionId: 1 }` | 5 anos |
| `contadores_de_busca` | Contador por usuário e janela de 10 minutos, com TTL ([RN17](../01-requisitos/regras-de-negocio.md#rn17)) | 10 minutos |

**Operação da Engenharia:** reconhecer alerta, mudar estado de ocorrência, reativar fluxo, reprocessar e registrar retorno oficial gravam um registro de auditoria com `tipo = operacao`. A reativação do Coletor guarda o resultado por `fluxoId` em `resultadoPorItem` ([RN47](../01-requisitos/regras-de-negocio.md#rn47)).

**Transações:** justificativa e acesso são gravados na mesma transação do MongoDB. O caso é um documento só; o índice único em `buscaId` garante um caso por busca ([RN30](../01-requisitos/regras-de-negocio.md#rn30)).

## O que não é gravado
- CPF, CNPJ e conta em claro, em nenhuma coleção ([PR05](../00-visao-geral/premissas.md#pr05)).
- O resultado da busca (semáforo, frases): é recalculado dos módulos a cada leitura, para não virar uma cópia do dado deles.
- O corpo da resposta, mascarado ou bruto ([RN45](../01-requisitos/regras-de-negocio.md#rn45)).
- Segredos: certificados e webhooks ficam só como referência ao cofre ([RN37](../01-requisitos/regras-de-negocio.md#rn37), [RN39](../01-requisitos/regras-de-negocio.md#rn39)).
- Valores de configuração dos módulos fora da auditoria: o valor atual sempre vem do módulo dono.
- Credenciais de teste das receptoras do Simulador: aparecem só na resposta da criação ([RN40a](../01-requisitos/regras-de-negocio.md#rn40a)).
