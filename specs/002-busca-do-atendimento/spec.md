# Especificação: Busca do Atendimento

**Branch**: `002-busca-do-atendimento` (a partir de `001-fundacao-e-perfis`, ainda sem merge)

**Criada**: 2026-11-27

**Situação**: Rascunho

**Entrada**: "Busca do Atendimento: critérios, HMAC pelo componente de pseudônimo, consulta em paralelo com
degradação, busca registrada, registro de acesso, limite de buscas, semáforo do cliente, linha do tempo e
catálogo de frases. Usar docs/, catalogo-de-frases.md e os .feature atendimento e privacidade."

**Origem**: UC02, UC03, RF02, RF03, RN10 a RN27, RNF01, RNF02, RNF05, PR05, PR06, PR12, ADR-005, ADR-008,
sequência 01, C-01, C-02, C-04, M-01, M-03, P-02, P-08, telas T01 e T02, catálogo de frases
`2026.11-rascunho`, `atendimento.feature` (busca e resultado) e `privacidade.feature`.

## Clarifications

### Session 2026-11-27

Respondidas pela opção recomendada, sem pausa, como o dono do produto pede no Spec Kit.

- Q: Como o BFF calcula o HMAC da conta, se a busca traz o `organisationId` do banco e o texto do HMAC
  pede o `compeCode`? → A: A conta da `NovaBusca` ganha `compeCode` (3 dígitos), obrigatório; o
  `organisationId` fica para o nome do banco. O portal tira os dois da lista de bancos. Pedido ao PCM: o
  cadastro de participantes (P-08) devolver o `compeCode`.
