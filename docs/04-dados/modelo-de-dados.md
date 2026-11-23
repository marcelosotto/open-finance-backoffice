# Modelo de dados

Relacionados: [modelo de domínio](../03-design/classes/modelo-de-dominio.md) · [ADR-006](../05-adr/ADR-006-stack-e-execucao-local.md) · [regras de retenção](../01-requisitos/regras-de-negocio.md#rn60)

Proposta. O BFF guarda só o que é dele, no **MongoDB**: auditoria, aprovações, chamados abertos, justificativas de acesso ao corpo e o que sustenta esses fluxos. O dado de Open Finance (chamadas, validações, consentimentos) continua nos módulos e **não** é copiado.

## MER

```mermaid
erDiagram
  BUSCA ||--o| CASO : "vira, ao escalar"
  CASO ||--|| CHAMADO : "abre"
  CHAMADO ||--o{ TENTATIVA_DE_ENVIO : "tenta"
  BUSCA ||--o{ REGISTRO_DE_ACESSO : "gera"
  CASO ||--o{ REGISTRO_DE_ACESSO : "gera"
  PROPOSTA ||--o{ DECISAO : "recebe"
  PROPOSTA ||--o| REGISTRO_DE_AUDITORIA : "aplicada ou recusada em"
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
    string buscaId FK
    json pseudonimos "cópia da busca"
    string criterioMascarado
    string escaladoPor
    datetime escaladoEm
    datetime guardarAte "90 dias após fechar o chamado"
  }
  CHAMADO {
    string chamadoId PK
    string casoId FK
    string idempotencyKey UK
    string situacao "PENDENTE_DE_ENVIO, ABERTO, FALHOU, FECHADO"
    string numeroExterno
    string linkExterno
    json conteudo "título, resumo, frases, dito ao cliente, observação, link do caso"
    string versaoDoCatalogoDeFrases
    datetime criadoEm
    datetime abertoEm
    datetime fechadoEm
  }
  TENTATIVA_DE_ENVIO {
    string chamadoId FK
    int tentativa
    datetime em
    string resultado
    string erro "sem conteúdo do chamado"
    datetime proximaEm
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
  PROPOSTA {
    string propostaId PK
    string chave "ex.: pcm.metas, coletor.cota"
    string modulo
    string operacao "alterar, criar, remover (transmissora: remover vira ativa = false; regras do PCM: sempre criar)"
    string versaoBase "ETag lido"
    json antes
    json depois
    string motivo
    string propostoPor
    bool pedeSegundoAprovador
    string situacao "PENDENTE, APLICADA, RECUSADA, CANCELADA, VENCIDA, DESATUALIZADA, RECUSADA_PELO_MODULO"
    datetime criadaEm
    datetime venceEm "7 dias"
  }
  DECISAO {
    string propostaId FK
    string usuario
    string decisao "aprovar, recusar, cancelar"
    string motivo
    datetime em
  }
  REGISTRO_DE_AUDITORIA {
    string id PK
    string tipo "configuracao ou operacao"
    string propostaId FK
    string propostoPor
    string aprovadoPor
    datetime em
    string modulo
    string chave
    json antes
    json depois
    string motivo
    string resultado "aplicada, recusada_pelo_modulo"
    json resultadoPorItem "ex.: reativação por fluxoId"
    string versaoNova "ETag devolvido"
    string correlationId
  }
  JUSTIFICATIVA_DE_ACESSO {
    string justificativaId PK
    string usuario
    string fapiInteractionId
    string motivo
    string chamado "chamado ou incidente"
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

## Coleções
| Coleção | Índices e observações | Retenção ([RN60](../01-requisitos/regras-de-negocio.md#rn60), pendente do jurídico) |
|---|---|---|
| `buscas` | `{ buscaId: 1 }` único; TTL em `expiraEm` | 24 horas |
| `casos` | `{ casoId: 1 }` único; `{ buscaId: 1 }`; TTL em `guardarAte` | Até 90 dias depois do fechamento do chamado |
| `chamados` | `{ casoId: 1 }` com índice único parcial para situação diferente de `FECHADO` (um aberto por caso); `{ idempotencyKey: 1 }` único; `{ situacao: 1, proximaEm: 1 }` para o worker | 13 meses |
| `caixa_de_saida` | Item a enviar à ferramenta de chamados, gravado na mesma transação do chamado; lease para uma instância só | Até o envio |
| `registros_de_acesso` | `{ em: -1 }`, `{ usuario: 1, em: -1 }`, `{ "pseudonimos.hash": 1 }` (para responder "quem viu este cliente"); só inserção | 5 anos |
| `propostas` e `decisoes` | `{ situacao: 1, venceEm: 1 }` para o vencimento; decisões dentro da proposta | 13 meses depois de encerrada |
| `auditoria` | `{ em: -1 }`, `{ modulo: 1, chave: 1, em: -1 }`, `{ propostoPor: 1 }`, `{ aprovadoPor: 1 }`; só inserção, sem permissão de update ou delete para o usuário da aplicação | 5 anos |
| `justificativas_de_acesso`, `acessos_ao_corpo`, `leituras_do_corpo` | `{ acessoId: 1 }` único; `{ usuario: 1, em: -1 }`; `{ fapiInteractionId: 1 }` | 5 anos |
| `contadores_de_busca` | Contador por usuário e janela de 10 minutos, com TTL ([RN17](../01-requisitos/regras-de-negocio.md#rn17)) | 10 minutos |

**Operação da Engenharia:** reconhecer alerta, mudar estado de ocorrência, reativar fluxo, reprocessar e registrar retorno oficial gravam um registro de auditoria com `tipo = operacao`, sem proposta. A reativação do Coletor guarda o resultado por `fluxoId` em `resultadoPorItem` ([RN47](../01-requisitos/regras-de-negocio.md#rn47)).

**Transações:** proposta e auditoria, chamado e caixa de saída, e justificativa e acesso são gravados na mesma transação do MongoDB.

## O que não é gravado
- CPF, CNPJ e conta em claro, em nenhuma coleção ([PR05](../00-visao-geral/premissas.md#pr05)).
- O resultado da busca (semáforo, frases): é recalculado dos módulos a cada leitura, para não virar uma cópia do dado deles.
- O corpo da resposta, mascarado ou bruto ([RN45](../01-requisitos/regras-de-negocio.md#rn45)).
- Segredos: certificados e webhooks ficam só como referência ao cofre ([RN37](../01-requisitos/regras-de-negocio.md#rn37), [RN39](../01-requisitos/regras-de-negocio.md#rn39)).
- Valores de configuração dos módulos fora da proposta e da auditoria: o valor atual sempre vem do módulo dono.
