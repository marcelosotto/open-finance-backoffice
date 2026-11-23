# Telas de configuração

Perfis: `configuracao` altera; `engenharia` só vê, sem os botões de mudar ([RN46](../01-requisitos/regras-de-negocio.md#rn46)). Quem tem os dois perfis recebe a união das permissões ([RN02](../01-requisitos/regras-de-negocio.md#rn02)). Nenhuma destas telas mostra dado de cliente ([PR07](../00-visao-geral/premissas.md#pr07)); a massa do Simulador é fictícia ([RN40a](../01-requisitos/regras-de-negocio.md#rn40a)). Casos de uso: [UC07](../01-requisitos/casos-de-uso/README.md#uc07) e [UC09](../01-requisitos/casos-de-uso/README.md#uc09). Itens: [RN32](../01-requisitos/regras-de-negocio.md#rn32).

Não há segundo aprovador ([Q06](../07-gerenciamento/perguntas.md#q06)): toda mudança vale na hora e fica auditada.

## Padrão de toda tela de configuração
```
┌──────────────────────────────────────────────────────────────────────────┐
│ {Menu} › {Item}                                         versão v12       │
│ {Duas linhas sobre para que serve o item.}                               │
│                                                                          │
│  Campo                        Valor atual       Novo valor               │
│  ...                          ...               [ ... ]                  │
│                                                                          │
│  Motivo da mudança (obrigatório)  [ ........................... ]        │
│                                                                          │
│                              [ Ver antes e depois ]  [ Salvar ]          │
│  Última mudança: Caio, 20/11 14:02, "motivo..." · [ Histórico ]          │
└──────────────────────────────────────────────────────────────────────────┘
```
- "Ver antes e depois" mostra as diferenças lado a lado; "Salvar" pede confirmação ("A mudança vale na hora e fica registrada com o seu nome e o motivo").
- O motivo vai ao BFF em `X-Motivo` e fica na auditoria.
- Erros: 412 "Alguém mudou este item antes de você. Recarregue para ver o valor atual."; 422 com a regra violada ([RN38](../01-requisitos/regras-de-negocio.md#rn38)) ou com a mensagem do módulo.
- Item só leitura (como a retenção do MQD): sem "Novo valor" e sem "Salvar", com a frase "Este item muda só por implantação."
- Engenharia: mesma tela, sem "Novo valor", sem "Motivo" e sem botões.

## <a id="t17"></a>T17 — Configuração do MQD
| Seção | Campos | Limite conferido |
|---|---|---|
| Semáforo | Verde a partir de (padrão 99%), amarelo a partir de (padrão 95%) | Amarelo ≥ 95% |
| Gatilhos | A1 a A5: ligado, limiar, nível (informativo, amarelo, vermelho), ritmo | A3 ≥ 95% |
| Amostragem | Percentual por `role` e classe de frequência (padrão 100%) | 0% a 100% |
| Máscara | Lista de atributos mascarados | Não tira `companyCnpj` |
| Limites | Tamanho máximo do corpo (padrão 2 MB), amostras por erro (1 a 10, padrão 5) | 1 a 10 |
| Régua | Réguas disponíveis, ativa, "Ativar" | Uma ativa por vez |
| Retenção | Prazos do corpo bruto, das amostras, dos resultados e dos agregados | **Só leitura:** muda por implantação, depois do jurídico |

Fonte: [M-12](../01-requisitos/apis-necessarias-dos-modulos.md#m-12), [M-13](../01-requisitos/apis-necessarias-dos-modulos.md#m-13).

## <a id="t25"></a>T25 — Regras e metas do PCM
| Seção | Campos | Limite conferido |
|---|---|---|
| Metas | Por indicador: meta oficial (só leitura) e meta interna; margem amarela (padrão 80% da folga) | Interna nunca mais frouxa que a oficial |
| Antecedência dos alertas | Antes das 08:00 (GMT) de D+1 (padrão 2 h); antes do 7º dia (padrão 24 h) | Maior que zero e menor que o prazo |
| Regras versionadas | Endpoints aceitos, matriz de `additionalInfo`, tolerâncias, margem da marca d'água: "Nova versão". Não há edição da versão vigente; as versões anteriores ficam para consulta | — |

Fonte: [P-09](../01-requisitos/apis-necessarias-dos-modulos.md#p-09).

## <a id="t32"></a>T32 — Configuração do Coletor
| Seção | Campos | Limite conferido |
|---|---|---|
| Cota da coleta | Teto da coleta (padrão 20% da cota mensal); parada pelo total (padrão 70%) | 1% a 100%, teto menor que a parada |
| Filtros da biblioteca | Filtro do MQD: métodos (`GET`), faixa de status (2XX), corpo não vazio, endpoint do catálogo. Aviso: "vale na biblioteca em até 30 segundos" | — |
| Famílias da coleta | Lista de famílias (padrão: transações, faturas e pagamentos) | Só famílias do catálogo |
| Semáforo do Coletor | Vermelho (padrão 60 min de atraso), amarelo (15 min ou 5% de erro) | Amarelo menor que vermelho |
| Coleta | Lease, teto por claim, fração do TPM, timeout (15 s), backoff, falhas até a quarentena | Timeout ≤ 15 s ([F07](../00-visao-geral/referencias.md#f07)) |

Fonte: [C-07](../01-requisitos/apis-necessarias-dos-modulos.md#c-07).

## <a id="t33"></a>T33 — Instituições e endpoints da coleta
```
┌──────────────────────────────────────────────────────────────────────────┐
│ Coletor › Instituições e endpoints                 [ + Nova instituição ] │
│ Para onde a coleta ativa chama e com qual certificado. O certificado     │
│ fica no cofre: aqui vai só a referência.                                 │
│                                                                          │
│  Instituição   organisationId   URL base                      QCA   Ativa │
│  Banco Alfa    4f1c…            https://api.banco-alfa.example 2.000  ✓   │
│                                                                          │
│  Editar Banco Alfa                                                       │
│   URL base                  [ https://api.banco-alfa.example/open-banking ] │
│   QCA                       [ 2000 ]                                     │
│   Referência do certificado [ cofre://open-finance/coleta/banco-alfa ]   │
│   Ativa                     [x]                         [ Inativar ]     │
└──────────────────────────────────────────────────────────────────────────┘
```
- O campo de certificado recusa conteúdo de certificado ou chave: "Informe só a referência do cofre" ([RN37](../01-requisitos/regras-de-negocio.md#rn37)). Se a referência não existe no cofre, o Coletor recusa, e a tela mostra a mensagem dele.
- Não há "Apagar": o botão é **"Inativar"**, que tira a transmissora da coleta (`ativa = false`) e mantém o histórico.
- Fonte: [C-08](../01-requisitos/apis-necessarias-dos-modulos.md#c-08).

## <a id="t40"></a>T40 — Bancos simulados
Lista de bancos do Simulador (endereço, nome, perfil, situação). Criar, alterar (nome, marca, público, produtos, comportamento, limites), inativar, reativar, relógio do banco e histórico. O autor vai em `x-sim-autor` ([RN40](../01-requisitos/regras-de-negocio.md#rn40)). Fonte: [S-01](../01-requisitos/apis-necessarias-dos-modulos.md#s-01).

## <a id="t41"></a>T41 — Perfis do Simulador
Perfis de comportamento (os cinco prontos, só leitura) e perfis de massa (prontos e criados; criar, alterar, apagar). Fonte: [S-01](../01-requisitos/apis-necessarias-dos-modulos.md#s-01).

## <a id="t42"></a>T42 — Cenários e anomalias
Regras de cenário (criar, alterar, ligar, desligar, apagar, "qual regra vence"), pacotes e anomalias por banco (ligar e desligar). Fonte: [S-01](../01-requisitos/apis-necessarias-dos-modulos.md#s-01).

## <a id="t43"></a>T43 — Massa de dados do Simulador
**Topo:** "Clientes de mentira dos bancos simulados. Nada aqui é dado de cliente real."

```
┌──────────────────────────────────────────────────────────────────────────┐
│ Simulador › Massa de dados                      ambiente: hml (simulado) │
│ Clientes de mentira dos bancos simulados. Nada aqui é dado real.         │
│                                                                          │
│  Resumo: 12.400 clientes · 3 bancos · mundo virtual definido             │
│                                                                          │
│  [Clientes] [Lotes] [Distribuições] [Mundo virtual] [Ajustes] [Limpeza]  │
│                                                                          │
│  Lotes                                                    [ + Novo lote ] │
│  Lote   Perfil       Quantidade  Banco         Situação      Ação        │
│  L-12   pf-padrao    5.000       banco-lento   Em andamento  [Cancelar]  │
│  L-11   pj-alcadas   200         banco-estavel Concluído                  │
│                                                                          │
│  Histórico: [ Ver histórico da massa ]                                   │
└──────────────────────────────────────────────────────────────────────────┘
```
| Aba | O que faz | Rota no Simulador |
|---|---|---|
| Clientes | Busca por banco (lista paginada) ou por documento fictício; detalhe com recursos e consentimentos; cria cliente avulso; adiciona produto | `GET /admin/massa/clientes`, `GET /admin/massa/clientes/{documento}`, `POST /admin/massa/clientes`, `POST /admin/clientes/{documento}/produtos` |
| Lotes | Cria, acompanha e cancela lotes | `POST`, `GET /admin/massa/lotes`, `GET .../{id}`, `GET .../{id}/clientes`, `POST .../{id}/cancelar` |
| Distribuições | Cria, altera e apaga distribuições | `GET`, `PUT`, `DELETE /admin/massa/distribuicoes/{nome}` |
| Mundo virtual | Define o mundo virtual (pede confirmação) e lista os itens | `GET`, `PUT /admin/massa/mundo-virtual`, `GET .../itens` |
| Ajustes | Ajusta um cliente, recurso ou transação | `POST /admin/massa/ajustes`, `GET /admin/massa/recursos/{id}/transacoes` |
| Limpeza | Mostra o que será apagado e apaga | `POST /admin/massa/limpezas` |

- Toda escrita pede motivo e fica na auditoria do BFF ([RN40a](../01-requisitos/regras-de-negocio.md#rn40a)).
- O documento fictício vai do portal ao BFF no corpo do pedido, como em toda busca ([PR05](../00-visao-geral/premissas.md#pr05)); só o adaptador do Simulador o põe no caminho, porque é assim a administração dele ([S-07](../01-requisitos/apis-necessarias-dos-modulos.md#s-07)).
- Vazio: "Ainda não há massa neste banco. Crie um lote ou um cliente avulso."
- Fonte: [S-01](../01-requisitos/apis-necessarias-dos-modulos.md#s-01).

## <a id="t44"></a>T44 — Consentimentos do Simulador
**Topo:** "Crie e mude consentimentos de teste nos bancos simulados, como se o cliente tivesse autorizado."

| Ação | O que faz | Rota no Simulador |
|---|---|---|
| Opções | Para um cliente fictício e um banco: grupos de permissões, contas e cartões, receptoras | `GET /admin/consentimentos/opcoes` |
| Criar | Cliente, banco, receptora, permissões, contas e cartões, prazo (1 a 12 meses), aprovações pendentes (1 a 10, só PJ) | `POST /admin/consentimentos` |
| Ver | Estado, permissões, alçada, decisões e recursos | `GET /admin/consentimentos/{consentId}` |
| Aprovar ou recusar alçada | Decisão de um titular, na alçada múltipla | `POST /admin/consentimentos/{consentId}/aprovar` e `/recusar` |
| Revogar | Com motivo; `fraude` grava `rejectedBy` `ASPSP` | `POST /admin/consentimentos/{consentId}/revogar` |
| Estado do recurso | `AVAILABLE`, `UNAVAILABLE`, `TEMPORARILY_UNAVAILABLE`, `PENDING_AUTHORISATION` ([F02](../00-visao-geral/referencias.md#f02)) | `PUT /admin/recursos/{resourceId}/estado` |

- "Aprovar" e "recusar" aqui são a decisão do titular simulado na alçada múltipla do consentimento, não aprovação de configuração.
- Os erros do Simulador (por exemplo, `COMBINACAO_PERMISSOES_INCORRETA`, `ORIGEM_INVALIDA`) aparecem como frase, com o código entre parênteses para a Engenharia.
- Fonte: [S-01](../01-requisitos/apis-necessarias-dos-modulos.md#s-01).

## <a id="t45"></a>T45 — Receptoras do Simulador
**Topo:** "As instituições receptoras que podem pedir token aos bancos simulados."

```
┌──────────────────────────────────────────────────────────────────────────┐
│ Simulador › Receptoras                               [ + Nova receptora ] │
│  Nome              organisationId                       Padrão           │
│  Receptora padrão  hml-p-receptora-padrao               ✓                │
│  App de testes     hml-p-app-de-testes                                   │
│                                                                          │
│  Nova receptora criada: usuário e senha de teste aparecem uma vez só.    │
│  Usuário [ ......... ] [Copiar]   Senha [ ......... ] [Copiar]           │
└──────────────────────────────────────────────────────────────────────────┘
```
- Cadastrar (`POST /admin/receptoras`), listar (`GET /admin/receptoras`) e ver uma (`GET /admin/receptoras/{organisationId}`).
- As credenciais de teste aparecem **só na resposta da criação**. O BFF não as grava, não as põe na auditoria nem em log, e a lista não as mostra ([RN40a](../01-requisitos/regras-de-negocio.md#rn40a)).
- Fonte: [S-01](../01-requisitos/apis-necessarias-dos-modulos.md#s-01).

## <a id="t50"></a>T50 — Destinos de alerta
```
┌──────────────────────────────────────────────────────────────────────────┐
│ Configuração › Destinos de alerta                                        │
│ Os níveis são iguais nos três módulos. Escolha para onde vão o amarelo   │
│ e o vermelho. O informativo fica só no painel.                           │
│                                                                          │
│  Módulo         Informativo   Amarelo (chat)       Vermelho (incidentes)  │
│  Validador MQD  só painel     [canal-open-finance] [serviço] [x] cópia conformidade │
│  Validador PCM  só painel     [canal-open-finance] [serviço] [x] cópia conformidade │
│  Coletor        só painel     [canal-open-finance] [serviço] [ ] cópia conformidade │
└──────────────────────────────────────────────────────────────────────────┘
```
- Só referências (canal, serviço); segredo de webhook fica no cofre ([RN39](../01-requisitos/regras-de-negocio.md#rn39)).
- Fonte: [M-12](../01-requisitos/apis-necessarias-dos-modulos.md#m-12), [P-09](../01-requisitos/apis-necessarias-dos-modulos.md#p-09), [C-09](../01-requisitos/apis-necessarias-dos-modulos.md#c-09).

## <a id="t51"></a>T51 — Semáforo do cliente
Janela (padrão 24 h), sucesso mínimo para verde (padrão 95%), tentativas sem sucesso para vermelho (padrão 3) e atraso da coleta para amarelo (padrão 15 min) ([RN19](../01-requisitos/regras-de-negocio.md#rn19), [RN20](../01-requisitos/regras-de-negocio.md#rn20)). Item do próprio BFF.

## <a id="t53"></a>T53 — Auditoria
Filtros: módulo, item, pessoa, tipo (configuração ou operação), período e resultado. Cada linha: quando, módulo, item, quem, perfil, motivo e resultado. Abrir mostra o antes e o depois lado a lado. Exportar CSV. Vazio: "Nenhuma mudança com esses filtros." ([RN36](../01-requisitos/regras-de-negocio.md#rn36)).

A tela não mostra o registro de acessos a dados de cliente (buscas, casos, corpo bruto): ele é só auditoria interna ([RN16](../01-requisitos/regras-de-negocio.md#rn16), [Q14](../07-gerenciamento/perguntas.md#q14)).
