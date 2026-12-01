# language: pt
# Perfil: engenharia (vê e muda; ADR-011)
# Telas: T43, T44, T45, T53 (../../08-telas/configuracao.md) · Regras: RN35, RN36, RN40, RN40a, PR05 · Fontes: S-01, S-07, S-08
# Spec 007 massa-consentimentos-receptoras. Rascunho, à espera de aprovação.
Funcionalidade: Massa, consentimentos e receptoras do Simulador
  Como quem configura a plataforma
  Quero criar e mudar a massa fictícia, os consentimentos de teste e as receptoras do Simulador
  Para montar os cenários de teste sem mexer no código do Simulador

  # RN40, RN36
  Cenário: Criar um lote de massa
    Quando "caio.teste" cria um lote de 50 clientes com o motivo "massa para o teste de carga"
    Então o Simulador deve receber o lote com "x-sim-autor" igual a "caio.teste"
    E a resposta deve trazer o lote do Simulador
    E a auditoria deve registrar "simulador.massa.lotes" como "aplicada" com o motivo "massa para o teste de carga"

  # RN35
  Cenário: Lote sem motivo
    Quando "caio.teste" cria um lote de 50 clientes sem motivo
    Então o pedido ao Simulador deve ser recusado com 422 e "Escreva o motivo da mudança"
    E nada deve ser escrito no Simulador

  # PR05, S-07: o documento fictício vai no corpo; só o adaptador o põe no caminho
  Cenário: Consultar um cliente fictício pelo documento
    Quando "igor.teste" com o perfil "engenharia" consulta o cliente fictício "95000000080"
    Então o Simulador deve receber o pedido em "/admin/massa/clientes/95000000080"
    E a resposta deve trazer os consentimentos do cliente

  # T43: a lista de clientes filtra por lote, sozinho ou junto com o banco
  Cenário: Listar os clientes de um lote num banco
    Quando "igor.teste" com o perfil "engenharia" lista os clientes do lote "lote-0" no banco "banco-alfa"
    Então o Simulador deve receber a consulta "/admin/massa/clientes?banco=banco-alfa&lote=lote-0&inicio=0&quantidade=50"

  # S-08: as credenciais de teste só na resposta da criação
  Cenário: Cadastrar uma receptora
    Quando "caio.teste" cadastra a receptora "App de testes" com o motivo "app novo de homologação"
    Então a resposta deve trazer o usuário e a senha de teste, sem cache
    E a auditoria não deve guardar o usuário nem a senha
    Quando "igor.teste" com o perfil "engenharia" lista as receptoras
    Então a lista não deve trazer usuário nem senha

  # RN40: a mensagem do Simulador aparece na tela
  Cenário: O Simulador recusa um consentimento
    Dado que o Simulador recusa consentimentos com "COMBINACAO_PERMISSOES_INCORRETA"
    Quando "caio.teste" cria um consentimento com o motivo "teste de permissões erradas"
    Então o pedido ao Simulador deve ser recusado com 422 e "O Simulador recusou o pedido."
    E a resposta deve trazer "COMBINACAO_PERMISSOES_INCORRETA"
    E a auditoria deve registrar "simulador.consentimentos" como "recusada_pelo_modulo" com o motivo "teste de permissões erradas"

  # T44
  Cenário: Revogar um consentimento
    Quando "caio.teste" revoga o consentimento "urn:hml:c1" pelo banco com o motivo "suspeita de fraude no teste"
    Então o Simulador deve receber a revogação de "urn:hml:c1" com o motivo "fraude"
    E a auditoria deve registrar "simulador.consentimentos.urn:hml:c1" como "aplicada" com o motivo "suspeita de fraude no teste"

  # T43: a prévia da limpeza não muda nada
  Cenário: Ver o que a limpeza vai apagar
    Quando "caio.teste" pede a prévia da limpeza do lote "lote-0"
    Então o Simulador deve receber a limpeza sem confirmar
    E a auditoria não deve ter registro

  # Matriz: a Engenharia vê e muda; o Atendimento, não (ADR-011)
  Cenário: Engenharia vê a massa e o Atendimento não cria lote
    Quando "igor.teste" com o perfil "engenharia" abre a massa do Simulador
    Então ele deve ver o resumo da massa
    Quando "bruna.teste" com o perfil "atendimento" cria um lote de 50 clientes com o motivo "massa para o teste de carga"
    Então o pedido ao Simulador deve ser recusado com 403 e "Seu perfil não tem acesso a esta tela."

  Cenário: Simulador fora do ar
    Dado que o Simulador está fora do ar
    Quando "caio.teste" cria um lote de 50 clientes com o motivo "massa para o teste de carga"
    Então o pedido ao Simulador deve ser recusado com 503
