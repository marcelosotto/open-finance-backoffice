# Especificação: Situação da plataforma e detalhe da coleta

> **Nota de 01/12/2026:** o perfil Configuração (`configuracao`) foi unificado na Engenharia ([ADR-011](../../docs/05-adr/ADR-011-configuracao-unificada-na-engenharia.md)). Esta spec guarda o texto da época; onde ela diz que a Configuração altera e a Engenharia só vê, hoje a Engenharia vê e altera, e o código `configuracao` é ignorado como perfil desconhecido.

**Branch**: `003-situacao-e-coleta` (a partir da `main` em `178f1c6`)

**Criada**: 2026-11-27

**Situação**: Rascunho

**Entrada**: item 3 da "Primeira entrega visível" (`docs/07-gerenciamento/sequencia-de-specs.md`): no BFF, a T00
(situação da plataforma) e o detalhe técnico da coleta para a Engenharia (T30, T31), com os bancos, perfis e cenários
do Simulador (T40 a T42). Fontes: API de operação do Coletor 0.2.0 (`/api/v1/saude`, `/api/v1/alertas`,
`/api/v1/fluxos`) e a administração do Simulador (S-01).

**Origem**: T00, T30, T31, T40 a T42, PR04, PR06, PR12, RN14, RN19, RN40, RN50 a RN52, RNF01, RNF05, C-05, C-06, C-10,
S-01, ADR-008, ADR-010 e `situacao-e-coleta.feature` (nova, à espera de aprovação).

## Clarifications

### Session 2026-11-27

Respondidas pela opção recomendada, sem pausa, como o dono do produto pede no Spec Kit.

- Q: Que rota alimenta a T00, se o contrato não tem nenhuma? → A: `GET /v1/situacao`, para os três perfis, com
  `x-sem-corte: true`: a resposta só tem cores e frases sobre a plataforma, sem dado de cliente, identificador nem
  número técnico, e a T00 é de todos (A, E, C). Os números ficam no detalhe (`GET /v1/coletor/saude`, classe
  `agregado`), que passa pelo corte.
- Q: De onde saem as frases da T00, se o catálogo não as tinha? → A: Seção nova "Situação da plataforma" no
  catálogo (`ST-nn` e `SD-nn`), revisada como o resto do catálogo (RN27). O motivo do Coletor (texto técnico) não
  vai para a T00; vai só para o detalhe.
- Q: Como o MQD e o PCM entram, se ainda não informam a saúde? → A: Cinza, "Ainda sem informação." (ST-08), sem
  consultar o módulo nesta spec, como diz a sequência de specs; quando a saúde deles existir, o bloco passa a vir do
  módulo.
- Q: O que entra de T31 a T33? → A: Só a leitura da T31 (`GET /v1/coletor/fluxos`). Reativar fluxos (escrita com
  motivo e auditoria) e a configuração do Coletor (T32, T33 pelo catálogo de itens) ficam para a spec
  `configuracao-e-auditoria`, que traz a auditoria.
- Q: Quando o banco amarelo é "atraso" e quando é "instabilidade"? → A: atraso de 15 minutos ou mais (o limite de
  RN19) vira "atraso"; abaixo disso, "instabilidade". A cor continua a do Coletor.

## Cenários de uso e testes *(obrigatório)*

### História 1 — Ver se a plataforma está de pé (P1)
Bruna abre o portal e vê a cor geral, um bloco por parte da plataforma (Coleta, Simulador, Qualidade e Métricas),
os bancos e o que dizer ao cliente, tudo em frases.

**Teste independente**: `GET /v1/situacao` com o Coletor e o Simulador falsos em vários estados.

**Cenários de aceite**: os de `situacao-e-coleta.feature` "Tudo certo, com informação faltando", "Banco com
atraso", "Coleta parada num banco", "Simulador não responde", "Ambiente sem Simulador" e "Todos os perfis veem a
situação".

### História 2 — Degradar sem derrubar a tela (P1)
Com o Coletor fora do ar ou lento, o bloco Coleta fica cinza e o resto da tela continua; a resposta sai em até 4 s.

**Cenários de aceite**: "Coletor fora do ar".

### História 3 — Copiar o resumo para a engenharia (P2)
A resposta traz pronto o texto de "Copiar resumo para a engenharia": hora, cor e frase de cada bloco e banco, sem
nada técnico.

**Cenários de aceite**: "Resumo para a engenharia sem nada técnico".

