# language: pt
# Perfil: engenharia
# Tela: T27 (../../08-telas/menus-dos-modulos.md#t27) · Matriz: ../matriz-de-permissoes.md · Fonte: P-11 do Validador PCM
# Spec 014 desempenho-das-transmissoras. O desempenho das transmissoras pela regra oficial da PCM, pelo BFF, contra a API
# P-11 do Validador PCM (spec 002 dele).
Funcionalidade: Desempenho das transmissoras no BFF
  Como SRE ou engenheira de plantão
  Quero ver, por banco e endpoint, a disponibilidade e o tempo de resposta pela regra oficial
  Para saber antes da PCM oficial quem está fora do SLA e descer até as chamadas que causam o número

  # T27, UI10 do PCM
  Cenário: Bancos do mês pelo nome
    Dado que o Validador PCM tem a transmissora "5a17c312-66de-4249-a161-e8939fa6b129" com 3 endpoints não conformes em "2026-12"
    E que a transmissora "5a17c312-66de-4249-a161-e8939fa6b129" está cadastrada no Coletor como "Banco Alfa"
    Quando Igor abre o desempenho das transmissoras de "2026-12"
    Então ele deve ver o "Banco Alfa" com 3 endpoints não conformes
    E o desempenho deve vir pela medição da instituição

  # T27, UI12 do PCM
  Cenário: O zoom repassa os filtros ao PCM, com o endpoint desconhecido vazio
    Dado que o Validador PCM tem os dias de um endpoint
    Quando Igor abre os dias do endpoint "" "GET" "v2" do banco "5a17c312-66de-4249-a161-e8939fa6b129" em "2026-12"
    Então o Validador PCM deve receber "/api/v1/desempenho/dias?mes=2026-12&transmissora=5a17c312-66de-4249-a161-e8939fa6b129&endpoint=&metodo=GET&versao=v2"

  # T27
  Cenário: Filtro inválido volta com o campo
    Dado que o Validador PCM recusa o mês
    Quando Igor abre o desempenho das transmissoras de "12-2026"
    Então ele deve receber 422
    E o erro deve apontar o campo "mes"

  # T27, RN14
  Cenário: Validador PCM fora do ar
    Quando Igor abre o desempenho das transmissoras de "2026-12"
    Então ele deve receber 503

  # T27, matriz
  Cenário: O Atendimento não vê o desempenho
    Dado que o Validador PCM tem a transmissora "5a17c312-66de-4249-a161-e8939fa6b129" com 3 endpoints não conformes em "2026-12"
    Quando Bruna, do Atendimento, abre o desempenho das transmissoras de "2026-12"
    Então ela deve receber 403
