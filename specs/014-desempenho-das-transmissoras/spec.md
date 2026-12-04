# Especificação: Desempenho das transmissoras no BFF (T27)

**Criada**: 2026-12-04 · **Fonte**: API P-11 do Validador PCM (spec 002 dele, contrato 0.3.0) · **Telas**: T27

## O que muda
O menu PCM ganha a T27, que mostra o desempenho das transmissoras pela regra oficial da PCM (disponibilidade, P95 contra o SLA da classe, situação do dia e do mês, limites, erros e chamadas de exemplo), calculado pelo Validador PCM com a medição da instituição.

## Requisitos
- **FR-001**: O BFF MUST oferecer `GET /v1/pcm/desempenho/transmissoras`, `/endpoints`, `/dias`, `/horas`, `/erros` e `/evidencias`, só para a Engenharia, repassando ao Validador PCM os parâmetros presentes, como vieram (um `endpoint` vazio é o endpoint desconhecido).
- **FR-002**: Nas listas de bancos e de endpoints, o BFF MUST pôr o `nome` do banco a partir do cadastro de transmissoras do Coletor; sem cadastro, `nome` nulo.
- **FR-003**: Um 422 do Validador PCM MUST voltar como 422 com os mesmos campos em `errors[]`; outro erro, 503.
- **FR-004**: Os campos são da classe `agregado`, menos as chamadas de exemplo, da classe `tecnico`; campo fora do contrato é cortado.

## Cenários
[desempenho-das-transmissoras.feature](../../docs/01-requisitos/gherkin/desempenho-das-transmissoras.feature).
