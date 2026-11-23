# language: pt
# Perfil: configuracao
# Casos de uso: UC07, UC08, UC09 — ../casos-de-uso/README.md
# Regras (RNxx): ../regras-de-negocio.md
Funcionalidade: Configuração da plataforma
  Como analista de configuração
  Quero ajustar a plataforma sem deploy
  Para que ela avise do jeito certo, com registro de tudo

  Contexto:
    Dado que Caio e Lívia entraram no portal com o perfil "configuracao"

  # RN32, RN36
  Cenário: Mudar a URL base de uma transmissora
    Dado a transmissora "Banco Alfa" na versão "v7"
    Quando Caio muda a URL base para "https://api.banco-alfa.example/open-banking" com o motivo "migração de endereço"
    Então a mudança deve valer na hora no Coletor
    E a auditoria deve registrar Caio, a hora, o antes, o depois e o motivo

  # RN32, C-08
  Cenário: Tirar uma transmissora da coleta
    Dado a transmissora "Banco Beta" ativa
    Quando Caio inativa o "Banco Beta" com o motivo "banco saiu do ecossistema"
    Então o Coletor deve receber "ativa" igual a falso
    E a transmissora não deve ser apagada

  # RN35, C-08
  Cenário: Referência de certificado inexistente
    Quando Caio informa a referência "cofre://open-finance/coleta/banco-inexistente"
    Então o Coletor deve recusar
    E Caio deve ver a mensagem do Coletor

  # RN32, M-12
  Cenário: Retenção do MQD só leitura
    Quando Caio abre a retenção do Validador MQD
    Então ele deve ver os prazos atuais
    E não deve ver o botão "Salvar"

  # RN32, P-09
  Cenário: Regras do PCM viram uma versão nova
    Quando Caio muda a tolerância do pareamento com o motivo "release nova da PCM oficial"
    Então o Validador PCM deve criar uma versão nova das regras
    E a versão anterior deve continuar consultável

  # RN37
  Cenário: Certificado só por referência ao cofre
    Quando Caio cola no campo do certificado um texto que começa com "-----BEGIN CERTIFICATE-----"
    Então ele deve ver "Informe só a referência do cofre"
    E nada deve ser enviado ao Coletor

  # RN32, RN33
  Cenário: Mudar a margem amarela pede segundo aprovador
    Quando Caio muda a margem amarela do SLA D+1 de 80% para 70% da folga
    Então a mudança deve ficar pendente de aprovação
    E o Validador PCM não deve ser chamado

  # RN33, RN35
  Cenário: Lívia aprova
    Dado a proposta de Caio para a margem amarela, pendente
    Quando Lívia aprova
    Então o BFF deve aplicar no Validador PCM com Caio como autor e Lívia como aprovadora
    E a auditoria deve registrar os dois, o antes e o depois

  # RN33
  Cenário: Ninguém aprova a própria proposta
    Dado a proposta de Caio para a cota da coleta, pendente
    Quando Caio tenta aprovar
    Então ele deve ver "Outra pessoa precisa aprovar"

  # RN34
  Cenário: Proposta desatualizada
    Dado a proposta de Caio para a antecedência dos alertas, feita sobre a versão "v3"
    E que o item foi para a versão "v4" depois disso
    Quando Lívia aprova
    Então a proposta deve ficar "desatualizada"
    E nada deve mudar no Validador PCM

  # RN33
  Cenário: Proposta vencida
    Dado uma proposta pendente há 7 dias
    Quando o prazo termina
    Então a proposta deve ficar "vencida" e não pode mais ser aprovada

  # RN38
  Esquema do Cenário: Limites que o BFF confere antes de propor
    Quando Caio propõe <mudanca>
    Então ele deve ver "<mensagem>"

    Exemplos:
      | mudanca                                         | mensagem                                                  |
      | a meta interna do SLA D+1 em 94%                 | A meta interna não pode ser mais frouxa que a oficial (95%) |
      | o amarelo do semáforo do MQD em 90%             | O amarelo do MQD não pode ficar abaixo de 95%             |
      | o teto da coleta em 80% e a parada total em 70% | O teto da coleta precisa ser menor que a parada pelo total |
      | a antecedência do alerta de D+1 em 0 hora       | A antecedência precisa ser maior que zero                 |

  # RN35
  Cenário: O módulo recusa
    Dado a proposta aprovada de Caio para os gatilhos do MQD
    Quando o Validador MQD responde que o valor é inválido
    Então a proposta deve ficar "recusada pelo módulo" com a mensagem dele

  # RN31
  Cenário: Alguém mudou antes
    Dado que Caio abriu os filtros da biblioteca na versão "v2"
    E que outra pessoa mudou para a versão "v3"
    Quando Caio salva a mudança dele
    Então ele deve ver "Alguém mudou este item antes de você. Recarregue para ver o valor atual."

  # RN39
  Cenário: Destino do vermelho
    Quando Caio escolhe para o vermelho do Validador PCM o serviço "plataforma-open-finance" da ferramenta de incidentes e a cópia para conformidade
    Então a mudança deve valer no Validador PCM
    E o informativo deve continuar só no painel

  # C-07, Q11
  Cenário: Filtro da biblioteca vale em até 30 segundos
    Quando Caio muda o filtro do MQD da biblioteca
    Então a tela deve dizer "vale na biblioteca em até 30 segundos"

  # RN40
  Cenário: Mudar um banco do Simulador
    Quando Caio muda o perfil do banco simulado "banco-lento" para "instavel"
    Então o Simulador deve receber a mudança com "x-sim-autor" igual ao usuário de Caio

  # PR07, RN03
  Cenário: Configuração não vê cliente
    Quando Caio tenta abrir a busca do Atendimento
    Então ele deve ver "Seu perfil não tem acesso a esta tela."
    E as respostas do BFF para Caio não devem ter nenhum campo das classes "cliente", "tecnico" ou "corpo"

  # RN52
  Cenário: Painel agregado para calibrar meta
    Quando Caio abre a visão geral do PCM
    Então ele deve ver os indicadores do dia por endpoint
    E não deve ver nenhum "fapiInteractionId"

  # RN36
  Cenário: Auditoria
    Quando Lívia filtra a auditoria por "Validador PCM" na última semana
    Então ela deve ver cada mudança com quem propôs, quem aprovou, quando, o antes e o depois
