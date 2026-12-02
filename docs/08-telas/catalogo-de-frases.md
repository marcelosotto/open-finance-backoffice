# Catálogo de frases

**Versão do catálogo:** `2026.12-rascunho`. Regras: [RN21](../01-requisitos/regras-de-negocio.md#rn21) a [RN27](../01-requisitos/regras-de-negocio.md#rn27). Decisão: [ADR-008](../05-adr/ADR-008-frases-do-atendimento-no-bff.md).

As frases saem do BFF. Marcadores: `{quando}` ("Ontem às 10:15", "20/11 às 14:02", "Hoje"), `{banco}` (nome do cadastro de participantes), `{produto}` ([produtos](../01-requisitos/regras-de-negocio.md#produtos)), `{quantidade}` (com 1, a frase diz "1 vez"), `{quem}` ([RN21](../01-requisitos/regras-de-negocio.md#rn21)), `{dados}` (o que o fluxo do Coletor busca: "as transações", "as faturas", "os pagamentos", "os eventos" ou "os dados") e `{dataCoberta}` (até que dia os dados estão atualizados, "23/11/2026"). A frase começa com `{quando}` e termina com ponto. Os fatos de origem usam os nomes e os valores oficiais ([F01](../00-visao-geral/referencias.md#f01), [F02](../00-visao-geral/referencias.md#f02), [F06](../00-visao-geral/referencias.md#f06), [F07](../00-visao-geral/referencias.md#f07)) ou, na coluna "Resultado da coleta", os valores do Coletor (`ultimoDesfecho` e `ultimoCodigoDeErro`); a frase não.

## Fontes
| Fonte | De onde vem | Frases |
|---|---|---|
| Coletor: consentimento | `status`, `rejection` e `recursos[]` da consulta de consentimentos (C-04) | FR-01 a FR-10 |
| Coletor: estado do fluxo | `fluxos[].estado`, `motivo` e `atrasoMinutos` (C-04) | FR-08, FR-24, FR-25, FR-27 |
| Coletor: resultado da coleta | `fluxos[].ultimoDesfecho`, `ultimoCodigoDeErro`, `falhasSeguidas`, `dataCoberta`, `ultimaColetaEm` e `proximoVencimento` (C-04), enquanto o PCM não está ligado ([ADR-012](../05-adr/ADR-012-resultado-da-coleta-pelo-coletor.md)) | FR-08 a FR-10, FR-12 a FR-21, FR-28, FR-29, FR-99 |
| Validador PCM | Cada chamada medida (P-02): `statusCode`, `outcome` e `statusOrigin` | FR-11 a FR-22, FR-40 a FR-43, FR-99 |
| Validador MQD | Validação `invalid` (M-03) | FR-23, FR-44 |

A mesma falha que o PCM e o Coletor trazem para o mesmo banco, produto e dia aparece uma vez só na linha do tempo, a do PCM; a do Coletor continua valendo para a cor e para o motivo do produto. O sucesso do Coletor (FR-28, FR-29) aparece ao lado da contagem do PCM (FR-11), porque diz até quando os dados estão atualizados ([ADR-012](../05-adr/ADR-012-resultado-da-coleta-pelo-coletor.md)).

## Linha do tempo — dados que o cliente trouxe de outros bancos (`role` `CLIENT`)
| Código | Fato de origem | Resultado da coleta (Coletor) | Cor | Frase |
|---|---|---|---|---|
| FR-01 | Consentimento `AWAITING_AUTHORISATION` | — | Amarelo | {quando}, o pedido de compartilhamento com o {banco} foi criado e ainda espera a confirmação do cliente no {banco}. |
| FR-02 | Consentimento `AUTHORISED` | — | Verde | {quando}, o cliente autorizou o compartilhamento dos dados de {produto} do {banco}. |
| FR-03 | `REJECTED` com `CUSTOMER_MANUALLY_REVOKED` | — | Vermelho | {quando}, o cliente cancelou a autorização de compartilhamento dos dados com o {banco}. |
| FR-04 | `REJECTED` com `CUSTOMER_MANUALLY_REJECTED` | — | Vermelho | {quando}, o cliente não confirmou o compartilhamento no {banco}. |
| FR-05 | `REJECTED` com `CONSENT_EXPIRED` | — | Vermelho | {quando}, o pedido de compartilhamento com o {banco} venceu antes de ser confirmado. |
| FR-06 | `REJECTED` com `CONSENT_MAX_DATE_REACHED` | — | Vermelho | {quando}, a autorização de compartilhamento com o {banco} chegou ao fim do prazo escolhido pelo cliente. |
| FR-07 | `REJECTED` com `CONSENT_TECHNICAL_ISSUE` ou `INTERNAL_SECURITY_REASON` | — | Vermelho | {quando}, a autorização com o {banco} foi encerrada por {quem}, por um motivo técnico ou de segurança. |
| FR-08 | Recurso `UNAVAILABLE`; fluxo `bloqueado` com motivo `recurso_indisponivel` | `recurso_indisponivel` | Vermelho | {quando}, o {banco} informou que este {produto} não está mais disponível (por exemplo, foi encerrado). |
| FR-09 | Recurso `TEMPORARILY_UNAVAILABLE` | `recurso_indisponivel_temporario` com `STATUS_RESOURCE_TEMPORARILY_UNAVAILABLE` | Amarelo | {quando}, o {banco} informou que este {produto} está indisponível por um tempo. |
| FR-10 | Recurso `PENDING_AUTHORISATION` | `recurso_indisponivel_temporario` com `STATUS_RESOURCE_PENDING_AUTHORISATION` | Amarelo | {quando}, o {banco} informou que falta a confirmação de outra pessoa para compartilhar este {produto}. |
| FR-11 | PCM: respostas 2XX agrupadas no dia | — (ver FR-28) | Verde | {quando}, buscamos os dados de {produto} no {banco} {quantidade} vezes e deu tudo certo. |
| FR-12 | PCM: 429 (`TOO_MANY_REQUESTS`) | `aguardando_retry`; `falha_transitoria` com `429` | Amarelo | {quando}, o {banco} pediu para esperarmos um pouco, porque recebeu pedidos demais ao mesmo tempo. |
| FR-13 | PCM: 529 (`SITE_IS_OVERLOADED`) | `falha_transitoria` com `529` | Amarelo | {quando}, o {banco} estava sobrecarregado e pediu para tentarmos mais tarde. |
| FR-14 | PCM: 423 (`LOCKED`, limite mensal) | `limite_mensal`; `sem_cota` (a cota do mês acabou antes do pedido) | Amarelo | {quando}, o limite de atualizações do mês para os dados de {produto} no {banco} foi atingido. Os dados voltam a ser atualizados no mês que vem. |
| FR-15 | PCM: 408 (`outcome` `timeout`) | `timeout` | Amarelo | {quando}, o {banco} demorou demais para responder, e a busca dos dados de {produto} não terminou. |
| FR-16 | PCM: 5XX da contraparte | `falha_transitoria` com `500` a `599` (menos `529`) | Amarelo | {quando}, o {banco} estava com problema e não entregou os dados de {produto}. |
| FR-17 | PCM: erro com `statusOrigin` `intermediary` | `falha_transitoria` com `token_do_proxy_recusado` | Amarelo | {quando}, houve uma falha no caminho entre nós e o {banco}, e os dados de {produto} não chegaram. |
| FR-18 | PCM: `connection-failure` | `falha_transitoria` com `rede` | Amarelo | {quando}, não conseguimos falar com o {banco} para buscar os dados de {produto}. |
| FR-19 | PCM: 401 ou 403 por autorização sem validade | `nao_autorizado`; `falha_transitoria` com `401` ou `403` | Vermelho | {quando}, o {banco} informou que a autorização de compartilhamento não vale mais para os dados de {produto}. |
| FR-20 | PCM: 404 | `falha_transitoria` com `404` | Amarelo | {quando}, o {banco} não encontrou os dados de {produto} que pedimos. |
| FR-21 | PCM: 422 ou 400 | `paginacao_recusada`, `parametro_invalido`; `falha_transitoria` com `400` ou `422` | Amarelo | {quando}, o {banco} recusou o nosso pedido dos dados de {produto}. Isso é com a nossa equipe técnica. |
| FR-22 | PCM: `cancelled-before-send` | — | — (não muda a cor) | {quando}, um pedido dos dados de {produto} ao {banco} foi cancelado antes de sair. |
| FR-23 | Validador MQD: resposta `invalid` | — | Amarelo | {quando}, o {banco} enviou parte dos dados de {produto} incompleta ou num formato errado. |
| FR-24 | Coletor: fluxo `em_quarentena` | — | Vermelho | {quando}, paramos de buscar os dados de {produto} no {banco} depois de várias falhas seguidas. A nossa equipe técnica vai olhar. |
| FR-25 | Coletor: fluxo `bloqueado` (menos `recurso_indisponivel`, que é FR-08) | — | Vermelho | {quando}, paramos de buscar os dados de {produto} no {banco}, porque a autorização não estava valendo. |
| FR-26 | Coletor: fluxo reativado | — | Verde | {quando}, voltamos a buscar os dados de {produto} no {banco}. |
| FR-27 | Coletor: atraso acima do limite | — | Amarelo | {quando}, a atualização dos dados de {produto} do {banco} está atrasada. |
| FR-28 | — | `sucesso` com `dataCoberta` | Verde | {quando}, buscamos {dados} de {produto} no {banco} e deu tudo certo. Os dados estão atualizados até {dataCoberta}. |
| FR-29 | — | `sucesso` sem `dataCoberta` | Verde | {quando}, buscamos {dados} de {produto} no {banco} e deu tudo certo. |

**Resultado da coleta:** `{quando}` é o `ultimaColetaEm`. O resultado vale como estado (a situação de agora, mesmo de uma coleta antiga) e não entra na conta de tentativas do PCM ([RN19](../01-requisitos/regras-de-negocio.md#rn19)). Não aparece para o fluxo `bloqueado` (FR-08 ou FR-25 já dizem o motivo), para o `desligado` nem para o fluxo `recursos`, que não é um produto. Outro desfecho ou código (`falha_no_envio`, `operacao_fora_do_catalogo`, um status sem frase) vira FR-99.

**Complemento da falha da coleta:** depois da frase, sem marcador próprio:
- com `falhasSeguidas` de 2 ou mais, "Já são {n} falhas seguidas.";
- com o fluxo `ativo` e o `proximoVencimento` no futuro, "A próxima tentativa é {quando}." ("hoje às 10:00", "amanhã às 05:00", "26/11 às 09:00"). Não vai no FR-14, que já diz "no mês que vem".

Exemplo: "Hoje às 08:00, o Banco Beta estava com problema e não entregou os dados de Cartão de crédito. Já são 3 falhas seguidas. A próxima tentativa é hoje às 09:30."

## Linha do tempo — dados que o cliente levou para outros bancos (`role` `SERVER`)
| Código | Fato de origem | Cor | Frase |
|---|---|---|---|
| FR-40 | PCM: respostas 2XX agrupadas no dia | Verde | {quando}, o {banco} buscou aqui os dados de {produto} do cliente {quantidade} vezes, e entregamos tudo certo. |
| FR-41 | PCM: 5XX ou 408 do nosso lado | Amarelo | {quando}, o nosso sistema teve um problema ao entregar os dados de {produto} ao {banco}. |
| FR-42 | PCM: 429 ou 529 nossos | Amarelo | {quando}, pedimos ao {banco} que esperasse um pouco, porque recebemos pedidos demais ao mesmo tempo. |
| FR-43 | PCM: 423 nosso (limite mensal) | Amarelo | {quando}, o {banco} chegou ao limite de atualizações do mês para os dados de {produto} do cliente. |
| FR-44 | Validador MQD: resposta nossa `invalid` | Amarelo | {quando}, entregamos ao {banco} parte dos dados de {produto} num formato errado. A nossa equipe técnica já foi avisada. |

## Genérica
| Código | Fato de origem | Cor | Frase |
|---|---|---|---|
| FR-99 | Fato sem frase no catálogo | Cinza | {quando}, aconteceu algo com os dados de {produto} no {banco} que a nossa equipe técnica precisa olhar. |

## <a id="situacao-curta"></a>Situação curta (tabela da T02)
A coluna "Situação" da tabela de cada banco na [T02](atendimento.md#t02). O BFF escolhe pela cor do produto e pelo resumo das coletas dele, na ordem abaixo; a primeira que vale ganha. A frase longa do motivo só aparece, abaixo do produto, quando ele não está verde.

| Ordem | Quando | Situação |
|---|---|---|
| 1 | Produto cinza | Sem informação |
| 2 | A última coleta de um fluxo falhou e há 2 ou mais falhas seguidas | Falhou {n} vezes seguidas |
| 3 | Produto verde, mas a última coleta de um fluxo falhou sem frase que mude a cor (FR-99) | Última coleta falhou |
| 4 | Produto verde só pela autorização (FR-02), sem coleta | Sem coleta |
| 5 | Produto verde | Em dia |
| 6 | Produto amarelo | Atenção |
| 7 | Produto vermelho | Com problema |

## O que dizer ao cliente
Escolhido pela pior situação do caso ([RN25](../01-requisitos/regras-de-negocio.md#rn25)). Com mais de um banco com problema, acrescenta "Vimos também algo em mais {n} banco(s)".

| Código | Situação | Texto |
|---|---|---|
| OD-01 | Tudo verde (FR-02, FR-11, FR-28, FR-29) | Está tudo funcionando com o {banco}. Se os dados ainda não aparecem, peça para atualizar o app ou entrar de novo. |
| OD-02 | Banco pediu para esperar (FR-12, FR-13) | O {banco} está recebendo muitos pedidos e pediu um tempo. Os dados de {produto} devem aparecer nas próximas horas, sem o cliente precisar fazer nada. |
| OD-03 | Limite do mês (FR-14) | Os dados de {produto} do {banco} já foram atualizados o máximo de vezes permitido neste mês. Eles voltam a ser atualizados no mês que vem. |
| OD-04 | Banco instável (FR-15 a FR-18, FR-20, FR-27) | O {banco} está com instabilidade. Estamos tentando de novo e os dados devem aparecer assim que o {banco} voltar ao normal. |
| OD-05 | Autorização cancelada ou vencida (FR-03 a FR-07, FR-19, FR-25) | A autorização para trazer os dados do {banco} não está mais valendo. Para voltar a ver esses dados, o cliente precisa fazer um novo compartilhamento pelo app. |
| OD-06 | Esperando confirmação (FR-01, FR-10) | O compartilhamento com o {banco} ainda espera uma confirmação no próprio {banco}. Peça para o cliente conferir o app do {banco}. |
| OD-07 | Produto indisponível no banco (FR-08, FR-09) | O {banco} informou que este {produto} não está disponível para compartilhamento agora. Se o cliente achar estranho, ele pode procurar o {banco}. |
| OD-08 | Dados com erro (FR-21, FR-23) ou falha nossa (FR-24, FR-41, FR-44) | Encontramos um problema na forma como esses dados chegam, e a nossa equipe técnica já está olhando. Os dados devem voltar ao normal sem o cliente precisar fazer nada. |
| OD-09 | Sem informação (cinza) | Não encontramos registro recente com o {banco}. Confirme com o cliente se o compartilhamento foi feito e, se foi, escale para a Engenharia. |
| OD-10 | Nada encontrado | Não encontramos compartilhamento de dados para este cliente nos últimos 30 dias. Confirme o número ou busque por outro dado. |

## <a id="situacao-da-plataforma"></a>Situação da plataforma (T00)
Entrou com a spec 003 (`situacao-e-coleta`). A cor de cada bloco e de cada banco é a do módulo, sem recalcular ([PR04](../00-visao-geral/premissas.md#pr04)); a frase é escolhida por ela. Marcadores: `{banco}` e `{atraso}` ("40 minutos", "1 hora", "2 horas").

### Blocos
| Código | Situação | Frase |
|---|---|---|
| ST-01 | Coleta verde | A coleta dos dados de outros bancos está funcionando. |
| ST-02 | Coleta: pior banco amarelo com atraso de 15 minutos ou mais | O {banco} está demorando para responder. Os dados dele chegam com até {atraso} de atraso. |
| ST-03 | Coleta: pior banco amarelo sem atraso | O {banco} está com instabilidade. Os dados dele podem demorar para chegar. |
| ST-04 | Coleta: pior banco vermelho | Paramos de buscar alguns dados do {banco}. A nossa equipe técnica vai olhar. |
| ST-05 | Coleta amarela ou vermelha sem banco apontado | A coleta está com problema. A nossa equipe técnica vai olhar. |
| ST-06 | Simulador responde | Os bancos simulados estão respondendo. |
| ST-07 | Simulador não responde | Os bancos simulados não estão respondendo. |
| ST-08 | Módulo que ainda não informa a saúde (MQD, PCM) | Ainda sem informação. |
| ST-09 | Módulo fora do ar ou lento | Não conseguimos saber agora como está esta parte. Tente de novo em alguns minutos. |

### Bancos
| Código | Situação | Frase |
|---|---|---|
| ST-10 | Verde | Tudo certo. |
| ST-11 | Amarelo com atraso de 15 minutos ou mais | Os dados chegam com atraso. |
| ST-12 | Amarelo sem atraso | O banco está com instabilidade. |
| ST-13 | Vermelho | Paramos de buscar alguns dados deste banco. |

### Situação geral
| Código | Situação | Frase |
|---|---|---|
| ST-20 | Verde, sem nada faltando | Tudo está funcionando. |
| ST-21 | Verde, com informação faltando | Tudo o que conseguimos ver está funcionando, mas falta informação de uma parte. |
| ST-22 | Amarelo | Parte dos dados de outros bancos está chegando com atraso. |
| ST-23 | Vermelho | Uma parte da plataforma não está funcionando. A nossa equipe técnica vai olhar. |
| ST-24 | Tudo cinza | Não conseguimos saber agora como está a plataforma. |

### O que dizer ao cliente (T00)
Com mais de um banco com problema, acrescenta "Vimos também algo em mais {n} banco(s)." como nos `OD-nn`.

| Código | Situação | Texto |
|---|---|---|
| SD-01 | Nenhum banco com problema | A plataforma está funcionando. Se os dados do cliente não aparecem, busque o cliente para ver o caso dele. |
| SD-02 | Pior banco com atraso (ST-11) | Os dados do {banco} podem demorar algumas horas para aparecer. Não é preciso fazer nada. |
| SD-03 | Pior banco com instabilidade (ST-12) | O {banco} está com instabilidade. Os dados devem aparecer assim que ele voltar ao normal. Não é preciso fazer nada. |
| SD-04 | Pior banco parado (ST-13) | Estamos com problema para buscar os dados do {banco}, e a nossa equipe técnica já está olhando. Não é preciso fazer nada por enquanto. |
| SD-05 | Coleta sem informação | Não conseguimos ver agora a situação da plataforma. Busque o cliente para ver o caso dele ou tente de novo em alguns minutos. |

### Resumo para copiar
"Copiar resumo para a engenharia" leva, em linhas: "Situação da plataforma em {data} às {hora} (horário de Brasília)", a palavra da cor geral ("Tudo certo", "Atenção", "Problema" ou "Sem informação", [estados comuns](estados-comuns.md#semáforo)) com a frase geral, uma linha por bloco e uma por banco. Sem identificador, status HTTP nem nome de campo.
