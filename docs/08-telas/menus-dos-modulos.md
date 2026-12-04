# Menus MQD, PCM e Coletor

As telas de leitura e de operação de cada módulo, servidas pelo BFF. O comportamento detalhado de cada tela continua no repositório do módulo (por exemplo, `docs/01-requisitos/interface.md` do Validador PCM e `docs/08-operacao/README.md` do Coletor); aqui está o que cada perfil vê. As telas de configuração estão em [configuracao.md](configuracao.md).

Legenda de perfis: **E** = Engenharia. Até 01/12/2026, os painéis agregados também eram da Configuração, que foi unificada na Engenharia ([ADR-011](../05-adr/ADR-011-configuracao-unificada-na-engenharia.md)). O Atendimento não vê nenhum destes menus.

## Menu MQD

### <a id="t10"></a>T10 — Prévia do IQD (E)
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
Fonte: [M-07](../01-requisitos/apis-necessarias-dos-modulos.md#m-07) e `GET /api/v1/indicadores/saude` ([M-14](../01-requisitos/apis-necessarias-dos-modulos.md#m-14)), pelo BFF em `GET /v1/mqd/saude`. FC sem as métricas do cliente oficial aparece como "não informado". Vazio: "Ainda não há respostas validadas neste mês." No ambiente local, o dado vem do banco do Simulador que faz o papel da própria instituição ([execução local](../02-arquitetura/execucao-local.md#a-própria-instituição-e-a-prévia-do-iqd)).

### <a id="seletor-de-periodo"></a>Seletor de período (T11, T12 com o zoom e T13)
No padrão do CloudWatch e do Dynatrace (spec 011 do BFF, spec 012 do portal):
- **Atalhos até agora:** últimos 5, 15 e 30 minutos, última 1, 3, 6 e 24 horas, últimos 7 e 30 dias. A tela abre na **última 1 hora**, para a massa de teste recente aparecer sem o passado.
- **Calendário**, no horário de Brasília: hoje, ontem, este mês e mês passado.
- **Intervalo de data e hora** (De, Até, Aplicar, Cancelar), de até 90 dias.
- **◀ ▶** andam um período do mesmo tamanho; ▶ só quando o período termina antes de agora.
- **Atualização automática:** desligada, a cada 10 s, 1 min ou 5 min, sem apagar os dados enquanto a janela anda.
- A janela consultada aparece escrita em Brasília ("De 03/12 às 12:05 a 03/12 às 13:05").
- O período vai no endereço: o atalho como `periodo=1h` (recalculado a cada vez) e o intervalo fixo com `de` e `ate`. O último escolhido fica guardado na aba para as outras telas do MQD. Links antigos com `mes` abrem o mês inteiro.
- O BFF recebe sempre `de` e `ate` e devolve 422 a um período incompleto, invertido ou de mais de 90 dias.

A T10 (prévia do IQD) continua mensal: o indicador oficial é medido por mês.

### <a id="t10-zoom"></a>T10 — Zoom da própria instituição (E)
"Investigar" em cada família da prévia abre os problemas **da própria instituição como transmissora** (`role` `SERVER`), com os mesmos níveis do zoom da [T12](#t12) e o [seletor de período](#seletor-de-periodo), que começa no mês da prévia (spec 013 do portal):
- **Família:** IC, conformidade ampliada, cobertura e respostas validadas, o porquê da cor numa frase, "O que mais derruba a nota" (os erros da família por impacto) e "Onde a nota cai" (os endpoints da pior nota para a melhor). A prévia conta só o tráfego de produção nos endpoints do escopo oficial; o zoom conta tudo o que o Validador MQD recebeu da família no período, e a tela avisa.
- **Endpoint** e **erro:** iguais aos da T12, com a resposta mascarada no papel `SERVER` e a evidência em nome da própria instituição.
- A trilha volta a "Prévia do IQD"; os níveis ficam no endereço (`#T10?familia=…&endpoint=…&erro=…&periodo=…`).

É aqui que se investigam os problemas da instituição: a T12 é só a visão de cliente, sem a própria instituição ([RN58 do MQD](../02-arquitetura/execucao-local.md#a-própria-instituição-e-a-prévia-do-iqd)).

### <a id="t11"></a>T11 — Conformidade por endpoint (E)
Filtros de papel (`SERVER` por padrão, ou `CLIENT`) e família, no período do [seletor](#seletor-de-periodo). Em cima, **Por endpoint**: uma linha por endpoint no período inteiro, com validadas de recebidas, IC, cobertura, conformidade ampliada, semáforo e "amostra insuficiente", do pior IC para o melhor (`agrupar=endpoint`). "Investigar" num endpoint mostra a série só dele, com a trilha "Todos os endpoints › endpoint" para voltar; o papel, a família, o endpoint e o período ficam no endereço (`#T11?role=CLIENT&familia=accounts&endpoint=…&periodo=1h`), para mandar o link a alguém. Mudar o papel ou a família tira o endpoint. Embaixo, **Ao longo do período**: a mesma conta ponto a ponto. A série sai por minuto até 1 hora, por hora até 3 dias e por dia acima disso; "Por" troca entre as resoluções que cabem na janela (por minuto até 6 horas, por hora até 31 dias). Fonte: [M-08](../01-requisitos/apis-necessarias-dos-modulos.md#m-08).

### <a id="t12"></a>T12 — Outras instituições (E)
Uma linha por transmissora (`role` `CLIENT`) no período do [seletor](#seletor-de-periodo): IC, cobertura, erros abertos e semáforo. "Uso interno, com a evidência pronta para levar ao banco." O zoom de cada banco (banco, endpoint e erro) usa o mesmo período, que segue no endereço. Fonte: [M-09](../01-requisitos/apis-necessarias-dos-modulos.md#m-09).

### <a id="t13"></a>T13 — Erros (E)
Lista de erros por `role`, instituição, endpoint, campo e tipo, com estado (`novo`, `ativo`, `resolvido`, `reaberto`), primeira e última vez, no período do [seletor](#seletor-de-periodo). Abrir conta o erro só no período e mostra o esperado, o valor mascarado, a primeira evidência e até 50 `fapiInteractionId` por hora, cada um com link para o [T07](engenharia.md#t07). Fonte: [M-10](../01-requisitos/apis-necessarias-dos-modulos.md#m-10). Vazio: "Nenhum erro aberto com esses filtros."

### <a id="t14"></a>T14 — Alertas (E)
Alertas por nível (informativo, amarelo, vermelho) e estado (aberto, reconhecido, encerrado). "Reconhecer" pede motivo ([RN47](../01-requisitos/regras-de-negocio.md#rn47)). Fonte: [M-11](../01-requisitos/apis-necessarias-dos-modulos.md#m-11).

### <a id="t15"></a>T15 — Retorno oficial (E)
Carga do arquivo de tickets semanais e do IQD mensal, como veio, e a lista das cargas. O canal do retorno oficial ainda está pendente no Validador MQD ([Q15](../07-gerenciamento/perguntas.md#q15)). Fonte: [M-15](../01-requisitos/apis-necessarias-dos-modulos.md#m-15).

### <a id="t16"></a>T16 — Reprocessar (E)
Período, régua e motivo; mostra o progresso. Fonte: [M-15](../01-requisitos/apis-necessarias-dos-modulos.md#m-15).

## Menu PCM

### <a id="t20"></a>T20 — Visão geral (E)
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

### <a id="t21"></a>T21 — Prazo de hoje (E)
Contagem regressiva até as 08:00 (GMT) de D+1, eventos ainda sem envio por endpoint e método, projeção do SLA D+1 e dias de tolerância usados no mês. Fonte: [P-05](../01-requisitos/apis-necessarias-dos-modulos.md#p-05). Vazio: "Tudo o que foi medido hoje já está em lote enviado."

### <a id="t22"></a>T22 — Ocorrências (E)
Lista filtrável por severidade, estado, validação, `role`, contraparte, endpoint e dia. Abrir mostra a regra, a evidência (até 5 `fapiInteractionId`) e o histórico. Mudar o estado (`EM_TRATAMENTO`, `RESOLVIDA`, `ACEITA`, `FALSO_POSITIVO`) pede motivo e usa a versão lida da ocorrência ([RN47](../01-requisitos/regras-de-negocio.md#rn47)). Se outra pessoa mudou antes: "Alguém mudou este item antes de você. Recarregue para ver o valor atual." Estado não permitido: "Esta mudança não é permitida para o estado atual da ocorrência." Fonte: [P-06](../01-requisitos/apis-necessarias-dos-modulos.md#p-06).

### <a id="t23"></a>T23 — Investigar chamada (E)
Campo de `fapiInteractionId` que abre o [T07](engenharia.md#t07). Fonte: [P-03](../01-requisitos/apis-necessarias-dos-modulos.md#p-03).

### <a id="t24"></a>T24 — Contrapartes (E)
Uma linha por participante: volume, pareamento estimado e divergências abertas, "para levar ao fórum do ecossistema". Fonte: [P-07](../01-requisitos/apis-necessarias-dos-modulos.md#p-07).

### <a id="t27"></a>T27 — Desempenho das transmissoras (E)
O que a PCM oficial vai apontar de cada banco, calculado antes, com a medição da instituição (a etiqueta "pela medição da instituição" fica no topo). Fonte: [P-11](../01-requisitos/apis-necessarias-dos-modulos.md#p-11). Zoom no endereço (`#T27?mes=&banco=&endpoint=&metodo=&versao=&dia=`), como a T12:
1. **Bancos do mês:** chamadas, endpoints conformes, em risco e não conformes, disponibilidade do mês e dos 90 dias, pior P95 contra o SLA e limites (429, 423, 529). Os piores primeiro.
2. **Endpoints de um banco:** a situação do mês e um quadrado por dia (conforme, dentro da tolerância, não conforme, sem SLA).
3. **Um endpoint:** a tabela dos dias (chamadas, P95, SLA, disponibilidade, validações), o gráfico por hora do dia escolhido e os erros agrupados por status, código e outcome, com "ainda acontecendo".
4. **Chamadas de exemplo:** até 5 do dia (as mais lentas) ou do erro escolhido, com o `fapiInteractionId`.

### <a id="t26"></a>T26 — Reprocessar (E)
Período, versão da regra e motivo; lista dos pedidos, progresso e resumo do que abriu e fechou. Fonte: [P-10](../01-requisitos/apis-necessarias-dos-modulos.md#p-10).

## Menu Coletor

### <a id="t30"></a>T30 — Saúde (E)
**Topo:** uma frase de resumo, montada dos números da saúde e do resumo dos fluxos, como "A coleta está em dia em 1 de 3 transmissoras. O Banco Lento está parado, com 840 coletas atrasadas há 2 h." Atualiza a cada 30 segundos.

```
┌──────────────────────────────────────────────────────────────────────────┐
│ Coletor › Saúde                                   atualizado às 10:42:30 │
│ A coleta está em dia em 1 de 3 transmissoras. O Banco Lento está parado, │
│ com 840 coletas atrasadas há 2 h.                                        │
│ ┌──────────┐ ┌───────────┐ ┌──────────────────────┐ ┌──────────────────┐ │
│ │ Em dia   │ │ Atrasados │ │ Coletas na última h. │ │ Lista de consent.│ │
│ │ 965      │ │ 865       │ │ 1.480                │ │ ✓ relida às 10:41│ │
│ │          │ │           │ │ 1.446 deram certo ·  │ │ 12 lidos,        │ │
│ │          │ │           │ │ 34 com erro          │ │ 10 gravados      │ │
│ └──────────┘ └───────────┘ └──────────────────────┘ └──────────────────┘ │
│ Transmissora  Situação  Fluxos ativos  Em dia  Atrasados   Última  Na última hora │
│ Banco Alfa    Em dia        960         960     0          há 1 min  1.225 · 5    │
│ Banco Lento   Parado        840           0   840 (2 h)    há 2 min    193 · 17   │
│ Banco Beta    Atenção        30           5    25 (30 min) há 1 h       28 · 12   │
│ ▸ Detalhes técnicos                                                      │
└──────────────────────────────────────────────────────────────────────────┘
```
**Cartões:** "Em dia" (fluxos ativos menos os vencidos), "Atrasados" (os vencidos), "Coletas na última hora" com "X deram certo · Y com erro" (de `coletasUltimaHora` e `taxaDeErro`) e "Lista de consentimentos", com a última releitura: quando foi, se deu certo e quantos consentimentos leu e gravou. Quando a última falhou, o cartão fica vermelho com "✕ Releitura da lista falhou às 10:41:00", a hora da última que deu certo e, para a Engenharia, o motivo. Sem nenhuma rodada ainda: "O Coletor ainda não releu a lista de consentimentos." Onde o Coletor não manda a releitura, o cartão não aparece. A hora segue a do "atualizado às", no horário de Brasília.

**Tabela por transmissora:** Situação, Fluxos ativos, Em dia, Atrasados com o atraso, Última coleta (relativa: "há 2 min") e Na última hora ("ok · erro"). A saúde e o resumo dos fluxos se juntam pelo `organisationId`. Cada título de coluna explica a conta ao passar o mouse. A situação é "Em dia" sem vencidos, "Atenção" com algum vencido ou taxa de erro alta (na cor que a saúde manda) e "Parado" quando há fluxos ativos e nenhum em dia. Clicar na transmissora abre o [zoom dos erros](#t30-erros) na própria T30, filtrado por ela; a Agenda ([T34](#t34)) continua a um clique. O cartão "Coletas na última hora" e a coluna "Na última hora" também abrem o zoom (spec 013), porque os fluxos que levaram 500 seguem ativos, reagendados pelo backoff, e não aparecem como atrasados na T34.

**Detalhes técnicos:** bloco recolhido com o que antes ficava no fim da tela: respostas 429, 423 e 529, fluxos em quarentena e bloqueados por transmissora, captura pelo gateway, envio aos ingestores e buffer, base de transações, instâncias e os alertas abertos.

Fonte: [C-05](../01-requisitos/apis-necessarias-dos-modulos.md#c-05), [C-06](../01-requisitos/apis-necessarias-dos-modulos.md#c-06) (`GET /v1/coletor/fluxos/resumo`), [C-12](../01-requisitos/apis-necessarias-dos-modulos.md#c-12) (`GET /v1/coletor/erros`, `GET /v1/coletor/erros/evolucao`), [C-10](../01-requisitos/apis-necessarias-dos-modulos.md#c-10). Os nomes de banco do exemplo são fictícios, como no Coletor.

#### <a id="t30-erros"></a>Zoom dos erros dentro da T30 (spec 013)
"Quais coletas deram erro, onde, com qual código e desde quando." Não é uma tela própria (decisão do usuário em 03/12/2026): o zoom abre na própria Saúde, pelo cartão "Coletas na última hora", pela coluna "Na última hora" ou pelo nome do banco na tabela, já com o banco filtrado, e desce ali mesmo. A trilha mostra Saúde › {banco} › {código em endpoint} › {fluxo}, e os filtros ficam no endereço da T30 (`#T30?banco=…&familia=…&fluxo=…&endpoint=…&desfecho=…&codigo=…&fluxoId=…`; `banco` é o `organisationId`, que vai ao BFF como `transmissora`).

1. **Erros da janela** (`GET /v1/coletor/erros`, janela de 1 a 48 h, padrão 1 h): os totais (coletas, com falha, sem sucesso, taxa de erro) e uma linha por banco, endpoint, desfecho e código, do maior número de ocorrências para o menor: ocorrências sobre as coletas do endpoint, fluxos afetados agora, última ocorrência, "ainda acontecendo", a explicação e a regra. O banco vem pelo nome cadastrado; o `organisationId` vai no filtro.
2. **Evolução** (`GET /v1/coletor/erros/evolucao`, padrão 24 h): por hora, as coletas, as com falha e as ocorrências do erro escolhido, com o começo do problema ("desde as 07:00" ou "antes da janela").
3. **Fluxos com esse erro** (`GET /v1/coletor/fluxos` com `transmissora`, `familia`, `fluxo`, `desfecho` e `codigo`): os fluxos, a última falha e quantas falhas faltam para a quarentena.
4. **Última falha do fluxo** (`GET /v1/coletor/fluxos/falha?fluxoId=`, classe `tecnico`): a hora, o desfecho e o código, e a chamada: método, URL como foi ao proxy do fornecedor de Open Finance, endpoint, status ou timeout, os x-fapi-interaction-id enviado e recebido, o correlationId, as repetições, os `errors[].code` e o corpo, só quando é o envelope de erro oficial (até 4 KB); sem ele, o motivo. Sem chamada (sem cota, consentimento inativo), a tela diz que a coleta não chegou a chamar a transmissora.

Os níveis 1 e 2 são da T30; os níveis 3 e 4 aparecem só para quem vê a [T34](#t34) (`listarFluxosComAtencao` e `obterUltimaFalhaDoFluxo`, hoje a Engenharia). Fonte: [C-12](../01-requisitos/apis-necessarias-dos-modulos.md#c-12) e [C-06](../01-requisitos/apis-necessarias-dos-modulos.md#c-06). Vazio: "Nenhuma coleta deu erro nesta janela."

### <a id="t31"></a>T31 — Fluxos com atenção (E)
Abas "Em quarentena" e "Bloqueados", com filtros por transmissora e família e paginação. "Reativar" por linha ou em lote, sempre com motivo obrigatório. O resultado aparece por fluxo: reativado, não estava parado, autorização sem validade ou não encontrado. As linhas mostram `consentId` e `resourceId` (classe `tecnico`). Fonte: [C-06](../01-requisitos/apis-necessarias-dos-modulos.md#c-06). Vazio: "Nenhum fluxo em quarentena."

### <a id="t34"></a>T34 — Agenda da coleta (E)
**Topo:** "Quando cada fluxo vai ser coletado de novo, do mais cedo para o mais tarde."

Filtros: transmissora, tipo de coleta, situação, "Só atrasados", "Último desfecho" (todos, com falha ou cada desfecho, com o código; `comFalha`, `desfecho` e `codigo`, spec 013) e busca por consentimento ou recurso. A lista vem pela próxima coleta (`ordem=proximaColeta`) e cresce com "Carregar mais", pelo cursor. Colunas: Transmissora, com o `consentId`; O que coleta (o nome em português de `familia:fluxo`, como "Transações da conta"), com o `resourceId`; Frequência ("todo dia", "a cada 6 dias", "todo mês"); Última coleta (hora, desfecho em palavras e "Nª falha seguida"); Próxima coleta (data e hora, "atrasado N min", "nova tentativa" ou "parado até reativar" para quarentena e bloqueado); Dados até (`dataCoberta` ou "nunca coletado"). Aberta pela [T30](#t30), já vem filtrada pela transmissora clicada. Fonte: [C-06](../01-requisitos/apis-necessarias-dos-modulos.md#c-06) (`GET /v1/coletor/fluxos` e `GET /v1/coletor/fluxos/resumo`). Vazio: "Nenhum fluxo com esses filtros."

