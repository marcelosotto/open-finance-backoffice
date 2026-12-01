# Telas de configuração

Perfil: `engenharia` vê e altera ([RN46](../01-requisitos/regras-de-negocio.md#rn46)); o Atendimento não vê estas telas. Até 01/12/2026 só o perfil Configuração alterava; ele foi unificado na Engenharia ([ADR-011](../05-adr/ADR-011-configuracao-unificada-na-engenharia.md)). Nenhuma destas telas mostra dado de cliente ([PR07](../00-visao-geral/premissas.md#pr07)); a massa do Simulador é fictícia ([RN40a](../01-requisitos/regras-de-negocio.md#rn40a)). Casos de uso: [UC07](../01-requisitos/casos-de-uso/README.md#uc07) e [UC09](../01-requisitos/casos-de-uso/README.md#uc09). Itens: [RN32](../01-requisitos/regras-de-negocio.md#rn32).

Não há segundo aprovador ([Q06](../07-gerenciamento/perguntas.md#q06)): toda mudança vale na hora e fica auditada.

O [protótipo navegável](../../prototipo/index.html) mostra estas telas funcionando, com dados fictícios. Em cada tela, o botão "Sobre esta tela" explica para que ela serve e como usar.

## Padrão de toda tela de configuração
A tela abre **em leitura**. Quem altera clica em **Editar**, muda os valores, escreve o motivo e salva.

```
┌──────────────────────────────────────────────────────────────────────────┐
│ {Menu} › {Item}                                                          │
│ {Duas linhas sobre para que serve o item.}          [ ⓘ Sobre esta tela ]│
│                                                                          │
│  {Item}  versão v12 · última mudança: Caio, 20/11 14:02 · histórico      │
│                                                              [ Editar ]  │
│  Item                         Valor atual              Regra             │
│  Teto da coleta na cota       20%                      1% a 100%         │
│  Fluxos da coleta             Contas · transações, …   Vale em 30 s      │
│  Retenção                     7 dias  [só por implantação]               │
└──────────────────────────────────────────────────────────────────────────┘

Depois de "Editar":
│  Teto da coleta na cota       [ 20% ]                  1% a 100%         │
│  Fluxos da coleta             [x] Contas · transações  [ ] Contas · saldos│
│  Motivo da mudança (obrigatório)  [ ........................... ]        │
│  [ ] simular 412     [ Cancelar ] [ Ver antes e depois ] [ Salvar ]       │
```
- **Tipo de campo certo:** número, lista de opções ou caixas de marcar. Texto livre só onde não há lista fechada. Opção que a regra não deixa tirar fica marcada e travada (por exemplo, `companyCnpj` na máscara do MQD).
- "Ver antes e depois" mostra as diferenças lado a lado. "Salvar" aplica na hora, sobe a versão e volta para a leitura. "Cancelar" volta sem mudar nada.
- O motivo vai ao BFF em `X-Motivo` e fica na auditoria.
- Erros: 412 "Alguém mudou este item antes de você. Recarregue para ver o valor atual."; 422 com a regra violada ([RN38](../01-requisitos/regras-de-negocio.md#rn38)) ou com a mensagem do módulo. O formulário continua aberto, com o erro embaixo.
- Item só leitura (como a retenção do MQD): a etiqueta "só por implantação" e nenhum campo, nem em edição.
- Engenharia: a mesma tela, sem o botão "Editar".

## <a id="padrao-de-cadastro"></a>Padrão de toda tela de cadastro
Vale para as telas que têm uma lista de itens: T33 e T40 a T45.

```
┌────────────────────────────────────────────────┬─────────────────────────┐
│ Simulador › Bancos simulados                   │ Editar Banco Estável  ✕ │
│                                                │ endereço banco-estavel  │
│  Bancos                         [ + Novo banco ]│                         │
│  Banco          Perfil    Situação              │ Nome *  [Banco Estável] │
│  Banco Estável  Estável   ✓ ativo  [Editar][Inativar] Perfil [Estável ▾] │
│  Banco Instável Instável  ? inativo [Editar][Reativar] Produtos           │
│                                                │ [x] Contas [x] Cartão … │
│                                                │ Motivo * [............] │
│                                                │      [Cancelar][Salvar] │
└────────────────────────────────────────────────┴─────────────────────────┘
```
1. A tela abre com a **lista** e o botão **"+ Novo …"** no canto direito.
2. Cada linha tem as **ações que valem para o estado dela**: Editar; Inativar ou Reativar; Apagar, quando a regra deixa; ações próprias, como "Cancelar" num lote em andamento.
3. "+ Novo" e "Editar" abrem um **painel lateral à direita**, com o formulário, o motivo obrigatório e **Cancelar** e **Salvar**. Fechar o painel (✕, Cancelar ou clique fora) não muda nada.
4. Ações de um clique (Inativar, Reativar, Apagar, ligar ou desligar um interruptor) pedem só o motivo, numa janela de confirmação.
5. Campo obrigatório tem `*`. O erro aparece embaixo do formulário, que continua aberto com o que foi preenchido.
6. **Engenharia** vê a lista com o botão **Ver**, que abre o mesmo painel em leitura, sem motivo e sem Salvar.
7. Listas fechadas viram lista de opções ou caixas de marcar, sempre com o rótulo em português e o código oficial por trás (produtos, perfis, permissões, estados).

## <a id="t17"></a>T17 — Configuração do MQD
| Seção | Campos | Limite conferido |
|---|---|---|
| Semáforo | Verde a partir de (padrão 99%), amarelo a partir de (padrão 95%) | Amarelo ≥ 95% |
| Gatilhos | A1 a A5: ligado, limiar, nível (informativo, amarelo, vermelho), ritmo | A3 ≥ 95% |
| Amostragem | Percentual por `role` e classe de frequência (padrão 100%), em lista de opções | 0% a 100% |
| Máscara | Caixas de marcar com os atributos mascarados | `companyCnpj` fica marcado e travado |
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
| Fluxos da coleta | Caixas de marcar com os fluxos do catálogo (padrão: Contas · transações, Cartão · faturas e Cartão · pagamentos de fatura). Aviso: "vale em até 30 segundos" | Só fluxos do catálogo |
| Semáforo do Coletor | Vermelho (padrão 60 min de atraso), amarelo (15 min ou 5% de erro) | Amarelo menor que vermelho |
| Coleta | Lease, teto por claim, fração do TPM, timeout (15 s), backoff, falhas até a quarentena | Timeout ≤ 15 s ([F07](../00-visao-geral/referencias.md#f07)) |

Fonte: [C-07](../01-requisitos/apis-necessarias-dos-modulos.md#c-07).

## <a id="t33"></a>T33 — Instituições e endpoints da coleta
Segue o [padrão de cadastro](#padrao-de-cadastro).

**Lista:** instituição, `organisationId` (abreviado), situação. Ações: **Editar**, **Inativar** ou **Reativar**.

| Campo do painel | Tipo | Regra |
|---|---|---|
| Nome * | Texto | Até 120 caracteres |
| `organisationId` * | Texto, 36 caracteres | Copiado do Diretório do Open Finance. Só na criação; depois, só leitura |

- O cadastro de transmissoras do Coletor guarda só o nome e a situação: o endereço, o certificado e o QCA não entram
  (ADR-010 do Coletor; clarificação da spec 005). URL base, QCA e referência do certificado (`cofre://`, [RN37](../01-requisitos/regras-de-negocio.md#rn37))
  voltam ao painel quando o Coletor os tiver.

- Não há "Apagar": **Inativar** tira a transmissora da coleta (`ativa = false`) e mantém o histórico.
- Fonte: [C-08](../01-requisitos/apis-necessarias-dos-modulos.md#c-08).

## <a id="t40"></a>T40 — Bancos simulados
Segue o [padrão de cadastro](#padrao-de-cadastro). O autor vai em `x-sim-autor` ([RN40](../01-requisitos/regras-de-negocio.md#rn40)).

**Lista:** banco (com a etiqueta "anomalia" quando há anomalia ligada), endereço, perfil, público, quantos produtos oferece, situação. Ações: **Editar**, **Inativar** ou **Reativar**.

| Campo do painel | Tipo | Regra |
|---|---|---|
| Nome * | Texto | O único obrigatório; o resto vem com o padrão do Simulador |
| Endereço | Só leitura | Gerado do nome; recusa nome que gere endereço repetido |
| Perfil de comportamento | Lista: Estável, Lento, Instável, Timeout, Restritivo, com a descrição de cada um | O perfil é copiado para o banco |
| Público atendido | Opções: pessoa física, pessoa jurídica, os dois | — |
| Produtos oferecidos | Caixas de marcar com os 12 produtos oficiais, "marcar todos" e "limpar" | Ao menos um. Produto não oferecido sai das permissões de seleção individual do consentimento |
| Limites (seção "avançado", fechada) | QCA, capacidade em requisições por segundo, limite operacional ligado | Capacidade mínima 300 |

- Inativo, o banco responde 503. Banco com clientes não é apagado, só inativado; por isso a tela não tem "Apagar". O Simulador apaga o banco que ainda não tem clientes: a confirmação de "Inativar" avisa "Banco sem clientes é apagado; com clientes, fica inativo." (spec 008).
- O banco novo leva só nome, perfil, público e produtos; a seção "avançado" aparece em "Editar" (o cadastro do Simulador não aceita limites).
- Relógio do banco e histórico ficam para uma versão seguinte da tela; as rotas já existem.
- Fonte: [S-01](../01-requisitos/apis-necessarias-dos-modulos.md#s-01).

## <a id="t41"></a>T41 — Perfis do Simulador
Duas partes.

**Perfis de comportamento** (prontos, só leitura): perfil, como se comporta e quais bancos o usam. Não há botão: o perfil é escolhido no cadastro do banco ([T40](#t40)).

**Perfis de dados** (o molde dos clientes fictícios), no [padrão de cadastro](#padrao-de-cadastro). Lista: nome, transações por dia, faixa de valor, saldo inicial, produtos, origem (pronto ou criado). Ações: **Ver** e **Copiar** nos prontos; **Editar**, **Copiar** e **Apagar** nos criados. Botão **"+ Novo perfil de dados"**.

| Campo do painel | Tipo | Regra |
|---|---|---|
| Nome * | Texto | Minúsculas, números e hífen; não muda depois de criado |
| Transações por dia, valor mínimo e máximo, saldo inicial | Números | Mínimo não maior que o máximo; no máximo 100 transações por dia |
| Tipos de lançamento | Caixas de marcar (Pix, TED, boleto, cartão, depósito, saque, folha, tarifas, rendimento, outros) | — |
| Produtos que o cliente pode ter | Caixas de marcar com os 12 produtos oficiais | Ao menos um |

- Os prontos (cliente comum, sem movimento, alto volume) não mudam: "Copiar" cria um parecido para ajustar. O alto volume tem 50 a 100 transações por dia.
- O teto de 100 transações por dia vale para qualquer perfil, como no Simulador (spec 003, Q9): acima disso, poucas contas enchiam a base de transações do Coletor.
- Os tipos de lançamento vão pelo código oficial de `transactionType`: PIX, TED, BOLETO, CARTAO, DEPOSITO, SAQUE, FOLHA_PAGAMENTO, TARIFA_SERVICOS_AVULSOS, RENDIMENTO_APLIC_FINANCEIRA e OUTROS.
- Fonte: [S-01](../01-requisitos/apis-necessarias-dos-modulos.md#s-01) (`/admin/massa/perfis`).

## <a id="t42"></a>T42 — Cenários e anomalias
**Regras de cenário**, no [padrão de cadastro](#padrao-de-cadastro). Lista: regra e pacote, alcance, efeito, período e um **interruptor "Ligada"**. Ações: **Editar** e **Apagar**. Botão **"+ Nova regra"**.

| Campo do painel | Tipo | Regra |
|---|---|---|
| Nome * | Texto | Minúsculas, números e hífen |
| Alcance: banco, endpoint, cliente fictício | Lista de bancos, lista de endpoints do catálogo, texto | Ao menos um filtro |
| Tipo de efeito | Lista: forçar status, janela de indisponibilidade, atraso extra, defeito de dado, falha de transporte | Os campos abaixo mudam conforme o tipo |
| Status e frequência; atraso; defeito e frequência; forma da indisponibilidade; falha | Lista e número | Status só onde a especificação declara (exceto 503); atraso acima de 15 s termina em 504 |
| Início e fim (UTC) | Data e hora, opcionais | Fim depois do início; sem período, vale até desligar |
| Pacote | Lista | Opcional |

**Anomalias de protocolo**: quadro com um banco por linha e uma anomalia por coluna (revogado com 403, chave de paginação recusada com 422, `x-fapi-interaction-id` diferente), cada célula com um interruptor. Mudar um interruptor pede o motivo. Todo banco nasce com todas desligadas.

- O endpoint do alcance vem do catálogo do Simulador (`GET /admin/catalogo`), pelo `operationId`; o defeito de dado, de `GET /admin/cenarios/defeitos`.
- "Qual regra vence" e os pacotes como lista própria ficam para uma versão seguinte da tela; as rotas já existem.
- Fonte: [S-01](../01-requisitos/apis-necessarias-dos-modulos.md#s-01).

## <a id="t43"></a>T43 — Massa de dados do Simulador
**Topo:** "Clientes de mentira dos bancos simulados. Nada aqui é dado de cliente real."

Resumo no alto (clientes, bancos, mundo virtual) e uma aba por assunto. Cada aba segue o [padrão de cadastro](#padrao-de-cadastro): lista, botão "+ Novo" e painel lateral.

| Aba | Lista e ações | Painel | Rota no Simulador |
|---|---|---|---|
| Clientes | Filtro por banco e por lote ("Todos os lotes" ou um lote; com os dois, os clientes do lote naquele banco). Documento (gerado), tipo, bancos, perfil de dados, produtos, consentimentos, natureza (persistido ou virtual). Ação: **Adicionar produto** (desligada em cliente virtual) | **"+ Cliente avulso":** tipo (PF ou PJ), banco, perfil de dados, produtos (caixas de marcar; recusa produto que o banco não oferece). O documento é **sempre gerado** pelo Simulador e aparece na mensagem de sucesso | `GET /admin/massa/clientes`, `GET /admin/massa/clientes/{documento}`, `POST /admin/massa/clientes`, `POST /admin/clientes/{documento}/produtos` |
| Lotes | Lote, quantidade, tipo, distribuição, situação (com o progresso). Ação: **Cancelar** (em andamento) ou **Apagar lote** (concluído; remove tudo o que ele criou) | **"+ Novo lote":** quantidade *, tipo de cliente, distribuição, semente (opcional) | `POST`, `GET /admin/massa/lotes`, `GET .../{id}`, `GET .../{id}/clientes`, `POST .../{id}/cancelar` |
| Distribuições | Nome, divisão por bancos e por perfis. Ação: **Editar** | Um número (%) por banco ativo e por perfil de dados, com o **total na hora**: cada grupo precisa fechar 100%. Um número por produto (0% a 100%, sem fechar) | `GET`, `PUT`, `DELETE /admin/massa/distribuicoes/{nome}` |
| Mundo virtual | Itens, distribuição, semente e quando foi definido. Botão **"Redefinir mundo virtual"** | Quantidade, distribuição, um banco (opcional), semente e a caixa "Entendi que o mundo virtual atual será substituído". Botão vermelho "Redefinir" | `GET`, `PUT /admin/massa/mundo-virtual`, `GET .../itens` |
| Ajustes | Os ajustes feitos (quando, alvo, mudança, quem), lidos da auditoria do BFF | **"+ Novo ajuste":** tipo de alvo (consentimento, recurso, transação, cliente), identificador, o que mudar e o novo valor; os campos mudam conforme o alvo | `POST /admin/massa/ajustes`, `GET /admin/massa/recursos/{id}/transacoes` |
| Limpeza | Sem lista. Banco e origem; **"Ver o que será apagado"** mostra a contagem | Depois da prévia: a caixa "Entendi que isso não pode ser desfeito", o motivo e o botão vermelho "Apagar" | `POST /admin/massa/limpezas` |

- Toda escrita pede motivo e fica na auditoria do BFF ([RN40a](../01-requisitos/regras-de-negocio.md#rn40a)).
- O documento fictício vai do portal ao BFF no corpo do pedido, como em toda busca ([PR05](../00-visao-geral/premissas.md#pr05)); só o adaptador do Simulador o põe no caminho, porque é assim a administração dele ([S-07](../01-requisitos/apis-necessarias-dos-modulos.md#s-07)).
- Vazio: "Ainda não há massa neste banco. Crie um lote ou um cliente avulso." Com lote: "Este lote ainda não tem clientes." ou, com banco, "Este lote não tem clientes neste banco."
- Fonte: [S-01](../01-requisitos/apis-necessarias-dos-modulos.md#s-01).

## <a id="t44"></a>T44 — Consentimentos do Simulador
**Topo:** "Crie e mude consentimentos de teste nos bancos simulados, como se o cliente tivesse autorizado."

Segue o [padrão de cadastro](#padrao-de-cadastro). A tela pede o documento de um cliente fictício e lista os consentimentos dele: a administração do Simulador não tem rota que liste todos (clarificação da spec 007). **Lista:** `consentId`, banco, permissões, estado (com a alçada). As **ações mudam conforme o estado**:

| Estado | Ações na linha |
|---|---|
| `AUTHORISED` | Recursos, **Revogar** |
| `AWAITING_AUTHORISATION` (PJ com alçada múltipla) | Recursos, **Aprovar alçada**, **Recusar alçada** |
| `REJECTED` (final) | Recursos, só leitura |

| Painel | Campos | Rota no Simulador |
|---|---|---|
| **"+ Novo consentimento"** | Cliente fictício (lista); banco (só os bancos onde o cliente tem produto); receptora; permissões em caixas de marcar pelos grupos oficiais; prazo (3, 6 ou 12 meses, ou sem prazo); aprovações pendentes (1 a 10, só PJ) | `GET /admin/consentimentos/opcoes`, `POST /admin/consentimentos` |
| **Recursos** | Um recurso por linha, com o estado numa lista (`AVAILABLE`, `TEMPORARILY_UNAVAILABLE`, `UNAVAILABLE`; `PENDING_AUTHORISATION` só se já estiver nele) ([F02](../00-visao-geral/referencias.md#f02)) | `GET /admin/consentimentos/{consentId}`, `PUT /admin/recursos/{resourceId}/estado` |
| **Revogar** | Quem revoga: o cliente (grava `USER`) ou o banco, por suspeita de fraude (grava `ASPSP`) | `POST /admin/consentimentos/{consentId}/revogar` |
| **Aprovar ou recusar alçada** | Só o motivo | `POST /admin/consentimentos/{consentId}/aprovar` e `/recusar` |

- "Aprovar" e "recusar" aqui são a decisão do titular simulado na alçada múltipla do consentimento, não aprovação de configuração.
- Os erros do Simulador (por exemplo, `COMBINACAO_PERMISSOES_INCORRETA`, `SEM_PERMISSOES_FUNCIONAIS_RESTANTES`) aparecem como frase, com o código entre parênteses para a Engenharia.
- Fonte: [S-01](../01-requisitos/apis-necessarias-dos-modulos.md#s-01).

## <a id="t45"></a>T45 — Receptoras do Simulador
**Topo:** "As instituições receptoras que podem pedir token aos bancos simulados."

Segue o [padrão de cadastro](#padrao-de-cadastro). **Lista:** nome, `organisationId`, padrão. Sem ações por linha: a administração do Simulador não muda nem apaga receptora. **"+ Nova receptora"** pede só o nome; o `organisationId` é gerado.

```
┌──────────────────────────────────────────────────────────────────────────┐
│ Simulador › Receptoras                               [ + Nova receptora ] │
│  ! Credenciais de App de homologação. Aparecem uma vez só.               │
│    Usuário teste-x1y2z3 · Senha ••••••••     [ Já copiei ]               │
│  Nome              organisationId                       Padrão           │
│  Receptora padrão  hml-p-receptora-padrao               ✓ padrão         │
│  App de testes     hml-p-app-de-testes                                   │
└──────────────────────────────────────────────────────────────────────────┘
```
- Cadastrar (`POST /admin/receptoras`), listar (`GET /admin/receptoras`) e ver uma (`GET /admin/receptoras/{organisationId}`).
- As credenciais de teste aparecem **só na resposta da criação**, numa faixa no alto da tela, até "Já copiei". O BFF não as grava, não as põe na auditoria nem em log, e a lista não as mostra ([RN40a](../01-requisitos/regras-de-negocio.md#rn40a), [S-08](../01-requisitos/apis-necessarias-dos-modulos.md#s-08)).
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
- Canal e serviço são escolhidos em listas com os destinos já cadastrados. Só referências; segredo de webhook fica no cofre ([RN39](../01-requisitos/regras-de-negocio.md#rn39)).
- Fonte: [M-12](../01-requisitos/apis-necessarias-dos-modulos.md#m-12), [P-09](../01-requisitos/apis-necessarias-dos-modulos.md#p-09), [C-09](../01-requisitos/apis-necessarias-dos-modulos.md#c-09).

## <a id="t51"></a>T51 — Semáforo do cliente
Janela (padrão 24 h), sucesso mínimo para verde (padrão 95%), tentativas sem sucesso para vermelho (padrão 3) e atraso da coleta para amarelo (padrão 15 min) ([RN19](../01-requisitos/regras-de-negocio.md#rn19), [RN20](../01-requisitos/regras-de-negocio.md#rn20)). Item do próprio BFF.

## <a id="t53"></a>T53 — Auditoria
Filtros: módulo, item, pessoa, tipo (configuração ou operação), período e resultado. Cada linha: quando, módulo, item, quem, perfil, motivo e resultado. Abrir mostra o antes e o depois lado a lado. Exportar CSV. Vazio: "Nenhuma mudança com esses filtros." ([RN36](../01-requisitos/regras-de-negocio.md#rn36)).

A tela não mostra o registro de acessos a dados de cliente (buscas, casos, corpo bruto): ele é só auditoria interna ([RN16](../01-requisitos/regras-de-negocio.md#rn16), [Q14](../07-gerenciamento/perguntas.md#q14)).
