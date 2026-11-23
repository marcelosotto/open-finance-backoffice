# Casos de Uso

Relacionados: [regras de negócio](../regras-de-negocio.md) · [requisitos](../requisitos.md) · [matriz](../matriz-de-permissoes.md) · [personas](../../00-visao-geral/personas.md) · [glossário](../glossario.md) · [cenários Gherkin](../gherkin/) · [sequências](../../03-design/sequencia/README.md)

## Atores
| Ator | Descrição |
|---|---|
| **Atendimento** | Atendente N1 (Bruna). Perfil `atendimento` |
| **Configuração** | Quem altera a plataforma (Caio) e quem aprova (Lívia). Perfil `configuracao` |
| **Engenharia** | Engenheiro de Open Finance (Igor). Perfil `engenharia` |
| **Portal interno** | Front-end da instituição. Faz o login e envia a identidade e o perfil ao BFF |
| **Módulos** | Validador MQD, Validador PCM, Coletor e Simulador, pelas APIs de consulta e configuração |
| **Ferramenta de chamados** | Sistema de chamados da empresa (a definir pelo time de infra) |

## Diagrama

```mermaid
flowchart LR
  AT([Atendimento])
  CF([Configuração])
  EN([Engenharia])
  PO([Portal interno])

  subgraph Comum["Comum"]
    UC01[UC01 Entrar e ver os menus]
    UC11[UC11 Ler o contrato no Swagger UI]
  end
  subgraph Atend["Atendimento"]
    UC02[UC02 Buscar o cliente]
    UC03[UC03 Entender o caso e responder]
    UC04[UC04 Escalar para Engenharia]
  end
  subgraph Eng["Engenharia"]
    UC05[UC05 Investigar o caso]
    UC06[UC06 Ver o corpo da resposta]
    UC10[UC10 Operar pelos menus dos módulos]
  end
  subgraph Conf["Configuração"]
    UC07[UC07 Mudar configuração]
    UC08[UC08 Aprovar mudança]
    UC09[UC09 Consultar a auditoria]
  end

  PO --> UC01
  AT --> UC02 & UC03 & UC04
  EN --> UC02 & UC03 & UC04 & UC05 & UC06 & UC09 & UC10
  CF --> UC07 & UC08 & UC09
  EN --> UC11
```

## Status dos casos de uso
| Status | Significado |
|---|---|
| **Rascunho** | Escrito, ainda não revisado pela equipe |
| **Em revisão** | Sendo validado; pode ter pontos em aberto |
| **Aprovado** | Revisado ponto a ponto, sem perguntas em aberto. Pronto para virar spec |
| **Adiado** | Fora desta versão |

Todos começam como **Rascunho**.

## Comum

### <a id="uc01"></a>UC01 — Entrar e ver os menus
- **Status:** Rascunho
- **Ator:** Portal interno, em nome de qualquer perfil
- **Objetivo:** mostrar ao usuário só os menus e as ações que o perfil dele permite.
- **Fluxo principal:**
  1. O usuário entra no portal interno da instituição, que já faz o login.
  2. O portal chama `GET /v1/eu` no BFF, com o token do usuário.
  3. O BFF confere o token e devolve o usuário, os perfis, os menus e as ações.
  4. O portal monta o menu à esquerda com esses itens.
