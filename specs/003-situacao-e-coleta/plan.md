# Plano de implementação: Situação da plataforma e detalhe da coleta

**Branch**: `003-situacao-e-coleta` | **Data**: 2026-11-27 | **Spec**: [spec.md](spec.md)

## Resumo
Rota nova `GET /v1/situacao` (T00) e as leituras `GET /v1/coletor/saude` (T30), `GET /v1/coletor/fluxos` (T31) e
`GET /v1/simulador/{bancos,perfis,cenarios}` (T40 a T42) deixam de responder 501. O domínio ganha o
`MontadorDaSituacao` e o catálogo `ST-nn`/`SD-nn`; a Infra ganha um cliente comum dos módulos (o envio da spec 002,
extraído), os adaptadores da saúde do Coletor e do Simulador. As leituras técnicas mapeiam o JSON do módulo para o
esquema do contrato e passam pelo corte por campo.

## Contexto técnico
- **Linguagem**: C# / .NET 10. **Dependências novas**: nenhuma.
- **Módulos**: Coletor (`/api/v1/saude`, `/api/v1/alertas?estado=aberto`, `/api/v1/fluxos`), Simulador
  (`/admin/instituicoes`, `/admin/perfis-de-comportamento`, `/admin/massa/perfis`, `/admin/cenarios/regras`,
  `/admin/cenarios/pacotes`). Tempo máximo de 3 s por chamada (RN14).
- **Armazenamento**: nenhum novo.

## Constitution Check
| Princípio | Como o plano atende | Situação |
|---|---|---|
| I. Fonte da verdade | Rota e esquemas novos no contrato; frases no catálogo; Gherkin novo | Ok |
| IV. Regra no módulo | Cor do Coletor sem recalcular (PR04) | Ok |
| VI. Matriz do contrato | `x-perfis` e `x-classe` em tudo; `x-sem-corte` só na T00, justificado | Ok |
| IX. Degradar | Bloco cinza por módulo; 503 só no detalhe do próprio módulo | Ok |
| X. Anonimato | Bancos fictícios nos testes e nos dublês | Ok |
| XI. Testes primeiro | Gherkin e testes do domínio antes do código | Ok |
| XIII. Simplicidade | Nenhuma dependência nova; o envio da spec 002 vira peça comum | Ok |

## Estrutura
```text
src/Backoffice.Bff.Dominio/Situacao/      SaudeDaColeta (entrada), CatalogoDaSituacao, MontadorDaSituacao
src/Backoffice.Bff.Aplicacao/Situacao/    portas e o caso de uso (paralelo, tempo máximo)
src/Backoffice.Bff.Infra/Modulos/         ClienteDosModulos (envio comum), SaudeHttp (Coletor e Simulador)
src/Backoffice.Bff.Api/Rotas/             RotasDaColeta (T00, T30, T31, T40 a T42)
dubles/respostas/coletor.json             saúde, alertas e fluxos do Coletor
tests/…/Aceitacao/SituacaoPassos.cs       situacao-e-coleta.feature
```

## Decisões (research)
- **R1**: `x-sem-corte` na T00 em vez de uma classe nova: a resposta é só de frases e cores, montada pelo BFF; o
  número técnico vai para o detalhe, que passa pelo corte. Uma classe nova pediria ADR e mudaria a matriz.
- **R2**: o MQD e o PCM ficam cinza sem consulta: não há saúde publicada que o BFF possa ler sem recalcular.
- **R3**: o envio aos módulos (cabeçalhos T-03, tempo máximo, falha vira "sem informação") passa para
  `ClienteDosModulos`, usado pela busca e pela situação.
- **R4**: o Simulador "responde" quando `GET /admin/instituicoes` dá 2xx no tempo máximo.
