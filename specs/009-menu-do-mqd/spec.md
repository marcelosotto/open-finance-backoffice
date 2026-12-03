# Especificação: Menu MQD no BFF

**Branch**: `009-menu-do-mqd` (o trabalho segue na branch atual do checkout) · **Criada**: 2026-12-03 · **Situação**: Implementada

**Entrada**: as rotas `/v1/mqd/*` do contrato respondiam 501. O Validador MQD já tem a API do back-office (spec 010 dele);
falta o BFF ler e agir por ela, para o menu MQD (T10 a T16). As telas no `open-finance-portal` vêm numa spec seguinte.

**Origem**: T10 a T16 ([menus-dos-modulos.md](../../docs/08-telas/menus-dos-modulos.md)), M-07 a M-11, M-14, M-15
([APIs necessárias](../../docs/01-requisitos/apis-necessarias-dos-modulos.md)), RN31, RN35, RN47, RN48, Q07 e
`menu-do-mqd.feature` (nova).

## Clarifications

### Session 2026-12-03

Respondidas pela opção recomendada, sem pausa, como o dono do produto pede no Spec Kit. O usuário escolheu fazer o BFF
antes do portal.

- Q: O contrato do BFF para o MQD foi escrito antes da API do MQD e diverge dela (`familia` × `family`, erro aninhado ×
  plano, alerta sem versão). → A: O BFF repassa o JSON do módulo, como nas telas do Coletor; os schemas do contrato do BFF
  passam a ter os nomes da API do MQD. O parâmetro `familia` da T11 vai ao MQD como `family`.
- Q: A contraparte vem como `organisationId`. → A: O BFF acrescenta `contraparteNome`, do cadastro de transmissoras do
  Coletor (C-08), na conformidade, nas instituições, nos erros e nos alertas; sem cadastro, nulo.
- Q: O MQD pede `If-Match` e `X-Motivo` no reconhecimento do alerta. → A: O `If-Match` é a `versao` do alerta lida na
  lista e é obrigatório no BFF (428 sem ele, nada vai ao MQD); o motivo vai no corpo para o BFF e em `X-Motivo`,
  codificado por percentual, para o MQD.
- Q: O retorno oficial no contrato pedia `periodo`, que o MQD tira do próprio arquivo. → A: Sai `periodo`; entra `motivo`
  no formulário. O BFF repassa o arquivo sem alteração e grava o SHA-256 dele na auditoria.
- Q: E a lista dos endpoints não suportados na T11? → A: O MQD ainda responde 501 nessa rota; a T11 lê só a
  conformidade. A lista entra quando o MQD a tiver.
- Q: E o bloco "Qualidade (MQD)" da T00? → A: Fica cinza nesta spec; a saúde do MQD na T00 é uma spec seguinte.

## Cenários de uso e testes *(obrigatório)*

### História 1 — Ler a qualidade (P1)
Igor (Engenharia) abre a prévia do IQD (T10), a conformidade (T11), as outras instituições pelo nome (T12), os erros com a
evidência por hora (T13) e os alertas (T14).

### História 2 — Agir sobre a qualidade (P1)
Igor reconhece um alerta com motivo e a versão lida, carrega o arquivo do retorno oficial como veio (T15) e pede um
reprocessamento (T16). O MQD recebe o usuário e o motivo, e a auditoria do BFF registra cada ação com o tipo "operacao".

### História 3 — Proteções (P1)
Sem motivo, 422; sem versão, 428; alerta mudado desde a leitura, 412; nada vai ao MQD nos dois primeiros. MQD fora do
ar, 503. O Atendimento não vê o menu (403).

## Requisitos *(obrigatório)*
- **FR-001**: As leituras do menu MQD DEVEM repassar o JSON do Validador MQD com o corte por campo do contrato: prévia,
  saúde, conformidade (sem `role`, `SERVER`), instituições (`CLIENT`), erros, detalhe do erro, alertas, retornos e
  reprocessamento.
- **FR-002**: A conformidade, as instituições, os erros e os alertas DEVEM trazer `contraparteNome` do cadastro do Coletor.
- **FR-003**: O reconhecimento DEVE exigir o `If-Match` e o motivo (10 a 500) e repassá-los ao MQD.
- **FR-004**: A carga do retorno oficial DEVE exigir o tipo, o arquivo (até 5 MB) e o motivo e repassar o arquivo sem
  alteração, em multipart.
- **FR-005**: O reprocessamento DEVE exigir o período (início antes do fim), a régua e o motivo.
- **FR-006**: Toda ação que chegou ao MQD DEVE gerar um registro de auditoria do tipo "operacao", aceita ou recusada.
- **FR-007**: Os filtros fechados (papel, estado, nível, granularidade, mês) DEVEM ser conferidos antes de chamar o MQD.

## Critérios de sucesso
- **SC-001**: Os cenários de `menu-do-mqd.feature` passam; domínio com 100%.
- **SC-002**: Contra o Validador MQD real do ambiente local, cada leitura responde com o dado da coleta forçada.
