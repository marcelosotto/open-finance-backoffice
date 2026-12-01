# Especificação: Mudar um banco do Simulador, com motivo e auditoria

> **Nota de 01/12/2026:** o perfil Configuração (`configuracao`) foi unificado na Engenharia ([ADR-011](../../docs/05-adr/ADR-011-configuracao-unificada-na-engenharia.md)). Esta spec guarda o texto da época; onde ela diz que a Configuração altera e a Engenharia só vê, hoje a Engenharia vê e altera, e o código `configuracao` é ignorado como perfil desconhecido.

**Branch**: `004-alteracao-do-simulador` (sobre `portal-no-compose`, ainda sem merge) · **Criada**: 2026-11-27 ·
**Situação**: Rascunho

**Entrada**: o que falta no BFF para a spec 002 `simulador` do portal (linha 5 da "Primeira entrega visível"):
mudar um cenário de um banco simulado pela tela. É um recorte da `configuracao-e-auditoria` só para o Simulador.

**Origem**: RN31, RN32, RN35, RN36, RN40, RN40a, PR08, Q06, T40, T42, T53, S-01, T-03, T-04, sequência 03 e
`alteracao-do-simulador.feature` (nova, à espera de aprovação; cobre também o cenário "Mudar um banco do Simulador"
de `configuracao.feature`).

## Clarifications

### Session 2026-11-27

Respondidas pela opção recomendada, sem pausa, como o dono do produto pede no Spec Kit.

- Q: Que itens entram? → A: Só `simulador.instituicoes.{endereco}`: o perfil de comportamento do banco e as
  anomalias ligadas. Os demais itens do catálogo seguem com 501 até a `configuracao-e-auditoria`.
- Q: Como fica o `If-Match`, se o Simulador não devolve ETag? → A: O BFF calcula a versão do item (hash do valor
  lido) e a confere antes de mudar, lendo de novo o Simulador (T-04 do lado do BFF). Versão mudada, 412; sem
  `If-Match`, 428.
- Q: Como o Simulador sabe quem mudou? → A: Pelo cabeçalho dele, `x-sim-autor`, com o usuário do portal
  (RN40, `configuracao.feature`).
- Q: Onde fica a auditoria? → A: Na coleção `auditoria` do MongoDB do BFF, só de inserção, com quem, quando, antes,
  depois, motivo, resultado e `correlationId` (RN36, modelo de dados); `GET /v1/configuracao/auditoria` lê.
- Q: Como se muda o perfil, se o Simulador não deixa editar o campo `perfil`? → A: O perfil é fixo no Simulador; o
  que muda é o `comportamento`. O BFF manda o comportamento do perfil escolhido no catálogo
  (`/admin/perfis-de-comportamento`) como JSON Merge Patch (RFC 7386, o que sai vira `null`) e mostra o perfil
  efetivo: o do catálogo com o mesmo comportamento (sem contar a ordem das chaves), ou "personalizado".
- Q: Que frase sai sem motivo? → A: "Escreva o motivo da mudança" (`configuracao.feature`), com 422; o motivo tem
  de 10 a 1000 caracteres (`X-Motivo` no contrato).

## Cenários de uso e testes *(obrigatório)*

### História 1 — Mudar o perfil de um banco simulado (P1)
Caio (Configuração) abre o banco e muda o perfil de "lento" para "instavel", com motivo. Vale na hora, o
Simulador recebe com `x-sim-autor` e a auditoria guarda o antes e o depois.

### História 2 — Ligar e desligar anomalias de um banco (P1)
Caio liga a anomalia "revogado-com-403" no banco; o BFF chama só o que mudou.

### História 3 — Proteções (P1)
Sem motivo, 422 e nada vai ao Simulador; versão mudada, 412; o Simulador recusa, 422 com a mensagem dele e a
tentativa auditada; Engenharia vê, mas não muda (403).

### História 4 — Auditoria (P2)
Configuração e Engenharia leem quem mudou o quê, quando e por quê.

### Casos de borda
- Chave de outro módulo: 501, como antes.
- Endereço inválido ou banco inexistente: 404.
- Simulador fora do ar: 503 e nada auditado como aplicado.
- Corpo sem `valor` ou com tipos errados: 422.

## Requisitos *(obrigatório)*
- **FR-001**: `GET /v1/configuracao/itens/simulador.instituicoes.{endereco}` DEVE devolver nome, perfil, situação e
  anomalias ligadas, com a versão no corpo e no `ETag`.
- **FR-002**: `PUT` do mesmo item DEVE exigir `X-Motivo` (10 a 1000) e `If-Match`, conferir a versão e aplicar no
  Simulador só o que mudou (perfil por `PATCH /admin/instituicoes/{endereco}`; anomalias por `ligar`/`desligar`).
- **FR-003**: Toda tentativa aplicada ou recusada pelo módulo DEVE gerar um registro de auditoria imutável.
- **FR-004**: `GET /v1/configuracao/auditoria` DEVE listar os registros do mais novo para o mais antigo, com filtro
  por `chave` e `limite`.
- **FR-005**: Só a Configuração muda; Engenharia e Configuração leem (`x-perfis` do contrato).

## Critérios de sucesso
- **SC-001**: Os cenários de `alteracao-do-simulador.feature` passam.
- **SC-002**: Domínio com 100% de linhas e ramos.

## Premissas
- O Simulador valida o perfil e a anomalia e responde 4xx quando não aceita.
