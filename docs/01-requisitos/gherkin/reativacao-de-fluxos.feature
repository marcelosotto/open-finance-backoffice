# language: pt
# Perfil: engenharia
# Telas: T31, T53 · Regras: RN47, Q07 · Fonte: C-06
# Spec 006 reativacao-de-fluxos. Recorta de engenharia.feature os cenários da reativação. Rascunho, à espera de aprovação.
Funcionalidade: Reativar fluxos do Coletor
  Como engenheira de plantão
  Quero reativar fluxos em quarentena ou bloqueados, com motivo
  Para a coleta voltar depois que o banco corrigiu o problema, com tudo auditado

  Contexto:
    Dado um fluxo "f-alfa-1" do Banco Alfa em quarentena
    E um fluxo "f-alfa-2" do Banco Alfa já ativo

  # RN47
  Cenário: Reativar fluxo do Coletor
    Quando Igor reativa o fluxo "f-alfa-1" com o motivo "banco confirmou a correção"
    Então o Coletor deve receber a reativação com o usuário de Igor e o motivo
    E ele deve ver "reativado" em "f-alfa-1"
    E a auditoria deve registrar a reativação com o tipo "operacao"

  # RN47, C-06
  Cenário: Reativação em lote com resultado por fluxo
    Quando Igor reativa os fluxos "f-alfa-1", "f-alfa-2" e "f-inexistente" com o motivo "banco confirmou a correção"
    Então ele deve ver "reativado" em "f-alfa-1"
    E ele deve ver "nao_estava_parado" em "f-alfa-2"
    E ele deve ver "nao_encontrado" em "f-inexistente"

  # RN35
  Cenário: Reativação sem motivo
    Quando Igor reativa o fluxo "f-alfa-1" sem motivo
    Então a reativação deve ser recusada com 422 e "Escreva o motivo da mudança"
    E nada deve ir ao Coletor

  # Q07: a reativação é ação de operação, da Engenharia
  Cenário: Configuração não reativa
    Quando Caio, da Configuração, reativa o fluxo "f-alfa-1" com o motivo "banco confirmou a correção"
    Então a reativação deve ser recusada com 403 e "Seu perfil não tem acesso a esta tela."
    E nada deve ir ao Coletor

  # C-08: o Coletor manda o organisationId; a tela mostra o nome cadastrado
  Cenário: Fluxos com o nome da transmissora
    Dado que a transmissora dos fluxos está cadastrada no Coletor como "Banco Alfa"
    Quando Igor lista os fluxos em quarentena
    Então ele deve ver o fluxo "f-alfa-1" da transmissora "Banco Alfa"

  Cenário: Coletor fora do ar
    Dado que o Coletor não responde à reativação
    Quando Igor reativa o fluxo "f-alfa-1" com o motivo "banco confirmou a correção"
    Então a reativação deve ser recusada com 503
