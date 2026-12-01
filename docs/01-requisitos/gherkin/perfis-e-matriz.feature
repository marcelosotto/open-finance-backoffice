# language: pt
# Todos os perfis
# Casos de uso: UC01, UC11 — ../casos-de-uso/README.md
# Regras (RNxx): ../regras-de-negocio.md · Matriz: ../matriz-de-permissoes.md
Funcionalidade: Perfis, matriz e modo local
  Como dono da plataforma
  Quero que cada perfil veja só o que pode
  Para proteger o dado do cliente e a configuração

  # RN04, RN50
  Esquema do Cenário: Menus por perfil
    Dado um usuário com o perfil "<perfil>"
    Quando o portal chama "GET /v1/eu"
    Então os menus devem ser "<menus>"

    Exemplos:
      | perfil      | menus                                                   |
      | atendimento | Atendimento                                             |
      | engenharia  | Atendimento, MQD, PCM, Coletor, Simulador, Configuração |

  # RN03
  Esquema do Cenário: Rota fora da matriz
    Dado um usuário com o perfil "<perfil>"
    Quando ele chama "<rota>"
    Então a resposta deve ser 403

    Exemplos:
      | perfil      | rota                                            |
      | atendimento | GET /v1/engenharia/chamadas/{fapiInteractionId} |
      | atendimento | PUT /v1/configuracao/itens/{chave}              |
      | atendimento | GET /v1/pcm/ocorrencias                         |
      | atendimento | POST /v1/simulador/massa/lotes                  |
      | atendimento | POST /v1/mqd/alertas/{alertaId}/reconhecimento  |

  # RN02, RN03, ADR-011: a Engenharia altera o que era da Configuração
  Esquema do Cenário: Engenharia altera a configuração
    Dado um usuário com o perfil "engenharia"
    Quando o portal chama "GET /v1/eu"
    Então os menus devem ser "Atendimento, MQD, PCM, Coletor, Simulador, Configuração"
    E ele deve poder chamar "<rota>"

    Exemplos:
      | rota                               |
      | PUT /v1/configuracao/itens/{chave} |
      | POST /v1/simulador/massa/lotes     |

  # RN03
  Cenário: Corte por campo
    Dado o mesmo resultado de busca
    Quando o BFF responde ao perfil "atendimento"
    Então a resposta não deve ter nenhum campo da classe "tecnico" nem "corpo"

  # RN02, Q05
  Esquema do Cenário: Perfis combinados recebem a união
    Dado um usuário com os perfis "<perfis>"
    Quando o portal chama "GET /v1/eu"
    Então os menus devem ser "<menus>"
    E ele deve poder chamar "<rota>"

    Exemplos:
      | perfis                  | menus                                                   | rota                                            |
      | atendimento, engenharia | Atendimento, MQD, PCM, Coletor, Simulador, Configuração | PUT /v1/configuracao/itens/{chave}              |
      | atendimento, engenharia | Atendimento, MQD, PCM, Coletor, Simulador, Configuração | GET /v1/engenharia/chamadas/{fapiInteractionId} |
      | atendimento, engenharia | Atendimento, MQD, PCM, Coletor, Simulador, Configuração | POST /v1/atendimento/buscas                     |

  # RN02, RN03, ADR-011: "configuracao" deixou de ser perfil e é ignorado como qualquer código desconhecido
  Cenário: Corte por campo com o código antigo da Configuração
    Dado um usuário com os perfis "atendimento" e "configuracao"
    Quando o BFF responde a um resultado de busca
    Então a resposta deve ter os campos da classe "cliente"
    E não deve ter os campos da classe "tecnico" nem "corpo"

  # RN02, ADR-011
  Esquema do Cenário: Perfil desconhecido
    Dado um usuário só com o perfil "<perfil>"
    Quando o portal chama "GET /v1/eu"
    Então a resposta deve ser 403

    Exemplos:
      | perfil       |
      | visitante    |
      | configuracao |

  # RN01
  Cenário: Token vencido
    Dado um token do portal vencido
    Quando o portal chama qualquer rota do BFF
    Então a resposta deve ser 401

  # RN05
  Cenário: Perfil fixo de teste no local
    Dado o BFF no modo local
    Quando alguém chama "GET /v1/eu" com "X-Perfil-Teste: engenharia" e "X-Usuario-Teste: igor.teste"
    Então a resposta deve trazer o usuário "igor.teste" com o perfil "engenharia"

  # RN05
  Cenário: Cabeçalho de teste fora do local
    Dado o BFF fora do modo local
    Quando alguém chama "GET /v1/eu" com "X-Perfil-Teste: engenharia"
    Então a resposta deve ser 400

  # RN05
  Cenário: Modo local não sobe em outro ambiente
    Dado o ambiente marcado como "homologacao"
    Quando o BFF sobe com o modo local ligado
    Então o BFF deve recusar a subida
