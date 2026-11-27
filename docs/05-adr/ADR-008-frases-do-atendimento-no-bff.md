# ADR-008: Frases do Atendimento geradas no BFF, de um catálogo versionado

**Status:** Proposto
**Data:** 2026-11-23

## Contexto
O Atendimento não pode ver nada técnico: nem JSON, nem status HTTP ([PR06](../00-visao-geral/premissas.md#pr06)). A mesma situação (por exemplo, 429 do Banco Alfa) precisa virar sempre a mesma frase, em qualquer tela e no texto para copiar. O texto dito ao cliente tem peso: não pode prometer o que a regra oficial não garante nem culpar o cliente.

## Decisão
- As frases saem do **BFF**, de um **catálogo versionado** no repositório ([catálogo de frases](../08-telas/catalogo-de-frases.md)).
- Cada frase tem código (`FR-nn`), o fato de origem (status oficial, código de erro, desfecho, resultado de validação), o texto com marcadores (`{banco}`, `{produto}`, `{quando}`, `{quantidade}`) e a versão do catálogo.
- A resposta leva o código e a versão, para a Engenharia saber de onde veio cada frase. A tela do Atendimento mostra só o texto.
- Mudar uma frase é mudança de código com revisão; a Configuração não edita frases ([RN27](../01-requisitos/regras-de-negocio.md#rn27)).
- Um fato sem frase no catálogo vira a frase genérica `FR-99` e um alerta informativo para a Engenharia completar o catálogo.

## Alternativas consideradas
- **Frases no portal:** o portal precisaria conhecer status e códigos do Open Finance, e o texto para copiar seria outro.
- **Frases editáveis pela Configuração:** rápido, mas o texto dito ao cliente passaria sem revisão.
- **Frases geradas por modelo de linguagem:** texto variável, difícil de testar e de auditar.

## Consequências
- Cada fato novo dos módulos precisa de frase. O teste de cobertura do catálogo lista os fatos sem frase.
- O catálogo é a fonte também do texto para copiar ao escalar ([RN28](../01-requisitos/regras-de-negocio.md#rn28)). Mudado em 2026-11-27: sem chamado (decisão do usuário).
