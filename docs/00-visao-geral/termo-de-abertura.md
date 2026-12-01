# Termo de abertura

**Situação:** rascunho, aguardando revisão.

## Para que serve
O back-office é o lugar comum onde as pessoas da instituição olham e mexem na plataforma de consumo de Open Finance. A plataforma tem quatro módulos, cada um no seu repositório: Simulador, Coletor, Validador MQD e Validador PCM. Cada módulo tem a sua API de consulta e de configuração. O back-office junta essas APIs numa só porta de entrada, o **BFF do back-office**, e descreve o que cada perfil vê.

As telas **não são desenvolvidas aqui**. Elas ficam dentro do **portal interno da instituição**, que já tem login, perfis, permissões e o menu à esquerda com as telas à direita ([ADR-002](../05-adr/ADR-002-telas-no-portal-interno.md)). Este repositório documenta:
- o que cada perfil vê e pode fazer: telas, campos, textos, wireframes, estados vazios e de erro ([telas](../08-telas/README.md));
- a matriz perfil × tela × ação ([matriz de permissões](../01-requisitos/matriz-de-permissoes.md));
- o BFF, com o contrato em OpenAPI 3.1 ([`openapi/bff.yaml`](../../openapi/bff.yaml));
- o que o BFF precisa de cada módulo ([APIs necessárias dos módulos](../01-requisitos/apis-necessarias-dos-modulos.md)).

## Problema
- Hoje, quando um cliente reclama que os dados de outro banco não chegaram, o atendimento não tem onde olhar. A pergunta vai para a engenharia, que procura em vários sistemas.
- Cada módulo da plataforma tem as suas telas planejadas (menus MQD, PCM e Coletor), mas sem um lugar comum, sem perfis e sem um jeito único de auditar quem mudou o quê.
- Uma mudança de meta, de prazo de alerta ou de cota muda o que a plataforma avisa. Ela precisa de registro: quem, quando, antes, depois e por quê.

## Objetivos
1. O **Atendimento (N1)** responde ao cliente em linguagem simples, sem ver nada técnico, e escala para a Engenharia com o caso já preenchido.
2. A **Configuração** muda endpoints, instituições, limites, metas, o Simulador e os destinos de alerta, sem ver dado de cliente, com toda mudança auditada.
3. A **Engenharia** vê tudo do Atendimento e mais o detalhe técnico: a chamada, as regras do MQD e do PCM, o cruzamento das duas pontas e os painéis das outras instituições.
4. O portal fala só com o BFF. O BFF aplica a matriz de permissões e traduz os dados dos módulos para as telas.
5. Tudo roda 100% local com `docker compose`, com o Simulador no papel dos outros bancos e um perfil fixo de teste por cabeçalho ([RNF08](../01-requisitos/requisitos.md#rnf08)).

## Escopo
**Dentro:**
- BFF do back-office: contrato, regras, perfis, matriz, auditoria, casos escalados e justificativas de acesso ao corpo.
- Descrição das telas de cada perfil no portal interno, para o time do portal construir com o design system corporativo (React) e a biblioteca de componentes corporativa.
- Lista dos endpoints que cada módulo precisa oferecer ao BFF.

**Fora:**
- Front-end, login, cadastro de usuários e de perfis: já existem no portal interno ([PR02](premissas.md#pr02)).
- As regras de cada módulo: o BFF só mostra e encaminha. A regra continua no módulo dono ([PR04](premissas.md#pr04)).
- Controle de chamados: não há. Ao escalar, o atendente copia um texto pronto com o código do caso e cola no canal que a equipe já usa ([RN28](../01-requisitos/regras-de-negocio.md#rn28)).

## Partes interessadas
| Papel | Interesse |
|---|---|
| Atendimento (N1) | Responder ao cliente rápido e sem jargão |
| Engenharia (configuração) | Ajustar a plataforma sem depender de deploy |
| Engenharia de Open Finance | Investigar a fundo e corrigir antes do regulador |
| Conformidade e jurídico | LGPD, acesso ao corpo bruto e retenção |
| Time do portal interno | Construir as telas a partir desta documentação |
| Time de infra | Cofre, identidade de serviço e onde tudo roda |

## Aprovação
O staff de engenharia aprova o técnico e as ADRs. Conformidade e jurídico aprovam o que é regulatório e de LGPD ([Q03](../07-gerenciamento/perguntas.md#q03), [Q04](../07-gerenciamento/perguntas.md#q04)).
