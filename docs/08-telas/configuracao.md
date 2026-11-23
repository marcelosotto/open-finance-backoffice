# Telas de configuração

Perfis: `configuracao` altera; `engenharia` só vê, sem os botões de mudar ([RN46](../01-requisitos/regras-de-negocio.md#rn46)). Nenhuma destas telas mostra dado de cliente ([PR07](../00-visao-geral/premissas.md#pr07)). Casos de uso: [UC07](../01-requisitos/casos-de-uso/README.md#uc07) a [UC09](../01-requisitos/casos-de-uso/README.md#uc09). Itens e aprovação: [RN32](../01-requisitos/regras-de-negocio.md#rn32).

## Padrão de toda tela de configuração
```
┌──────────────────────────────────────────────────────────────────────────┐
│ {Menu} › {Item}                                         versão v12       │
│ {Duas linhas sobre para que serve o item.}                               │
│ 🔒 Pede segundo aprovador        (só nos itens de RN32 marcados "Sim")    │
│                                                                          │
│  Campo                        Valor atual       Novo valor               │
│  ...                          ...               [ ... ]                  │
│                                                                          │
│  Motivo da mudança (obrigatório)  [ ........................... ]        │
│                                                                          │
│                     [ Ver antes e depois ]  [ Propor mudança ]           │
│  Última mudança: Caio, 20/11 14:02, aprovada por Lívia · [ Histórico ]   │
└──────────────────────────────────────────────────────────────────────────┘
```
- "Ver antes e depois" mostra as diferenças lado a lado antes de confirmar.
- Item sem segundo aprovador: o botão diz **"Salvar"** e a mudança vale na hora.
- Item com segundo aprovador: o botão diz **"Propor mudança"**, e a tela mostra "Pendente de aprovação desde {data}" com o nome de quem propôs. Enquanto há proposta pendente para o item, não cabe outra.
- Erros: 412 "Alguém mudou este item antes de você. Recarregue para ver o valor atual."; 422 com a regra violada ([RN38](../01-requisitos/regras-de-negocio.md#rn38)).
- Engenharia: mesma tela, sem "Novo valor", sem "Motivo" e sem botões.

## <a id="t17"></a>T17 — Configuração do MQD
| Seção | Campos | Aprovação | Limite conferido |
|---|---|---|---|
| Semáforo | Verde a partir de (padrão 99%), amarelo a partir de (padrão 95%) | Sim | Amarelo ≥ 95% |
| Gatilhos | A1 a A5: ligado, limiar, nível (informativo, amarelo, vermelho), ritmo | Sim | A3 ≥ 95% |
| Amostragem | Percentual por `role` e classe de frequência (padrão 100%) | Não | 0% a 100% |
| Máscara | Lista de atributos mascarados | Não | Não tira `companyCnpj` |
| Limites | Tamanho máximo do corpo (padrão 2 MB), amostras por erro (1 a 10, padrão 5) | Não | 1 a 10 |
| Régua | Réguas disponíveis, ativa, "Ativar" | Não | Uma ativa por vez |
| Retenção | Prazos do corpo bruto, das amostras, dos resultados e dos agregados | Só leitura | Muda por implantação, depois do jurídico |

Fonte: [M-12](../01-requisitos/apis-necessarias-dos-modulos.md#m-12), [M-13](../01-requisitos/apis-necessarias-dos-modulos.md#m-13).

## <a id="t25"></a>T25 — Regras e metas do PCM
| Seção | Campos | Aprovação | Limite conferido |
|---|---|---|---|
| Metas | Por indicador: meta oficial (só leitura) e meta interna; margem amarela (padrão 80% da folga) | **Sim** | Interna nunca mais frouxa que a oficial |
| Antecedência dos alertas | Antes das 08:00 (GMT) de D+1 (padrão 2 h); antes do 7º dia (padrão 24 h) | **Sim** | Maior que zero e menor que o prazo |
| Regras versionadas | Endpoints aceitos, matriz de `additionalInfo`, tolerâncias, margem da marca d'água: "Nova versão". Não há edição da versão vigente; versões anteriores ficam para consulta | Não | — |

Fonte: [P-09](../01-requisitos/apis-necessarias-dos-modulos.md#p-09).

## <a id="t32"></a>T32 — Configuração do Coletor
| Seção | Campos | Aprovação | Limite conferido |
|---|---|---|---|
| Cota da coleta | Teto da coleta (padrão 20% da cota mensal); parada pelo total (padrão 70%) | **Sim** | 1% a 100%, teto menor que a parada |
| Filtros da biblioteca | Filtro do MQD: métodos (`GET`), faixa de status (2XX), corpo não vazio, endpoint do catálogo. Aviso: "vale na biblioteca em até 30 segundos" | Não | — |
| Famílias da coleta | Lista de famílias (padrão: transações, faturas e pagamentos) | Não | Só famílias do catálogo |
| Semáforo do Coletor | Vermelho (padrão 60 min de atraso), amarelo (15 min ou 5% de erro) | Não | Amarelo menor que vermelho |
| Coleta | Lease, teto por claim, fração do TPM, timeout (15 s), backoff, falhas até a quarentena | Não | Timeout ≤ 15 s ([F07](../00-visao-geral/referencias.md#f07)) |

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
│   Ativa                     [x]                                          │
└──────────────────────────────────────────────────────────────────────────┘
```
- Sem segundo aprovador. O campo de certificado recusa conteúdo de certificado ou chave: "Informe só a referência do cofre" ([RN37](../01-requisitos/regras-de-negocio.md#rn37)). Referência que não existe no cofre: o Coletor recusa, e a tela mostra a mensagem dele.
- Não há "Apagar": o botão é **"Inativar"**, que tira a transmissora da coleta (`ativa = false`) e mantém o histórico.
- Fonte: [C-08](../01-requisitos/apis-necessarias-dos-modulos.md#c-08).

## <a id="t40"></a>T40 — Bancos simulados
Lista de bancos do Simulador (endereço, nome, perfil, situação). Criar, alterar (nome, marca, público, produtos, comportamento, limites), inativar, reativar, relógio do banco e histórico. Sem segundo aprovador; o autor vai em `x-sim-autor` ([RN40](../01-requisitos/regras-de-negocio.md#rn40)). Fonte: [S-01](../01-requisitos/apis-necessarias-dos-modulos.md#s-01).

## <a id="t41"></a>T41 — Perfis do Simulador
Perfis de comportamento (os cinco prontos, só leitura) e perfis de massa (prontos e criados; criar, alterar, apagar). Fonte: [S-01](../01-requisitos/apis-necessarias-dos-modulos.md#s-01).

## <a id="t42"></a>T42 — Cenários e anomalias
Regras de cenário (criar, alterar, ligar, desligar, apagar, "qual regra vence"), pacotes e anomalias por banco (ligar e desligar). Fonte: [S-01](../01-requisitos/apis-necessarias-dos-modulos.md#s-01).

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
- Só referências (canal, serviço); segredo de webhook fica no cofre ([RN39](../01-requisitos/regras-de-negocio.md#rn39)). Sem segundo aprovador.
- Fonte: [M-12](../01-requisitos/apis-necessarias-dos-modulos.md#m-12), [P-09](../01-requisitos/apis-necessarias-dos-modulos.md#p-09), [C-09](../01-requisitos/apis-necessarias-dos-modulos.md#c-09).

## <a id="t51"></a>T51 — Semáforo do cliente
Janela (padrão 24 h), sucesso mínimo para verde (padrão 95%), tentativas sem sucesso para vermelho (padrão 3), atraso da coleta para amarelo (padrão 15 min) ([RN19](../01-requisitos/regras-de-negocio.md#rn19), [RN20](../01-requisitos/regras-de-negocio.md#rn20)). Item do próprio BFF; sem segundo aprovador.

## <a id="t52"></a>T52 — Aprovações
```
┌──────────────────────────────────────────────────────────────────────────┐
│ Configuração › Aprovações                    [Pendentes ▼] [Módulo ▼]    │
│ Mudanças que esperam uma segunda pessoa. Você não pode aprovar a sua.    │
│                                                                          │
│  Proposta  Item                 Por    Quando        Vence em  Situação  │
│  P-0042    PCM · Metas          Caio   23/11 09:10   7 dias    Pendente  │
│                                                                          │
│  P-0042 · PCM · Metas · motivo: "SLA D+1 caindo perto do corte"          │
│   Campo                    Antes    Depois                               │
│   Margem amarela SLA D+1   80%      70%                                  │
│                                                                          │
│   Motivo da recusa (se recusar) [ ............... ]                      │
│                               [ Recusar ]  [ Aprovar ]                   │
└──────────────────────────────────────────────────────────────────────────┘
```
- Quem propôs vê "Cancelar proposta" no lugar de "Aprovar".
- Resultados: "Aplicada"; "Recusada"; "Desatualizada: o valor mudou desde a proposta. Peça uma nova."; "Recusada pelo módulo: {mensagem}"; "Vencida".
- Vazio: "Nenhuma proposta pendente."
- Engenharia vê a lista, sem botões.

## <a id="t53"></a>T53 — Auditoria
Filtros: módulo, item, pessoa (propôs ou aprovou), período e resultado. Cada linha: quando, módulo, item, quem propôs, quem aprovou, motivo, resultado. Abrir mostra o antes e o depois lado a lado. Exportar CSV. Vazio: "Nenhuma mudança com esses filtros." ([RN36](../01-requisitos/regras-de-negocio.md#rn36)).
