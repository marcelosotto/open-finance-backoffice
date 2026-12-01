# language: pt
# Perfil: engenharia (vê e muda; ADR-011)
# Telas: T40, T41, T42, T53 (../../08-telas/configuracao.md) · Regras: RN31, RN35, RN36, RN38, RN40 · Fonte: S-01
# Spec 008 cadastros-do-simulador. Rascunho, à espera de aprovação.
Funcionalidade: Cadastros do Simulador
  Como quem configura a plataforma
  Quero criar e mudar bancos, perfis de dados e regras de cenário do Simulador na hora
  Para montar os testes da coleta sem implantação, com tudo auditado

  Contexto:
    Dado que o Simulador tem o banco "banco-lento" com o perfil "lento" e sem anomalias

  # T40, RN40: só o nome é obrigatório; o endereço sai do nome
  Cenário: Criar um banco simulado
    Quando "caio.teste" com o perfil "engenharia" cria o banco "Banco Novo" com o motivo "banco para teste novo"
    Então o item deve ser criado com a chave "simulador.instituicoes.banco-novo"
    E o Simulador deve receber o cadastro do banco com "x-sim-autor" igual a "caio.teste"
    E a auditoria deve registrar a criação de "simulador.instituicoes.banco-novo" com o motivo "banco para teste novo"

  # RN38: o BFF confere cedo
  Cenário: Banco sem nome
    Quando "caio.teste" com o perfil "engenharia" cria o banco "" com o motivo "banco para teste novo"
    Então a mudança deve ser recusada com 422 e "Confira os campos."
    E nada deve ser enviado ao Simulador

  # T40: o Simulador recusa nome que gere endereço repetido
  Cenário: Banco com nome repetido
    Quando "caio.teste" com o perfil "engenharia" cria o banco "Banco Lento" com o motivo "banco repetido de teste"
    Então a mudança deve ser recusada com 409 e "O Simulador não deixou: o item já existe ou está em uso."
    E a auditoria deve registrar a tentativa em "simulador.instituicoes" como "recusada_pelo_modulo"

  # T40: público, produtos e a seção "avançado"; vai ao Simulador só o que mudou
  Cenário: Editar público, produtos e capacidade
    Quando "caio.teste" com o perfil "engenharia" muda o "banco-lento" para o público "PF", os produtos "contas,cartoes" e a capacidade 500 com o motivo "ajuste do banco lento"
    Então a mudança deve valer na hora
    E o Simulador deve receber só o que mudou no "banco-lento"

  # T40: capacidade mínima 300
  Cenário: Capacidade abaixo do mínimo
    Quando "caio.teste" com o perfil "engenharia" muda o "banco-lento" para o público "PF", os produtos "contas" e a capacidade 200 com o motivo "ajuste do banco lento"
    Então a mudança deve ser recusada com 422 e "Confira os campos."
    E nada deve ser enviado ao Simulador

  # T40: banco com clientes não é apagado, só inativado; depois, Reativar
  Cenário: Inativar e reativar um banco
    Dado que o "banco-lento" tem clientes fictícios
    Quando "caio.teste" com o perfil "engenharia" inativa o "banco-lento" com o motivo "pausa no banco lento"
    Então o Simulador deve dizer que o banco foi "inativada"
    Quando "caio.teste" com o perfil "engenharia" reativa o "banco-lento" com o motivo "volta do banco lento"
    Então a mudança deve valer na hora
    E o "banco-lento" deve estar "ativa" no Simulador

  # T41
  Cenário: Criar um perfil de dados
    Quando "caio.teste" com o perfil "engenharia" cria o perfil de dados "poucas-transacoes" de 0 a 2 transações por dia com o motivo "perfil para teste leve"
    Então o item deve ser criado com a chave "simulador.massa-perfis.poucas-transacoes"
    E o Simulador deve ter o perfil de dados "poucas-transacoes"

  # T41, RN38: mínimo não maior que o máximo
  Cenário: Perfil de dados com mínimo maior que o máximo
    Quando "caio.teste" com o perfil "engenharia" cria o perfil de dados "invertido" de 5 a 2 transações por dia com o motivo "perfil para teste leve"
    Então a mudança deve ser recusada com 422 e "Confira os campos."
    E nada deve ser enviado ao Simulador

  # T41: os prontos não mudam; "Copiar" cria um parecido
  Cenário: Perfil pronto não muda
    Dado que o Simulador tem o perfil de dados "cliente-comum"
    Quando "caio.teste" com o perfil "engenharia" muda o perfil de dados "cliente-comum" para 0 a 9 transações por dia com o motivo "teste do perfil pronto"
    Então a mudança deve ser recusada com 422 e "O perfil pronto não muda."
    E nada deve ser enviado ao Simulador

  # T41
  Cenário: Mudar e apagar um perfil criado
    Dado que o Simulador tem o perfil de dados "meu-perfil"
    Quando "caio.teste" com o perfil "engenharia" muda o perfil de dados "meu-perfil" para 0 a 9 transações por dia com o motivo "mais transações no perfil"
    Então a mudança deve valer na hora
    Quando "caio.teste" com o perfil "engenharia" apaga o perfil de dados "meu-perfil" com o motivo "perfil não serve mais"
    Então a remoção deve valer na hora
    E o Simulador não deve ter o perfil de dados "meu-perfil"

  # T42: alcance, efeito e período
  Cenário: Criar uma regra de cenário
    Quando "caio.teste" com o perfil "engenharia" cria a regra "lento-nas-contas" de atraso de 3000 ms no "banco-lento" com o motivo "testar atraso nas contas"
    Então o item deve ser criado numa chave de "simulador.cenarios-regras"
    E o Simulador deve ter a regra "lento-nas-contas" ligada

  # T42, RN38: ao menos um filtro de alcance
  Cenário: Regra sem alcance
    Quando "caio.teste" com o perfil "engenharia" cria a regra "sem-alcance" de atraso de 3000 ms no "" com o motivo "testar atraso nas contas"
    Então a mudança deve ser recusada com 422 e "Confira os campos."
    E nada deve ser enviado ao Simulador

  # T42: o interruptor "Ligada" só liga ou desliga
  Cenário: Desligar e apagar uma regra
    Dado que o Simulador tem a regra "r-abc123" ligada
    Quando "caio.teste" com o perfil "engenharia" desliga a regra "r-abc123" com o motivo "pausa na regra de teste"
    Então a mudança deve valer na hora
    E o Simulador deve receber só o pedido de desligar a regra "r-abc123"
    Quando "caio.teste" com o perfil "engenharia" apaga a regra "r-abc123" com o motivo "regra não serve mais"
    Então a remoção deve valer na hora

  # RN31: a versão é o resumo do valor, calculado pelo BFF
  Cenário: Alguém mudou a regra antes
    Dado que o Simulador tem a regra "r-abc123" ligada
    E que "caio.teste" abriu a regra "r-abc123"
    E que a regra "r-abc123" mudou no Simulador
    Quando "caio.teste" desliga a regra lida com o motivo "pausa na regra de teste"
    Então a mudança deve ser recusada com 412 e "Alguém mudou este item antes de você. Recarregue para ver o valor atual."
    E nada deve ser enviado ao Simulador

  # RN35
  Cenário: Criar sem motivo
    Quando "caio.teste" com o perfil "engenharia" cria o banco "Banco Novo" sem motivo
    Então a mudança deve ser recusada com 422 e "Escreva o motivo da mudança"
    E nada deve ser enviado ao Simulador

  # Matriz: a Engenharia vê e muda; o Atendimento, não (ADR-011)
  Cenário: Engenharia vê as listas e o Atendimento não cria
    Dado que o Simulador tem o perfil de dados "cliente-comum"
    E que o Simulador tem o perfil de dados "meu-perfil"
    Quando "igor.teste" com o perfil "engenharia" abre os cenários do Simulador
    Então ele deve ver os endpoints do catálogo e os defeitos de dado
    Quando "igor.teste" com o perfil "engenharia" abre os perfis do Simulador
    Então ele deve ver a origem de cada perfil de dados
    Quando "bruna.teste" com o perfil "atendimento" cria o banco "Banco Novo" com o motivo "banco para teste novo"
    Então o pedido deve ser negado com 403
