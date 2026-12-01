# language: pt
# Perfil: engenharia
# Casos de uso: UC05, UC06, UC10 — ../casos-de-uso/README.md
# Regras (RNxx): ../regras-de-negocio.md
Funcionalidade: Investigação pela Engenharia
  Como engenheiro de Open Finance
  Quero ir do caso escalado à chamada e à regra quebrada
  Para corrigir antes do regulador

  Contexto:
    Dado que Igor entrou no portal com o perfil "engenharia"

  # RN41
  Cenário: Engenharia vê tudo do Atendimento
    Quando Igor busca pelo CPF "123.456.789-09"
    Então ele deve ver o semáforo, a linha do tempo e o texto "o que dizer ao cliente"
    E deve ver também a lista técnica das chamadas

  # RN41
  Cenário: Lista técnica
    Dado uma busca com uma chamada CLIENT ao Banco Alfa que terminou em timeout
    Quando Igor abre a lista técnica
    Então ele deve ver "role" "CLIENT", "statusCode" 408, "outcome" "timeout"
    E deve ver "fapiInteractionId", "processTimespan", "timeToFirstByte" e "errorCodes"

  # RN28, RN30a
  Cenário: Abrir o caso pelo código
    Dado um caso escalado por Bruna com o código "C-1024"
    Quando Igor abre o caso pelo código "C-1024"
    Então ele deve ver o mesmo resultado que Bruna viu, sem precisar do CPF

  # RN42
  Cenário: Regra do MQD quebrada
    Dado uma resposta do Banco Alfa com erro "pattern" em "data.transactionAmount.amount"
    Quando Igor abre o detalhe da chamada
    Então ele deve ver a origem "schema", o campo, o esperado, o valor recebido mascarado e as ocorrências
    E a régua usada, com o hash do schema

  # RN42
  Cenário: Cruzamento das duas pontas
    Dado uma chamada que a instituição mediu com 200 e que o lote do fornecedor reportou com 500
    Quando Igor abre o detalhe da chamada
    Então ele deve ver lado a lado o medido, o reportado e o estimado da contraparte
    E o estimado deve ter a etiqueta "estimativa"

  # RN43
  Cenário: Corpo mascarado por padrão
    Dado uma resposta de 2 dias atrás
    Quando Igor abre "Corpo da resposta"
    Então ele deve ver o corpo com as strings mascaradas pela regra do MQD

  # RN43
  Cenário: Corpo expirado
    Dado uma resposta de 10 dias atrás
    Quando Igor abre "Corpo da resposta"
    Então ele deve ver "O corpo desta resposta não está mais disponível. Os erros continuam abaixo."

  # RN44, PR09
  Cenário: Corpo bruto desligado até o jurídico
    Dado que o acesso ao corpo bruto está desligado
    Quando Igor clica em "Ver sem máscara"
    Então ele deve ver "Ver sem máscara está desligado até a aprovação do jurídico."

  # RN44, M-06
  Cenário: Corpo bruto desligado no Validador MQD
    Dado que o acesso ao corpo bruto está ligado no BFF
    E desligado na chave de implantação do Validador MQD
    Quando Igor registra a justificativa e pede o corpo bruto
    Então ele deve ver "Ver sem máscara está desligado até a aprovação do jurídico."

  # RN44, RN45
  Cenário: Corpo bruto com justificativa
    Dado que o acesso ao corpo bruto está ligado
    E uma resposta de 2 dias atrás
    Quando Igor registra o motivo "Banco Alfa diz que mandou o campo; conferir o valor exato" e o caso "C-1024"
    Então ele deve ver o corpo sem máscara com a faixa "Corpo bruto: dado pessoal. Acesso registrado"
    E a justificativa e a leitura devem ficar registradas no BFF e no Validador MQD
    E a resposta deve ter "Cache-Control: no-store"

  # RN44
  Esquema do Cenário: Justificativa recusada
    Quando Igor pede o corpo bruto com <falha>
    Então ele deve ver "<mensagem>"

    Exemplos:
      | falha                            | mensagem                                              |
      | o motivo "ver"                   | Escreva um motivo com pelo menos 30 caracteres         |
      | sem código do caso nem incidente | Informe o código do caso ou o número do incidente     |
      | uma resposta de 8 dias atrás     | O corpo desta resposta não está mais disponível       |

  # RN44
  Cenário: Acesso vence em 15 minutos
    Dado que Igor recebeu acesso ao corpo bruto há 16 minutos
    Quando ele abre o corpo bruto de novo
    Então ele deve ver "Seu acesso venceu. Registre um novo motivo."

  # RN46, ADR-011
  Cenário: Engenharia vê e altera a configuração
    Quando Igor abre a cota da coleta
    Então ele deve ver o valor atual e o histórico
    E deve ver o botão "Editar"

  # RN47
  Cenário: Reativar fluxo do Coletor
    Dado um fluxo do Banco Alfa em quarentena
    Quando Igor reativa o fluxo com o motivo "banco confirmou a correção"
    Então o Coletor deve receber a reativação com o usuário de Igor e o motivo
    E a auditoria deve registrar a ação

  # RN47, P-06
  Cenário: Ocorrência mudou antes
    Dado que Igor abriu a ocorrência na versão "v3"
    E que outra pessoa mudou a ocorrência para a versão "v4"
    Quando Igor muda o estado para "EM_TRATAMENTO"
    Então ele deve ver "Alguém mudou este item antes de você. Recarregue para ver o valor atual."

  # RN47, P-06
  Cenário: Estado de ocorrência inválido
    Dado uma ocorrência "RESOLVIDA"
    Quando Igor tenta mudar o estado para "ABERTA"
    Então ele deve ver que a mudança não é permitida para o estado atual

  # RN47, C-06
  Cenário: Reativação em lote com resultado por fluxo
    Dado dois fluxos do Banco Alfa, um em quarentena e outro já ativo
    Quando Igor reativa os dois com o motivo "banco confirmou a correção"
    Então ele deve ver "reativado" no primeiro e "nao_estava_parado" no segundo

  # RN47, Q07
  Esquema do Cenário: Ações de operação ficam com a Engenharia
    Quando Igor faz "<acao>" com o motivo "análise do incidente"
    Então o módulo deve receber o "X-Motivo"
    E a auditoria deve registrar a ação com o tipo "operacao"

    Exemplos:
      | acao                              |
      | reconhecer um alerta do MQD        |
      | mudar o estado de uma ocorrência   |
      | reativar um fluxo do Coletor       |
      | pedir um reprocessamento no PCM    |
      | registrar um retorno oficial do MQD |

  # RN40a
  Cenário: Engenharia vê a massa do Simulador, sem alterar
    Quando Igor abre a massa de dados do Simulador
    Então ele deve ver os lotes e os clientes fictícios
    E não deve ver o botão "Novo lote"

  # RN48
  Cenário: Painel das outras instituições
    Quando Igor abre "Outras instituições" no menu MQD
    Então ele deve ver o IC de cada transmissora no papel "CLIENT"
