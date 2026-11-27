# language: pt
# Todos os perfis
# Regras (RNxx): ../regras-de-negocio.md · Premissas: ../../00-visao-geral/premissas.md
Funcionalidade: Privacidade no BFF
  Como responsável pela LGPD
  Quero que o documento e a conta nunca apareçam em claro
  Para reduzir a exposição de dado pessoal

  # PR05, RN13
  Cenário: Documento só no corpo do pedido
    Quando o portal faz uma busca por CPF
    Então o CPF deve ir no corpo de um "POST"
    E a URL, os cabeçalhos e o log de acesso do BFF não devem ter o CPF

  # RN13
  Cenário: Troca da chave do HMAC
    Dado que a chave do HMAC tem as versões "k1" e "k2" válidas
    Quando Bruna busca por um CPF
    Então o BFF deve consultar os módulos com o HMAC das duas versões

  # RNF02
  Cenário: Varredura depois dos cenários
    Dado que todos os cenários Gherkin rodaram no ambiente local
    Quando a varredura procura CPF, CNPJ e conta usados nos testes
    Então não deve haver nenhuma ocorrência nos logs, nos traces e no MongoDB do BFF

  # RN15, RN60
  Cenário: Busca registrada vence
    Dado uma busca registrada há 25 horas, sem escalar
    Quando alguém abre o "buscaId"
    Então a resposta deve ser 404 com "Esta busca venceu. Faça a busca de novo."

  # RN16
  Cenário: Registro de acesso
    Quando Bruna busca por um CPF
    Então deve ficar registrado quem buscou, quando, o tipo de critério e a quantidade de resultados
    E o registro não deve ter o CPF em claro

  # RN28
  @ignore @escalar-para-engenharia
  Cenário: Texto para copiar sem dado do cliente
    Quando Bruna escala um caso
    Então o texto para copiar não deve ter CPF, CNPJ, conta, pseudônimo, "consentId" nem "fapiInteractionId"
