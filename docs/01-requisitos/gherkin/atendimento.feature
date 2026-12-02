# language: pt
# Perfil: atendimento
# Casos de uso: UC02, UC03, UC04 — ../casos-de-uso/README.md
# Regras (RNxx): ../regras-de-negocio.md
Funcionalidade: Atendimento ao cliente
  Como atendente N1
  Quero achar o cliente e entender o que aconteceu em linguagem simples
  Para responder sem depender da Engenharia

  Contexto:
    Dado que Bruna entrou no portal com o perfil "atendimento"
    E que o Banco Alfa e o Banco Beta estão no cadastro de participantes

  # RN10, RN12, RN13
  Cenário: Busca por CPF sem expor o documento
    Quando Bruna busca pelo CPF "123.456.789-09"
    Então o BFF deve consultar os módulos só com o HMAC do CPF
    E a tela deve mostrar o cliente como "***.456.789-**"
    E nenhum log, trace ou registro do BFF deve conter "12345678909"

  # RN10
  Esquema do Cenário: Critério inválido
    Quando Bruna busca pelo <criterio> "<valor>"
    Então ela deve ver a mensagem "Confira o número digitado"

    Exemplos:
      | criterio      | valor              |
      | CPF           | 123.456.789-00     |
      | CNPJ          | 11.222.333/0001-00 |
      | protocolo     | nao-e-um-uuid      |

  # RN10, RN12, C-01
  Cenário: Busca por conta
    Dado que a biblioteca de captura envia o HMAC da conta
    Quando Bruna busca pela conta "agência 1234, conta 56789-0" do "Banco Alfa"
    Então o BFF deve consultar os módulos só com o HMAC da conta
    E a tela deve mostrar a conta como "agência 1234, conta ****89-0"

  # RN12, C-01
  Cenário: Busca por conta mostra só o produto Conta
    Dado que o cliente tem conta e cartão de crédito no Banco Alfa
    Quando Bruna busca pela conta do cliente no "Banco Alfa"
    Então ela deve ver o produto "Conta" do "Banco Alfa"
    E não deve ver o produto "Cartão de crédito", porque só a conta tem pseudônimo

  # RN14, M-01
  Cenário: Validador MQD ainda sem pseudônimo gravado
    Dado que a gravação de pseudônimos do Validador MQD está desligada
    Quando Bruna busca pelo CPF "123.456.789-09"
    Então ela deve ver o aviso "Parte das informações está indisponível agora"
    E a qualidade dos dados não deve deixar nenhum produto verde

  # RN10
  Cenário: Busca pelo protocolo
    Quando Bruna busca pelo protocolo "8f2b6d1e-4c3a-4b8e-9f5d-2a1c7e9b0d34"
    Então ela deve ver o banco e o produto daquela chamada
    E não deve ver o texto "8f2b6d1e-4c3a-4b8e-9f5d-2a1c7e9b0d34" em nenhum outro lugar da tela

  # RN19, RN22
  Cenário: Banco pediu para esperar
    Dado que, ontem, o Banco Alfa respondeu 429 às buscas do cartão de crédito do cliente
    Quando Bruna abre o resultado
    Então "Cartão de crédito" do "Banco Alfa" deve estar amarelo
    E a linha do tempo deve ter a frase "Ontem às 10:15, o Banco Alfa pediu para esperarmos um pouco, porque recebeu pedidos demais ao mesmo tempo."

  # RN19, RN22
  Cenário: Autorização cancelada pelo cliente
    Dado que o consentimento do Banco Beta está "REJECTED" com o motivo "CUSTOMER_MANUALLY_REVOKED"
    Quando Bruna abre o resultado
    Então todos os produtos do "Banco Beta" devem estar vermelhos
    E a linha do tempo deve dizer que "o cliente cancelou a autorização de compartilhamento"

  # RN19
  Cenário: Limite do mês atingido
    Dado que o Banco Alfa respondeu 423 à busca da conta do cliente
    Quando Bruna abre o resultado
    Então "Conta" do "Banco Alfa" deve estar amarelo
    E a frase deve dizer que o limite de atualizações do mês para esses dados foi atingido

  # RN19, RN23
  Cenário: Tudo certo
    Dado que, nas últimas 24 horas, todas as buscas de conta no Banco Alfa deram certo
    Quando Bruna abre o resultado
    Então "Conta" do "Banco Alfa" deve estar verde
    E a linha do tempo deve ter uma só frase com a contagem das buscas do dia

  # RN19, RN22, ADR-012: enquanto o PCM não está ligado, o resultado da coleta vem do Coletor
  Cenário: Última coleta com sucesso diz até quando os dados estão atualizados
    Dado que a última coleta das transações da conta no Banco Alfa deu certo hoje às 07:00, com os dados até 23/11/2026
    Quando Bruna abre o resultado
    Então "Conta" do "Banco Alfa" deve estar verde
    E a linha do tempo deve ter a frase "Hoje às 07:00, buscamos as transações de Conta no Banco Alfa e deu tudo certo. Os dados estão atualizados até 23/11/2026."
    E a tabela do "Banco Alfa" deve mostrar "Conta" como "Em dia", com a última coleta hoje às 07:00 e os dados até 23/11/2026

  # RN19, RN22, ADR-012
  Cenário: Última coleta com falha diz o erro, as falhas seguidas e a próxima tentativa
    Dado que a última coleta do cartão de crédito no Banco Beta falhou hoje às 08:00 com o banco fora do ar, pela 3ª vez seguida
    Quando Bruna abre o resultado
    Então "Cartão de crédito" do "Banco Beta" deve estar amarelo
    E a linha do tempo deve ter a frase "Hoje às 08:00, o Banco Beta estava com problema e não entregou os dados de Cartão de crédito. Já são 3 falhas seguidas. A próxima tentativa é hoje às 09:30."
    E a tabela do "Banco Beta" deve mostrar "Cartão de crédito" como "Falhou 3 vezes seguidas", com a próxima tentativa hoje às 09:30

  # RN19, ADR-012
  Cenário: Coleta parada depois de várias falhas
    Dado que a coleta da conta no Banco Alfa entrou em quarentena depois de 5 falhas seguidas
    Quando Bruna abre o resultado
    Então "Conta" do "Banco Alfa" deve estar vermelho
    E a linha do tempo deve dizer que "paramos de buscar os dados de Conta no Banco Alfa depois de várias falhas seguidas"

  # RN22, ADR-012
  Cenário: Falha que o PCM também mediu aparece uma vez
    Dado que a última coleta da conta no Banco Alfa terminou em timeout hoje às 07:00
    E que o PCM mediu o mesmo timeout
    Quando Bruna abre o resultado
    Então a linha do tempo deve ter uma só frase que diz que "demorou demais para responder"

  # T02, RN16, ADR-013
  Cenário: Recursos do produto e o payload da última coleta
    Dado que a última coleta das faturas do cartão "hml-p-r100x0" no Banco Alfa guardou 3 registros
    Quando Bruna abre o resultado
    Então o "Cartão de crédito" do "Banco Alfa" deve mostrar o recurso "hml-p-r100x0" com o fluxo "Faturas", que tem payload
    Quando Bruna abre o payload das faturas do recurso "hml-p-r100x0"
    Então ela deve ver os 3 registros da última coleta, como vieram do banco
    E deve ficar registrado o acesso ao payload das faturas, com 3 resultados
    E nenhum log do BFF deve conter o payload

  # ADR-013: só o payload de um fluxo da busca
  Cenário: Payload de um fluxo que não é da busca
    Dado que a última coleta das faturas do cartão "hml-p-r100x0" no Banco Alfa guardou 3 registros
    Quando Bruna abre o resultado
    E Bruna pede o payload de um fluxo que não é desta busca
    Então a resposta deve ser 404 com "Não encontramos o que você pediu."
    E o BFF não deve ter pedido os registros ao Coletor

  # ADR-013, RN15
  Cenário: Payload de uma busca vencida
    Dado que a última coleta das faturas do cartão "hml-p-r100x0" no Banco Alfa guardou 3 registros
    E uma busca registrada há 25 horas, sem escalar
    Quando Bruna abre o payload das faturas do recurso "hml-p-r100x0"
    Então a resposta deve ser 404 com "Esta busca venceu. Faça a busca de novo."

  # ADR-013, RN47 do Coletor: a base de transações fica desligada em produção até o jurídico responder
  Cenário: Base de transações desligada
    Dado que a última coleta das faturas do cartão "hml-p-r100x0" no Banco Alfa guardou 3 registros
    E que a base de transações do Coletor está desligada
    Quando Bruna abre o resultado
    E Bruna abre o payload das faturas do recurso "hml-p-r100x0"
    Então a resposta deve ser 503 com "O dado bruto não está disponível neste ambiente."

  # ADR-013, RN14
  Cenário: Coletor não responde ao pedido do payload
    Dado que a última coleta das faturas do cartão "hml-p-r100x0" no Banco Alfa guardou 3 registros
    E que o Coletor falha ao devolver os registros
    Quando Bruna abre o resultado
    E Bruna abre o payload das faturas do recurso "hml-p-r100x0"
    Então a resposta deve ser 503 com "Não conseguimos carregar esta tela agora. Tente de novo em alguns minutos."

  # ADR-013
  Cenário: Pedido do payload com limite fora da faixa
    Quando Bruna abre o resultado
    E Bruna pede o payload com o limite 500
    Então a resposta deve ser 422 com "Confira o fluxo e o limite."

  # RN18
  Cenário: Dados que o cliente levou para outro banco
    Dado que o Banco Gama buscou na instituição os dados de conta do cliente
    Quando Bruna abre o resultado
    Então o Banco Gama deve aparecer em "Dados que o cliente levou para outros bancos"

  # RN25, PR06
  Cenário: Texto pronto sem nada técnico
    Dado um caso com o pior produto amarelo por lentidão do Banco Alfa
    Quando Bruna abre o resultado
    Então o texto "o que dizer ao cliente" deve citar o "Banco Alfa"
    E não deve conter número de status, nome de campo, JSON nem identificador técnico

  # RN14, PR12
  Cenário: Módulo fora do ar
    Dado que o Validador MQD não responde
    Quando Bruna busca pelo CPF "123.456.789-09"
    Então ela deve ver o aviso "Parte das informações está indisponível agora"
    E nenhum produto deve estar verde só por falta de informação

  # UC02
  Cenário: Nada encontrado
    Dado um CPF sem nenhum registro nos últimos 30 dias
    Quando Bruna busca por esse CPF
    Então ela deve ver "Não encontramos nada do Open Finance para este cliente nos últimos 30 dias"

  # RN17
  Cenário: Buscas demais
    Dado que Bruna fez 30 buscas nos últimos 10 minutos
    Quando Bruna faz mais uma busca
    Então ela deve ver "Muitas buscas seguidas. Aguarde alguns minutos."

  # RN28
  @ignore @escalar-para-engenharia
  Cenário: Escalar para Engenharia
    Dado um resultado de busca aberto
    Quando Bruna clica em "Escalar para Engenharia" com a observação "Cliente ligou duas vezes"
    Então o caso deve ser guardado com um código
    E Bruna deve ver o código e o texto para copiar, com o semáforo, as frases e a hora
    E o texto não deve conter CPF, CNPJ, conta, pseudônimo nem identificador técnico

  # RN29
  @ignore @escalar-para-engenharia
  Cenário: Observação com documento
    Quando Bruna escala com a observação "CPF 123.456.789-09 ligou"
    Então ela deve ver "Não escreva documento nem conta na observação"
    E nenhum caso deve ser guardado

  # RN30
  @ignore @escalar-para-engenharia
  Cenário: Escalar duas vezes
    Dado que Bruna já escalou este caso hoje às 09:40
    Quando ela clica em "Escalar para Engenharia" de novo
    Então ela deve ver "Este caso já foi escalado em 23/11 às 09:40"
    E ela deve ver o mesmo código e o mesmo texto
    E nenhum caso novo deve ser guardado

