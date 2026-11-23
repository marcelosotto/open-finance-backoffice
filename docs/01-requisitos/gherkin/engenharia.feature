# language: pt
# Perfil: engenharia
# Casos de uso: UC05, UC06, UC10 — ../casos-de-uso/README.md
# Regras (RNxx): ../regras-de-negocio.md
Funcionalidade: Investigação pela Engenharia
  Como engenheiro de Open Finance
  Quero ir do chamado à chamada e à regra quebrada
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
  Cenário: Abrir o caso pelo chamado
    Dado um chamado aberto por Bruna
    Quando Igor abre o link do caso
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

  # RN44, RN45
  Cenário: Corpo bruto com justificativa
    Dado que o acesso ao corpo bruto está ligado
    E uma resposta de 2 dias atrás
    Quando Igor registra o motivo "Banco Alfa diz que mandou o campo; conferir o valor exato" e o chamado "CH-1024"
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
      | sem número de chamado            | Informe o número do chamado ou do incidente           |
      | uma resposta de 8 dias atrás     | O corpo desta resposta não está mais disponível       |

  # RN44
  Cenário: Acesso vence em 15 minutos
    Dado que Igor recebeu acesso ao corpo bruto há 16 minutos
    Quando ele abre o corpo bruto de novo
    Então ele deve ver "Seu acesso venceu. Registre um novo motivo."

  # RN46
  Cenário: Engenharia vê a configuração, sem alterar
    Quando Igor abre a cota da coleta
    Então ele deve ver o valor atual e o histórico
    E não deve ver o botão "Propor mudança"

  # RN47
  Cenário: Reativar fluxo do Coletor
    Dado um fluxo do Banco Alfa em quarentena
    Quando Igor reativa o fluxo com o motivo "banco confirmou a correção"
    Então o Coletor deve receber a reativação com o usuário de Igor e o motivo
    E a auditoria deve registrar a ação

  # RN48
  Cenário: Painel das outras instituições
    Quando Igor abre "Outras instituições" no menu MQD
    Então ele deve ver o IC de cada transmissora no papel "CLIENT"
