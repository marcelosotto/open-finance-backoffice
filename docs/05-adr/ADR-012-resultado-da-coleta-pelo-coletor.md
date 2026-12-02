# ADR-012: Resultado da coleta pelo Coletor enquanto o PCM não está ligado

**Status:** Aceito (decisão do usuário)
**Data:** 2026-12-01

## Contexto
Na busca do Atendimento (T01 a T03), as frases de sucesso e de falha da coleta (FR-11 a FR-21) saem das chamadas medidas pelo Validador PCM (P-02). O PCM ainda não está ligado: no ambiente local, ele é um dublê com respostas fixas. Assim, o N1 que busca o cliente que reclama que "não vieram os dados" não vê a última coleta de verdade.

O Coletor já devolve, por consentimento, o resultado da última coleta de cada fluxo na consulta de consentimentos (C-04, `POST /api/v1/consentimentos/consultas`): `fluxo`, `ultimoDesfecho`, `ultimoCodigoDeErro`, `falhasSeguidas`, `dataCoberta`, `ultimaColetaEm` e `proximoVencimento`. O BFF usava só a família, o estado, a hora e o atraso (FR-24, FR-25 e FR-27).

## Decisão
- O BFF passa a gerar, por produto, uma frase do **resultado da última coleta** de cada fluxo do Coletor ([catálogo](../08-telas/catalogo-de-frases.md#fontes), versão `2026.12-rascunho`):
  - **Sucesso:** FR-28, "{quando}, buscamos {dados} de {produto} no {banco} e deu tudo certo. Os dados estão atualizados até {dataCoberta}."; sem `dataCoberta`, FR-29, a mesma frase sem a data.
  - **Falha:** a frase que já existe para o mesmo erro (FR-08 a FR-10, FR-12 a FR-21), pelo `ultimoDesfecho` e pelo `ultimoCodigoDeErro`, com o mesmo mapa de status das chamadas do PCM. Por exemplo, `aguardando_retry` vira FR-12, `falha_transitoria` com `503` vira FR-16 e `timeout` vira FR-15. O que não tem frase vira FR-99.
  - A falha ganha "Já são {n} falhas seguidas." com 2 ou mais, e "A próxima tentativa é {quando}." com o fluxo `ativo` e o `proximoVencimento` no futuro.
- O resultado da coleta vale como **fato de estado**: é a situação de agora, mesmo que a última coleta seja antiga (o fluxo de faturas é mensal). Ele pinta o produto pela cor da frase e não entra na conta de tentativas do PCM ([RN19](../01-requisitos/regras-de-negocio.md#rn19)), que continua sendo só das chamadas medidas.
- **Sem repetir o PCM:** a falha do Coletor com a mesma frase que o PCM mediu para o mesmo banco, produto e dia sai da linha do tempo, e continua valendo para a cor e o motivo. O sucesso do Coletor fica ao lado da contagem do PCM (FR-11), porque diz até quando os dados estão atualizados, o que o PCM não sabe.
- Não há resultado para o fluxo `bloqueado` (o FR-25 ou, com o motivo `recurso_indisponivel`, o FR-08 já dizem a causa), para o `desligado` nem para o fluxo `recursos`, que não é um produto.
- O BFF traduz as famílias da API de operação do Coletor para os nomes oficiais (`contas` → `accounts`, `cartao` → `credit-cards-accounts`, `emprestimo` → `loans` e, desde a API de operação 0.5.0 do Coletor, `financiamento` → `financings`, `adiantamento_a_depositantes` → `unarranged-accounts-overdraft`, `direitos_creditorios` → `invoice-financings`, `cambio` → `exchanges`, `renda_fixa_bancaria` → `bank-fixed-incomes`, `renda_fixa_credito` → `credit-fixed-incomes`, `renda_variavel` → `variable-incomes`, `tesouro_direto` → `treasure-titles` e `fundos` → `funds`). Os cinco fluxos de investimento entram juntos no produto "Investimentos". Sem isso, os fluxos do Coletor de verdade não apareciam na busca. O fluxo `recursos` continua fora da tela: ele lê a API de Recursos e não é um produto.

## Alternativas consideradas
- **Esperar o PCM:** o N1 continuaria sem ver a coleta até o PCM entrar no ar, e o PCM não tem a data coberta.
- **Contar o resultado do Coletor como tentativa:** o Coletor guarda só a última coleta de cada fluxo, não as tentativas da janela. Somar com as chamadas do PCM contaria duas vezes a mesma chamada e mudaria a taxa de sucesso da RN19.
- **Tirar o fato do Coletor sempre que o PCM tiver dado:** perderia a data coberta e as falhas seguidas, e uma falha antiga do PCM fora da janela deixaria o produto sem cor.

## Consequências
- A busca mostra a última coleta real por produto: quando foi, se deu certo, o erro e até quando os dados estão atualizados. O PCM e o MQD ficam como estavam.
- Quando o PCM for ligado, as duas fontes convivem pela regra acima; este ADR deve ser revisto para decidir se o resultado da coleta continua como estado.
- O catálogo passa a `2026.12-rascunho`, com FR-28, FR-29, os marcadores `{dados}` e `{dataCoberta}` e a coluna do resultado da coleta.
- Os valores de `ultimoDesfecho` e `ultimoCodigoDeErro` são do Coletor (`DesfechoDaColeta` e a execução da coleta, no repositório dele). Um valor novo lá vira FR-99 aqui até o mapa ser atualizado.