### História 4 — Detalhe técnico da coleta e o Simulador (P2)
A Engenharia (e a Configuração, nos painéis agregados, RN52) vê a saúde do Coletor com números e alertas abertos;
a Engenharia vê os fluxos em quarentena ou bloqueados; Configuração e Engenharia veem bancos, perfis e cenários do
Simulador.

**Cenários de aceite**: "Detalhe técnico da coleta", "Atendimento não vê o detalhe técnico", "Fluxos em quarentena
para a Engenharia", "Fluxos sem estado", "Bancos do Simulador para a Configuração" e "Simulador fora do ar na lista
de bancos".

### Casos de borda
- Coletor responde sem transmissoras: bloco pela cor do Coletor; sem banco apontado, ST-05 se não for verde.
- Alertas não respondem: a saúde sai sem "desde"; não é módulo fora do ar.
- Simulador não configurado: sem bloco Simulador na T00 (RN40) e 404 nas rotas `/v1/simulador/*`.
- Cor desconhecida do Coletor: tratada como cinza (sem informação), nunca verde.
- Atraso abaixo de 60 minutos: "{n} minutos"; de 60 em diante, horas arredondadas para cima.

## Requisitos *(obrigatório)*

### Requisitos funcionais
- **FR-001**: `GET /v1/situacao` DEVE devolver a cor geral, a frase geral, `informacaoFaltando`, os blocos, os
  bancos, o "o que dizer" e o resumo para copiar, para os três perfis.
- **FR-002**: A cor do bloco Coleta e a de cada banco DEVEM ser as do Coletor (`/api/v1/saude`), sem recalcular
  (PR04); a frase sai do catálogo `ST-nn` pela cor e pelo atraso.
- **FR-003**: O bloco Coleta DEVE trazer "desde HH:MM" do alerta aberto mais antigo de nível amarelo ou vermelho do
  pior banco (ou do Coletor) (`/api/v1/alertas?estado=aberto`), no horário de Brasília.
- **FR-004**: O bloco Simulador DEVE existir só com o Simulador configurado (RN40): verde se
  `GET /admin/instituicoes` responde, vermelho se não.
- **FR-005**: MQD e PCM DEVEM sair cinza com "Ainda sem informação." (ST-08).
- **FR-006**: Módulo fora do ar ou acima do tempo máximo (3 s) DEVE deixar o bloco cinza com ST-09, sem derrubar a
  resposta (PR12, RN14).
- **FR-007**: A cor geral DEVE ser a pior dos blocos; cinza não piora, mas impede o "tudo certo" (RN19).
- **FR-008**: O "o que dizer" DEVE vir de `SD-nn` pelo pior banco, com "Vimos também algo em mais N banco(s)."
- **FR-009**: O resumo para copiar DEVE seguir o catálogo e não ter identificador, status HTTP nem nome de campo.
- **FR-010**: `GET /v1/coletor/saude` DEVE devolver o semáforo, o motivo, as transmissoras com os números, a
  captura, o envio, a base de transações, as instâncias e os alertas abertos, sem `organisationId`; Coletor fora do
  ar, 503.
- **FR-011**: `GET /v1/coletor/fluxos` DEVE exigir `estado` (`em_quarentena` ou `bloqueado`, 422 sem ele) e repassar
  `transmissora`, `familia`, `cursor` e `limite` ao Coletor.
- **FR-012**: `GET /v1/simulador/bancos`, `/perfis` e `/cenarios` DEVEM ler a administração do Simulador (S-01);
  sem Simulador, 404; fora do ar, 503.
- **FR-013**: Os dublês DEVEM servir a saúde, os alertas e os fluxos do Coletor para o ambiente local.

### Entidades principais
- **Saúde da coleta**: semáforo, transmissoras (nome, cor, atraso, quarentena, bloqueados) e alertas abertos.
- **Situação da plataforma**: cor geral, frase, blocos, bancos, o que dizer e resumo.

## Critérios de sucesso *(obrigatório)*
- **SC-001**: 100% dos cenários de `situacao-e-coleta.feature` passam.
- **SC-002**: Com o Coletor fora do ar, `GET /v1/situacao` responde em até 4 s (RNF01, RNF05).
- **SC-003**: Domínio com 100% de linhas e ramos.

## Premissas
- A cor do Coletor tem só verde, amarelo e vermelho (contrato 0.2.0); o cinza é do BFF.
- O Simulador responde na porta de administração sem token no local.
- O `X-Perfil` enviado aos módulos segue a regra da spec 002.
