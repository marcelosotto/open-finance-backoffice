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
  Cenário: Escalar para Engenharia
    Dado um resultado de busca aberto
    Quando Bruna clica em "Escalar para Engenharia" com a observação "Cliente ligou duas vezes"
    Então um chamado deve ser aberto com o semáforo, as frases e o link do caso
    E o chamado não deve conter CPF, CNPJ, conta, pseudônimo nem identificador técnico
    E Bruna deve ver "Chamado aberto" com o número do chamado

  # RN29
  Cenário: Observação com documento
    Quando Bruna escala com a observação "CPF 123.456.789-09 ligou"
    Então ela deve ver "Não escreva documento nem conta na observação"
    E nenhum chamado deve ser aberto

  # RN30
  Cenário: Escalar duas vezes
    Dado que Bruna já escalou este caso hoje às 09:40
    Quando ela clica em "Escalar para Engenharia" de novo
    Então ela deve ver "Este caso já foi escalado em 23/11 às 09:40"
    E nenhum chamado novo deve ser aberto

  # RN30
  Cenário: Ferramenta de chamados fora do ar
    Dado que a ferramenta de chamados não responde
    Quando Bruna escala o caso
    Então ela deve ver "Registramos o pedido. O chamado será aberto assim que possível."
    E o BFF deve tentar abrir o chamado de novo por até 24 horas
