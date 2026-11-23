# ADR-009: Cenários Gherkin executados com Reqnroll

**Status:** Proposto
**Data:** 2026-11-23

## Contexto
Os cenários em [gherkin](../01-requisitos/gherkin/) são a especificação por perfil. Os módulos usam Reqnroll em .NET.

## Decisão
- Os `.feature` deste repositório são executados com **Reqnroll**, contra o BFF no ambiente local, com os dublês dos módulos e a ferramenta de chamados falsa.
- Os passos usam o perfil fixo de teste por cabeçalho ([RN05](../01-requisitos/regras-de-negocio.md#rn05)).
- Depois de todos os cenários, roda a varredura de privacidade nos logs e no MongoDB do BFF ([RNF02](../01-requisitos/requisitos.md#rnf02)).

## Consequências
- O Gherkin aprovado vem antes da implementação de cada spec.
- Os textos das telas nos cenários são os do [catálogo de frases](../08-telas/catalogo-de-frases.md) e das [telas](../08-telas/README.md): mudar um texto quebra o cenário de propósito.
