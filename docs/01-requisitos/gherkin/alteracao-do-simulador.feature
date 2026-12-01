# language: pt
# Perfil: engenharia (vê e muda; ADR-011)
# Telas: T40, T42, T53 (../../08-telas/configuracao.md) · Regras: RN31, RN35, RN36, RN40, PR08
# Spec 004 alteracao-do-simulador. Rascunho, à espera de aprovação.
Funcionalidade: Mudar um banco do Simulador
  Como quem configura a plataforma
  Quero mudar o comportamento de um banco simulado na hora
  Para ver a coleta reagir, com tudo auditado

  Contexto:
    Dado que o Simulador tem o banco "banco-lento" com o perfil "lento" e sem anomalias

  # RN40, configuracao.feature
  Cenário: Mudar o perfil de um banco simulado
    Quando "caio.teste" com o perfil "engenharia" muda o perfil do "banco-lento" para "instavel" com o motivo "teste de instabilidade"
    Então a mudança deve valer na hora
    E o Simulador deve receber a mudança com "x-sim-autor" igual a "caio.teste"
    E a auditoria deve registrar "caio.teste", a hora, o antes, o depois e o motivo "teste de instabilidade"

  # RN40: o Simulador aplica JSON Merge Patch; voltar ao perfil de antes tira o que o outro perfil tinha a mais
  Cenário: Mudar e voltar ao perfil de antes
    Quando "caio.teste" com o perfil "engenharia" muda o perfil do "banco-lento" para "instavel" com o motivo "teste de instabilidade"
    E "caio.teste" com o perfil "engenharia" muda o perfil do "banco-lento" para "lento" com o motivo "volta ao perfil de antes"
    E "caio.teste" com o perfil "engenharia" abre o "banco-lento"
    Então ele deve ver o perfil "lento"

  # RN40
  Cenário: Ligar uma anomalia
    Quando "caio.teste" com o perfil "engenharia" liga a anomalia "revogado-com-403" no "banco-lento" com o motivo "testar consentimento revogado"
    Então a mudança deve valer na hora
    E o Simulador deve receber só o pedido de ligar "revogado-com-403"

  # RN35
  Cenário: Mudança sem motivo
    Quando "caio.teste" com o perfil "engenharia" muda o perfil do "banco-lento" para "instavel" sem motivo
    Então a mudança deve ser recusada com 422 e "Escreva o motivo da mudança"
    E nada deve ser enviado ao Simulador

  # RN31
  Cenário: Alguém mudou antes
    Dado que "caio.teste" abriu o "banco-lento"
    E que "livia.teste" mudou o perfil do "banco-lento" para "estavel" com o motivo "voltar ao normal agora"
    Quando "caio.teste" salva o perfil "instavel" com o motivo "teste de instabilidade"
    Então a mudança deve ser recusada com 412 e "Alguém mudou este item antes de você. Recarregue para ver o valor atual."

  # RN38: o BFF confere cedo, quem decide é o módulo
  Cenário: Perfil que o Simulador não tem
    Quando "caio.teste" com o perfil "engenharia" muda o perfil do "banco-lento" para "perfil-que-nao-existe" com o motivo "teste de perfil errado"
    Então a mudança deve ser recusada com 422 e "Escolha um perfil de comportamento do Simulador."
    E nada deve ser enviado ao Simulador

  # RN35
  Cenário: O Simulador recusa
    Dado que o Simulador recusa mudanças no "banco-lento"
    Quando "caio.teste" com o perfil "engenharia" muda o perfil do "banco-lento" para "instavel" com o motivo "teste com banco inativo"
    Então a mudança deve ser recusada com 422 e "O Simulador recusou a mudança."
    E a auditoria deve registrar a tentativa como "recusada_pelo_modulo"

  # Matriz: a Engenharia vê e muda o Simulador; o Atendimento, não (ADR-011)
  Cenário: Engenharia vê e o Atendimento não muda
    Quando "igor.teste" com o perfil "engenharia" abre o "banco-lento"
    Então ele deve ver o perfil "lento"
    Quando "bruna.teste" com o perfil "atendimento" muda o perfil do "banco-lento" para "instavel" com o motivo "teste de instabilidade"
    Então a mudança deve ser recusada com 403 e "Seu perfil não tem acesso a esta tela."
