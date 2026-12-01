# language: pt
# Perfil: engenharia (a Configuração foi unificada na Engenharia, ADR-011)
# Casos de uso: UC07, UC09 — ../casos-de-uso/README.md
# Regras (RNxx): ../regras-de-negocio.md
Funcionalidade: Configuração da plataforma
  Como engenheiro que cuida da configuração
  Quero ajustar a plataforma sem deploy
  Para que ela avise do jeito certo, com registro de tudo

  Contexto:
    Dado que Caio e Lívia entraram no portal com o perfil "engenharia"

  # RN32, RN36
  Cenário: Mudar a URL base de uma transmissora
    Dado a transmissora "Banco Alfa" na versão "v7"
    Quando Caio muda a URL base para "https://api.banco-alfa.example/open-banking" com o motivo "migração de endereço"
    Então a mudança deve valer na hora no Coletor
    E a auditoria deve registrar Caio, a hora, o antes, o depois e o motivo

  # RN32, RN35, Q06
  Cenário: Mudar a margem amarela vale na hora, sem segundo aprovador
    Quando Caio muda a margem amarela do SLA D+1 de 80% para 70% da folga com o motivo "SLA D+1 caindo perto do corte"
    Então o Validador PCM deve receber a mudança com "X-Usuario" de Caio e o "X-Motivo"
    E o BFF não deve enviar "X-Aprovador" nem "X-Proposta-Id"
    E a auditoria deve registrar Caio, a hora, o antes, o depois e o motivo

  # RN35
  Cenário: Mudança sem motivo
    Quando Caio tenta salvar a cota da coleta sem motivo
    Então ele deve ver "Escreva o motivo da mudança"
    E nada deve ser enviado ao Coletor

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
    E a auditoria deve registrar a tentativa como "recusada pelo módulo"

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

  # RN38
  Esquema do Cenário: Limites que o BFF confere antes de aplicar
    Quando Caio muda <mudanca>
    Então ele deve ver "<mensagem>"
    E nada deve ser enviado ao módulo

    Exemplos:
      | mudanca                                         | mensagem                                                  |
      | a meta interna do SLA D+1 para 94%               | A meta interna não pode ser mais frouxa que a oficial (95%) |
      | o amarelo do semáforo do MQD para 90%           | O amarelo do MQD não pode ficar abaixo de 95%             |
      | o teto da coleta para 80% e a parada total para 70% | O teto da coleta precisa ser menor que a parada pelo total |
      | a antecedência do alerta de D+1 para 0 hora     | A antecedência precisa ser maior que zero                 |

  # RN35
  Cenário: O módulo recusa
    Quando Caio muda os gatilhos do MQD e o Validador MQD responde que o valor é inválido
    Então Caio deve ver a mensagem do Validador MQD
    E a auditoria deve registrar a tentativa como "recusada pelo módulo"

  # RN31
  Cenário: Alguém mudou antes
    Dado que Caio abriu os filtros da biblioteca na versão "v2"
    E que Lívia mudou para a versão "v3"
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

  # RN40a, Q13
  Cenário: Criar um lote de massa no Simulador
    Quando Caio cria um lote de 200 clientes do perfil "pj-alcadas" no "banco-estavel" com o motivo "teste de alçada"
    Então o Simulador deve receber o lote
    E a auditoria deve registrar a operação com o motivo

  # RN40a, Q13
  Cenário: Criar consentimento de teste no Simulador
    Dado um cliente fictício do "banco-estavel"
    Quando Caio cria um consentimento com as permissões de contas para a receptora padrão
    Então ele deve ver o consentimento criado com o estado do Simulador

  # RN40a, Q13
  Cenário: Credenciais de teste da receptora aparecem uma vez
    Quando Caio cadastra a receptora "App de testes"
    Então ele deve ver o usuário e a senha de teste uma vez
    E a auditoria e os logs do BFF não devem ter a senha

  # PR07, RN03, ADR-011
  Cenário: O Atendimento não vê a configuração
    Quando Bruna, do Atendimento, tenta abrir a cota da coleta
    Então ela deve ver "Seu perfil não tem acesso a esta tela."
    E as respostas do BFF para Bruna não devem ter nenhum campo das classes "tecnico", "corpo" ou "configuracao"

  # RN02, ADR-011
  Cenário: O código antigo da Configuração não dá acesso
    Dado que Lívia entrou no portal só com o código antigo "configuracao"
    Quando ela abre a cota da coleta
    Então ela deve ver "Seu perfil não tem acesso a esta tela."

  # Q08 (sem efeito desde o ADR-011)
  Cenário: Painel do dia para calibrar meta
    Quando Caio abre a visão geral do PCM
    Então ele deve ver os indicadores do dia por endpoint

  # RN36
  Cenário: Auditoria
    Quando Lívia filtra a auditoria por "Validador PCM" na última semana
    Então ela deve ver cada mudança com quem mudou, quando, o antes, o depois e o motivo
