# Matriz de permissões

Perfil × tela × ação. O BFF aplica esta matriz em toda rota e em todo campo ([RN03](regras-de-negocio.md#rn03), [ADR-004](../05-adr/ADR-004-perfis-e-matriz.md)). O portal interno da instituição monta o menu a partir de `GET /v1/eu` e nunca decide sozinho ([RN04](regras-de-negocio.md#rn04)).

Relacionados: [regras de negócio](regras-de-negocio.md) · [telas](../08-telas/README.md) · [contrato do BFF](../../openapi/bff.yaml)

**Legenda:** **Ver** = só leitura · **Fazer** = executa a ação, com motivo e auditoria · **Alterar** = muda a configuração na hora, com motivo e auditoria (não há segundo aprovador, [Q06](../07-gerenciamento/perguntas.md#q06)) · — = sem acesso (o item nem aparece no menu).

## Perfis
| Perfil | Código | Resumo |
|---|---|---|
| Atendimento (N1) | `atendimento` | Busca o cliente, vê semáforo, linha do tempo e o que dizer, e escala. Nada técnico |
| Engenharia | `engenharia` | Vê tudo do Atendimento e o detalhe técnico. Altera a configuração da plataforma e faz as ações de operação ([Q07](../07-gerenciamento/perguntas.md#q07)) |

Até 01/12/2026 havia um terceiro perfil, Configuração (`configuracao`), que alterava a plataforma sem ver dado de cliente. Ele foi unificado na Engenharia ([ADR-011](../05-adr/ADR-011-configuracao-unificada-na-engenharia.md)): o código `configuracao` agora é desconhecido e ignorado ([RN02](regras-de-negocio.md#rn02)). A classe de campo `configuracao` e o menu Configuração continuam.

**Perfis combinados** ([Q05](../07-gerenciamento/perguntas.md#q05), [RN02](regras-de-negocio.md#rn02)): quem tem mais de um perfil recebe a **união** das colunas abaixo, em rota e em campo. Exemplo: `atendimento` + `engenharia` recebe o mesmo que `engenharia`, que já vê tudo do Atendimento.

## Classes de campo
Todo campo de resposta do BFF tem uma classe, marcada no contrato com `x-classe` ([ADR-003](../05-adr/ADR-003-openapi-e-swagger-ui.md)).

| Classe | Exemplos | Atendimento | Engenharia |
|---|---|---|---|
| `agregado` | IC, SLA D+1, contagens por endpoint, saúde do Coletor | — (não há tela) | Ver |
| `cliente` | critério mascarado, semáforo do cliente, frases, `buscaId`, caso | Ver | Ver |
| `tecnico` | `fapiInteractionId`, `consentId`, `statusCode`, `processTimespan`, `timeToFirstByte`, `errorCodes`, `role`, `organisationId`, regra do MQD, ocorrência do PCM | — | Ver |
| `corpo` | corpo da resposta mascarado | — | Ver |
| `corpo-bruto` | corpo da resposta sem máscara | — | Fazer, com justificativa ([RN44](regras-de-negocio.md#rn44)), desligado até o jurídico aprovar |
| `configuracao` | valores de metas, cota, destinos, Simulador (inclusive a massa fictícia) | — | Ver, Alterar |

## Menu Atendimento
| Tela | Ação | Rota do BFF | Atendimento | Engenharia |
|---|---|---|---|---|
| [T01 Busca do cliente](../08-telas/atendimento.md#t01) | Buscar por CPF/CNPJ, consentimento, protocolo ou conta | `POST /v1/atendimento/buscas` | Fazer | Fazer |
| [T02 Resultado do cliente](../08-telas/atendimento.md#t02) | Ver semáforo, linha do tempo e "o que dizer ao cliente" | `GET /v1/atendimento/buscas/{buscaId}` | Ver | Ver |
| [T02 Resultado do cliente](../08-telas/atendimento.md#t02) | Ver os recursos do produto e o payload da última coleta de um fluxo ([ADR-013](../05-adr/ADR-013-payload-da-ultima-coleta-na-busca.md)) | `GET /v1/atendimento/buscas/{buscaId}/registros` | Ver | Ver |
| [T03 Escalar para Engenharia](../08-telas/atendimento.md#t03) | Guardar o caso e receber o código e o texto para copiar | `POST /v1/atendimento/buscas/{buscaId}/escalacoes` | Fazer | Fazer |

## Detalhe da Engenharia
| Tela | Ação | Rota do BFF | Atendimento | Engenharia |
|---|---|---|---|---|
| [T05 Caso](../08-telas/engenharia.md#t05) | Abrir o caso pelo código | `GET /v1/engenharia/casos/{codigo}` | — | Ver |
| [T06 Chamadas da busca](../08-telas/engenharia.md#t06) | Ver a lista técnica | `GET /v1/engenharia/buscas/{buscaId}/chamadas` | — | Ver |
| [T07 Detalhe da chamada](../08-telas/engenharia.md#t07) | Ver medição, regras MQD e PCM e cruzamento das duas pontas | `GET /v1/engenharia/chamadas/{fapiInteractionId}` | — | Ver |
| [T08 Corpo mascarado](../08-telas/engenharia.md#t08) | Ver o corpo da resposta mascarado | `GET /v1/engenharia/chamadas/{fapiInteractionId}/corpo` | — | Ver |
| [T09 Corpo bruto](../08-telas/engenharia.md#t09) | Registrar justificativa e ver o bruto | `POST /v1/engenharia/chamadas/{fapiInteractionId}/acessos-ao-corpo-bruto`, `GET /v1/engenharia/acessos-ao-corpo-bruto/{acessoId}/corpo` | — | Fazer (desligado até o jurídico) |

## Menu MQD
| Tela | Ação | Rota do BFF | Atendimento | Engenharia |
|---|---|---|---|---|
| [T10 Prévia do IQD](../08-telas/menus-dos-modulos.md#t10) | Ver IC, IR, FC, IQF e IQD do mês | `GET /v1/mqd/previa-iqd`, `GET /v1/mqd/saude` | — | Ver |
| [T11 Conformidade por endpoint](../08-telas/menus-dos-modulos.md#t11) | Ver IC, cobertura e semáforo por endpoint (`SERVER`) | `GET /v1/mqd/conformidade` | — | Ver |
| [T12 Outras instituições](../08-telas/menus-dos-modulos.md#t12) | Ver a qualidade das transmissoras (`CLIENT`) | `GET /v1/mqd/instituicoes` | — | Ver |
| [T13 Erros](../08-telas/menus-dos-modulos.md#t13) | Ver erros, ciclo de vida e evidência | `GET /v1/mqd/erros`, `GET /v1/mqd/erros/{chave}` | — | Ver |
| [T14 Alertas](../08-telas/menus-dos-modulos.md#t14) | Ver e reconhecer alertas | `GET /v1/mqd/alertas`, `POST /v1/mqd/alertas/{alertaId}/reconhecimento` | — | Ver, Fazer |
| [T15 Retorno oficial](../08-telas/menus-dos-modulos.md#t15) | Registrar tickets e IQD oficiais | `POST /v1/mqd/retornos-oficiais` | — | Fazer |
| [T16 Reprocessar](../08-telas/menus-dos-modulos.md#t16) | Pedir reprocessamento com outra régua | `POST /v1/mqd/reprocessamentos`, `GET /v1/mqd/reprocessamentos/{reprocessamentoId}` | — | Fazer |
| [T17 Configuração do MQD](../08-telas/configuracao.md#t17) | Limiares, gatilhos, amostragem, máscara e régua | `GET /v1/configuracao/itens/{chave}`, `PUT /v1/configuracao/itens/{chave}` | — | Ver, Alterar |

## Menu PCM
| Tela | Ação | Rota do BFF | Atendimento | Engenharia |
|---|---|---|---|---|
| [T20 Visão geral](../08-telas/menus-dos-modulos.md#t20) | Ver indicadores do dia com meta interna e oficial | `GET /v1/pcm/indicadores` | — | Ver |
| [T21 Prazo de hoje](../08-telas/menus-dos-modulos.md#t21) | Ver o que falta enviar antes do corte | `GET /v1/pcm/prazo-de-hoje` | — | Ver |
| [T22 Ocorrências](../08-telas/menus-dos-modulos.md#t22) | Ver e tratar ocorrências | `GET /v1/pcm/ocorrencias`, `POST /v1/pcm/ocorrencias/{ocorrenciaId}/transicoes` | — | Ver, Fazer |
| [T23 Investigar chamada](../08-telas/menus-dos-modulos.md#t23) | Tudo sobre um `fapiInteractionId` | `GET /v1/engenharia/chamadas/{fapiInteractionId}` | — | Ver |
| [T24 Contrapartes](../08-telas/menus-dos-modulos.md#t24) | Divergências por participante | `GET /v1/pcm/contrapartes` | — | Ver |
| [T25 Regras e metas do PCM](../08-telas/configuracao.md#t25) | Metas, margem amarela, antecedência dos alertas e regras versionadas | `GET /v1/configuracao/itens/{chave}`, `PUT /v1/configuracao/itens/{chave}` | — | Ver, Alterar |
| [T27 Desempenho das transmissoras](../08-telas/menus-dos-modulos.md#t27) | Disponibilidade e tempo de resposta por banco e endpoint, pela regra oficial, com zoom até as chamadas | `GET /v1/pcm/desempenho/transmissoras`, `/endpoints`, `/dias`, `/horas`, `/erros` e `/evidencias` | — | Ver |
| [T26 Reprocessar](../08-telas/menus-dos-modulos.md#t26) | Aplicar uma versão de regra ao passado | `POST` e `GET /v1/pcm/reprocessamentos`, `GET /v1/pcm/reprocessamentos/{reprocessamentoId}` | — | Fazer |

## Menu Coletor
| Tela | Ação | Rota do BFF | Atendimento | Engenharia |
|---|---|---|---|---|
| [T30 Saúde](../08-telas/menus-dos-modulos.md#t30) | Resumo, cartões, tabela por transmissora e detalhes técnicos | `GET /v1/coletor/saude`, `GET /v1/coletor/fluxos/resumo`, `GET /v1/coletor/erros`, `GET /v1/coletor/erros/evolucao` | — | Ver |
| [T31 Fluxos com atenção](../08-telas/menus-dos-modulos.md#t31) | Ver e reativar fluxos em quarentena ou bloqueados | `GET /v1/coletor/fluxos`, `POST /v1/coletor/fluxos/reativacoes` | — | Ver, Fazer |
| [T34 Agenda da coleta](../08-telas/menus-dos-modulos.md#t34) | Ver quando cada fluxo vai ser coletado, com filtros | `GET /v1/coletor/fluxos`, `GET /v1/coletor/fluxos/resumo` | — | Ver |
| [T30 › zoom dos erros](../08-telas/menus-dos-modulos.md#t30-erros) | Dentro da Saúde: as coletas sem sucesso por banco, endpoint e código, desde quando, os fluxos presos e a última chamada que falhou | `GET /v1/coletor/erros`, `GET /v1/coletor/erros/evolucao`; nos níveis 3 e 4, só para quem vê a T34, `GET /v1/coletor/fluxos` e `GET /v1/coletor/fluxos/falha` | — | Ver |
| [T32 Configuração do Coletor](../08-telas/configuracao.md#t32) | Cota da coleta, filtros da biblioteca, famílias, semáforo | `GET /v1/configuracao/itens/{chave}`, `PUT /v1/configuracao/itens/{chave}` | — | Ver, Alterar |
| [T33 Instituições e endpoints](../08-telas/configuracao.md#t33) | URL base, QCA, referência do certificado e inativar (não há apagar) | `GET /v1/configuracao/itens/{chave}`, `PUT /v1/configuracao/itens/{chave}` | — | Ver, Alterar |

## Menu Simulador
Só onde o Simulador existe ([RN40](regras-de-negocio.md#rn40)).

| Tela | Ação | Rota do BFF | Atendimento | Engenharia |
|---|---|---|---|---|
| [T40 Bancos simulados](../08-telas/configuracao.md#t40) | Criar, alterar, inativar e reativar bancos | `GET /v1/simulador/bancos`, `POST /v1/configuracao/colecoes/{colecao}`, `PUT` e `DELETE /v1/configuracao/itens/{chave}` | — | Ver, Alterar |
| [T41 Perfis](../08-telas/configuracao.md#t41) | Perfis de comportamento (leitura) e perfis de dados | `GET /v1/simulador/perfis`, `PUT /v1/configuracao/itens/{chave}` | — | Ver, Alterar |
| [T42 Cenários e anomalias](../08-telas/configuracao.md#t42) | Regras de cenário, pacotes e anomalias por banco | `GET /v1/simulador/cenarios`, `PUT /v1/configuracao/itens/{chave}` | — | Ver, Alterar |
| [T43 Massa de dados](../08-telas/configuracao.md#t43) | Resumo, clientes, lotes, distribuições, mundo virtual, ajustes, limpeza e histórico | `GET /v1/simulador/massa`, `POST /v1/simulador/massa/clientes/consultas`, `GET /v1/simulador/massa/lotes`, `GET /v1/simulador/massa/historico` (ver); `POST /v1/simulador/massa/clientes`, `/massa/clientes/produtos`, `/massa/lotes`, `/massa/lotes/{loteId}/cancelamento`, `/massa/ajustes`, `/massa/limpezas`, `PUT /v1/simulador/massa/mundo-virtual`, `PUT` e `DELETE /v1/simulador/massa/distribuicoes/{nome}` (alterar) | — | Ver, Alterar |
| [T44 Consentimentos do Simulador](../08-telas/configuracao.md#t44) | Opções, criar, ver, decisão de alçada, revogar, estado do recurso | `POST /v1/simulador/consentimentos/opcoes`, `GET /v1/simulador/consentimentos/{consentId}` (ver); `POST /v1/simulador/consentimentos`, `.../{consentId}/alcada/aprovacao`, `.../alcada/recusa`, `.../revogacao`, `PUT /v1/simulador/recursos/{resourceId}/estado` (alterar) | — | Ver, Alterar |
| [T45 Receptoras do Simulador](../08-telas/configuracao.md#t45) | Cadastrar, listar e ver; credenciais de teste só na criação | `GET /v1/simulador/receptoras`, `GET /v1/simulador/receptoras/{organisationId}` (ver); `POST /v1/simulador/receptoras` (alterar) | — | Ver, Alterar |

## Menu Configuração
| Tela | Ação | Rota do BFF | Atendimento | Engenharia |
|---|---|---|---|---|
| [T50 Destinos de alerta](../08-telas/configuracao.md#t50) | Para onde vão o amarelo e o vermelho de cada módulo | `GET /v1/configuracao/itens/{chave}`, `PUT /v1/configuracao/itens/{chave}` | — | Ver, Alterar |
| [T51 Semáforo do cliente](../08-telas/configuracao.md#t51) | Janela e limites do semáforo do Atendimento | `GET /v1/configuracao/itens/{chave}`, `PUT /v1/configuracao/itens/{chave}` | — | Ver, Alterar |
| [T53 Auditoria](../08-telas/configuracao.md#t53) | Quem mudou o quê, quando, antes, depois e motivo (configuração e operação) | `GET /v1/configuracao/auditoria` | — | Ver |

## Comum
| Rota | Atendimento | Engenharia |
|---|---|---|
| `GET /v1/eu` | Fazer | Fazer |
| `GET /saude/vivo`, `GET /saude/pronto` | Sem perfil (uso da infraestrutura) |  |
