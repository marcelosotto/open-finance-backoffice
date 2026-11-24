# C1 — Contexto

Níveis: [C2 — Contêineres](C2-conteineres.md) · [C3 — Componentes](C3-componentes.md) · [C4 — Código](C4-codigo.md)

```mermaid
flowchart TB
  at(["<b>Atendimento (N1)</b><br/><small>busca o cliente e escala</small>"])
  cf(["<b>Configuração</b><br/><small>altera a plataforma, sem ver cliente</small>"])
  en(["<b>Engenharia</b><br/><small>investiga a fundo</small>"])

  portal["<b>Portal interno da instituição</b><br/><small>login, perfis, permissões, menu<br/>design system corporativo (React)</small>"]

  bff["<b>BFF do back-office</b><br/><small>este repositório<br/>matriz, frases, auditoria</small>"]

  subgraph plat["Plataforma de consumo de Open Finance"]
    mqd["<b>Validador MQD</b>"]
    pcm["<b>Validador PCM</b>"]
    col["<b>Coletor</b>"]
    sim["<b>Simulador</b><br/><small>só local e homologação</small>"]
  end

  cofre[("<b>Cofre de segredos</b><br/><small>chave do HMAC</small>")]
  cham["<b>Ferramenta de chamados</b><br/><small>a definir (infra)</small>"]

  at & cf & en --> portal
  portal -->|"HTTPS · token do usuário<br/>com o perfil"| bff
  bff -->|"consulta e configuração"| mqd & pcm & col & sim
  bff -->|"lê a chave pelo componente<br/>de pseudônimo do Coletor"| cofre
  bff -->|"abre chamado preenchido"| cham
```

<!-- svg: 02-arquitetura--c4--C1-contexto--1.svg --><sub>🔍 [Abrir o diagrama em tela cheia (SVG, com zoom)](../../diagramas/02-arquitetura--c4--C1-contexto--1.svg)</sub>

| Elemento | Papel |
|---|---|
| Portal interno da instituição | Já existe. Faz o login, guarda os perfis e desenha as telas descritas em [telas](../../08-telas/README.md). Só fala com o BFF ([ADR-002](../../05-adr/ADR-002-telas-no-portal-interno.md)) |
| BFF do back-office | Recebe a identidade e o perfil, aplica a [matriz](../../01-requisitos/matriz-de-permissoes.md), junta os módulos e traduz para as telas ([ADR-001](../../05-adr/ADR-001-bff-unico.md)) |
| Validador MQD | Qualidade do conteúdo das respostas, nos dois papéis; corpo mascarado e bruto (7 dias) |
| Validador PCM | Métricas de cada chamada, prazos, pareamento e ocorrências; cadastro de participantes |
| Coletor | Consentimentos e fluxos da coleta ativa, saúde, cota e filtros da biblioteca; dono da função do HMAC |
| Simulador | Faz o papel das outras instituições fora de produção |
| Cofre de segredos | Guarda a chave única do HMAC, versionada ([ADR-005](../../05-adr/ADR-005-pseudonimo-na-busca.md)) |
| Ferramenta de chamados | Recebe o chamado do botão "Escalar para Engenharia". Qual ferramenta é depende do time de infra ([Q01](../../07-gerenciamento/perguntas.md#q01)) |

**Fora do contexto:** a PCM oficial, o MQD oficial, o fornecedor de Open Finance e as outras instituições. O BFF nunca fala com eles: tudo chega pelos módulos.
