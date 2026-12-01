# Constituição do back-office da plataforma de Open Finance

## Princípios centrais

### I. A documentação e o contrato são a fonte da verdade
A documentação em `docs/` e o contrato em `openapi/bff.yaml` mandam. Toda spec, plano e tarefa
cita os IDs de origem (RN, UC, RF, RNF, ADR, PR, Q, T/M/P/C/S). O código **não cria regra**: uma
regra que não esteja na documentação entra primeiro na documentação.

### II. Regra oficial por padrão
Nomes, códigos e status vêm do Open Finance Brasil, com fonte e versão em
`docs/00-visao-geral/referencias.md`. Desvio de regra oficial **só com ADR** (PR01).

### III. Telas no portal, BFF como porta única
Este repositório não tem front nem login. O portal só fala com o BFF, e o BFF é a única porta para
as APIs dos módulos (PR02, PR03, ADR-001, ADR-010).

### IV. A regra fica no módulo dono
O BFF não recalcula IQD, SLA, pareamento nem semáforo de módulo. Ele decide só o que é dele:
perfis, matriz, frases, semáforo do cliente, casos, justificativas e auditoria (PR04).

### V. Documento e conta só em HMAC
CPF, CNPJ e conta viram HMAC na hora, pelo componente de pseudônimo do Coletor. O valor em claro
**nunca** vai para log, trace, métrica, URL, banco ou texto para copiar, e nunca sai do processo
do BFF (PR05, ADR-005).

### VI. Matriz por rota e por campo, gerada do contrato
A permissão por rota vem de `x-perfis` e o corte por campo vem de `x-classe`, lidos do contrato;
não há tabela de permissão escrita à mão no código. O Atendimento não recebe nada técnico; a
Os perfis são dois, Atendimento e Engenharia; a Configuração foi unificada na Engenharia (ADR-011). Perfis combinados recebem a união (PR06, PR07, ADR-004).

### VII. Toda mudança vale na hora e fica auditada
Toda mudança grava quem, quando, o antes, o depois e o `X-Motivo`. Não há segundo aprovador
(PR08, Q06). O registro de auditoria só aceita inserção.

### VIII. Corpo bruto só com justificativa, dentro dos 7 dias, desligado até o jurídico
O corpo bruto sai só com justificativa registrada, dentro da janela de 7 dias, e fica desligado
por configuração até o jurídico aprovar (PR09, Q03).

### IX. Degradar sem esconder
Módulo fora vira aviso e cinza, **nunca verde** por falta de dado (PR12, RN14).

### X. Anonimato
Nenhum nome, marca, sistema, domínio ou dado que identifique a instituição dona da plataforma, em
código, documentos, exemplos, contratos, nomes de arquivo ou commits. Ela é "a instituição" ou
"Instituição A"; as outras têm nomes fictícios; o fornecedor de Open Finance fica sem nome (PR11).
Todo commit passa pela varredura dos termos proibidos.

### XI. Testes primeiro (inegociável)
O Gherkin aprovado vem antes da implementação. O domínio tem 100% de linhas e ramos cobertos.
Toda rota tem teste de corte por perfil. A varredura de privacidade e a de anonimato fazem parte
dos portões.

### XII. Roda 100% local
`docker compose` sobe o BFF, o MongoDB dele, o Simulador no papel dos bancos e os módulos ou os
dublês deles, com o perfil fixo de teste por cabeçalho. Os testes de integração usam
Testcontainers (PR10, RNF08).

### XIII. Simplicidade
Nenhuma dependência nova sem necessidade demonstrada, registrada no plano da spec. Trocar um item
da stack exige ADR.

## Restrições da plataforma
- Stack: .NET 10, MongoDB, OpenAPI 3.1 com Swagger UI, erros em `application/problem+json`
  (RFC 9457), xUnit, Reqnroll e Testcontainers (ADR-003, ADR-006, ADR-009).
- Sem ClickHouse, Kafka nem Redis no BFF; ele não lê banco nem log de módulo.
- O modo local (`X-Perfil-Teste`, `X-Usuario-Teste`) só liga com o ambiente `local`; em outro
  ambiente o BFF recusa a subida (RN05, RNF11).
- Os repositórios dos módulos (Coletor, MQD, PCM, Simulador) são só lidos daqui; pedidos a eles
  vão para `docs/01-requisitos/apis-necessarias-dos-modulos.md`.

## Fluxo de trabalho e portões
- Cada spec segue a `docs/07-gerenciamento/sequencia-de-specs.md`: specify, clarify, plan, tasks,
  analyze e implement, num branch próprio.
- Os portões rodam **na máquina**, num contêiner do SDK do .NET: formatação, build com avisos
  como erro, testes com cobertura, portão de 100% no domínio, conferência do contrato
  (`x-perfis` em toda operação e `x-classe` em todo campo de resposta), corte por perfil,
  varredura de privacidade e varredura de anonimato. O CI do GitHub, se existir, só roda em push
  na `main` e pelo disparo manual; não é portão de merge.
- Push, PR e merge só com ordem do dono do produto.

## Governança
Esta constituição vale acima de qualquer outra prática do repositório. Emendar exige mudança
neste arquivo com o motivo, a versão nova e, quando muda a stack ou a matriz, uma ADR. O staff de
engenharia aprova o que é técnico e as ADRs; conformidade e jurídico aprovam o regulatório e a
LGPD. Versão semântica: MAJOR para retirar ou redefinir princípio, MINOR para princípio ou seção
nova, PATCH para redação. Todo plano passa pelo Constitution Check, e toda revisão confere a
aderência aos princípios.

**Versão**: 1.0.0 | **Ratificada**: 2026-11-27 | **Última emenda**: 2026-11-27
