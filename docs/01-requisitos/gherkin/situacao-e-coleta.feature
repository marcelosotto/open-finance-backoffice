# language: pt
# Todos os perfis na T00; Engenharia e Configuração no detalhe da coleta e no Simulador
# Telas: T00 (../../08-telas/situacao-da-plataforma.md), T30, T31 (../../08-telas/menus-dos-modulos.md), T40 a T42
# Regras: PR04, PR06, PR12, RN14, RN19, RN40 · Frases: ../../08-telas/catalogo-de-frases.md#situacao-da-plataforma
# Spec 003 situacao-e-coleta. Rascunho, à espera de aprovação.
Funcionalidade: Situação da plataforma e detalhe da coleta
  Como quem entra no portal
  Quero saber em segundos se a plataforma está de pé
  Para responder ao cliente ou chamar a Engenharia

  Contexto:
    Dado que a coleta conhece o Banco Alfa, o Banco Lento e o Banco Beta

  # T00, RN19
  Cenário: Tudo certo, com informação faltando
    Dado que o Coletor está verde e os três bancos estão verdes
    E que o Simulador responde
    Quando "bruna.teste" com o perfil "atendimento" abre a situação da plataforma
    Então o bloco "Coleta" deve estar verde com a frase "A coleta dos dados de outros bancos está funcionando."
    E o bloco "Simulador" deve estar verde com a frase "Os bancos simulados estão respondendo."
    E o bloco "Qualidade (MQD)" deve estar cinza com a frase "Ainda sem informação."
    E o bloco "Métricas (PCM)" deve estar cinza com a frase "Ainda sem informação."
    E a cor geral deve ser verde, com informação faltando

  # T00, PR04
  Cenário: Banco com atraso
    Dado que o Coletor está amarelo e o Banco Lento está amarelo com 2 horas de atraso desde as 08:15
    Quando "bruna.teste" com o perfil "atendimento" abre a situação da plataforma
    Então o bloco "Coleta" deve estar amarelo com a frase "O Banco Lento está demorando para responder. Os dados dele chegam com até 2 horas de atraso."
    E o bloco "Coleta" deve dizer "desde 08:15"
    E o banco "Banco Lento" deve estar amarelo com a frase "Os dados chegam com atraso."
    E a frase geral deve ser "Parte dos dados de outros bancos está chegando com atraso."
    E o texto "o que dizer ao cliente" deve ser "Os dados do Banco Lento podem demorar algumas horas para aparecer. Não é preciso fazer nada."

  # T00, PR04
  Cenário: Coleta parada num banco
    Dado que o Coletor está vermelho e o Banco Beta está vermelho com fluxos em quarentena
    Quando "bruna.teste" com o perfil "atendimento" abre a situação da plataforma
    Então o banco "Banco Beta" deve estar vermelho com a frase "Paramos de buscar alguns dados deste banco."
    E a cor geral deve ser vermelho

  # PR12, RN14
  Cenário: Coletor fora do ar
    Dado que o Coletor não responde
    E que o Simulador responde
    Quando "bruna.teste" com o perfil "atendimento" abre a situação da plataforma
    Então o bloco "Coleta" deve estar cinza com a frase "Não conseguimos saber agora como está esta parte. Tente de novo em alguns minutos."
    E o bloco "Simulador" deve estar verde com a frase "Os bancos simulados estão respondendo."
    E a resposta deve chegar em até 4 segundos

  # T00
  Cenário: Simulador não responde
    Dado que o Coletor está verde e os três bancos estão verdes
    E que o Simulador não responde
    Quando "bruna.teste" com o perfil "atendimento" abre a situação da plataforma
    Então o bloco "Simulador" deve estar vermelho com a frase "Os bancos simulados não estão respondendo."

  # RN40
  Cenário: Ambiente sem Simulador
    Dado que o Coletor está verde e os três bancos estão verdes
    E que este ambiente não tem Simulador
    Quando "bruna.teste" com o perfil "atendimento" abre a situação da plataforma
    Então não deve haver o bloco "Simulador"

  # T00, PR06
  Cenário: Resumo para a engenharia sem nada técnico
    Dado que o Coletor está amarelo e o Banco Lento está amarelo com 2 horas de atraso desde as 08:15
    Quando "bruna.teste" com o perfil "atendimento" abre a situação da plataforma
    Então o resumo para copiar deve ter a hora, a cor e a frase de cada bloco e de cada banco
    E o resumo não deve ter identificador técnico, status HTTP nem nome de campo

  # T00 para os três perfis
  Esquema do Cenário: Todos os perfis veem a situação
    Dado que o Coletor está verde e os três bancos estão verdes
    Quando "<usuario>" com o perfil "<perfil>" abre a situação da plataforma
    Então a resposta deve ter os blocos e os bancos

    Exemplos:
      | usuario     | perfil       |
      | bruna.teste | atendimento  |
      | caio.teste  | configuracao |
      | igor.teste  | engenharia   |

  # T30, RN03
  Cenário: Detalhe técnico da coleta
    Dado que o Coletor está amarelo e o Banco Lento está amarelo com 2 horas de atraso desde as 08:15
    Quando "igor.teste" com o perfil "engenharia" abre a saúde do Coletor
    Então a resposta deve trazer o atraso de 120 minutos do "Banco Lento"
    E a resposta deve trazer o alerta aberto do "Banco Lento"
    E a resposta não deve ter "organisationId"

  # T30, RN03 (RN81a do Coletor)
  Esquema do Cenário: A última releitura da lista de consentimentos
    Dado que a última releitura da lista falhou com "a página 1 da lista não respondeu (NameResolutionError)."
    Quando "<usuario>" com o perfil "<perfil>" abre a saúde do Coletor
    Então a releitura deve trazer a falha e a última que deu certo
    E o motivo da falha <motivo>

    Exemplos:
      | usuario    | perfil       | motivo            |
      | igor.teste | engenharia   | deve aparecer     |
      | caio.teste | configuracao | não deve aparecer |

  # T30, RN03
  Cenário: Atendimento não vê o detalhe técnico
    Quando "bruna.teste" com o perfil "atendimento" abre a saúde do Coletor
    Então a resposta da coleta deve ser 403

  # T31
  Cenário: Fluxos em quarentena para a Engenharia
    Dado que o Banco Beta tem um fluxo em quarentena
    Quando "igor.teste" com o perfil "engenharia" lista os fluxos "em_quarentena"
    Então a resposta deve ter 1 fluxo do "Banco Beta"

  # T31
  Cenário: Fluxos sem estado
    Quando "igor.teste" com o perfil "engenharia" lista os fluxos ""
    Então a resposta da coleta deve ser 422

  # T40, RN40
  Cenário: Bancos do Simulador para a Configuração
    Dado que o Simulador tem o "Banco Estável" e o "Banco Lento"
    Quando "caio.teste" com o perfil "configuracao" lista os bancos do Simulador
    Então a resposta deve ter os bancos "Banco Estável" e "Banco Lento"

  # T40, PR12
  Cenário: Simulador fora do ar na lista de bancos
    Dado que o Simulador não responde
    Quando "caio.teste" com o perfil "configuracao" lista os bancos do Simulador
    Então a resposta da coleta deve ser 503
