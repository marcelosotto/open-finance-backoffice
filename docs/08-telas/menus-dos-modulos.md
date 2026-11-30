# Menus MQD, PCM e Coletor

As telas de leitura e de operação de cada módulo, servidas pelo BFF. O comportamento detalhado de cada tela continua no repositório do módulo (por exemplo, `docs/01-requisitos/interface.md` do Validador PCM e `docs/08-operacao/README.md` do Coletor); aqui está o que cada perfil vê. As telas de configuração estão em [configuracao.md](configuracao.md).

Legenda de perfis: **E** = Engenharia · **C** = Configuração (só painéis agregados, [RN52](../01-requisitos/regras-de-negocio.md#rn52)). O Atendimento não vê nenhum destes menus.

## Menu MQD

### <a id="t10"></a>T10 — Prévia do IQD (E, C)
**Topo:** "Como o IQD da instituição deve fechar no mês, antes do resultado oficial. Valores do mês em andamento são provisórios."

```
┌──────────────────────────────────────────────────────────────────────┐
│ MQD › Prévia do IQD                      novembro/2026 · provisório  │
│  IQD 0,962  ✓ CONFORME (limiar 0,95)                                 │
│  Família          IC      IR     FC          IQF     IA     Cor      │
│  Contas           99,1%   1,00   não inform. 0,993   41%    ✓        │
│  Cartões          96,4%   0,90   não inform. 0,948   22%    !        │
│  Crédito          98,0%   1,00   não inform. 0,985   37%    ✓        │
│  Cobertura 97% · amostra insuficiente: nenhuma família               │
└──────────────────────────────────────────────────────────────────────┘
```
Fonte: [M-07](../01-requisitos/apis-necessarias-dos-modulos.md#m-07) e `GET /api/v1/indicadores/saude` ([M-14](../01-requisitos/apis-necessarias-dos-modulos.md#m-14)), pelo BFF em `GET /v1/mqd/saude`. FC sem as métricas do cliente oficial aparece como "não informado". Vazio: "Ainda não há respostas validadas neste mês."

### <a id="t11"></a>T11 — Conformidade por endpoint (E, C)
Tabela por endpoint e versão, `role` `SERVER`: recebidas, validadas, IC, cobertura, conformidade ampliada, semáforo e "amostra insuficiente". Gráfico por hora nas últimas 24 h. Fonte: [M-08](../01-requisitos/apis-necessarias-dos-modulos.md#m-08). Para a Configuração, sem link para erros nem chamadas.

### <a id="t12"></a>T12 — Outras instituições (E)
Uma linha por transmissora (`role` `CLIENT`): IC, cobertura, erros abertos e semáforo. "Uso interno, com a evidência pronta para levar ao banco." Fonte: [M-09](../01-requisitos/apis-necessarias-dos-modulos.md#m-09).

### <a id="t13"></a>T13 — Erros (E)
Lista de erros por `role`, instituição, endpoint, campo e tipo, com estado (`novo`, `ativo`, `resolvido`, `reaberto`), primeira e última vez. Abrir mostra o esperado, o valor mascarado, a primeira evidência e até 50 `fapiInteractionId` por hora, cada um com link para o [T07](engenharia.md#t07). Fonte: [M-10](../01-requisitos/apis-necessarias-dos-modulos.md#m-10). Vazio: "Nenhum erro aberto com esses filtros."

### <a id="t14"></a>T14 — Alertas (E)
Alertas por nível (informativo, amarelo, vermelho) e estado (aberto, reconhecido, encerrado). "Reconhecer" pede motivo ([RN47](../01-requisitos/regras-de-negocio.md#rn47)). Fonte: [M-11](../01-requisitos/apis-necessarias-dos-modulos.md#m-11).

### <a id="t15"></a>T15 — Retorno oficial (E)
Carga do arquivo de tickets semanais e do IQD mensal, como veio, e a lista das cargas. O canal do retorno oficial ainda está pendente no Validador MQD ([Q15](../07-gerenciamento/perguntas.md#q15)). Fonte: [M-15](../01-requisitos/apis-necessarias-dos-modulos.md#m-15).

### <a id="t16"></a>T16 — Reprocessar (E)
Período, régua e motivo; mostra o progresso. Fonte: [M-15](../01-requisitos/apis-necessarias-dos-modulos.md#m-15).

## Menu PCM

### <a id="t20"></a>T20 — Visão geral (E, C)
**Topo:** "Indicadores do dia, com a meta interna (amarelo) e a meta oficial (vermelho). Janela aberta é provisória."

```
┌──────────────────────────────────────────────────────────────────────┐
│ PCM › Visão geral                         23/11 · provisório 10:00   │
│  ┌──────────────┐ ┌──────────────┐ ┌──────────────┐ ┌──────────────┐ │
│  │ SLA D+1      │ │ SLA 7 dias   │ │ Pareamento   │ │ additionalInfo│ │
│  │ 97,2%  !     │ │ 99,6%  ✓     │ │ 96,1% (est.) │ │ 99,9%  ✓     │ │
│  │ interna 98%  │ │ interna 99,5%│ │ oficial 95%  │ │              │ │
│  │ oficial 95%  │ │ oficial 99%  │ │ estimativa   │ │              │ │
│  └──────────────┘ └──────────────┘ └──────────────┘ └──────────────┘ │
└──────────────────────────────────────────────────────────────────────┘
```
Fonte: [P-04](../01-requisitos/apis-necessarias-dos-modulos.md#p-04). As cores seguem as metas do Validador PCM.

### <a id="t21"></a>T21 — Prazo de hoje (E, C)
Contagem regressiva até as 08:00 (GMT) de D+1, eventos ainda sem envio por endpoint e método, projeção do SLA D+1 e dias de tolerância usados no mês. Fonte: [P-05](../01-requisitos/apis-necessarias-dos-modulos.md#p-05). Vazio: "Tudo o que foi medido hoje já está em lote enviado."

### <a id="t22"></a>T22 — Ocorrências (E)
Lista filtrável por severidade, estado, validação, `role`, contraparte, endpoint e dia. Abrir mostra a regra, a evidência (até 5 `fapiInteractionId`) e o histórico. Mudar o estado (`EM_TRATAMENTO`, `RESOLVIDA`, `ACEITA`, `FALSO_POSITIVO`) pede motivo e usa a versão lida da ocorrência ([RN47](../01-requisitos/regras-de-negocio.md#rn47)). Se outra pessoa mudou antes: "Alguém mudou este item antes de você. Recarregue para ver o valor atual." Estado não permitido: "Esta mudança não é permitida para o estado atual da ocorrência." Fonte: [P-06](../01-requisitos/apis-necessarias-dos-modulos.md#p-06).

### <a id="t23"></a>T23 — Investigar chamada (E)
Campo de `fapiInteractionId` que abre o [T07](engenharia.md#t07). Fonte: [P-03](../01-requisitos/apis-necessarias-dos-modulos.md#p-03).

### <a id="t24"></a>T24 — Contrapartes (E)
Uma linha por participante: volume, pareamento estimado e divergências abertas, "para levar ao fórum do ecossistema". Fonte: [P-07](../01-requisitos/apis-necessarias-dos-modulos.md#p-07).

### <a id="t26"></a>T26 — Reprocessar (E)
Período, versão da regra e motivo; lista dos pedidos, progresso e resumo do que abriu e fechou. Fonte: [P-10](../01-requisitos/apis-necessarias-dos-modulos.md#p-10).

## Menu Coletor

### <a id="t30"></a>T30 — Saúde (E, C)
**Topo:** "Se o Coletor está capturando, coletando e enviando. Atualiza a cada 30 segundos."

```
┌──────────────────────────────────────────────────────────────────────┐
│ Coletor › Saúde          ! Banco Lento com 2 h de atraso (e mais 1)  │
│                                              atualizado às 10:42:30  │
│  ✓ Releitura da lista às 10:41:00: deu certo · 12 lidos, 10 gravados │
│  Transmissora   vencidos  atraso  coletas/h  429  423  529  erro  quar. bloq. │
│  Banco Alfa        12      4 min    1.230     3    0    0   0,4%   0     2    │
│  Banco Lento      840      2 h        210     0    0   12   7,9%   5     0    │
│  Captura: registros/s por papel · URLs fora do catálogo · versões da biblioteca │
│  Envio: aceite e recusas por ingestor · buffer da coleta: tamanho e idade      │
│  Instâncias: 3 ativas · 0 paradas                                    │
└──────────────────────────────────────────────────────────────────────┘
```
**Releitura da lista:** uma linha logo abaixo do topo diz quando o Coletor releu a lista de consentimentos pela última vez, se deu certo e quantos consentimentos leu e gravou. Quando a última falhou, a linha fica vermelha com "✕ Releitura da lista falhou às 10:41:00", a hora da última que deu certo e, para a Engenharia, o motivo. A hora segue a do "atualizado às", no horário de Brasília. Sem nenhuma rodada ainda: "O Coletor ainda não releu a lista de consentimentos." Onde o Coletor não manda a releitura, a linha não aparece.

Fonte: [C-05](../01-requisitos/apis-necessarias-dos-modulos.md#c-05), [C-10](../01-requisitos/apis-necessarias-dos-modulos.md#c-10). Os nomes de banco do exemplo são fictícios, como no Coletor.

### <a id="t31"></a>T31 — Fluxos com atenção (E)
Abas "Em quarentena" e "Bloqueados", com filtros por transmissora e família e paginação. "Reativar" por linha ou em lote, sempre com motivo obrigatório. O resultado aparece por fluxo: reativado, não estava parado, autorização sem validade ou não encontrado. As linhas mostram `consentId` e `resourceId` (classe `tecnico`). Fonte: [C-06](../01-requisitos/apis-necessarias-dos-modulos.md#c-06). Vazio: "Nenhum fluxo em quarentena."
