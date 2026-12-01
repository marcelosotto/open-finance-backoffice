# Especificação: Fundação e perfis

> **Nota de 01/12/2026:** o perfil Configuração (`configuracao`) foi unificado na Engenharia ([ADR-011](../../docs/05-adr/ADR-011-configuracao-unificada-na-engenharia.md)). Esta spec guarda o texto da época; onde ela diz que a Configuração altera e a Engenharia só vê, hoje a Engenharia vê e altera, e o código `configuracao` é ignorado como perfil desconhecido.

**Branch**: `001-fundacao-e-perfis`

**Criada**: 2026-11-27

**Situação**: Rascunho

**Entrada**: "Fundação e perfis: solução .NET 10, docker compose com MongoDB, Simulador e dublês dos
módulos, OpenAPI 3.1 com Swagger UI, identidade do portal e modo local, matriz por rota e por campo
gerada de x-perfis e x-classe, GET /v1/eu, problem+json e redação de log. Usar docs/,
openapi/bff.yaml e perfis-e-matriz.feature."

**Origem**: [UC01](../../docs/01-requisitos/casos-de-uso/README.md#uc01),
[UC11](../../docs/01-requisitos/casos-de-uso/README.md#uc11), RF01, RF11, RN01 a RN05, RN50, RNF02,
RNF03, RNF07, RNF08, RNF09, RNF11, PR03, PR05 a PR07, PR10, ADR-001, ADR-003, ADR-004, ADR-006,
ADR-009, ADR-010 e os cenários de
[perfis-e-matriz.feature](../../docs/01-requisitos/gherkin/perfis-e-matriz.feature).

## Clarifications

### Session 2026-11-27

Respondidas pela opção recomendada, sem pausa, como o dono do produto pede no Spec Kit.

- Q: Como o `GET /v1/eu` chega ao Atendimento, se todos os campos de `Eu` são `agregado` e o
  Atendimento não vê `agregado`? → A: A operação `obterEu` ganha no contrato a extensão
  `x-sem-corte: true`: a resposta descreve o próprio usuário e a matriz, não dado de módulo. O corte
  por campo vale para toda outra resposta de sucesso.
- Q: As respostas de erro (`problem+json`) passam pelo corte? → A: Não. O `Problema` é escrito pelo
  próprio BFF, sem dado de módulo nem de cliente; o corte vale só para as respostas 2xx.
- Q: Quais ações o `GET /v1/eu` devolve por tela, já que o contrato ainda lista `propor` e
  `aprovar`? → A: `ver`, `fazer` e `alterar`, como na matriz; `propor` e `aprovar` saem do contrato
  porque não há segundo aprovador (Q06).
- Q: Em que menu ficam as telas T05 a T09 da Engenharia? → A: No menu Atendimento ("Abrir caso" e
  o detalhe a partir dele), como no desenho do menu em `docs/08-telas/README.md`; só a Engenharia as
  recebe.
- Q: Que declarações do token do portal o BFF lê enquanto a Q02 não fecha? → A: `sub` (id),
  `name` (nome) e `perfis` (uma ou mais), num JWT assinado com emissor, público e chave
  configuráveis.

## Cenários de uso e testes *(obrigatório)*

### História 1 — Entrar e ver os menus do meu perfil (Prioridade: P1)

Quem abre o portal recebe do BFF quem é, que perfis tem e quais menus, telas e ações pode usar. O
portal monta o menu só com isso (RN04). Atendimento vê só o menu Atendimento; Configuração vê MQD,
PCM, Coletor, Simulador e Configuração; Engenharia vê os seis. Perfis combinados recebem a união
(RN02, Q05).

**Por que esta prioridade**: sem a identidade e os menus, nenhuma tela do portal abre. É a base da
primeira entrega visível.

**Teste independente**: chamar `GET /v1/eu` com cada perfil e conferir os menus.

**Cenários de aceite**:

1. **Dado** um usuário com o perfil `atendimento`, **quando** o portal chama `GET /v1/eu`, **então**
   os menus são "Atendimento".
2. **Dado** um usuário com o perfil `configuracao`, **quando** chama `GET /v1/eu`, **então** os
   menus são "MQD, PCM, Coletor, Simulador, Configuração".
3. **Dado** um usuário com o perfil `engenharia`, **quando** chama `GET /v1/eu`, **então** os menus
   são "Atendimento, MQD, PCM, Coletor, Simulador, Configuração".
4. **Dado** um usuário com os perfis `configuracao` e `engenharia` (ou `atendimento` e
   `configuracao`), **quando** chama `GET /v1/eu`, **então** os menus são os seis.
5. **Dado** um usuário só com o perfil `visitante`, **quando** chama `GET /v1/eu`, **então** a
   resposta é 403 com a frase "Seu perfil não tem acesso a esta tela."

---

### História 2 — Cada perfil só chega às rotas e aos campos que pode (Prioridade: P1)

O BFF recusa com 403 toda rota fora da matriz do perfil e corta da resposta todo campo de classe
que o perfil não vê, mesmo que a tela não o mostre (RN03, PR06, PR07). A matriz vem do contrato:
`x-perfis` em cada operação e `x-classe` em cada campo (ADR-003, ADR-004).

**Por que esta prioridade**: é a proteção do dado do cliente e da configuração; toda spec seguinte
depende dela.

**Teste independente**: chamar as rotas da tabela de "Rota fora da matriz" com o perfil proibido e
conferir o 403; aplicar o corte a um resultado de busca completo e conferir as classes que sobram.

**Cenários de aceite**:

1. **Dado** o perfil `atendimento`, **quando** ele chama `GET /v1/engenharia/chamadas/{id}` ou
   `PUT /v1/configuracao/itens/{chave}`, **então** a resposta é 403.
2. **Dado** o perfil `configuracao`, **quando** ele chama `POST /v1/atendimento/buscas`,
   `GET /v1/pcm/ocorrencias` ou `POST /v1/mqd/alertas/{id}/reconhecimento`, **então** a resposta
   é 403.
3. **Dado** o perfil `engenharia`, **quando** ele chama `PUT /v1/configuracao/itens/{chave}` ou
   `POST /v1/simulador/massa/lotes`, **então** a resposta é 403.
4. **Dado** os perfis `configuracao` e `engenharia`, **quando** ele chama
   `PUT /v1/configuracao/itens/{chave}` ou `GET /v1/engenharia/chamadas/{id}`, **então** a resposta
   não é 401 nem 403.
5. **Dado** um resultado de busca com campos de todas as classes, **quando** o BFF responde ao
   perfil `atendimento`, **então** não sobra campo da classe `tecnico` nem `corpo`.
6. **Dado** os perfis `atendimento` e `configuracao`, **quando** o BFF responde a um resultado de
   busca, **então** ficam os campos da classe `cliente` e não sobra `tecnico` nem `corpo`.

---

### História 3 — Identidade do portal e modo local (Prioridade: P1)

Fora do ambiente local, a identidade vem do token assinado do portal; token ausente, inválido ou
vencido responde 401 (RN01). No modo local, e só nele, o perfil vem dos cabeçalhos
`X-Perfil-Teste` e `X-Usuario-Teste`, para testar sem o portal (RN05). O modo local não sobe em
outro ambiente, e fora dele esses cabeçalhos respondem 400.

**Por que esta prioridade**: o modo local é o que permite ver a plataforma funcionando já; a
recusa fora do local é a proteção contra um perfil forjado.

**Teste independente**: subir o BFF com e sem modo local e chamar `GET /v1/eu` com os cabeçalhos de
teste e com tokens válidos e vencidos.

**Cenários de aceite**:

1. **Dado** um token do portal vencido, **quando** o portal chama qualquer rota `/v1`, **então** a
   resposta é 401 com a frase "Sua sessão terminou. Entre de novo no portal."
2. **Dado** o BFF no modo local, **quando** alguém chama `GET /v1/eu` com
   `X-Perfil-Teste: engenharia` e `X-Usuario-Teste: igor.teste`, **então** a resposta traz o usuário
   `igor.teste` com o perfil `engenharia`.
3. **Dado** o BFF fora do modo local, **quando** alguém chama `GET /v1/eu` com
   `X-Perfil-Teste: engenharia`, **então** a resposta é 400.
4. **Dado** o ambiente marcado como `homologacao`, **quando** o BFF sobe com o modo local ligado,
   **então** o BFF recusa a subida.

---

### História 4 — Ler e testar o contrato no Swagger UI com tudo de pé no local (Prioridade: P2)

Quem testa sobe o ambiente com `docker compose`, abre o Swagger UI do BFF, escolhe o perfil de
teste e chama as rotas (UC11). O ambiente traz o MongoDB do BFF, o Simulador no papel dos bancos e
dublês do Coletor, do Validador MQD e do Validador PCM (RNF08, execução local).

**Por que esta prioridade**: é o caminho para o time do portal e para a Engenharia verem o BFF sem
o portal; depende das histórias 1 a 3.

**Teste independente**: `docker compose --profile dubles up --build`, abrir
`http://localhost:8090/swagger` e chamar `GET /v1/eu` com um perfil de teste.

**Cenários de aceite**:

1. **Dado** o ambiente local de pé, **quando** alguém abre `/swagger`, **então** vê o contrato
   `openapi/bff.yaml` com "Try it out" ligado e os dois cabeçalhos de teste como segurança.
2. **Dado** o BFF fora do modo local, **quando** alguém abre `/swagger`, **então** o contrato é só
   leitura, sem "Try it out".
3. **Dado** o ambiente local de pé, **quando** a infraestrutura chama `/saude/pronto`, **então** a
   resposta é 200 com o MongoDB do BFF alcançável e 503 sem ele.

---

### História 5 — Erros claros e logs sem dado do cliente (Prioridade: P2)

Todo erro do BFF sai em `application/problem+json`, com a frase da tela em `title` e o
`correlationId` (ADR-003, estados comuns). Nenhum CPF, CNPJ, conta ou token vai para o log
(PR05, RNF02). Todo pedido tem `X-Correlation-Id`, gerado se não vier, devolvido na resposta
(RNF07).

**Por que esta prioridade**: protege a privacidade desde o primeiro dia e dá ao portal um formato
de erro único.

**Teste independente**: provocar 400, 401, 403, 404, 500 e 501 e conferir o formato; escrever no
log um texto com CPF, CNPJ e token e conferir que sai redigido.

**Cenários de aceite**:

1. **Dado** qualquer erro, **quando** o BFF responde, **então** o tipo é `application/problem+json`
   com `type`, `title`, `status` e `correlationId`.
2. **Dado** um erro inesperado, **quando** o BFF responde, **então** é 500 com "Algo deu errado do
   nosso lado. Tente de novo. Se continuar, avise a Engenharia." e sem detalhe interno.
3. **Dado** um texto de log com CPF, CNPJ ou `Bearer <token>`, **quando** o BFF escreve o log,
   **então** esses valores saem trocados por uma marca de redação.
4. **Dado** um pedido sem `X-Correlation-Id`, **quando** o BFF responde, **então** a resposta traz
   um `X-Correlation-Id` gerado; com o cabeçalho, devolve o mesmo valor.

### Casos de borda

- Perfil com maiúsculas ou espaços em `X-Perfil-Teste` (`" Engenharia , atendimento"`): os
  códigos são comparados sem diferença de maiúscula e sem espaços; códigos desconhecidos são
  ignorados (RN02).
- `X-Perfil-Teste` sem nenhum perfil conhecido: 403.
- Modo local sem `X-Perfil-Teste` e sem token: 401.
- Rota do contrato ainda não construída: passa pela matriz (401/403 primeiro) e responde 501 em
  `problem+json` com "Esta tela ainda não está disponível."
- Rota fora do contrato: 404 em `problem+json`.
- Operação sem `x-perfis` ou campo de resposta sem `x-classe` no contrato: o teste de contrato
  falha; em execução, campo sem classe é cortado (fecha por padrão).
- Menu Simulador: só aparece quando o endereço do Simulador está configurado (RN40).
- Rotas `/saude/vivo` e `/saude/pronto`: sem perfil, sem token (uso da infraestrutura).

## Requisitos *(obrigatório)*

### Requisitos funcionais

- **FR-001**: O BFF DEVE ler o contrato `openapi/bff.yaml` e, dele, montar a matriz por rota
  (`x-perfis`) e por campo (`x-classe`), sem tabela de permissão escrita à mão (ADR-003, ADR-004).
- **FR-002**: Toda operação do contrato DEVE ficar exposta no BFF e passar pela matriz antes de
  qualquer outra coisa; a que ainda não tem implementação responde 501.
- **FR-003**: O BFF DEVE responder 401 sem identidade válida, 403 quando nenhum perfil do usuário
  está em `x-perfis` da operação e 403 quando o usuário não tem nenhum dos três perfis (RN01 a
  RN03).
- **FR-004**: Perfis combinados DEVEM receber a união das rotas e das classes de campo (RN02).
- **FR-005**: O BFF DEVE cortar das respostas de sucesso todo campo cuja classe o perfil não vê,
  pela tabela de classes do ADR-004, e todo campo sem classe. Ficam fora do corte só as operações
  marcadas no contrato com `x-sem-corte: true` (hoje, `obterEu`) e as respostas de erro.
- **FR-006**: `GET /v1/eu` DEVE devolver o usuário (id e nome), os perfis reconhecidos, se o modo
  local está ligado e os menus, cada um com as telas e as ações (`ver`, `fazer`, `alterar`)
  liberadas, calculados do `x-perfis` das operações de cada tela (RN04, RN50). As telas T05 a T09
  ficam no menu Atendimento.
- **FR-007**: Fora do modo local, o BFF DEVE validar o token do portal: assinatura, emissor,
  público e validade (RN01).
- **FR-008**: Com o modo local ligado, o BFF DEVE aceitar `X-Perfil-Teste` (um ou mais perfis
  separados por vírgula) e `X-Usuario-Teste` (RN05).
- **FR-009**: O BFF DEVE recusar a subida quando o modo local estiver ligado e o ambiente não for
  `local` (RN05, RNF11).
- **FR-010**: Fora do modo local, um pedido com `X-Perfil-Teste` ou `X-Usuario-Teste` DEVE
  responder 400 (RN05).
- **FR-011**: Todo erro DEVE sair em `application/problem+json` com `type`, `title` (a frase da
  tela), `status` e `correlationId` (ADR-003, estados comuns).
- **FR-012**: O BFF DEVE servir o contrato e o Swagger UI em `/swagger`, com "Try it out" só no
  modo local (ADR-003, UC11).
- **FR-013**: O log do BFF DEVE redigir CPF, CNPJ (também o alfanumérico formatado) e tokens, e
  nunca registrar corpo de pedido nem de resposta (PR05, RNF02).
- **FR-014**: Todo pedido DEVE ter um `X-Correlation-Id`, aceito do portal ou gerado, devolvido na
  resposta e presente no escopo do log (RNF07).
- **FR-015**: `/saude/vivo` DEVE responder 200 enquanto o processo vive, e `/saude/pronto`, 200 só
  com o MongoDB do BFF alcançável (503 sem ele).
- **FR-016**: `docker compose` DEVE subir o BFF no modo local, o MongoDB do BFF, o Simulador (com
  o MongoDB e o Redis dele) e, no perfil `dubles`, dublês do Coletor, do Validador MQD e do
  Validador PCM gerados dos contratos publicados por eles (RNF08, execução local).
- **FR-017**: Um teste de contrato DEVE falhar se alguma operação não tiver `x-perfis` válido ou
  algum campo de resposta não tiver `x-classe` válida (ADR-003).
- **FR-018**: Um teste gerado do contrato DEVE conferir, para toda rota e cada um dos três
  perfis, que a resposta cortada não tem classe proibida (RNF03).
- **FR-019**: Os cenários de `perfis-e-matriz.feature` DEVEM rodar como testes de aceitação.

### Entidades principais

- **Usuário**: id, nome e perfis reconhecidos; vem do token ou dos cabeçalhos de teste.
- **Perfil**: `atendimento`, `configuracao` ou `engenharia`.
- **Classe de campo**: `agregado`, `cliente`, `tecnico`, `corpo`, `corpo-bruto` ou
  `configuracao`; cada perfil vê um conjunto delas (ADR-004).
- **Operação do contrato**: método, rota, `operationId`, perfis permitidos e o esquema de cada
  resposta, com as classes dos campos.
- **Tela e menu**: código da tela (T01…T53), nome, menu e as operações que dão cada ação.

## Critérios de sucesso *(obrigatório)*

### Resultados mensuráveis

- **SC-001**: 100% dos cenários de `perfis-e-matriz.feature` passam.
- **SC-002**: 100% das operações do contrato passam pela matriz: para cada uma, um perfil fora de
  `x-perfis` recebe 403.
- **SC-003**: Em 100% das rotas × 3 perfis, a resposta cortada não tem campo de classe proibida.
- **SC-004**: Quem testa sobe o ambiente com um comando e chama `GET /v1/eu` pelo Swagger UI em
  menos de 5 minutos depois das imagens prontas.
- **SC-005**: Zero ocorrência de CPF, CNPJ ou token em claro no log do BFF depois dos testes.
- **SC-006**: Domínio com 100% de linhas e ramos cobertos.

## Premissas

- O formato do token do portal ainda depende do time do portal (Q02). Até lá, o BFF valida um JWT
  assinado, com emissor, público e chave configuráveis, o id em `sub`, o nome em `name` e os perfis
  na declaração `perfis`.
  Mudar o formato é configuração ou um adaptador novo, sem mudar a matriz.
- Os dublês dos módulos respondem com exemplos montados dos contratos publicados pelos módulos
  (Coletor `coletor-operacao.yaml`, Validador MQD `validador-mqd.yaml`, Validador PCM
  `validador-pcm.yaml`), copiados para este repositório com o commit de origem.
- O Simulador é montado a partir do repositório dele, ao lado deste, sem nenhuma mudança nele.
- Nesta spec o BFF ainda não grava nada no MongoDB; o MongoDB entra para a saúde e para as specs
  seguintes (busca, casos, auditoria).
- Os portões rodam na máquina, num contêiner do SDK, porque o CI do GitHub não é portão.
- A T00 (Situação da plataforma) fica para a spec `situacao-e-coleta`; ela não entra nos menus
  desta spec.
