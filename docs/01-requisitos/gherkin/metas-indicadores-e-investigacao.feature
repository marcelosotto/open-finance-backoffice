# language: pt
# Perfil: engenharia
# Telas: T20, T23 e T25 (../../08-telas/menus-dos-modulos.md) · Regras: RN42, RN61, RN36 · Fonte: P-03, P-04 e P-09 do Validador PCM (spec 011 dele)
# Spec 016 metas-indicadores-e-investigacao. Os indicadores do dia com o nome do banco, a investigação de uma chamada com
# o PCM e o MQD juntos, e as metas internas do PCM como item de configuração.
Funcionalidade: Metas, indicadores e investigação no BFF
  Como engenheira de plantão
  Quero ver os indicadores com cor, investigar uma chamada e ajustar as metas internas
  Para agir antes que a PCM oficial aponte o problema

  # T20, P-04
  Cenário: Indicadores do dia pelo nome do banco
    Dado que o Validador PCM tem o indicador "disponibilidade_diaria" da transmissora "5a17c312-66de-4249-a161-e8939fa6b129" com valor "0.97" e cor "amarelo"
    E que a transmissora "5a17c312-66de-4249-a161-e8939fa6b129" está cadastrada no Coletor como "Banco Alfa"
    Quando Igor abre os indicadores do dia "2026-12-03"
    Então o Validador PCM deve receber "/api/v1/indicadores?dia=2026-12-03"
    E ele deve ver o indicador "disponibilidade_diaria" do "Banco Alfa" em "amarelo"

  # T23, RN42
  Cenário: Investigar uma chamada com o PCM e o MQD
    Dado que o Validador PCM mediu a chamada "6f1c2d3e-0000-4000-8000-000000000001" com o erro "TIMEOUT_UPSTREAM" e uma ocorrência da "VAL-65"
    E que o Validador MQD validou a chamada "6f1c2d3e-0000-4000-8000-000000000001" como "invalid"
    Quando Igor investiga a chamada "6f1c2d3e-0000-4000-8000-000000000001"
    Então ele deve ver a medição com o erro "TIMEOUT_UPSTREAM" e o consentimento
    E ele deve ver a ocorrência da "VAL-65" e o resultado "invalid" do MQD
    E o item do lote deve vir vazio

  # T23
  Cenário: Chamada que nenhum módulo conhece
    Dado que o Validador PCM não conhece a chamada "6f1c2d3e-0000-4000-8000-000000000009"
    Quando Igor investiga a chamada "6f1c2d3e-0000-4000-8000-000000000009"
    Então ele deve receber 404

  # T25, RN61, RN36
  Cenário: Mudar a meta interna com motivo e versão
    Dado que o Validador PCM tem as metas na versão "v1"
    Quando Igor muda a meta interna de "disponibilidade_diaria" para "0.99" na versão "v1" com o motivo "subir a régua do plantão"
    Então o Validador PCM deve receber as metas com o If-Match "v1" e o motivo
    E a auditoria deve registrar a mudança de "pcm.metas"

  # T25, RN61
  Cenário: Meta interna mais frouxa que a oficial
    Dado que o Validador PCM tem as metas na versão "v1"
    E que o Validador PCM recusa a meta de "disponibilidade_diaria" por ser mais frouxa que a oficial
    Quando Igor muda a meta interna de "disponibilidade_diaria" para "0.90" na versão "v1" com o motivo "teste de meta frouxa"
    Então ele deve receber 422
    E o erro deve apontar o campo "valor.itens.disponibilidade_diaria"

  # T25, RN35
  Cenário: Mudar a meta sem motivo
    Quando Igor muda a meta interna de "disponibilidade_diaria" para "0.99" na versão "v1" com o motivo ""
    Então ele deve receber 422
    E nada deve chegar ao Validador PCM
