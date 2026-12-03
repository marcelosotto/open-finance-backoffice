# language: pt
# Perfil: engenharia
# Telas: T10 a T16 · Regras: RN47, RN48, Q07 · Fonte: M-07 a M-11, M-14, M-15
# Spec 009 menu-do-mqd. As leituras e as ações do menu MQD pelo BFF, contra a API do Validador MQD (spec 010 dele).
Funcionalidade: Menu MQD no BFF
  Como engenheira de plantão
  Quero ver a qualidade dos dados e agir sobre ela pelo back-office
  Para saber o que o IQD vai mostrar e cuidar dos erros antes do retorno oficial

  # T10, M-07
  Cenário: Prévia do IQD do mês
    Dado que o Validador MQD tem a prévia de "2026-12" com IQD 0,962 e IC de "accounts" igual a 0,991
    Quando Igor abre a prévia do IQD de "2026-12"
    Então ele deve ver o IQD 0,962 classificado como "CONFORME"
    E ele deve ver a família "accounts" com IC 0,991

  # T10, RN14
  Cenário: Validador MQD fora do ar
    Dado que o Validador MQD não responde
    Quando Igor abre a prévia do IQD de "2026-12"
    Então ele deve receber 503

  # T12, M-09, RN48
  Cenário: Outras instituições pelo nome
    Dado que o Validador MQD tem a transmissora "5a17c312-66de-4249-a161-e8939fa6b129" com IC 0,6 no mês
    E que a transmissora "5a17c312-66de-4249-a161-e8939fa6b129" está cadastrada no Coletor como "Banco Alfa"
    Quando Igor abre "Outras instituições" de "2026-12"
    Então ele deve ver o "Banco Alfa" com IC 0,6 no papel "CLIENT"

  # T13, M-10, RN29
  Cenário: Erro com a evidência por hora
    Dado que o Validador MQD tem o erro "k1" de "pattern" em "data.transactionAmount.amount" com 2 interações às 10h
    Quando Igor abre o erro "k1"
    Então ele deve ver o campo "data.transactionAmount.amount" e o tipo "pattern"
    E ele deve ver 2 interações na hora das 10h

  # T14, M-11, RN47
  Cenário: Reconhecer um alerta com motivo
    Dado que o Validador MQD tem o alerta "al-1" aberto na versão "v1"
    Quando Igor reconhece o alerta "al-1" na versão "v1" com o motivo "banco avisado do defeito"
    Então o Validador MQD deve receber o reconhecimento com o If-Match "v1" e o motivo
    E ele deve ver o alerta "al-1" como "reconhecido"
    E a auditoria deve registrar o reconhecimento com o tipo "operacao"

  # T14, RN31
  Cenário: Reconhecer sem a versão do alerta
    Dado que o Validador MQD tem o alerta "al-1" aberto na versão "v1"
    Quando Igor reconhece o alerta "al-1" sem a versão, com o motivo "banco avisado do defeito"
    Então ele deve receber 428
    E nada deve chegar ao Validador MQD

  # T14, RN31
  Cenário: Alerta mudou desde a leitura
    Dado que o Validador MQD tem o alerta "al-1" aberto na versão "v2"
    Quando Igor reconhece o alerta "al-1" na versão "v1" com o motivo "banco avisado do defeito"
    Então ele deve receber 412

  # T14, RN35
  Cenário: Reconhecer sem motivo
    Dado que o Validador MQD tem o alerta "al-1" aberto na versão "v1"
    Quando Igor reconhece o alerta "al-1" na versão "v1" com o motivo "curto"
    Então ele deve receber 422
    E nada deve chegar ao Validador MQD

  # T14, RN35
  Cenário: Motivo que não é texto válido
    Dado que o Validador MQD tem o alerta "al-1" aberto na versão "v1"
    Quando Igor reconhece o alerta "al-1" na versão "v1" com um motivo que não é UTF-8
    Então ele deve receber 422
    E nada deve chegar ao Validador MQD

  # T15, M-15, RN47
  Cenário: Registrar o IQD oficial como veio
    Quando Igor envia o arquivo "iqd-2026-11.csv" do tipo "iqd" com o motivo "retorno oficial de novembro"
    Então o Validador MQD deve receber o arquivo sem alteração e o motivo
    E ele deve ver a carga registrada com o SHA-256 do arquivo
    E a auditoria deve registrar a carga com o tipo "operacao"

  # T16, M-15, RN47
  Cenário: Pedir um reprocessamento
    Quando Igor pede o reprocessamento de "2026-12-01" a "2026-12-02" com a régua "7f736742" e o motivo "régua corrigida na spec 011"
    Então o Validador MQD deve receber o pedido com o motivo
    E ele deve ver o reprocessamento "pendente"
    E a auditoria deve registrar o reprocessamento com o tipo "operacao"

  # Matriz, RN03
  Cenário: Atendimento não vê o menu MQD
    Quando Bruna, do Atendimento, abre a prévia do IQD de "2026-12"
    Então ela deve receber 403

  # Spec 010 (zoom da instituição): T12 → banco → endpoint → erro → evidência
  Cenário: Onde a nota do banco cai, por endpoint, com os limiares
    Dado que o Validador MQD agrupa a conformidade do banco "5a17c312-66de-4249-a161-e8939fa6b129" por endpoint
    Quando Igor abre a conformidade do banco "5a17c312-66de-4249-a161-e8939fa6b129" agrupada por "endpoint" em dezembro
    Então o Validador MQD deve receber "agrupar=endpoint" e "contraparte=5a17c312-66de-4249-a161-e8939fa6b129"
    E ele deve ver o limiar oficial 0,95 e o amarelo 0,95

  # Spec 010 (zoom da instituição)
  Cenário: Erros do banco no mês, do que mais tirou da nota para o que menos tirou
    Quando Igor abre os erros do banco "5a17c312-66de-4249-a161-e8939fa6b129" em dezembro por impacto
    Então o Validador MQD deve receber "ordem=impacto", "contraparte=5a17c312-66de-4249-a161-e8939fa6b129" e o período de dezembro

  # Spec 010 (zoom da instituição)
  Cenário: Alertas do banco
    Quando Igor abre os alertas abertos do banco "5a17c312-66de-4249-a161-e8939fa6b129"
    Então o Validador MQD deve receber "contraparte=5a17c312-66de-4249-a161-e8939fa6b129" nos alertas

  # Spec 010 (zoom da instituição), M-05, RN43
  Cenário: A resposta real, mascarada, como evidência
    Dado que o Validador MQD tem o corpo mascarado da interação "aaaaaaaa-0000-4000-8000-000000000001"
    Quando Igor abre o corpo da interação "aaaaaaaa-0000-4000-8000-000000000001" no papel "CLIENT"
    Então ele deve ver o corpo mascarado com o caminho em destaque "/data/0/creditDebitType"

  # Spec 010 (zoom da instituição), RN43
  Cenário: Corpo que já saiu da retenção
    Quando Igor abre o corpo da interação "aaaaaaaa-0000-4000-8000-000000000009" no papel "CLIENT"
    Então ele deve receber 410

  # Spec 011 (seletor de período): o período curto vai ao Validador MQD
  Cenário: Instituições na última hora
    Quando Igor abre as instituições de "2026-12-03T15:00:00.000Z" a "2026-12-03T16:00:00.000Z"
    Então o Validador MQD deve receber "de=2026-12-03T15%3A00%3A00.000Z" e "ate=2026-12-03T16%3A00%3A00.000Z"

  # Spec 011 (seletor de período)
  Cenário: O erro contado só no período
    Quando Igor abre o erro "Q0xJRU5U" de "2026-12-03T15:00:00.000Z" a "2026-12-03T16:00:00.000Z"
    Então o Validador MQD deve receber "/api/v1/erros/Q0xJRU5U?de=2026-12-03T15%3A00%3A00.000Z" e "ate=2026-12-03T16%3A00%3A00.000Z"

  # Spec 011 (seletor de período)
  Cenário: A série por minuto para a janela curta
    Quando Igor abre a conformidade por "minuto"
    Então o Validador MQD deve receber "granularidade=minuto" e "role=SERVER"

  # Spec 011 (seletor de período)
  Cenário: Período com o fim antes do início
    Quando Igor abre as instituições de "2026-12-03T16:00:00.000Z" a "2026-12-03T15:00:00.000Z"
    Então ele deve receber 422
    E nenhuma consulta deve chegar ao Validador MQD
