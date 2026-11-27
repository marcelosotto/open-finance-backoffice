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
| `mqd`, `pcm`, `coletor` | **Perfil `dubles`** (padrão enquanto os módulos não existem): servidores falsos gerados do OpenAPI de cada módulo, com respostas de exemplo. **Perfil `modulos`**: as imagens dos módulos, quando existirem, com o Simulador no papel dos bancos | — |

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
| `configuracao` | `caio.teste` e `livia.teste` | Mudança auditada, concorrência (`If-Match`) e Simulador |
| `configuracao,engenharia` | `igor.config.teste` | Perfis combinados: união das permissões ([RN02](../01-requisitos/regras-de-negocio.md#rn02)) |
| `engenharia` | `igor.teste` | Detalhe técnico, corpo, menus |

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
