# Pesquisa: Fundação e perfis

## R1 — Como ler `x-perfis` e `x-classe` do contrato
- **Decisão**: ler `openapi/bff.yaml` com YamlDotNet, converter para `JsonNode` e percorrer à mão:
  `paths` → operações (método, rota, `operationId`, `x-perfis`, `x-sem-corte`) e o esquema da
  resposta 2xx JSON, resolvendo `$ref`, `items`, `properties` e `oneOf`/`allOf`. O contrato vai
  embutido no assembly da Infra para o BFF não depender do caminho do repositório.
- **Por quê**: no OpenAPI 3.1 a extensão fica ao lado do `$ref` (`cor: { $ref: Cor, x-classe: cliente }`);
  um leitor que troca o `$ref` pelo alvo pode perder a extensão do lado. Ler a árvore crua deixa a
  regra explícita: a classe do lado do `$ref` vale para o campo.
- **Alternativas**: Microsoft.OpenApi 3.11 (usado pelos módulos) — não garante as extensões ao lado
  do `$ref`; gerar código no build — mais peças, e o contrato muda muito nesta fase.

## R2 — Token do portal (Q02 pendente)
- **Decisão**: JWT assinado validado pelo `Microsoft.AspNetCore.Authentication.JwtBearer`, com
  `Bff:Identidade:Emissor`, `Bff:Identidade:Publico` e `Bff:Identidade:ChaveDeAssinatura` (HS256,
  base64) configuráveis; declarações `sub`, `name` e `perfis`. Tolerância de relógio de 30 s.
- **Por quê**: é a proposta da Q02 e o componente padrão do ASP.NET; trocar para uma chave pública
  (JWKS) depois é configuração.
- **Alternativas**: cabeçalhos de um gateway — depende do time do portal; validar à mão — mais
  código de segurança para manter.

## R3 — Rota do contrato ainda não construída
- **Decisão**: o BFF registra todas as operações do contrato no roteamento. As que têm
  implementação usam o manipulador próprio; as demais respondem 501 `problem+json`. A matriz roda
  antes, num filtro único por operação.
- **Por quê**: os cenários "Rota fora da matriz" e "deve poder chamar" pedem a matriz em rotas das
  specs 002 a 006; o portal recebe 501 em vez de 404 e sabe que a rota existe.

## R4 — Corte por campo
- **Decisão**: depois do manipulador, a resposta vira `JsonNode` e é cortada pelo esquema da
  operação: fica só a propriedade com classe liberada ao perfil (união, RN02); propriedade sem
  classe ou fora do esquema é cortada. Valores `null` ficam se a classe for liberada.
- **Tabela de classes** (ADR-004): `atendimento` → `cliente`; `configuracao` → `agregado`,
  `configuracao`; `engenharia` → `agregado`, `cliente`, `tecnico`, `corpo`, `configuracao`.
  `corpo-bruto` não sai pelo corte comum: só pelo fluxo de justificativa da spec 004.

## R5 — Menus
- **Decisão**: catálogo de telas no código da Aplicação (código, nome, menu e, para cada ação, as
  `operationId`), tirado da [matriz](../../docs/01-requisitos/matriz-de-permissoes.md). A ação é
  liberada se algum perfil do usuário está no `x-perfis` de alguma operação dela; a tela aparece com
  ao menos uma ação; o menu, com ao menos uma tela. O Simulador só entra com
  `Bff:Modulos:Simulador:Url` configurado (RN40).
- **Por quê**: a mesma rota (`/v1/configuracao/itens/{chave}`) serve várias telas, então a tela não
  sai só do contrato; mas a permissão sai, e o teste confere que toda `operationId` do catálogo
  existe no contrato.

## R6 — Redação de log
- **Decisão**: um formatador de console próprio aplica o `RedatorDeTexto` (domínio) a mensagem,
  escopos e exceção: CPF (com ou sem pontuação), CNPJ numérico e alfanumérico formatado, 14 dígitos
  seguidos e `Bearer <token>`. O BFF não registra corpo de pedido nem de resposta (não usa
  `HttpLogging` de corpo).
- **Alternativas**: `Microsoft.Extensions.Compliance.Redaction` — exige marcar cada campo e não
  pega o valor dentro de um texto livre.

## R7 — Dublês dos módulos
- **Decisão**: `tools/Backoffice.Dubles`, um ASP.NET mínimo que lê um contrato (`Dubles:Contrato`),
  casa método e rota e devolve o `example` da resposta 2xx, ou um exemplo montado do esquema
  (primeiro valor do `enum`, UUID fixo, data fixa, texto "exemplo"). Uma imagem para os três, cada
  serviço com o seu contrato. Os contratos ficam copiados em `dubles/contratos/` com o commit de origem.
- **Alternativas**: Prism — outra imagem de terceiros e suporte parcial ao 3.1.

## R8 — Simulador no compose
- **Decisão**: `build: ../open-finance-simulator` (contexto do repositório vizinho, sem mudança
  nele), com o MongoDB e o Redis dele e `Simulador__ReceptoraPadrao__Nome=Instituição A`. O BFF
  chama `http://simulador:8081`.

## R9 — Portões na máquina
- **Decisão**: `tools/portoes-no-docker.sh`, no molde do Coletor: copia o código sem `bin/obj`
  para um contêiner `mcr.microsoft.com/dotnet/sdk:10.0`, com o socket do Docker e
  `TESTCONTAINERS_HOST_OVERRIDE=host.docker.internal`; restaura, confere formatação, builda com
  avisos como erro, roda os testes com cobertura e confere 100% de linhas e ramos no domínio pelo
  relatório Cobertura. A varredura de anonimato é feita antes do commit, fora do repositório, porque
  a lista de termos não pode ser escrita aqui.
