# Especificação: Configuração do Coletor, com motivo e auditoria

> **Nota de 01/12/2026:** o perfil Configuração (`configuracao`) foi unificado na Engenharia ([ADR-011](../../docs/05-adr/ADR-011-configuracao-unificada-na-engenharia.md)). Esta spec guarda o texto da época; onde ela diz que a Configuração altera e a Engenharia só vê, hoje a Engenharia vê e altera, e o código `configuracao` é ignorado como perfil desconhecido.

**Branch**: `005-configuracao-do-coletor` · **Criada**: 2026-11-28 · **Situação**: Rascunho

**Entrada**: as telas T32 (Configuração do Coletor) e T33 (Instituições e endpoints da coleta) ainda respondiam 501 no
BFF. Esta spec liga os itens do Coletor no padrão de configuração da spec 004: ler com a versão, mudar com motivo e
`If-Match`, e auditar.

**Origem**: RN31, RN32, RN35, RN36, RN38, Q06, T32, T33, T53, C-07, C-08, `configuracao.feature` e
`configuracao-do-coletor.feature` (nova, à espera de aprovação).

## Clarifications

### Session 2026-11-28

Respondidas pela opção recomendada, sem pausa, como o dono do produto pede no Spec Kit.

- Q: Que itens entram? → A: As seis seções da configuração do Coletor (`coletor.cota`, `coletor.filtro-mqd`,
  `coletor.fluxos`, `coletor.semaforo`, `coletor.coleta`, `coletor.destinos-de-alerta`) e as transmissoras
  (`coletor.transmissoras.{organisationId}` e a coleção `coletor.transmissoras`).
- Q: De onde vem a versão? → A: Do `ETag` do Coletor, que confere o `If-Match` e responde 412 ou 428. O BFF repassa o
  `If-Match` da tela, sem versão própria (diferente do Simulador, que não tem ETag).
- Q: A T33 pede URL base, QCA e referência do certificado; o Coletor guarda só o nome e a situação. → A: Vale o
  contrato do Coletor (o ADR-010 dele tira endereço, certificado e QCA da transmissora). A tela mostra e muda o nome e a
  situação; os outros campos ficam para quando o Coletor os tiver. Nenhuma rota nova é pedida ao Coletor.
- Q: Como o motivo com acento chega ao Coletor? → A: Codificado por percentual, como o BFF recebe do portal; o
  cabeçalho HTTP não leva acento. A auditoria do BFF guarda o motivo decodificado.
- Q: Remover uma transmissora? → A: Não há remoção (C-08): `DELETE` responde 422 "Uma transmissora não é apagada. Use
  Inativar." e "Inativar" manda `ativa = false`.
- Q: O que o catálogo de itens (`GET /v1/configuracao/itens`) lista? → A: Nesta spec, só os itens do Coletor, com o
  valor e a versão de cada seção. Os outros módulos seguem com 501 até as specs deles.

## Cenários de uso e testes *(obrigatório)*

### História 1 — Mudar uma seção da configuração do Coletor (P1)
Caio (Configuração) abre a cota da coleta, muda o teto de 20% para 25% com motivo e salva. Vale na hora, o Coletor
recebe com a versão lida, o usuário e o motivo, e a auditoria guarda o antes e o depois.

### História 2 — Proteções (P1)
Sem motivo, 422 e nada vai ao Coletor. Teto maior que a parada, 422 com o campo e nada vai ao Coletor (RN38). Versão
mudada, 412. O Coletor recusa, 422 com a mensagem e os campos dele, e a tentativa auditada. Engenharia vê, mas não muda.

### História 3 — Cadastrar e inativar transmissoras (P1)
Caio cadastra uma transmissora pelo `organisationId` e o nome; repetida, 409. Inativar tira da coleta; não há apagar.

### História 4 — Catálogo do Coletor (P2)
Configuração e Engenharia veem as seis seções e as transmissoras numa lista só, com a última mudança de cada item.

### Casos de borda
- Seção que o Coletor não tem ou `organisationId` inválido: 501, como os itens ainda não ligados.
- Coletor fora do ar: 503 e nada auditado como aplicado.
- Corpo sem `valor`: 422.

## Requisitos *(obrigatório)*
- **FR-001**: `GET /v1/configuracao/itens/coletor.{secao}` e `coletor.transmissoras.{organisationId}` DEVEM devolver
  o valor do Coletor, o nome do item, a versão do Coletor no corpo e no `ETag`, e a última mudança aplicada.
- **FR-002**: `PUT` desses itens DEVE exigir `X-Motivo` (10 a 1000) e `If-Match`, conferir os limites da T32 e mandar
  ao Coletor `PUT /api/v1/configuracao/{secao}` ou `PATCH /api/v1/transmissoras/{organisationId}` com `If-Match`,
  `X-Usuario`, `X-Perfil` e `X-Motivo`.
- **FR-003**: `POST /v1/configuracao/colecoes/coletor.transmissoras` DEVE cadastrar no Coletor; repetida, 409.
- **FR-004**: `DELETE` de transmissora DEVE responder 422 sem chamar o Coletor.
- **FR-005**: Toda tentativa que chegou ao Coletor e foi aplicada ou recusada DEVE gerar um registro de auditoria.
- **FR-006**: `GET /v1/configuracao/itens?modulo=coletor` DEVE listar as seis seções e as transmissoras.
- **FR-007**: Só a Configuração muda; Engenharia e Configuração leem (`x-perfis`). T32 e T33 ganham as operações de
  listar e, na T33, de criar.

## Critérios de sucesso
- **SC-001**: Os cenários de `configuracao-do-coletor.feature` passam.
- **SC-002**: Domínio com 100% de linhas e ramos.
- **SC-003**: Contra o Coletor real (perfil `coletor` do compose), a T32 lê e muda a cota e a T33 lista as transmissoras.

## Premissas
- O Coletor valida as regras finais e devolve `errors` com `campo` e `mensagem` no 422.
