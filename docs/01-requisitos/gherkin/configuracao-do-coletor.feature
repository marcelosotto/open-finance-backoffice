# language: pt
# Perfil: configuracao (muda); engenharia (vê)
# Telas: T32, T33, T53 (../../08-telas/configuracao.md) · Regras: RN31, RN32, RN35, RN36, RN38 · Fontes: C-07, C-08
# Spec 005 configuracao-do-coletor. Rascunho, à espera de aprovação.
Funcionalidade: Configuração do Coletor
  Como quem configura a plataforma
  Quero mudar a configuração do Coletor e as transmissoras da coleta na hora
  Para ajustar a coleta sem implantação, com tudo auditado

  Contexto:
    Dado que o Coletor tem a cota com teto de 20% e parada de 70%
    E que o Coletor tem a transmissora "Banco Alfa" ativa

  # C-07, RN31: a versão é a do Coletor
  Cenário: Ler a cota da coleta
    Quando "igor.teste" com o perfil "engenharia" abre o item "coletor.cota"
    Então ele deve ver o teto de 20% com a versão do Coletor

  # RN35, RN36
  Cenário: Mudar a cota da coleta
    Quando "caio.teste" com o perfil "configuracao" muda o teto da cota para 25% com o motivo "mais folga para a coleta"
    Então a mudança deve valer na hora
    E o Coletor deve receber a mudança com a versão lida, "caio.teste" e o motivo
    E a auditoria deve registrar a mudança de "coletor.cota" com o motivo "mais folga para a coleta"
    E o item "coletor.cota" deve mostrar a última mudança de "caio.teste"

  # RN38: o BFF confere cedo; quem decide é o Coletor
  Cenário: Teto maior que a parada
    Quando "caio.teste" com o perfil "configuracao" muda o teto da cota para 80% com o motivo "teste de limite da tela"
    Então a mudança deve ser recusada com 422 e "Confira os valores."
    E nada deve ser enviado ao Coletor

  # RN35
  Cenário: Mudança da cota sem motivo
    Quando "caio.teste" com o perfil "configuracao" muda o teto da cota para 25% sem motivo
    Então a mudança deve ser recusada com 422 e "Escreva o motivo da mudança"
    E nada deve ser enviado ao Coletor

  # RN31
  Cenário: Alguém mudou a cota antes
    Dado que alguém mudou a cota no Coletor depois da leitura
    Quando "caio.teste" salva o teto de 25% com a versão lida e o motivo "mais folga para a coleta"
    Então a mudança deve ser recusada com 412 e "Alguém mudou este item antes de você. Recarregue para ver o valor atual."

  # RN35: a mensagem do Coletor aparece na tela
  Cenário: O Coletor recusa
    Dado que o Coletor recusa a cota com "o teto da coleta não pode passar da parada pelo total"
    Quando "caio.teste" com o perfil "configuracao" muda o teto da cota para 25% com o motivo "mais folga para a coleta"
    Então a mudança deve ser recusada com 422 e "O Coletor recusou a mudança."
    E a resposta deve trazer a mensagem do Coletor
    E a auditoria deve registrar a tentativa em "coletor.cota" como "recusada_pelo_modulo"

  # C-08, T33
  Cenário: Cadastrar uma transmissora
    Quando "caio.teste" com o perfil "configuracao" cadastra a transmissora "Banco Novo" com o motivo "nova instituição na coleta"
    Então a transmissora deve ser criada
    E o Coletor deve ter a transmissora "Banco Novo" ativa

  Cenário: Transmissora repetida
    Quando "caio.teste" com o perfil "configuracao" cadastra de novo a transmissora "Banco Alfa" com o motivo "cadastro repetido de teste"
    Então a mudança deve ser recusada com 409 e "Já existe uma transmissora com esse organisationId."

  # C-08: não há remoção; ativa = false tira da coleta
  Cenário: Inativar uma transmissora
    Quando "caio.teste" com o perfil "configuracao" inativa a transmissora "Banco Alfa" com o motivo "instituição fora do ar"
    Então a mudança deve valer na hora
    E o Coletor deve ter a transmissora "Banco Alfa" inativa

  Cenário: Uma transmissora não é apagada
    Quando "caio.teste" com o perfil "configuracao" apaga a transmissora "Banco Alfa" com o motivo "teste de remoção"
    Então a mudança deve ser recusada com 422 e "Uma transmissora não é apagada. Use Inativar."

  # RN32, T32, T33
  Cenário: Engenharia vê os itens do Coletor, mas não muda
    Quando "igor.teste" com o perfil "engenharia" lista os itens do Coletor
    Então ele deve ver as seis seções e a transmissora "Banco Alfa"
    Quando "igor.teste" com o perfil "engenharia" muda o teto da cota para 25% com o motivo "mais folga para a coleta"
    Então a mudança deve ser recusada com 403 e "Seu perfil não tem acesso a esta tela."
