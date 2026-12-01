# Premissas do Projeto

Premissas valem para **toda** a documentação e para todo o desenvolvimento do back-office. Qualquer exceção precisa estar escrita e justificada em ADR.

**Situação:** rascunho, aguardando revisão.

## <a id="pr01"></a>PR01 — Regra oficial por padrão
Nomes de campos, códigos, status e prazos vêm da documentação pública do Open Finance Brasil e do Banco Central, com fonte e versão em [referências](referencias.md). O BFF usa os mesmos nomes dos módulos: `role`, `fapiInteractionId`, `processTimespan`, `statusCode`, `endpoint`, `httpMethod`, `clientOrgId`, `serverOrgId`, `additionalInfo` e `errorCodes`. O que não tem nome oficial fica em inglês no contrato técnico. Para se afastar de uma regra oficial, só com ADR.

## <a id="pr02"></a>PR02 — As telas seguem o portal interno da instituição
O destino das telas é o portal interno da instituição, que já tem login, perfis, permissões e menu ([ADR-002](../05-adr/ADR-002-telas-no-portal-interno.md)). Para ver a plataforma funcionando desde já, construímos as telas em React no repositório `open-finance-portal`, no mesmo formato do portal e falando só com o BFF ([ADR-010](../05-adr/ADR-010-telas-proprias-em-react.md)). Não há login a desenvolver: no local, o perfil vem de um seletor. As telas seguem [telas](../08-telas/README.md).

## <a id="pr03"></a>PR03 — O portal só fala com o BFF
Nenhuma tela chama a API de um módulo direto. O BFF recebe a identidade e o perfil que o portal envia, aplica a [matriz](../01-requisitos/matriz-de-permissoes.md) e traduz os dados para a tela ([ADR-001](../05-adr/ADR-001-bff-unico.md)).

## <a id="pr04"></a>PR04 — A regra fica no módulo dono
O BFF não recalcula IQD, SLA, pareamento nem semáforo de módulo. Ele lê o resultado de cada módulo e só decide o que é dele: o que cada perfil vê, as frases do Atendimento, o semáforo do cliente por banco e produto, as aprovações e a auditoria. Uma validação de limite (por exemplo, meta interna mais frouxa que a oficial) é repetida no BFF só para dar a mensagem cedo; quem decide é o módulo.

## <a id="pr05"></a>PR05 — Documento e conta só em HMAC
CPF, CNPJ e conta digitados na busca viram HMAC na hora, dentro do BFF, com a mesma função e a mesma chave da biblioteca de captura do Coletor ([ADR-005](../05-adr/ADR-005-pseudonimo-na-busca.md)). O valor em claro:
- nunca vai para log, trace, métrica, URL, banco ou texto para copiar;
- nunca sai do processo do BFF;
- é descartado assim que o HMAC é calculado.

O valor digitado só volta para a tela mascarado (por exemplo, `***.456.789-**`).

## <a id="pr06"></a>PR06 — Atendimento sem nada técnico
A tela do Atendimento não mostra JSON, status HTTP, nome de campo, código de erro, nome de endpoint nem identificador técnico. Tudo vira frase. As frases saem do BFF, de um catálogo versionado ([ADR-008](../05-adr/ADR-008-frases-do-atendimento-no-bff.md)).

## <a id="pr07"></a>PR07 — Cada perfil vê só a classe de campo dele
Até 01/12/2026, o perfil Configuração alterava a plataforma sem ver dado de cliente. Ele foi unificado na Engenharia ([ADR-011](../05-adr/ADR-011-configuracao-unificada-na-engenharia.md)), que vê o dado de cliente para investigar casos. A premissa continua no corte por campo: cada perfil recebe só as classes que a matriz lhe dá, e o BFF corta o resto na resposta, não só esconde a tela ([RN03](../01-requisitos/regras-de-negocio.md#rn03)). Quem tem também outro perfil recebe a união das permissões ([RN02](../01-requisitos/regras-de-negocio.md#rn02)). A massa do Simulador é fictícia e não conta como dado de cliente ([RN40a](../01-requisitos/regras-de-negocio.md#rn40a)).

## <a id="pr08"></a>PR08 — Toda mudança é auditada
Toda mudança feita pelo back-office vale na hora e grava quem, quando, o antes, o depois e o motivo (`X-Motivo`), no BFF e no histórico do módulo. Não há segundo aprovador ([Q06](../07-gerenciamento/perguntas.md#q06); o [ADR-007](../05-adr/ADR-007-mudanca-com-segundo-aprovador.md) foi rejeitado).

## <a id="pr09"></a>PR09 — Corpo bruto só com justificativa e dentro dos 7 dias
A Engenharia vê o corpo da resposta mascarado por padrão. O bruto só aparece com justificativa registrada e dentro dos 7 dias em que o corpo bruto existe no log do Validador MQD. **Pendente do jurídico** ([Q03](../07-gerenciamento/perguntas.md#q03)): até a aprovação, o acesso ao bruto fica desligado.

## <a id="pr10"></a>PR10 — Roda 100% local
`docker compose` sobe o BFF, o MongoDB dele e os módulos, com o Simulador no papel dos outros bancos. No ambiente local, o perfil vem de um cabeçalho fixo de teste e o Swagger UI substitui o portal ([RNF08](../01-requisitos/requisitos.md#rnf08), [execução local](../02-arquitetura/execucao-local.md)).

## <a id="pr11"></a>PR11 — Anonimato
Nenhum nome, marca, sistema, domínio ou dado que identifique a instituição dona da plataforma aparece nos documentos, exemplos, contratos ou commits. Ela é "a instituição" ou "Instituição A". As outras instituições têm nomes fictícios. O fornecedor de Open Finance fica sem nome.

## <a id="pr12"></a>PR12 — Degradar sem esconder
Se um módulo estiver fora do ar, a tela mostra o que os outros módulos responderam e diz, em frase simples, que parte da informação está indisponível. Nunca mostra verde por falta de dado ([RN14](../01-requisitos/regras-de-negocio.md#rn14)).
