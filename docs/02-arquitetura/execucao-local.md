# Execução local

O back-office roda 100% local com `docker compose` ([PR10](../00-visao-geral/premissas.md#pr10), [RNF08](../01-requisitos/requisitos.md#rnf08), [ADR-006](../05-adr/ADR-006-stack-e-execucao-local.md)). O ambiente nasceu na spec 001 (`specs/001-fundacao-e-perfis`), num compose só. Desde 03/12/2026, ele é separado em **cinco projetos compose, um por escopo**, em [`compose/`](../../compose). Cada projeto sobe a própria infraestrutura e não divide banco, Redis nem Redpanda com outro. Entre eles há só chamadas HTTP de contrato, pela rede comum `open-finance-local`, e nenhum `depends_on`. No Docker Desktop, cada projeto aparece como um bloco.

## O que sobe
| Projeto (arquivo) | Serviços | Porta no host |
|---|---|---|
| `of-backoffice` ([`backoffice.yml`](../../compose/backoffice.yml)) | `bff`, o BFF no **modo local** (`Bff__ModoLocal=true`, `Bff__Ambiente=local`), com o Swagger UI em `/swagger` (lendo `openapi/bff.yaml`, com "Try it out" ligado só no local). `portal`, as telas em React do repositório `open-finance-portal` ([ADR-010](../05-adr/ADR-010-telas-proprias-em-react.md)), com o seletor de perfil no topo: só chama o BFF, porque o nginx do portal repassa `/v1` ao `bff:8090`. `mongo-bff`, o MongoDB do BFF | `127.0.0.1:8090` (BFF), `127.0.0.1:5173` (portal) |
| `of-simulador` ([`simulador.yml`](../../compose/simulador.yml)) | `simulador`, no papel dos outros bancos, com `mongo-simulador` e `redis-simulador`. As APIs Open Finance ficam na 8080 do contêiner; a administração, na 8081, que o BFF e o Coletor chamam pela rede comum (`simulador:8081`) | `18080`, `127.0.0.1:8081` |
| `of-coleta` ([`coleta.yml`](../../compose/coleta.yml)) | **Modo `coletor`**: o Coletor de verdade (`coletor-real`), montado do repositório `open-finance-coletor` ao lado deste, que atende por `coletor` na rede comum. Ao lado dele, `coletor-coleta` (instâncias extras só de coleta, 0 no perfil leve), `coletor-mongodb` (replica set), `coletor-redis`, `coletor-clickhouse`, `coletor-redpanda` e `coletor-topico`. Ele coleta do Simulador, que também faz o papel do proxy do fornecedor para o gateway. **Modo `dubles`**: só o dublê `coletor` | `127.0.0.1:8180` (API de operação), `127.0.0.1:18123` e `19000` (ClickHouse) |
| `of-mqd` ([`mqd.yml`](../../compose/mqd.yml)) | **Modo `coletor`**: o Validador MQD de verdade, do repositório `open-finance-mqd`, com `mqd-ingestor`, `mqd-worker` (um ou mais, um por partição no máximo), `mqd-avaliador` (alertas e indicadores, numa instância só) e `mqd-api` (que atende por `mqd`). A infraestrutura é própria: `mqd-redpanda`, `mqd-clickhouse`, `mqd-mongo` e `mqd-redis`. Ele recebe a coleta (`CLIENT`) e o banco que faz o papel da própria instituição (`SERVER`, [abaixo](#a-própria-instituição-e-a-prévia-do-iqd)). **Modo `dubles`**: só o dublê `mqd` | `127.0.0.1:8095` (API, com `Bearer token-de-servico-local`), `127.0.0.1:18124` (ClickHouse) |
| `of-pcm` ([`pcm.yml`](../../compose/pcm.yml)) | **Modo `coletor`**: o Validador PCM de verdade, do repositório `open-finance-pcm`, com `pcm-ingestor` (recebe a medição do Coletor), `pcm-worker` (grava no ClickHouse e lê as transmissoras do Coletor para o cadastro de participantes) e `pcm-api` (que atende por `pcm`). A infraestrutura é própria: `pcm-redpanda`, `pcm-clickhouse` e `pcm-mongo`. **Modo `dubles`**: o dublê `pcm`, com as chamadas fixas de bancos fictícios (`pcm.json`) | `127.0.0.1:8105` (API, com `Bearer token-de-servico-local`), `127.0.0.1:18126` (ClickHouse) |

Os dublês são servidores falsos gerados do OpenAPI de cada módulo, com respostas de exemplo. Todos usam uma imagem só (`tools/Backoffice.Dubles`), cada um com o contrato do módulo copiado em `dubles/contratos/`.

## Subir e derrubar
O [`tools/ambiente.sh`](../../tools/ambiente.sh) cria a rede e os volumes, se faltarem, e sobe os projetos na ordem: simulador, mqd, pcm, coleta e back-office. Cada projeto sobe com `--build --wait`:

```bash
bash tools/ambiente.sh up            # perfil leve, com os módulos de verdade
bash tools/ambiente.sh up carga      # perfil carga
bash tools/ambiente.sh up --dubles   # dublês do Coletor, do MQD e do PCM
bash tools/ambiente.sh down          # derruba tudo, sem apagar volumes
bash tools/ambiente.sh ps            # o que está de pé, por projeto
```

Para um projeto só, use `PROJETOS="mqd" bash tools/ambiente.sh up`. Por baixo, cada projeto é um `docker compose -p of-<escopo> -f compose/<escopo>.yml --env-file compose/perfis/<perfil>.env --profile coletor`. Também dá para rodar esse comando direto, por exemplo com `logs` ou `restart`.

Os volumes do Simulador, do BFF e do Coletor mantêm o nome de antes da separação (`open-finance-backoffice_dados-*`, declarados como `external`), para não perder a massa. Os do MQD são do projeto `of-mqd`. `bash tools/ambiente.sh zerar-mqd` apaga só esses, depois de pedir confirmação.

## Perfis de recursos
Os tetos de cada peça vêm de variáveis de ambiente, em [`compose/perfis`](../../compose/perfis). A convenção é `<ESCOPO>_<PEÇA>_<RECURSO>`:
- `MEMORIA` é o teto do contêiner;
- `CPUS` é o teto de CPU, com `0` para sem teto.

As variáveis cobrem:
- a memória e a CPU de cada serviço;
- o cache do WiredTiger dos Mongo (`*_MONGO_CACHE_GB`);
- os caches do ClickHouse, em bytes (`*_CLICKHOUSE_MARK_CACHE` e `*_CLICKHOUSE_UNCOMPRESSED_CACHE`, via [`compose/clickhouse/caches.xml`](../../compose/clickhouse/caches.xml));
- o `maxmemory` dos Redis (0 é sem teto, sempre com `noeviction`);
- a memória e o `--smp` dos Redpanda;
- a concorrência, as réplicas de coleta, o intervalo do aceite e a espera do lote do Coletor (`COLETOR_CONCORRENCIA`, `COLETOR_REPLICAS_COLETA`, `COLETOR_ACEITE_INTERVALO`, `COLETOR_LOTE_MAX_ESPERA`);
- os workers, as partições, a retenção e o TTL da idempotência do MQD (`MQD_WORKER_REPLICAS`, `MQD_PARTICOES`, `MQD_RETENCAO_DIAS`, `MQD_IDEMPOTENCIA_TTL`, este ignorado até o Validador MQD aceitar a chave).

São dois perfis:
- **`leve`**: o dia a dia, com os tetos de antes da separação.
- **`carga`**: usa o máximo da máquina, para descobrir até onde o ambiente escala. Foi feito para o Docker com 16 GB e 16 CPUs, com os outros projetos parados. Os tetos não reservam memória, mas os caches do Mongo e do ClickHouse enchem até eles: o total fica perto de 22 GB, com uso real esperado de 12 a 14 GB. `MQD_PARTICOES` e `MQD_RETENCAO_DIAS` só valem na criação dos tópicos: com o MQD já criado, rode `zerar-mqd` antes.

`--env arquivo.env` aplica um arquivo por cima do perfil, para um ajuste sem editar os dois.

## Consumo durante a carga
`bash tools/ambiente.sh consumo` mostra, por projeto e por contêiner:
- a CPU, em % de um núcleo (16 núcleos são 1600%);
- a memória;
- o disco dos volumes.

Com `--seguir 30`, repete a cada 30 segundos. `--csv saida.csv` grava cada leitura, para ver depois onde saturou.

## Massa de dados
Depois de subir, uma vez, a carga de dados ([`tools/carga-local.sh`](../../tools/carga-local.sh)). Ela usa só as APIs da administração do Simulador e da operação do Coletor:

```bash
bash tools/carga-local.sh
```

Ela cria quatro bancos simulados fictícios com perfis diferentes (Banco Alfa `estavel`, Banco Gama `lento`, Banco Beta `instavel`, Banco Delta `timeout`), um lote de 300 clientes com 2 consentimentos cada nesses bancos e o nome de cada banco no cadastro de transmissoras do Coletor (sem nome, a tela mostraria o `organisationId`). Os bancos oferecem os 12 produtos do Simulador, e 60% dos clientes têm todos eles (perfil `carteira-completa`). A carga também liga no Coletor os fluxos de todas as famílias, quando a configuração gravada tem só parte deles: uma configuração de antes da API de operação 0.5.0 do Coletor tem só os 4 fluxos de Conta, Cartão e Empréstimo. Pode rodar de novo: o que existe só é conferido; `CARGA_MAIS=1` cria outro lote e `CARGA_CLIENTES` muda o tamanho.

O Coletor relê a lista de consentimentos a cada minuto enquanto a base dele está vazia e, depois, de hora em hora. Em poucos minutos o portal (`http://localhost:5173`, perfil `engenharia`) mostra a coleta no **T00** (situação) e no **T30** (saúde do Coletor), banco a banco. Para ver a coleta reagir, mude o perfil de um banco no **T41** (Simulador) ou ligue uma anomalia: o Coletor sente na rodada seguinte.

## A própria instituição e a prévia do IQD
A prévia do IQD (**T10**) só conta as respostas da própria instituição como **transmissora**: `role` `SERVER`, `source` `trafego` e o ambiente da prévia (RN15 e RN50 do Validador MQD). A coleta é o outro lado (`CLIENT`), então, sem mais nada, a T10 fica vazia no ambiente local.

No ambiente local, o **Banco Estável** do projeto `of-simulador` chega ao `mqd-ingestor` do `of-mqd` pela rede comum `open-finance-local`. O **Banco Estável** do Simulador faz o papel da própria instituição:
- **O Simulador** (`Simulador__Captura__*`, RN131 do Simulador) envia cada resposta `GET` 2XX desse banco ao `mqd-ingestor` como `SERVER` de tráfego, como a biblioteca de captura das APIs de verdade faria. As regras de defeito do T41 ligadas nesse banco derrubam a T10.
- **O Validador MQD** (`Mqd__Indicadores__InstituicaoPropria`, RN58 do MQD) tira a coleta desse banco (`CLIENT`) das outras instituições (**T12**), do alerta A4 e da lista de erros: a instituição não se avalia como se fosse outra.

Com o `of-mqd` vazio (na separação ou depois de `zerar-mqd`), a T10 só volta a ter dado depois que o Coletor passar pelo proxy do Simulador de novo.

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

## Como testar sem o portal
1. `bash tools/ambiente.sh up --dubles`.
2. Abrir `http://localhost:8090/swagger`.
3. Escolher `X-Perfil-Teste` e `X-Usuario-Teste`.
4. Chamar `POST /v1/atendimento/buscas` com um CPF de teste da massa do Simulador.

O BFF recusa subir com `Bff__ModoLocal=true` fora de `Bff__Ambiente=local`, e fora do local exige `Bff__Identidade__ChaveDeAssinatura`.

Os testes de integração usam Testcontainers com o mesmo MongoDB e os mesmos dublês ([estratégia de testes](../06-testes/estrategia-de-testes.md)).
