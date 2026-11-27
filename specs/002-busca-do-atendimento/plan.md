# Plano de implementação: Busca do Atendimento

**Branch**: `002-busca-do-atendimento` | **Data**: 2026-11-27 | **Spec**: [spec.md](spec.md)

## Resumo
`POST /v1/atendimento/buscas` e `GET /v1/atendimento/buscas/{buscaId}` deixam de responder 501. O
domínio ganha critérios (validação e máscara), o catálogo de frases, a tradução dos fatos dos módulos, o
semáforo do cliente, a linha do tempo e o "o que dizer". A aplicação orquestra pseudônimo, consulta em
paralelo com tempo máximo, nomes dos bancos, gravação da busca e do acesso e o limite de buscas. A Infra
traz os adaptadores HTTP do Coletor, do PCM e do MQD, o pseudonimizador pelo pacote do Coletor e os
repositórios MongoDB. Os dublês passam a servir respostas por arquivo, com tempo relativo.

## Contexto técnico
- **Linguagem**: C# / .NET 10, como na spec 001.
- **Dependências novas**: `OpenFinance.Coletor.Pseudonimo` (pacote local em `pacotes/`, montado do
  Coletor, commit `05aadb1`, ADR-005); `Microsoft.Extensions.Http` vem com o ASP.NET;
  `Microsoft.Extensions.TimeProvider.Testing` 10.11.0 só nos testes (relógio fixo, estratégia de testes).
- **Armazenamento**: MongoDB, coleções `buscas` (TTL em `expiraEm`), `registros_de_acesso` (só inserção)
  e `buscas_por_usuario` (TTL de 10 min, para o limite).
- **Metas**: 4 s no p95 com módulos a 3 s (RNF01); os três módulos em paralelo.
- **Restrições**: o valor em claro só no corpo do `POST` e só até o HMAC (PR05); nenhuma regra de módulo
  recalculada (PR04).

## Constitution Check
| Princípio | Como o plano atende | Situação |
|---|---|---|
| I. Fonte da verdade | Regras RN10 a RN27, catálogo `2026.11-rascunho`; contrato ganha `compeCode` | Ok |
| II. Regra oficial | Status e motivos oficiais de consentimento e recurso (F01, F02); formato do `consentId` (F01) | Ok |
| IV. Regra no módulo | O BFF só traduz o que o módulo devolveu; semáforo do cliente é do BFF (PR04) | Ok |
| V. HMAC | Pacote do Coletor, todas as versões; teste de varredura no log, no MongoDB e nos pedidos aos módulos | Ok |
| VI. Matriz | `ResultadoDoCliente` passa pelo corte da spec 001 | Ok |
| IX. Degradar | Aviso por módulo e cinza no lugar do verde | Ok |
| XI. Testes primeiro | Gherkin aprovado; domínio 100% | Ok |
| XIII. Simplicidade | Uma dependência nova (o pacote exigido pela ADR-005) e uma só de teste | Ok |

## Estrutura
```text
src/Backoffice.Bff.Dominio/Busca/        Criterios, Mascaras, Produtos, CatalogoDeFrases, Fatos,
                                         Quando, Semaforo, MontadorDoResultado
src/Backoffice.Bff.Aplicacao/Busca/      Portas, BuscarCliente (caso de uso), opções
src/Backoffice.Bff.Infra/Modulos/        ClienteDosModulos (Coletor, PCM, MQD, participantes)
src/Backoffice.Bff.Infra/Pseudonimo/     adaptador do pacote do Coletor
src/Backoffice.Bff.Infra/Mongo/          RepositorioDeBuscas, registros de acesso, limite
src/Backoffice.Bff.Api/Rotas/            buscarCliente e obterBusca
tools/Backoffice.Dubles/ + dubles/respostas/  respostas por arquivo para o compose
pacotes/                                 o .nupkg do pseudônimo
tests/…/Aceitacao/                       atendimento.feature e privacidade.feature
```

## Decisões (research)
- **R1 Pseudônimo**: pacote local, não cópia do código, para a função ser a mesma da biblioteca
  (ADR-005). No local, a chave falsa `local-1` do Coletor.
- **R2 Módulos**: `HttpClient` nomeado por módulo, com `Authorization: Bearer` (token de serviço),
  `X-Correlation-Id`, `X-Usuario` e `X-Perfil`; tempo máximo por chamada (`Bff:Modulos:TempoMaximoMs`,
  3000). Qualquer falha vira "sem informação". O MQD com 409 é consultado de novo com `role` `CLIENT` e
  `SERVER`; com 422 `criterio-indisponivel`, sem informação.
- **R3 Semáforo**: fatos de estado (consentimento, recurso, fluxo) valem sempre; fatos de chamada só na
  janela (24 h) e os do MQD em 7 dias. Vermelho, amarelo e verde como RN19; sem evidência, cinza; com
  módulo sem informação, verde vira cinza.
- **R4 Limite**: um documento por busca aceita em `buscas_por_usuario`, com TTL; conta as dos últimos 10
  minutos antes de aceitar a nova.
- **R5 Testes**: os módulos são falsos no nível HTTP (o `HttpMessageHandler` de cada cliente), para o
  teste ver o corpo que sai do BFF; MongoDB real (Testcontainers) com um banco por cenário; relógio fixo.
- **R6 Dublês**: `Dubles:Respostas` aponta uma pasta com `{método} {rota}.json`; `{{agora-26h}}` vira a
  data relativa na hora de responder.
