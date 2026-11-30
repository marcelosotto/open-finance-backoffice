# 03 — Mudança auditada

Caso de uso: [UC07](../../01-requisitos/casos-de-uso/README.md#uc07). Regras: [RN31](../../01-requisitos/regras-de-negocio.md#rn31), [RN32](../../01-requisitos/regras-de-negocio.md#rn32), [RN35](../../01-requisitos/regras-de-negocio.md#rn35) a [RN38](../../01-requisitos/regras-de-negocio.md#rn38). Pedidos aos módulos: [T-03](../../01-requisitos/apis-necessarias-dos-modulos.md#t-03), [T-04](../../01-requisitos/apis-necessarias-dos-modulos.md#t-04), [P-09](../../01-requisitos/apis-necessarias-dos-modulos.md#p-09).

Não há segundo aprovador ([Q06](../../07-gerenciamento/perguntas.md#q06); o [ADR-007](../../05-adr/ADR-007-mudanca-com-segundo-aprovador.md) foi rejeitado). Toda mudança de configuração vale na hora e fica auditada, com quem, quando, antes, depois e o `X-Motivo`.

Exemplo: Caio muda a margem amarela do SLA D+1 no Validador PCM.

```mermaid
sequenceDiagram
  autonumber
  actor C as Caio (configuracao)
  participant P as Portal interno
  participant BFF as BFF
  participant DB as MongoDB do BFF
  participant PCM as Validador PCM

  C->>P: abre "Regras e metas do PCM"
  P->>BFF: GET /v1/configuracao/itens/pcm.metas
  BFF->>PCM: GET /api/v1/metas
  PCM-->>BFF: valor + ETag "v12"
  BFF-->>P: valor, versão "v12"
  C->>P: muda a margem de 80% para 70%, vê o antes e o depois,<br/>escreve o motivo e salva
  P->>BFF: PUT /v1/configuracao/itens/pcm.metas<br/>If-Match: "v12", X-Motivo: "SLA D+1 caindo perto do corte"<br/>{ valor }
  BFF->>BFF: perfil configuracao? limites (RN38)
  BFF->>PCM: PUT /api/v1/metas<br/>If-Match: "v12", X-Usuario: caio, X-Perfil: configuracao,<br/>X-Motivo, X-Correlation-Id
  alt módulo aceita
    PCM-->>BFF: 200 + ETag "v13" (grava no histórico dele)
    BFF->>DB: registro de auditoria: Caio, quando, antes, depois, motivo, "v12" → "v13"
    BFF-->>P: 200 { versao: "v13", auditoriaId }
  else versão mudou no meio do caminho
    PCM-->>BFF: 412
    BFF-->>P: 412 "Alguém mudou este item antes de você. Recarregue para ver o valor atual."
  else módulo recusa
    PCM-->>BFF: 422 problem+json
    BFF->>DB: registro de auditoria com resultado recusada_pelo_modulo
    BFF-->>P: 422 com a mensagem do módulo
  end
```

<!-- svg: 03-design--sequencia--03-mudanca-auditada--1.svg --><sub>🔍 [Abrir o diagrama em tela cheia (SVG, com zoom)](../../diagramas/03-design--sequencia--03-mudanca-auditada--1.svg)</sub>

## Particularidades dos módulos
- **Validador PCM, regras versionadas:** não há `PUT`. A mudança cria uma versão nova com `POST /api/v1/versoes-regras` ([P-09](../../01-requisitos/apis-necessarias-dos-modulos.md#p-09)); no BFF, é `POST /v1/configuracao/colecoes/pcm.versoes-regras`.
- **Validador MQD, retenção:** a seção `retencao` é só leitura (`PUT` responde 405). O BFF responde 422 "Este item é só leitura" sem chamar o módulo ([M-12](../../01-requisitos/apis-necessarias-dos-modulos.md#m-12)).
- **Coletor, transmissoras:** não há `DELETE`. Tirar da coleta é um `PUT` do item com `ativa = false`, que o BFF aplica com `PATCH /api/v1/transmissoras/{organisationId}`. Referência de certificado inexistente no cofre responde 422 ([C-08](../../01-requisitos/apis-necessarias-dos-modulos.md#c-08)).
- **Motivo:** vai sempre em `X-Motivo`, obrigatório no BFF e no MQD e o único lugar aceito pelo PCM.
- **Sem `X-Aprovador` nem `X-Proposta-Id`:** o BFF não manda mais esses cabeçalhos ([T-03](../../01-requisitos/apis-necessarias-dos-modulos.md#t-03)).

## Simulador
O Simulador ainda não tem `If-Match` ([S-05](../../01-requisitos/apis-necessarias-dos-modulos.md#s-05)). O BFF relê o banco ou a regra logo antes de aplicar e compara com a versão que a tela leu. O autor vai em `x-sim-autor`, e o motivo, em `x-sim-motivo` quando o Simulador aceitar ([S-03](../../01-requisitos/apis-necessarias-dos-modulos.md#s-03)). O motivo sempre fica na auditoria do BFF. As operações de massa, consentimentos e receptoras seguem o mesmo caminho, pelas rotas `/v1/simulador/*` ([RN40a](../../01-requisitos/regras-de-negocio.md#rn40a)).
