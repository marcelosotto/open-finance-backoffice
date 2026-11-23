# Estratégia de testes

Relacionados: [requisitos](../01-requisitos/requisitos.md) · [Gherkin](../01-requisitos/gherkin/) · [ADR-009](../05-adr/ADR-009-gherkin-reqnroll.md) · [execução local](../02-arquitetura/execucao-local.md)

## Pirâmide
| Nível | O que cobre | Ferramenta | Meta |
|---|---|---|---|
| Domínio | Semáforo do cliente, agrupamento e escolha de frases, máquina de estados da proposta e do chamado, validação de critério (CPF, CNPJ alfanumérico, `consentId`, UUID, conta), detecção de documento na observação | xUnit | 100% de linhas e ramos |
| Aplicação | Casos de uso com portas falsas (módulos, pseudonimizador, ferramenta de chamados, relógio) | xUnit | 90% |
| Contrato do BFF | Lint do `openapi/bff.yaml`; resposta real conferida contra o contrato; toda operação com `x-perfis` e toda propriedade com `x-classe` | Lint de OpenAPI e teste de contrato | 100% das rotas |
| Corte por perfil | Para cada rota e cada perfil, a resposta não tem campo de classe proibida ([RNF03](../01-requisitos/requisitos.md#rnf03)) | Teste gerado do `x-classe` | 100% das rotas × 3 perfis |
| Adaptadores | Cada adaptador contra o OpenAPI publicado pelo módulo ([T-01](../01-requisitos/apis-necessarias-dos-modulos.md#t-01)); enquanto não houver, contra o dublê | Teste de contrato do consumidor | 100% dos pedidos M, P, C e S usados |
| Integração | MongoDB real (transações, TTL, índice único parcial do chamado, auditoria só de inserção) | Testcontainers | Fluxos das sequências 01 a 04 |
| Aceitação | Os `.feature` por perfil, no `docker compose`, com dublês e ferramenta de chamados falsa | Reqnroll | 100% dos cenários |
| Privacidade | Varredura de CPF, CNPJ e conta de teste nos logs, traces e MongoDB do BFF depois da aceitação ([RNF02](../01-requisitos/requisitos.md#rnf02)) | Script no CI | Zero ocorrências |
| Pseudônimo | O BFF e a biblioteca de captura dão o mesmo HMAC para os mesmos valores de teste ([ADR-005](../05-adr/ADR-005-pseudonimo-na-busca.md)) | Teste com a chave falsa fixa | 100% dos casos de normalização |
| Carga | Busca do Atendimento a 4 s no p95 com módulos a 3 s ([RNF01](../01-requisitos/requisitos.md#rnf01)) | k6 | Antes de produção |
| Anonimato | Busca por palavra inteira, sem diferenciar maiúsculas, dos termos proibidos em todo arquivo e mensagem de commit | Gancho e job do CI | Zero ocorrências |

## Dados de teste
- CPFs e CNPJs válidos de teste, gerados, nunca de pessoas reais. A massa do Simulador fornece clientes fictícios.
- Instituições: Banco Alfa, Banco Beta, Banco Gama e as do Simulador.
- Chave do HMAC falsa e fixa, versão `local-1` (e `local-2` para o teste de troca de chave).
- Relógio fixo nos testes de semáforo e de vencimento (busca de 24 h, proposta de 7 dias, acesso de 15 min).

## Portões de CI
Formatação, análise estática, testes com cobertura, lint e contrato do OpenAPI, corte por perfil, aceitação no compose, varredura de privacidade e varredura de anonimato.
