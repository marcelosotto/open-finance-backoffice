# 03 — Mudança com aprovação

Casos de uso: [UC07](../../01-requisitos/casos-de-uso/README.md#uc07), [UC08](../../01-requisitos/casos-de-uso/README.md#uc08). Regras: [RN31](../../01-requisitos/regras-de-negocio.md#rn31) a [RN36](../../01-requisitos/regras-de-negocio.md#rn36). Pedidos aos módulos: [T-03](../../01-requisitos/apis-necessarias-dos-modulos.md#t-03), [T-04](../../01-requisitos/apis-necessarias-dos-modulos.md#t-04), [P-09](../../01-requisitos/apis-necessarias-dos-modulos.md#p-09).

Exemplo: Caio muda a margem amarela do SLA D+1 no Validador PCM, e Lívia aprova.

```mermaid
sequenceDiagram
  autonumber
  actor C as Caio (configuracao)
  actor L as Lívia (configuracao)
  participant P as Portal interno
  participant BFF as BFF
  participant DB as MongoDB do BFF
  participant PCM as Validador PCM

  C->>P: abre "Regras e metas do PCM"
  P->>BFF: GET /v1/configuracao/itens/pcm.metas
  BFF->>PCM: GET /api/v1/metas
  PCM-->>BFF: valor + ETag "v12"
  BFF-->>P: valor, versão "v12", pedeSegundoAprovador: true
  C->>P: muda a margem de 80% para 70% e escreve o motivo
  P->>BFF: POST /v1/configuracao/propostas<br/>{ chave, versaoBase: "v12", depois, motivo }
  BFF->>BFF: confere limites (RN38)
  BFF->>DB: grava a proposta PENDENTE (antes, depois, Caio, vence em 7 dias)
  BFF-->>P: 201 { propostaId, situacao: PENDENTE }

  L->>P: abre "Aprovações"
  P->>BFF: GET /v1/configuracao/propostas?situacao=PENDENTE
  BFF-->>P: proposta de Caio (antes × depois, motivo)
  L->>P: aprova
  P->>BFF: POST /v1/configuracao/propostas/{id}/aprovacao
  BFF->>BFF: Lívia é outra pessoa e tem o perfil configuracao? (RN33)
  BFF->>PCM: GET /api/v1/metas
  PCM-->>BFF: ETag atual
  alt versão mudou (diferente de "v12")
    BFF->>DB: proposta DESATUALIZADA (RN34)
    BFF-->>P: 409 "O valor mudou desde a proposta. Peça uma nova."
  else mesma versão
    BFF->>PCM: PUT /api/v1/metas<br/>If-Match: "v12", X-Usuario: caio,<br/>X-Aprovador: livia, X-Motivo, X-Proposta-Id
    alt módulo aceita
      PCM-->>BFF: 200 + ETag "v13" (grava no histórico dele)
      BFF->>DB: transação: proposta APLICADA + registro de auditoria
      BFF-->>P: 200 { situacao: APLICADA }
    else módulo recusa (422)
      PCM-->>BFF: problem+json com o motivo
      BFF->>DB: proposta RECUSADA_PELO_MODULO + auditoria
      BFF-->>P: 422 com a mensagem do módulo
    else módulo responde 412 (corrida)
      BFF->>DB: proposta DESATUALIZADA
      BFF-->>P: 409
    end
  end
```

## Mudança sem segundo aprovador
Para os itens que não pedem aprovação ([RN32](../../01-requisitos/regras-de-negocio.md#rn32)), o `POST /v1/configuracao/propostas` aplica na hora: o BFF chama o módulo com `If-Match`, sem `X-Aprovador`, e responde 200 com `situacao: APLICADA`. A auditoria fica igual.

## Particularidades dos módulos
- **Validador PCM, regras versionadas:** não há `PUT`. A proposta usa `operacao: criar`, e o BFF aplica com `POST /api/v1/versoes-regras`, que cria uma versão nova ([P-09](../../01-requisitos/apis-necessarias-dos-modulos.md#p-09)).
- **Validador MQD, retenção:** a seção `retencao` é só leitura (`PUT` responde 405); o BFF não aceita proposta para ela ([M-12](../../01-requisitos/apis-necessarias-dos-modulos.md#m-12)).
- **Coletor, transmissoras:** não há `DELETE`. "Remover" vira `PATCH` com `ativa = false`. Referência de certificado inexistente no cofre responde 422, e a proposta fica `RECUSADA_PELO_MODULO` ([C-08](../../01-requisitos/apis-necessarias-dos-modulos.md#c-08)).
- **Motivo:** vai sempre em `X-Motivo`, obrigatório no MQD e único lugar aceito pelo PCM.

## Simulador
O Simulador ainda não tem `If-Match` ([S-05](../../01-requisitos/apis-necessarias-dos-modulos.md#s-05)). O BFF relê o banco ou a regra logo antes de aplicar e compara com o "antes" da proposta. O autor vai em `x-sim-autor`.
