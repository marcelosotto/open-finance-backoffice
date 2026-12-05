# language: pt
# Perfil: engenharia
# Tela: T22 (../../08-telas/menus-dos-modulos.md#t22) · Regras: RN47 · Fonte: P-06 do Validador PCM (spec 003 dele)
# Spec 015 ocorrencias-do-pcm. As ocorrências do Validador PCM pelo BFF: lista com o nome do banco, detalhe com o ETag e
# a mudança de estado com motivo e If-Match, registrada na auditoria.
Funcionalidade: Ocorrências do PCM no BFF
  Como engenheira de plantão
  Quero ver e tratar as ocorrências que o Validador PCM abriu
  Para dar dono e destino a cada problema antes da PCM oficial

  # T22, P-06
  Cenário: Lista pelo nome do banco
    Dado que o Validador PCM tem a ocorrência "11111111-0000-4000-8000-000000000001" da "VAL-65" com a transmissora "5a17c312-66de-4249-a161-e8939fa6b129"
    E que a transmissora "5a17c312-66de-4249-a161-e8939fa6b129" está cadastrada no Coletor como "Banco Alfa"
    Quando Igor abre as ocorrências críticas
    Então o Validador PCM deve receber "/api/v1/ocorrencias?severidade=critica"
    E ele deve ver a ocorrência "11111111-0000-4000-8000-000000000001" do "Banco Alfa"

  # T22, RN47, RN31
  Cenário: Mudar o estado com motivo e versão
    Dado que o Validador PCM aceita a mudança da ocorrência "11111111-0000-4000-8000-000000000001" para "EM_TRATAMENTO" na versão "v2"
    Quando Igor muda a ocorrência "11111111-0000-4000-8000-000000000001" para "EM_TRATAMENTO" na versão "v1" com o motivo "assumi o caso com o fornecedor"
    Então o Validador PCM deve receber a mudança com o If-Match "v1" e o motivo
    E ele deve receber a versão "v2"
    E a auditoria deve registrar a mudança de estado com o tipo "operacao"

  # T22, RN35
  Cenário: Mudar o estado sem motivo
    Quando Igor muda a ocorrência "11111111-0000-4000-8000-000000000001" para "ACEITA" na versão "v1" com o motivo ""
    Então ele deve receber 422
    E nada deve chegar ao Validador PCM

  # T22, RN72 do PCM
  Cenário: Mudança fora da máquina de estados
    Dado que o Validador PCM recusa a mudança da ocorrência "11111111-0000-4000-8000-000000000001" por estar fora da máquina de estados
    Quando Igor muda a ocorrência "11111111-0000-4000-8000-000000000001" para "RESOLVIDA" na versão "v1" com o motivo "resolvido pelo fornecedor"
    Então ele deve receber 409
