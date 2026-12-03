# language: pt
# Engenharia
# Spec 013 zoom-dos-erros-da-coleta. Os erros da coleta pelo BFF, contra a API de operação 0.7.0 do Coletor (spec 011 dele).
# Telas: T30, com o zoom dos erros dentro dela, e T34 (../../08-telas/menus-dos-modulos.md#t30-erros) · Matriz: ../matriz-de-permissoes.md
Funcionalidade: Zoom dos erros da coleta
  Como Engenharia
  Quero ver quais coletas deram erro, onde, com qual código e desde quando
  Para achar o problema que a saúde do Coletor só mostra como "com erro"

  Contexto:
    Dado que o Banco Beta está cadastrado no Coletor

  # T30
  Cenário: O resumo dos erros com o nome cadastrado
    Dado que o Coletor tem 3663 coletas com o código "500" no Banco Beta na última hora
    Quando Igor abre os erros da coleta do Banco Beta nas últimas 6 horas
    Então o Coletor deve receber "transmissora=b2b2b2b2-0000-4000-8000-000000000002, horas=6" em "/api/v1/erros"
    E o erro "500" deve vir do "Banco Beta" com o organisationId, 3663 ocorrências e o endpoint
    E os totais dos erros devem ser 13890 coletas e 3663 com falha
    E o erro não deve trazer campo fora do contrato

  # T30
  Cenário: Os erros sem filtro vão ao Coletor sem consulta
    Dado que o Coletor tem 3663 coletas com o código "500" no Banco Beta na última hora
    Quando Igor abre os erros da coleta
    Então o Coletor deve receber o pedido "/api/v1/erros" sem consulta

  # T30, PR12, ADR-012 do Coletor
  Cenário: Com a base de transações do Coletor desligada, os erros não estão disponíveis
    Quando Igor abre os erros da coleta
    Então a resposta deve ser 503 com "Os erros da coleta não estão disponíveis neste ambiente."

  # T30
  Cenário: A evolução repassa os filtros ao Coletor
    Dado que o Coletor tem a evolução de um erro desde 3 horas atrás
    Quando Igor abre a evolução pela consulta "transmissora=b2b2b2b2-0000-4000-8000-000000000002&familia=contas&fluxo=transacoes&endpoint=/accounts/v2/accounts/{accountId}/transactions&desfecho=falha_transitoria&codigo=500&horas=24"
    Então o Coletor deve receber "transmissora=b2b2b2b2-0000-4000-8000-000000000002, familia=contas, fluxo=transacoes, endpoint=/accounts/v2/accounts/{accountId}/transactions, desfecho=falha_transitoria, codigo=500, horas=24" em "/api/v1/erros/evolucao"
    E a evolução deve trazer as horas com o começo do problema 3 horas atrás

  # T30
  Esquema do Cenário: Janela dos erros fora de 1 a 48 horas
    Quando Igor abre "<rota>" pela consulta "horas=<horas>"
    Então a resposta da coleta deve ser 422
    E o campo com erro deve ser "horas"
    E nada deve chegar ao Coletor em "<caminho>"

    Exemplos:
      | rota                       | horas | caminho                |
      | /v1/coletor/erros          | 0     | /api/v1/erros          |
      | /v1/coletor/erros          | 49    | /api/v1/erros          |
      | /v1/coletor/erros/evolucao | seis  | /api/v1/erros/evolucao |

  # T30, T34
  Cenário: A lista dos fluxos repassa os filtros novos ao Coletor
    Quando "igor.teste" com o perfil "engenharia" lista os fluxos pela consulta "transmissora=b2b2b2b2-0000-4000-8000-000000000002&fluxo=transacoes&desfecho=falha_transitoria&codigo=500&comFalha=true&ordem=ultimaFalha"
    Então o Coletor deve receber "transmissora=b2b2b2b2-0000-4000-8000-000000000002, fluxo=transacoes, desfecho=falha_transitoria, codigo=500, comFalha=true, ordem=ultimaFalha"

  # T30, T34
  Cenário: Só os fluxos com falha, com os campos novos
    Dado que o Banco Beta tem um fluxo com falha "500" e um fluxo com sucesso
    Quando "igor.teste" com o perfil "engenharia" lista os fluxos pela consulta "comFalha=true"
    Então só o fluxo com falha deve vir, com o correlationId, a hora da falha e 3 falhas para a quarentena

  # T34
  Cenário: Filtro de falha que não é booleano
    Quando "igor.teste" com o perfil "engenharia" lista os fluxos pela consulta "comFalha=sim"
    Então a resposta da coleta deve ser 422
    E o campo com erro deve ser "comFalha"

  # T30, nível 4 do zoom
  Cenário: A última falha do fluxo com a chamada
    Dado que o fluxo "f-beta-500" do Banco Beta falhou com 500 na chamada ao endpoint de transações
    Quando Igor abre a última falha do fluxo "f-beta-500"
    Então o Coletor deve receber "id=f-beta-500" em "/api/v1/fluxos/falha"
    E a última falha deve vir do "Banco Beta" com o organisationId, o status 500, a URL e o envelope de erro

  # T30, nível 4 do zoom
  Cenário: Fluxo que o Coletor não conhece
    Quando Igor abre a última falha do fluxo "f-nao-existe"
    Então a resposta da coleta deve ser 404

  # T30, nível 4 do zoom
  Cenário: A última falha sem o fluxo
    Quando Igor abre "/v1/coletor/fluxos/falha" pela consulta ""
    Então a resposta da coleta deve ser 400
    E o campo com erro deve ser "fluxoId"

  # T30, RN03
  Esquema do Cenário: O Atendimento não vê o zoom dos erros
    Quando Bruna, do Atendimento, abre "<rota>"
    Então a resposta da coleta deve ser 403

    Exemplos:
      | rota                                |
      | /v1/coletor/erros                   |
      | /v1/coletor/erros/evolucao          |
      | /v1/coletor/fluxos/falha?fluxoId=f1 |

  # T30, RN04, RN50: o zoom fica dentro da Saúde, sem tela própria (decisão do usuário em 03/12/2026)
  Cenário: O zoom dos erros dentro da T30, sem tela nova no menu Coletor
    Quando "igor.teste" com o perfil "engenharia" pede os menus
    Então o menu "Coletor" deve ter as telas "T30, T31, T34, T32, T33"
    E a tela "T30" deve se chamar "Saúde" e só ver

  # T30, RN04
  Cenário: O Atendimento não tem o zoom dos erros
    Quando "bruna.teste" com o perfil "atendimento" pede os menus
    Então não deve haver o menu "Coletor"
