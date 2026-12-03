# Execução local

O back-office roda 100% local com `docker compose` ([PR10](../00-visao-geral/premissas.md#pr10), [RNF08](../01-requisitos/requisitos.md#rnf08), [ADR-006](../05-adr/ADR-006-stack-e-execucao-local.md)). Este documento descreve o ambiente; o [`docker-compose.yml`](../../docker-compose.yml) nasceu na spec 001 (`specs/001-fundacao-e-perfis`).

## O que sobe
| Serviço | Papel | Porta no host |
|---|---|---|
| `bff` | BFF do back-office no **modo local** (`Bff__ModoLocal=true`, `Bff__Ambiente=local`) | `127.0.0.1:8090` |
| `portal` | As telas em React do repositório `open-finance-portal` ([ADR-010](../05-adr/ADR-010-telas-proprias-em-react.md)), com o seletor de perfil no topo. Só chama o BFF: o nginx do portal repassa `/v1` ao `bff:8090`. Abrir `http://localhost:5173` | `127.0.0.1:5173` |
| Swagger UI | Servido pelo próprio BFF em `/swagger`, lendo `openapi/bff.yaml`, com "Try it out" ligado só no local | `127.0.0.1:8090/swagger` |
| `mongo-bff` | MongoDB do BFF | — (só na rede do compose) |
| `simulador` | Simulador, no papel dos outros bancos. As APIs Open Finance em 8080 e a administração em 8081, que o BFF chama pela rede do compose (`simulador:8081`) | `8080`, `127.0.0.1:8081` |
| `mqd`, `pcm`, `coletor` | **Perfil `dubles`**: servidores falsos gerados do OpenAPI de cada módulo, com respostas de exemplo | — |
| `mqd`, `pcm-local` | **Perfil `coletor`**: os dublês do MQD e do PCM ao lado do Coletor real. O `pcm-local` atende por `pcm` e responde à consulta de chamadas com a lista vazia (`dubles/respostas/pcm-local.json`), para a busca do Atendimento mostrar só o que o Coletor trouxe do cliente; o `pcm.json` do perfil `dubles` tem chamadas fixas de bancos fictícios | — |
| `coletor-real` e `coletor-*` | **Perfil `coletor`**: o Coletor de verdade, montado do repositório `open-finance-coletor` ao lado deste, com MongoDB (replica set), Redis, ClickHouse, Redpanda, os ingestores falsos dos Validadores e o proxy falso. Ele coleta do **mesmo** `simulador` que o BFF usa e atende por `coletor` na rede do compose, no lugar do dublê |
| `mqd-ingestor`, `mqd-worker`, `mqd-api` | **Perfil `coletor`**: o Validador MQD de verdade, do repositório `open-finance-mqd`, que recebe a coleta (`CLIENT`) e o banco que faz o papel da própria instituição (`SERVER`, [abaixo](#a-própria-instituição-e-a-prévia-do-iqd)) | `127.0.0.1:8095` (API, com `Bearer token-de-servico-local`) | `127.0.0.1:8180` (API de operação) |

## Subir tudo com o Coletor real
Um comando sobe o BFF, o portal, o Simulador e o Coletor real com as dependências dele (não misturar com o perfil `dubles`). Com a 8080 da máquina ocupada, a variável troca a porta das APIs dos bancos simulados:

```bash
SIMULADOR_PORTA=18080 docker compose --profile coletor up -d --build --wait
```

Depois, uma vez, a carga de dados ([`tools/carga-local.sh`](../../tools/carga-local.sh)), que usa só as APIs da administração do Simulador e da operação do Coletor:

```bash
bash tools/carga-local.sh
```

Ela cria quatro bancos simulados fictícios com perfis diferentes (Banco Alfa `estavel`, Banco Gama `lento`, Banco Beta `instavel`, Banco Delta `timeout`), um lote de 300 clientes com 2 consentimentos cada nesses bancos e o nome de cada banco no cadastro de transmissoras do Coletor (sem nome, a tela mostraria o `organisationId`). Os bancos oferecem os 12 produtos do Simulador, e 60% dos clientes têm todos eles (perfil `carteira-completa`). A carga também liga no Coletor os fluxos de todas as famílias, quando a configuração gravada tem só parte deles: uma configuração de antes da API de operação 0.5.0 do Coletor tem só os 4 fluxos de Conta, Cartão e Empréstimo. Pode rodar de novo: o que existe só é conferido; `CARGA_MAIS=1` cria outro lote e `CARGA_CLIENTES` muda o tamanho.

O Coletor relê a lista de consentimentos a cada minuto enquanto a base dele está vazia e, depois, de hora em hora. Em poucos minutos o portal (`http://localhost:5173`, perfil `engenharia`) mostra a coleta no **T00** (situação) e no **T30** (saúde do Coletor), banco a banco. Para ver a coleta reagir, mude o perfil de um banco no **T41** (Simulador) ou ligue uma anomalia: o Coletor sente na rodada seguinte.

Para derrubar: `docker compose --profile coletor down` (com `-v` apaga também os dados).

## A própria instituição e a prévia do IQD
A prévia do IQD (**T10**) só conta as respostas da própria instituição como **transmissora**: `role` `SERVER`, `source` `trafego` e o ambiente da prévia (RN15 e RN50 do Validador MQD). A coleta é o outro lado (`CLIENT`), então, sem mais nada, a T10 fica vazia no ambiente local.

No compose, o **Banco Estável** do Simulador faz o papel da própria instituição:
- **O Simulador** (`Simulador__Captura__*`, RN131 do Simulador) envia cada resposta `GET` 2XX desse banco ao `mqd-ingestor` como `SERVER` de tráfego, como a biblioteca de captura das APIs de verdade faria. As regras de defeito do T41 ligadas nesse banco derrubam a T10.
- **O Validador MQD** (`Mqd__Indicadores__InstituicaoPropria`, RN58 do MQD) tira a coleta desse banco (`CLIENT`) das outras instituições (**T12**), do alerta A4 e da lista de erros: a instituição não se avalia como se fosse outra.

Para escolher outro banco, troque os dois juntos: `INSTITUICAO_PROPRIA` (o endereço do banco no Simulador) e `INSTITUICAO_PROPRIA_ORG` (o `organisationId`, em `GET http://127.0.0.1:8081/admin/instituicoes/{banco}`). Se a base do Simulador for recriada, o `organisationId` muda e precisa ser atualizado.

Em homologação, um dos bancos da coleta aponta para os endpoints de verdade da instituição: quem envia o `SERVER` é a biblioteca de captura das APIs, a captura do Simulador fica desligada, e só o `Mqd__Indicadores__InstituicaoPropria` continua.

## Perfil fixo de teste
No modo local, o BFF aceita a identidade por cabeçalho, sem token ([RN05](../01-requisitos/regras-de-negocio.md#rn05)). `X-Perfil-Teste` aceita mais de um perfil, separados por vírgula:

```http
GET /v1/eu HTTP/1.1
Host: localhost:8090
X-Perfil-Teste: atendimento
X-Usuario-Teste: bruna.teste
```

| Perfil de teste | Usuário sugerido | Para testar |
|---|---|---|
| `atendimento` | `bruna.teste` | Busca, resultado, escalar |
| `engenharia` | `igor.teste` | Detalhe técnico, corpo, menus |
| `engenharia` | `caio.teste` e `livia.teste` | Mudança auditada, concorrência (`If-Match`) e Simulador |
| `atendimento,engenharia` | `igor.atendimento.teste` | Perfis combinados: união das permissões ([RN02](../01-requisitos/regras-de-negocio.md#rn02)) |

`configuracao` não é mais perfil ([ADR-011](../05-adr/ADR-011-configuracao-unificada-na-engenharia.md)): em `X-Perfil-Teste`, é ignorado como qualquer código desconhecido.

O Swagger UI tem os dois cabeçalhos como parâmetros de segurança, para escolher o perfil antes de chamar.

## Chave do HMAC
No local, o componente de pseudônimo usa uma **chave falsa fixa**, a mesma da biblioteca de captura no local, com a versão `local-1` ([ADR-005](../05-adr/ADR-005-pseudonimo-na-busca.md)). Assim, o HMAC calculado na busca bate com o dos eventos gerados contra o Simulador.

## Esboço do compose
O arquivo real é o [`docker-compose.yml`](../../docker-compose.yml) da raiz. Diferenças do esboço abaixo: o Simulador tem o MongoDB e o Redis próprios (`mongo-simulador`, `redis-simulador`) e sobe com a receptora padrão "Instituição A"; os dublês são uma imagem só (`tools/Backoffice.Dubles`), cada um com o contrato do módulo copiado em `dubles/contratos/`. O BFF recusa subir com `Bff__ModoLocal=true` fora de `Bff__Ambiente=local`, e fora do local exige `Bff__Identidade__ChaveDeAssinatura`.

```yaml
services:
  bff:
    build: .
    ports: ["127.0.0.1:8090:8090"]
    environment:
      Bff__Ambiente: local
      Bff__ModoLocal: "true"
      Bff__Mongo__Conexao: mongodb://mongo-bff:27017
      Bff__Modulos__Mqd__Url: http://mqd:8080
      Bff__Modulos__Pcm__Url: http://pcm:8080
      Bff__Modulos__Coletor__Url: http://coletor:8080
      Bff__Modulos__Simulador__Url: http://simulador:8081
      Bff__CorpoBruto__Habilitado: "false"   # até o jurídico aprovar (Q03)
  mongo-bff:
    image: mongo:8.0
  simulador:
    image: open-finance-simulator:local      # construída a partir do repositório do Simulador
    ports: ["8080:8080", "127.0.0.1:8081:8081"]
  mqd:
    profiles: ["dubles"]
    image: dubles-dos-modulos:local          # dublê gerado do OpenAPI do Validador MQD
  pcm:
    profiles: ["dubles"]
    image: dubles-dos-modulos:local
  coletor:
    profiles: ["dubles"]
    image: dubles-dos-modulos:local
```

## Como testar sem o portal
1. `docker compose --profile dubles up --build`.
2. Abrir `http://localhost:8090/swagger`.
3. Escolher `X-Perfil-Teste` e `X-Usuario-Teste`.
4. Chamar `POST /v1/atendimento/buscas` com um CPF de teste da massa do Simulador.

Os testes de integração usam Testcontainers com o mesmo MongoDB e os mesmos dublês ([estratégia de testes](../06-testes/estrategia-de-testes.md)).
