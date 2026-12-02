# ADR-013: Payload da última coleta na busca do cliente

**Status:** Aceito (decisão do dono do produto)
**Data:** 2026-12-02

## Contexto
Na busca do cliente (T02), o Atendimento vê por produto a situação curta e o resumo das coletas ([ADR-012](ADR-012-resultado-da-coleta-pelo-coletor.md)), mas não vê o que o banco entregou. Quando o cliente diz que "a fatura veio errada" ou que "falta uma transação", o N1 precisa pedir à Engenharia para olhar a base de transações do Coletor.

O Coletor já devolve, na consulta de consentimentos (C-04), os recursos de cada consentimento (`resourceId`, `type`, `status`) e, por fluxo, o `fluxoId` e o `resourceId`; o BFF descartava os dois. A coleta ativa do Coletor grava os registros de cada página dos fluxos de lista (transações, faturas, pagamentos e eventos de câmbio) na base de transações (RN47 e ADR-004 do Coletor). Até aqui, essa base era só para a análise da engenharia de Open Finance e não ia a outros módulos.

Decisão do dono do produto (02/12/2026): na busca do cliente, o usuário clica no produto de um banco, vê os recursos daquele produto e, clicando no fluxo de um recurso, vê o payload Open Finance guardado da última coleta.

## Decisão
- **Recursos no resultado.** Cada produto do resultado (`ProdutoDto`) ganha `recursos`, sempre presente: os `resourceId` distintos dos fluxos da família do produto nos consentimentos daquele banco, por `resourceId`, com o `tipo` e o `status` tirados de `recursos[]` do mesmo consentimento. Cada recurso traz os fluxos, na ordem do catálogo (transações, faturas, pagamentos, eventos, saldos, limites, dados, parcelas, garantias, recursos) e depois pelo código, com `fluxoId`, `fluxo` (código do Coletor), `nome` (texto da tela; o código desconhecido vem como veio), `ultimaColetaEm`, `deuCerto` (nulo se nunca coletou), `dadosAte` e `temPayload` (verdadeiro só para `transacoes`, `faturas`, `pagamentos` e `eventos`). O produto só autorizado ("Sem coleta") e a seção "levou" vêm com `recursos: []`. O mesmo fluxo em dois consentimentos do banco vale pelo que coletou por último.
- **Rota nova** `GET /v1/atendimento/buscas/{buscaId}/registros?fluxoId=&limite=` (`obterRegistrosDoFluxo`, limite de 1 a 200, padrão 50), com os perfis da busca (`atendimento` e `engenharia`). O BFF:
  1. reabre a busca guardada com as regras de `GET /v1/atendimento/buscas/{buscaId}` (vencida: 404 "Esta busca venceu. Faça a busca de novo.");
  2. pergunta de novo ao Coletor pelos critérios guardados (pelo protocolo, com o `consentId` da chamada no PCM, como na sequência 01) e confere que o `fluxoId` é de um consentimento da busca; na busca por conta, só do produto Conta, que é o que a tela mostra. Fora disso, 404 "Não encontramos o que você pediu.": não se lê o payload de um cliente que não foi buscado;
  3. pede `GET /api/v1/fluxos/registros?id={fluxoId}&limite={n}` ao Coletor e devolve `fluxoId`, `resourceId`, `fluxo`, `nome`, `coletadoEm`, `total`, `mostrados` e `registros[] { pagina, registro }`, com o registro como veio do banco;
  4. registra o acesso ([RN16](../01-requisitos/regras-de-negocio.md#rn16)) com `tipo = registros`, o `fluxoId` e `resultados = total`.
- **Erros.** Coletor com 503 (base de transações desligada): 503 `urn:backoffice:sem-dado-bruto`, "O dado bruto não está disponível neste ambiente.". Coletor com 404: 404. Coletor fora do ar, demorando ou com outro erro, inclusive na conferência dos consentimentos: o 503 de módulo indisponível que o BFF já usa. `fluxoId` ausente ou limite fora de 1 a 200: 422 "Confira o fluxo e o limite.".
- **Classe dos campos.** Os campos novos, inclusive o `registro`, são `x-classe: cliente`: o Atendimento é quem abre o payload na T02, e o `fluxoId` precisa chegar a ele para o clique.
- **Privacidade.** O BFF nunca escreve o payload em log nem o guarda no MongoDB; o registro de acesso tem só pseudônimos, o `buscaId` e o `fluxoId`.

## Alternativas consideradas
- **Deixar o payload só para a Engenharia (`x-classe: corpo`):** seguiria a RN47 do Coletor como estava, mas o N1 continuaria sem ver o que o banco entregou, que é o pedido do dono do produto.
- **Ler o payload pelo `resourceId` sem conferir a busca:** mais simples, mas qualquer `fluxoId` conhecido abriria os dados de qualquer cliente. A conferência pelos critérios guardados amarra o acesso à busca, que já fica registrada (RN15, RN16).
- **Guardar os recursos e fluxos na busca registrada:** evitaria a segunda consulta ao Coletor, mas a busca guarda só pseudônimos e critério (RN15); a consulta de novo segue o que `GET /v1/atendimento/buscas/{buscaId}` já faz.

## Consequências
- A T02 ganha o detalhe do recurso: produto → recursos → fluxo → registros da última coleta.
- A RN47 e o ADR-004 do Coletor são revistos em paralelo, no repositório dele: a base de transações passa a ser lida também pelo back-office, por esta rota, e não só pela análise da engenharia.
- **Produção:** a base de transações fica desligada por configuração até o jurídico responder a Q12 do Coletor (forma, acesso e retenção). Até lá, em produção, a tela diz "O dado bruto não está disponível neste ambiente." e o resto da busca segue igual.
- O BFF depende de uma rota nova do Coletor, `GET /api/v1/fluxos/registros` ([C-11](../01-requisitos/apis-necessarias-dos-modulos.md#c-11)).
- A matriz ganha a linha da rota na T02, e o contrato passa a 70 operações.