- Q: Que texto sai no 422, se a T01 tem uma frase por critério e o Gherkin pede "Confira o número
  digitado" para todos? → A: `title` sempre "Confira o número digitado" (RN10, Gherkin); em `errors[]`, a
  frase do campo da T01 ("Confira o código da autorização", "Confira o protocolo...", "Confira a agência
  e a conta").
- Q: Como agrupar fatos iguais do dia que não têm `{quantidade}` na frase? → A: viram uma frase só, com
  o `{quando}` do mais recente; só FR-11 e FR-40 levam a contagem. Nenhum texto novo fora do catálogo.
- Q: O que deixa um produto cinza quando um módulo falha? → A: com qualquer módulo sem informação (fora,
  lento, 422 `criterio-indisponivel` ou 409 depois dos dois papéis), o produto que sairia verde sai cinza;
  amarelo e vermelho ficam, porque têm fato que os sustenta (RN14, PR12).
- Q: Como os fatos de consentimento entram por produto? → A: o consentimento vale para todos os produtos
  daquele banco na seção "trouxe" (os recursos e fluxos dele dão os produtos); sem recurso nem fluxo, o
  produto é "Autorização de compartilhamento".

## Cenários de uso e testes *(obrigatório)*

### História 1 — Buscar o cliente sem expor o documento (P1)
Bruna escolhe um critério (CPF ou CNPJ, consentimento, protocolo ou conta) e busca. O BFF confere o
valor, transforma documento e conta em HMAC com todas as versões válidas da chave, descarta o valor em
claro, consulta os módulos em paralelo e registra a busca e o acesso.

**Teste independente**: `POST /v1/atendimento/buscas` com cada critério contra os dublês dos módulos.

**Cenários de aceite**:
1. **Dado** o CPF `123.456.789-09`, **quando** Bruna busca, **então** os módulos recebem só o HMAC, a
   resposta traz `***.456.789-**` e nada do BFF (log, MongoDB) contém `12345678909`.
2. **Dado** um CPF, um CNPJ ou um protocolo inválidos, **quando** Bruna busca, **então** a resposta é 422
   "Confira o número digitado".
3. **Dado** a conta "agência 1234, conta 56789-0" do Banco Alfa, **quando** Bruna busca, **então** os
   módulos recebem só o `accountHash`, a tela mostra "agência 1234, conta ****89-0" e só o produto Conta.
4. **Dado** um protocolo, **quando** Bruna busca, **então** ela vê o banco e o produto daquela chamada.
5. **Dado** duas versões válidas da chave, **quando** Bruna busca um CPF, **então** os módulos recebem o
   HMAC das duas.
6. **Dado** 30 buscas de Bruna em 10 minutos, **quando** ela busca de novo, **então** a resposta é 429
   "Muitas buscas seguidas. Aguarde alguns minutos."

### História 2 — Entender o caso em frases (P1)
O resultado mostra, por banco e produto e em duas seções, o semáforo com a frase do motivo, a linha do
tempo em frases do catálogo e o texto "o que dizer ao cliente".

**Teste independente**: dublês com fatos montados; conferir cores, frases e o texto pronto.

**Cenários de aceite**: os de `atendimento.feature` "Banco pediu para esperar", "Autorização cancelada
pelo cliente", "Limite do mês atingido", "Tudo certo", "Dados que o cliente levou para outro banco",
"Texto pronto sem nada técnico" e "Nada encontrado".

### História 3 — Degradar sem esconder (P1)
Com um módulo fora do ar, lento ou sem pseudônimo gravado, a resposta sai com o que os outros devolveram
e o aviso "Parte das informações está indisponível agora."; nenhum produto fica verde só por falta de
informação.

**Cenários de aceite**: "Validador MQD ainda sem pseudônimo gravado" e "Módulo fora do ar".

### História 4 — Reabrir a busca e privacidade (P2)
O `buscaId` reabre o resultado por 24 horas, sem digitar o documento de novo; depois disso, 404 "Esta
busca venceu. Faça a busca de novo." Toda busca deixa um registro de acesso sem o valor em claro.

**Cenários de aceite**: os de `privacidade.feature` "Documento só no corpo do pedido", "Troca da chave do
HMAC", "Varredura depois dos cenários", "Busca registrada vence" e "Registro de acesso".

### Casos de borda
- Dois critérios no mesmo pedido, ou nenhum: 422.
- `periodoDias` fora de 7, 30 ou 90: 422; ausente: 30.
- Banco sem nome no cadastro de participantes: vale o nome da transmissora no Coletor; sem os dois,
  "um banco" (nunca o `organisationId`, RN26).
- Família sem nome na tela (token, DCR, desconhecida): fora do resultado do Atendimento.
- Fato sem frase no catálogo: FR-99, cinza.
- Mais de 50 frases: as 50 mais novas e `temMais: true`.
- Busca por protocolo: o `consentId` sai do `additionalInfo` da chamada e completa a consulta ao Coletor.
- Coletor, PCM e MQD responderem 401, 5xx, corpo inválido ou demorarem mais de 3 s: módulo sem informação.

## Requisitos *(obrigatório)*

### Requisitos funcionais
- **FR-001**: `POST /v1/atendimento/buscas` DEVE aceitar um critério por vez e validar CPF (dígito), CNPJ
  numérico e alfanumérico (dígito), `consentId` (formato oficial F01), protocolo (UUID) e conta
  (`compeCode` de 3 dígitos, agência de 4, número só dígitos, dígito alfanumérico) (RN10).
- **FR-002**: Documento e conta DEVEM virar HMAC pelo pacote `OpenFinance.Coletor.Pseudonimo`, com todas
  as versões válidas da chave; o valor em claro não sai do pedido (RN12, RN13, ADR-005).
- **FR-003**: O BFF DEVE consultar Coletor, PCM e MQD em paralelo, com tempo máximo configurável (3 s),
  e o cadastro de participantes do PCM para os nomes, com cache (RN14, RN26).
- **FR-004**: Módulo sem informação DEVE virar aviso e deixar cinza o que sairia verde (RN14).
- **FR-005**: O semáforo DEVE seguir RN19 por banco × produto, com a cor do banco e a geral pela pior
  cor e `informacaoFaltando` quando houver cinza ou aviso.
- **FR-006**: A linha do tempo DEVE usar só o catálogo `2026.11-rascunho`, agrupar por dia, banco,
  produto e frase, vir do mais novo para o mais antigo, com até 50 frases e `temMais` (RN22, RN23).
- **FR-007**: `{quando}` DEVE sair no horário de Brasília: "Hoje às 10:15", "Ontem às 10:15",
  "20/11 às 14:02"; no agrupado do dia, "Hoje", "Ontem" ou "Em 20/11" (RN24).
- **FR-008**: "O que dizer ao cliente" DEVE ser o OD da pior situação, com o nome do banco e "Vimos
  também algo em mais {n} banco(s)." quando houver outros bancos com problema (RN25).
- **FR-009**: Toda busca DEVE ficar registrada por 24 horas com `buscaId`, pseudônimos e critério
  mascarado, e gerar um registro de acesso só de inserção (RN15, RN16).
- **FR-010**: `GET /v1/atendimento/buscas/{buscaId}` DEVE recalcular o resultado com os pseudônimos
  guardados; vencida ou inexistente, 404 "Esta busca venceu. Faça a busca de novo." (RN15). O `buscaId` é
  um identificador aleatório e não fica preso a quem buscou, porque a Engenharia reabre buscas (spec 004).
- **FR-011**: Mais de 30 buscas do mesmo usuário em 10 minutos (configurável) DEVEM responder 429 com
  `Retry-After` (RN17).
- **FR-012**: Nenhum CPF, CNPJ ou conta em claro DEVE ir para log, MongoDB, URL ou pedido a módulo
  (RNF02); os testes varrem o log e o MongoDB.
- **FR-013**: Os dublês dos módulos DEVEM servir respostas montadas por arquivo, com tempo relativo, para
  o ambiente local mostrar um caso completo.

### Entidades principais
- **Critério**: tipo, valor validado, máscara para a tela.
- **Busca registrada**: `buscaId`, usuário, tipo, critério mascarado, pseudônimos, `consentId` ou
  `fapiInteractionId`, período, criada e vence em.
- **Registro de acesso**: usuário, perfil, tipo `busca`, tipo de critério, pseudônimos, `buscaId`,
  quantidade de resultados, em.
- **Fato**: o que um módulo devolveu, já com direção, banco, produto, código da frase, cor e quando.
- **Resultado do cliente**: o esquema `ResultadoDoCliente` do contrato.

## Critérios de sucesso *(obrigatório)*
- **SC-001**: 100% dos cenários de busca e resultado de `atendimento.feature` e dos de
  `privacidade.feature` desta spec passam; os de escalar ficam marcados para a spec 003.
- **SC-002**: Com um módulo fora, a busca responde em até 4 s, com aviso (RNF01, RNF05).
- **SC-003**: Zero ocorrência dos documentos e contas de teste no log e no MongoDB do BFF.
- **SC-004**: Domínio com 100% de linhas e ramos.

## Premissas
- O pacote do pseudônimo não está publicado: entra como pacote local (`pacotes/`), montado do repositório
  do Coletor (commit `05aadb1`), sem cópia do código.
- No local, a chave falsa `local-1` do Coletor. Fora do local, depende da Q19.
- Os módulos são dublês no compose; o Coletor real entra quando a imagem dele subir neste compose.
- O `X-Perfil` enviado aos módulos é o perfil mais amplo do usuário (`engenharia`, senão `atendimento`).
