# Sequência de specs (Spec Kit)

Relacionados: [casos de uso](../01-requisitos/casos-de-uso/README.md) · [cenários Gherkin](../01-requisitos/gherkin/) · [APIs necessárias dos módulos](../01-requisitos/apis-necessarias-dos-modulos.md) · [insumo da constituição](insumo-da-constituicao.md)

**Antes de rodar:** aprovar os casos de uso da spec, gerar a constituição pelo [insumo](insumo-da-constituicao.md) e responder às perguntas que a bloqueiam.

| # | Spec | Casos de uso | Cenários Gherkin | Depende de | Bloqueada por | Comando |
|---|---|---|---|---|---|---|
| 001 | `fundacao-e-perfis` | [UC01](../01-requisitos/casos-de-uso/README.md#uc01), [UC11](../01-requisitos/casos-de-uso/README.md#uc11) | perfis-e-matriz | — | [Q02](perguntas.md#q02) (só para produção) | `/speckit-specify Fundação e perfis: solução .NET 10, docker compose com MongoDB, Simulador e dublês dos módulos, OpenAPI 3.1 com Swagger UI, identidade do portal e modo local, matriz por rota e por campo gerada de x-perfis e x-classe, GET /v1/eu, problem+json e redação de log. Usar docs/, openapi/bff.yaml e perfis-e-matriz.feature. Nome curto: fundacao-e-perfis` |
| 002 | `busca-do-atendimento` | [UC02](../01-requisitos/casos-de-uso/README.md#uc02), [UC03](../01-requisitos/casos-de-uso/README.md#uc03) | atendimento (busca e resultado), privacidade | 001 | [C-02](../01-requisitos/apis-necessarias-dos-modulos.md#c-02) (componente de pseudônimo), [M-03](../01-requisitos/apis-necessarias-dos-modulos.md#m-03), [P-02](../01-requisitos/apis-necessarias-dos-modulos.md#p-02), [C-04](../01-requisitos/apis-necessarias-dos-modulos.md#c-04) (ou dublês) | `/speckit-specify Busca do Atendimento: critérios, HMAC pelo componente de pseudônimo, consulta em paralelo com degradação, busca registrada, registro de acesso, limite de buscas, semáforo do cliente, linha do tempo e catálogo de frases. Usar docs/, catalogo-de-frases.md e os .feature atendimento e privacidade. Nome curto: busca-do-atendimento` |
| 003 | `escalar-para-engenharia` | [UC04](../01-requisitos/casos-de-uso/README.md#uc04) | atendimento (escalar) | 002 | — | `/speckit-specify Escalar para Engenharia: caso com código, um caso por busca, texto para copiar sem dado do cliente e abertura do caso pelo código na Engenharia. Sem chamado nem ferramenta de chamados. Usar docs/ e atendimento.feature. Nome curto: escalar-para-engenharia` |
| 004 | `detalhe-da-engenharia` | [UC05](../01-requisitos/casos-de-uso/README.md#uc05), [UC06](../01-requisitos/casos-de-uso/README.md#uc06) | engenharia (detalhe e corpo) | 002 | [M-04](../01-requisitos/apis-necessarias-dos-modulos.md#m-04), [M-05](../01-requisitos/apis-necessarias-dos-modulos.md#m-05), [P-03](../01-requisitos/apis-necessarias-dos-modulos.md#p-03); corpo bruto: [Q03](perguntas.md#q03) (jurídico) | `/speckit-specify Detalhe da Engenharia: caso, lista técnica, detalhe da chamada com MQD, PCM e as duas pontas, corpo mascarado e corpo bruto com justificativa (desligado por padrão). Usar docs/ e engenharia.feature. Nome curto: detalhe-da-engenharia` |
| 005 | `configuracao-e-auditoria` | [UC07](../01-requisitos/casos-de-uso/README.md#uc07), [UC09](../01-requisitos/casos-de-uso/README.md#uc09) | configuracao (hoje engenharia, [ADR-011](../05-adr/ADR-011-configuracao-unificada-na-engenharia.md)) | 001 | [M-12](../01-requisitos/apis-necessarias-dos-modulos.md#m-12), [P-09](../01-requisitos/apis-necessarias-dos-modulos.md#p-09), [C-07](../01-requisitos/apis-necessarias-dos-modulos.md#c-07) a [C-09](../01-requisitos/apis-necessarias-dos-modulos.md#c-09), [S-01](../01-requisitos/apis-necessarias-dos-modulos.md#s-01) | `/speckit-specify Configuração e auditoria: catálogo de itens, mudança na hora com ETag, If-Match e X-Motivo, auditoria imutável, destinos de alerta, semáforo do cliente e o Simulador inteiro (bancos, perfis, cenários, massa, consentimentos, receptoras). Sem segundo aprovador. Usar docs/ e configuracao.feature. Nome curto: configuracao-e-auditoria` |
| 006 | `menus-dos-modulos` | [UC10](../01-requisitos/casos-de-uso/README.md#uc10) | engenharia (operação e painéis) | 004, 005 | [M-07](../01-requisitos/apis-necessarias-dos-modulos.md#m-07) a [M-11](../01-requisitos/apis-necessarias-dos-modulos.md#m-11), [M-14](../01-requisitos/apis-necessarias-dos-modulos.md#m-14), [M-15](../01-requisitos/apis-necessarias-dos-modulos.md#m-15), [P-04](../01-requisitos/apis-necessarias-dos-modulos.md#p-04) a [P-07](../01-requisitos/apis-necessarias-dos-modulos.md#p-07), [P-10](../01-requisitos/apis-necessarias-dos-modulos.md#p-10), [C-05](../01-requisitos/apis-necessarias-dos-modulos.md#c-05), [C-06](../01-requisitos/apis-necessarias-dos-modulos.md#c-06), [C-10](../01-requisitos/apis-necessarias-dos-modulos.md#c-10) | `/speckit-specify Menus dos módulos: telas MQD, PCM e Coletor pelo BFF, painéis agregados para a Configuração e ações de operação da Engenharia com motivo e auditoria. Usar docs/ e menus-dos-modulos.md. Nome curto: menus-dos-modulos` |

## Primeira entrega visível
Pedido do usuário: ver a plataforma funcionando o quanto antes, pelos perfis, com dado real do Coletor e do Simulador ([ADR-010](../05-adr/ADR-010-telas-proprias-em-react.md)). A ordem passa a ser:

| Ordem | Repositório | Spec | O que entrega |
|---|---|---|---|
| 1 | back-office | 001 `fundacao-e-perfis` (acima) | O BFF de pé, com perfis, matriz, `GET /v1/eu` e modo local |
| 2 | back-office | 002 `busca-do-atendimento` (acima) | No BFF: a busca do cliente por CPF ou CNPJ, consentimento, protocolo (`fapiInteractionId`) ou conta, com o resultado em frases ([T01](../08-telas/atendimento.md#t01) e [T02](../08-telas/atendimento.md#t02)). Começa com o Coletor; MQD e PCM aparecem cinza até existirem |
| 3 | back-office | `situacao-e-coleta` | No BFF: a [T00](../08-telas/situacao-da-plataforma.md#t00), a saúde, os fluxos, as transmissoras e a configuração do Coletor ([T30](../08-telas/menus-dos-modulos.md#t30) a [T33](../08-telas/configuracao.md#t33)) e os bancos, perfis e cenários do Simulador ([T40](../08-telas/configuracao.md#t40) a [T42](../08-telas/configuracao.md#t42)) |
| 4 | `open-finance-portal` | 001 `casca-e-situacao` | O portal em React: menu escuro que abre e fecha, barra do topo, seletor de perfil, a T00, a busca do cliente (T01 e T02) e as telas da coleta |
| 5 | `open-finance-portal` | 002 `simulador` | As telas do Simulador: mudar um cenário e ver a coleta reagir |
| 6 | Coletor | 009 | O que falta na API do Coletor para a Engenharia ver todos os fluxos, não só os parados, e o resumo por transmissora |

As specs 003 a 006 da tabela acima seguem depois, na mesma ordem. MQD e PCM entram na T00 como cinza ("ainda sem informação") até terem a saúde deles.

**Numeração na pasta `specs/`:** segue a ordem em que as specs rodam, não a coluna "#" da tabela. Ficou assim: `001-fundacao-e-perfis`, `002-busca-do-atendimento` e `003-situacao-e-coleta` (item 3 da primeira entrega). O menu MQD no BFF (parte MQD da `menus-dos-modulos`) rodou como `009-menu-do-mqd`, antes das telas dele no portal. As specs `escalar-para-engenharia` e seguintes ganham o próximo número livre quando rodarem; os cenários delas no Gherkin levam a marca `@escalar-para-engenharia`, e não um número.

## Ciclo de cada spec
1. `/speckit-specify` da linha.
2. `/speckit-clarify`: resolver ambiguidades.
3. `/speckit-plan`: plano com o Constitution Check.
4. `/speckit-tasks`: tarefas, com testes antes da implementação.
5. `/speckit-analyze`: consistência entre spec, plano e tarefas.
6. `/speckit-implement`: implementação.
