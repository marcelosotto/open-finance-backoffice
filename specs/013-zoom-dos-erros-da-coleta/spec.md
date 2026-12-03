# Especificação: Zoom dos erros da coleta no BFF

**Branch**: `013-zoom-dos-erros-da-coleta` (o trabalho segue na branch atual do checkout) · **Criada**: 2026-12-03 · **Situação**: Implementada

**Entrada**: na T30, o cartão "Coletas na última hora" mostra 13.890 · 10.227 deram certo · 3.663 com erro, e todos os
bancos aparecem em "Atenção", mas a tela não diz onde está o erro. A T34 parece normal, porque os fluxos que levaram 500
seguem ativos, reagendados pelo backoff. Falta o zoom: de qual banco, em qual endpoint, com qual código, desde quando,
quantos fluxos estão presos nele e qual foi a chamada que falhou. O Coletor ganhou as contagens por desfecho e a última
falha guardada no fluxo na spec 011 dele (API de operação 0.7.0); o BFF repassa.

**Origem**: T30, com o zoom dos erros dentro dela, e T34 ([menus-dos-modulos.md](../../docs/08-telas/menus-dos-modulos.md#t30-erros)), C-05, C-06,
C-12 ([APIs necessárias](../../docs/01-requisitos/apis-necessarias-dos-modulos.md)), RN03, RN04, RN50 e
`zoom-dos-erros.feature` (nova).

## Clarifications

### Session 2026-12-03

Respondidas pela opção recomendada, sem pausa.

- Q: Tela própria ou dentro da Saúde? → A: Dentro da T30, decisão do usuário em 03/12/2026. O cartão "Coletas na última
  hora", a coluna "Na última hora" e o nome do banco abrem o zoom na própria T30, que desce em quatro níveis: os erros da
  janela, a evolução de um erro por hora, os fluxos com esse erro e a última falha de um fluxo. No portal, o endereço é
  `#T30?banco=…&familia=…&fluxo=…&endpoint=…&desfecho=…&codigo=…&fluxoId=…`. Não há tela nova no menu Coletor (a T35 da
  primeira versão desta spec saiu).
- Q: Quem vê? → A: Os perfis da T30 (hoje, a Engenharia, [ADR-011](../../docs/05-adr/ADR-011-configuracao-unificada-na-engenharia.md)).
  Os erros e a evolução são classe `agregado`; a última falha, com a URL e os identificadores, é `tecnico`. Os níveis 3
  e 4 (`listarFluxosComAtencao` e `obterUltimaFalhaDoFluxo`) aparecem só para quem vê a T34.
- Q: A transmissora vem como? → A: Como nos fluxos: `organisationId` é o id que veio do Coletor, e `transmissora` é o
  nome cadastrado (C-08); sem cadastro, o nome que o Coletor mandou, e por fim o id. O campo `nome` do resumo do Coletor
  não entra no contrato do BFF. Nos filtros, `transmissora` é o `organisationId`.
- Q: A janela? → A: `horas` de 1 a 48, conferida no BFF (422 com o campo); sem ela, vale o padrão do Coletor (1 h nos
  erros, 24 h na evolução). `desfecho` e `codigo` são texto livre, porque o Coletor pode ganhar desfechos novos (como
  `em_preparacao`, do 202 da API de Recursos) sem mudar o BFF.
- Q: A lista dos fluxos? → A: Ganha os filtros `fluxo`, `desfecho`, `codigo` e `comFalha` (booleano, 422 fora de true e
  false) e os campos `ultimoCorrelationId`, `ultimaFalhaEm` e `faltamParaQuarentena`. Nada muda para quem não os usa.
- Q: A última falha sem o fluxo? → A: 400 com o campo `fluxoId`; fluxo que o Coletor não conhece, 404.
- Q: E onde a base de transações do Coletor está desligada? → A: decisão do usuário: o que é volume (as execuções, a
  série por hora e a chamada que falhou) vai para o ClickHouse do Coletor, com a mesma chave da base de transações
  (ADR-012 do Coletor). Desligada, o Coletor responde 503, e o BFF devolve 503 com "Os erros da coleta não estão
  disponíveis neste ambiente." nas três rotas do zoom; o Coletor fora do ar continua com a frase de módulo indisponível.

## Cenários de uso e testes *(obrigatório)*

### História 1 — Onde está o erro (P1)
Igor (Engenharia) clica no cartão "Coletas na última hora" da T30 e vê, ali mesmo, os erros da última hora do maior para o menor: Banco Beta, 3.663
coletas com 500 em transações da conta, 812 fluxos presos nele, ainda acontecendo.

### História 2 — Desde quando (P1)
Igor escolhe o erro e vê a evolução por hora nas últimas 24 h, com a hora em que o problema começou.

### História 3 — Qual chamada (P1)
Igor abre os fluxos com esse desfecho e código, quantas falhas faltam para a quarentena, e a última falha de um deles:
a URL como foi ao proxy do fornecedor de Open Finance, o status, os x-fapi-interaction-id e o envelope de erro.

### História 4 — Proteções (P1)
O Atendimento não vê o zoom nem as rotas (403). Janela fora de 1 a 48 h, 422 e nada vai ao Coletor. Coletor fora do ar,
503.

## Requisitos *(obrigatório)*
- **FR-001**: `GET /v1/coletor/erros` (`obterErrosDaColeta`) DEVE repassar `transmissora` e `horas` a
  `GET /api/v1/erros` do Coletor e devolver cada item com `organisationId` e `transmissora` pelo nome cadastrado.
- **FR-002**: `GET /v1/coletor/erros/evolucao` (`obterEvolucaoDosErros`) DEVE repassar `transmissora`, `familia`,
  `fluxo`, `endpoint`, `desfecho`, `codigo` e `horas` a `GET /api/v1/erros/evolucao`.
- **FR-003**: `GET /v1/coletor/fluxos` DEVE repassar `fluxo`, `desfecho`, `codigo`, `comFalha` e `ordem=ultimaFalha` (a falha mais recente primeiro) e devolver
  `ultimoCorrelationId`, `ultimaFalhaEm` e `faltamParaQuarentena`.
- **FR-004**: `GET /v1/coletor/fluxos/falha?fluxoId=` (`obterUltimaFalhaDoFluxo`) DEVE repassar
  `GET /api/v1/fluxos/falha?id=`, com a transmissora pelo nome e o `organisationId` à parte; 400 sem `fluxoId`; 404 do
  Coletor vira 404.
- **FR-005**: A T30 DEVE ver também `obterErrosDaColeta` e `obterEvolucaoDosErros`, com o zoom dos erros dentro dela;
  o menu Coletor NÃO DEVE ganhar tela nova.
- **FR-006**: O corte do contrato DEVE tirar todo campo que o contrato do BFF não traz.

## Critérios de sucesso
- **SC-001**: Os cenários de `zoom-dos-erros.feature` passam; domínio com 100%.
- **SC-002**: Com o Coletor 0.7.0 no compose, o zoom dos erros da T30 mostra os erros reais do ambiente local.