- **Fluxo alternativo — modo local:** sem portal, quem testa usa o Swagger UI com `X-Perfil-Teste` e `X-Usuario-Teste` ([RN05](../regras-de-negocio.md#rn05)).
- **Exceções:** token inválido ou vencido: 401; nenhum perfil conhecido: 403 com "Seu perfil não tem acesso a esta tela".
- **Regras:** [RN01](../regras-de-negocio.md#rn01) a [RN05](../regras-de-negocio.md#rn05), [RN50](../regras-de-negocio.md#rn50).

### <a id="uc11"></a>UC11 — Ler o contrato no Swagger UI
- **Status:** Rascunho
- **Ator:** Engenharia (e o time do portal)
- **Objetivo:** ver e testar as rotas do BFF sem o portal.
- **Fluxo principal:**
  1. Quem testa sobe o ambiente com `docker compose up`.
  2. Abre o Swagger UI do BFF, que lê `openapi/bff.yaml`.
  3. Escolhe o perfil de teste no cabeçalho e chama as rotas.
- **Exceção:** fora do ambiente `local`, o Swagger UI fica só de leitura, sem "Try it out" ([ADR-003](../../05-adr/ADR-003-openapi-e-swagger-ui.md)).
- **Regras:** [RN05](../regras-de-negocio.md#rn05), [RNF08](../requisitos.md#rnf08).

## Atendimento

### <a id="uc02"></a>UC02 — Buscar o cliente
- **Status:** Rascunho
- **Ator:** Atendimento (também Engenharia)
- **Objetivo:** achar tudo o que aconteceu com o cliente no Open Finance, sem expor o documento.
- **Pré-condição:** o cliente está em contato e informou um dos critérios.
- **Fluxo principal:**
  1. Bruna escolhe o critério (CPF ou CNPJ, consentimento, protocolo ou conta) e digita o valor.
  2. O BFF confere o formato e o dígito verificador.
  3. Para documento e conta, o BFF calcula o HMAC com todas as versões válidas da chave e descarta o valor em claro.
  4. O BFF consulta em paralelo o Coletor (consentimentos e fluxos), o Validador PCM (chamadas) e o Validador MQD (validações), pelos pseudônimos ou pelo identificador.
  5. O BFF registra a busca (24 h) e o acesso, e devolve o resultado ([UC03](#uc03)).
- **Fluxo alternativo — nada encontrado:** a tela mostra "Não encontramos nada do Open Finance para este cliente nos últimos 30 dias" e sugere conferir o número ou buscar por outro critério.
- **Fluxo alternativo — módulo fora do ar:** o resultado sai com o que os outros módulos devolveram e com o aviso "Parte das informações está indisponível agora" ([RN14](../regras-de-negocio.md#rn14)).
- **Exceções:** valor inválido: 422 "Confira o número digitado"; buscas demais: 429 ([RN17](../regras-de-negocio.md#rn17)).
- **Pós-condição:** busca registrada com `buscaId`, só com pseudônimos.
- **Regras:** [RN10](../regras-de-negocio.md#rn10) a [RN17](../regras-de-negocio.md#rn17).
- **Exemplo:** Bruna busca o CPF `123.456.789-09`. A tela mostra "Cliente `***.456.789-**`" e dois bancos: Banco Alfa e Banco Beta.

### <a id="uc03"></a>UC03 — Entender o caso e responder
- **Status:** Rascunho
- **Ator:** Atendimento
- **Objetivo:** em poucos segundos, saber o que aconteceu e o que dizer ao cliente.
- **Fluxo principal:**
  1. A tela mostra a cor geral e, por banco e produto, o semáforo com uma frase curta de motivo.
  2. Abaixo, a linha do tempo em frases, do mais novo para o mais antigo.
  3. Ao lado, o texto pronto "o que dizer ao cliente", com o botão "Copiar".
- **Fluxo alternativo — tudo verde:** o texto pronto diz que está tudo funcionando e sugere ao cliente atualizar o app.
- **Regras:** [RN18](../regras-de-negocio.md#rn18) a [RN27](../regras-de-negocio.md#rn27).
- **Exemplo:** "Cartão de crédito · Banco Alfa · amarelo: o Banco Alfa pediu para esperarmos um pouco". Texto pronto: "O Banco Alfa está recebendo muitos pedidos e pediu um tempo. Os dados do seu cartão devem aparecer nas próximas horas."

### <a id="uc04"></a>UC04 — Escalar para Engenharia
- **Status:** Rascunho
- **Ator:** Atendimento (também Engenharia)
- **Objetivo:** passar o caso para a Engenharia sem retrabalho e sem expor dado do cliente no chamado.
- **Fluxo principal:**
  1. Bruna clica em "Escalar para Engenharia" e escreve uma observação, se quiser.
  2. O BFF confere que a observação não tem documento nem conta.
  3. O BFF transforma a busca em caso e abre o chamado na ferramenta de chamados, com o resumo e o link do caso.
  4. A tela mostra "Chamado aberto" com o número e o link.
- **Fluxo alternativo — já escalado:** a tela mostra "Este caso já foi escalado em {data}" e o chamado existente ([RN30](../regras-de-negocio.md#rn30)).
- **Fluxo alternativo — ferramenta fora do ar:** o chamado fica pendente de envio e a tela diz "Registramos o pedido. O chamado será aberto assim que possível."
- **Exceção:** observação com documento ou conta: 422 "Não escreva documento nem conta na observação".
- **Regras:** [RN28](../regras-de-negocio.md#rn28) a [RN30a](../regras-de-negocio.md#rn30a).

## Engenharia

### <a id="uc05"></a>UC05 — Investigar o caso
- **Status:** Rascunho
- **Ator:** Engenharia
- **Objetivo:** do chamado à chamada, à regra quebrada e à evidência.
- **Fluxo principal:**
  1. Igor abre o link do caso no chamado. O portal mostra a mesma tela do Atendimento.
  2. Abaixo, a lista técnica das chamadas: `fapiInteractionId`, `role`, `statusCode`, `processTimespan`, `timeToFirstByte`, `errorCodes` e o resultado do MQD.
  3. Igor abre uma chamada e vê a medição, o lote do fornecedor, a resposta da PCM oficial, a previsão de pareamento, o cruzamento das duas pontas e os erros do MQD (regra, campo, esperado × recebido).
  4. Se precisar, segue para os menus MQD e PCM (erro, ocorrência, outras instituições).
- **Fluxo alternativo — sem caso:** Igor busca direto, como no [UC02](#uc02).
- **Regras:** [RN41](../regras-de-negocio.md#rn41), [RN42](../regras-de-negocio.md#rn42), [RN48](../regras-de-negocio.md#rn48).

### <a id="uc06"></a>UC06 — Ver o corpo da resposta
- **Status:** Rascunho (o corpo bruto depende do jurídico)
- **Ator:** Engenharia
- **Objetivo:** ver o conteúdo que o banco mandou, com o mínimo de exposição.
- **Fluxo principal:**
  1. No detalhe da chamada, Igor abre "Corpo da resposta". O BFF mostra o corpo mascarado.
  2. Para ver o bruto, Igor clica em "Ver sem máscara", escreve o motivo e o número do chamado ou do incidente.
  3. O BFF confere que a chamada tem menos de 7 dias, registra a justificativa e libera o acesso por 15 minutos.
  4. O BFF lê o bruto no Validador MQD e mostra, com a faixa "dado pessoal, acesso registrado".
- **Fluxo alternativo — mais de 7 dias:** "O corpo desta resposta não está mais disponível. Os erros continuam abaixo."
- **Fluxo alternativo — acesso desligado:** "Ver sem máscara está desligado até a aprovação do jurídico."
- **Exceções:** motivo curto ou sem número de chamado: 422; acesso vencido: 410.
- **Regras:** [RN43](../regras-de-negocio.md#rn43) a [RN45](../regras-de-negocio.md#rn45).

### <a id="uc10"></a>UC10 — Operar pelos menus dos módulos
- **Status:** Rascunho
- **Ator:** Engenharia (leitura dos painéis agregados também pela Configuração)
- **Objetivo:** usar as telas de cada módulo num lugar só.
- **Fluxo principal:** Igor abre o menu MQD, PCM, Coletor ou Simulador. O BFF traz os dados do módulo. As ações de operação (reconhecer alerta, tratar ocorrência, reativar fluxo, reprocessar, registrar retorno oficial) pedem motivo e vão para a auditoria.
- **Regras:** [RN47](../regras-de-negocio.md#rn47), [RN48](../regras-de-negocio.md#rn48), [RN50](../regras-de-negocio.md#rn50) a [RN52](../regras-de-negocio.md#rn52).

## Configuração

### <a id="uc07"></a>UC07 — Mudar configuração
- **Status:** Rascunho
- **Ator:** Configuração
- **Objetivo:** ajustar a plataforma sem deploy e com registro.
- **Fluxo principal:**
  1. Caio abre o item (por exemplo, "Instituições e endpoints da coleta") e vê o valor atual e a versão.
  2. Muda o valor e escreve o motivo.
  3. O BFF confere os limites ([RN38](../regras-de-negocio.md#rn38)) e mostra o antes e o depois.
  4. Caio confirma. Se o item não pede segundo aprovador, o BFF aplica no módulo e grava a auditoria.
  5. Se pede, vira proposta pendente ([UC08](#uc08)).
- **Fluxo alternativo — alguém mudou antes:** 412 "Alguém mudou este item antes de você. Recarregue."
- **Exceções:** valor fora do limite oficial: 422 com a regra; certificado colado no lugar da referência: 422 "Informe só a referência do cofre".
- **Regras:** [RN31](../regras-de-negocio.md#rn31), [RN32](../regras-de-negocio.md#rn32), [RN35](../regras-de-negocio.md#rn35) a [RN40](../regras-de-negocio.md#rn40).

### <a id="uc08"></a>UC08 — Aprovar mudança
- **Status:** Rascunho (o segundo aprovador é proposta)
- **Ator:** Configuração (segunda pessoa)
- **Objetivo:** duas pessoas para mudar meta, prazo de alerta ou cota.
- **Fluxo principal:**
  1. Lívia abre "Aprovações" e vê a proposta de Caio, com o antes, o depois e o motivo.
  2. Aprova.
  3. O BFF lê o item de novo no módulo; a versão é a mesma da proposta.
  4. O BFF aplica, com Caio como autor e Lívia como aprovadora, e grava a auditoria.
- **Fluxo alternativo — recusa:** Lívia recusa com motivo; nada muda.
- **Fluxo alternativo — desatualizada:** a versão mudou desde a proposta; ela fica `DESATUALIZADA` e não é aplicada ([RN34](../regras-de-negocio.md#rn34)).
- **Fluxo alternativo — vencida:** sem decisão em 7 dias, a proposta vence.
- **Exceções:** Caio tenta aprovar a própria proposta: 403 "Outra pessoa precisa aprovar"; o módulo recusa: `RECUSADA_PELO_MODULO` com a mensagem dele.
- **Regras:** [RN33](../regras-de-negocio.md#rn33) a [RN36](../regras-de-negocio.md#rn36).

### <a id="uc09"></a>UC09 — Consultar a auditoria
- **Status:** Rascunho
- **Ator:** Configuração e Engenharia
- **Objetivo:** saber quem mudou o quê, quando, e por quê.
- **Fluxo principal:** filtrar por módulo, item, pessoa e período; abrir um registro e ver o antes e o depois lado a lado.
- **Regras:** [RN36](../regras-de-negocio.md#rn36), [RN46](../regras-de-negocio.md#rn46).
