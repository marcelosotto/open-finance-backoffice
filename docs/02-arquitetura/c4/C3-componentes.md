# C3 — Componentes do BFF

Níveis: [C1 — Contexto](C1-contexto.md) · [C2 — Contêineres](C2-conteineres.md) · [C4 — Código](C4-codigo.md)

```mermaid
flowchart TB
  portal["Portal interno"]

  subgraph bff["BFF"]
    auth["<b>Identidade</b><br/><small>token do portal ou modo local</small>"]
    pol["<b>Matriz</b><br/><small>rota × perfil · corte por classe de campo</small>"]
    log["<b>Redação de log</b><br/><small>tira documento, conta e corpo</small>"]

    subgraph rotas["Rotas /v1"]
      ra["Atendimento"]
      re["Engenharia"]
      rm["Menus MQD, PCM,<br/>Coletor, Simulador"]
      rc["Configuração"]
    end

    busca["<b>Orquestrador da busca</b><br/><small>paralelo, 3 s por módulo, degradação</small>"]
    pse["<b>Pseudonimizador</b><br/><small>componente do Coletor · todas as versões da chave</small>"]
    sem["<b>Semáforo do cliente</b>"]
    lt["<b>Linha do tempo</b><br/><small>agrupa fatos · catálogo de frases</small>"]
    esc["<b>Escalonamento</b><br/><small>caso, chamado, caixa de saída</small>"]
    corpo["<b>Corpo</b><br/><small>mascarado · bruto com justificativa</small>"]
    cfg["<b>Configuração</b><br/><small>catálogo de itens, aplicação<br/>na hora, auditoria</small>"]
    aud["<b>Auditoria e acessos</b><br/><small>só inserção</small>"]

    subgraph adap["Adaptadores de módulo"]
      amqd["MQD"]
      apcm["PCM"]
      acol["Coletor"]
      asim["Simulador<br/><small>traduz { erros: [] }</small>"]
    end
    ach["Ferramenta de chamados<br/><small>real ou falsa no local</small>"]
  end

  mg[("MongoDB do BFF")]

  portal --> auth --> pol --> rotas
  ra --> busca --> pse
  busca --> amqd & apcm & acol
  busca --> sem --> lt
  ra --> esc --> ach
  re --> busca
  re --> corpo --> amqd
  rm --> amqd & apcm & acol & asim
  rc --> cfg --> amqd & apcm & acol & asim
  busca & esc & corpo & cfg --> aud
  busca & esc & cfg & aud --> mg
```

<!-- svg: 02-arquitetura--c4--C3-componentes--1.svg --><sub>🔍 [Abrir o diagrama em tela cheia (SVG, com zoom)](../../diagramas/02-arquitetura--c4--C3-componentes--1.svg)</sub>

| Componente | Responsabilidade | Regras |
|---|---|---|
| Identidade | Confere o token do portal (assinatura, emissor, público, validade) ou, no modo local, lê `X-Perfil-Teste` e `X-Usuario-Teste` | [RN01](../../01-requisitos/regras-de-negocio.md#rn01), [RN05](../../01-requisitos/regras-de-negocio.md#rn05) |
| Matriz | Libera a rota pelo perfil e corta da resposta os campos de classe proibida. A tabela vem do `x-perfis` e do `x-classe` do OpenAPI, gerada no build | [RN02](../../01-requisitos/regras-de-negocio.md#rn02) a [RN04](../../01-requisitos/regras-de-negocio.md#rn04), [ADR-004](../../05-adr/ADR-004-perfis-e-matriz.md) |
| Redação de log | Nenhum corpo de pedido de busca, nenhum corpo de resposta de módulo e nenhum campo marcado como pessoal vai para log ou trace | [PR05](../../00-visao-geral/premissas.md#pr05), [RNF02](../../01-requisitos/requisitos.md#rnf02) |
| Orquestrador da busca | Valida o critério, pede o pseudônimo, chama os três módulos em paralelo e junta. Registra a busca e o acesso | [RN10](../../01-requisitos/regras-de-negocio.md#rn10) a [RN17](../../01-requisitos/regras-de-negocio.md#rn17) |
| Pseudonimizador | Usa o componente de pseudônimo do Coletor: normaliza, calcula o HMAC com cada versão válida da chave e descarta o valor em claro | [RN12](../../01-requisitos/regras-de-negocio.md#rn12), [RN13](../../01-requisitos/regras-de-negocio.md#rn13), [ADR-005](../../05-adr/ADR-005-pseudonimo-na-busca.md) |
| Semáforo do cliente | Calcula a cor por banco × produto e a do caso | [RN18](../../01-requisitos/regras-de-negocio.md#rn18) a [RN21](../../01-requisitos/regras-de-negocio.md#rn21) |
| Linha do tempo | Transforma fatos em frases do catálogo, agrupa e escolhe o "o que dizer" | [RN22](../../01-requisitos/regras-de-negocio.md#rn22) a [RN27](../../01-requisitos/regras-de-negocio.md#rn27), [ADR-008](../../05-adr/ADR-008-frases-do-atendimento-no-bff.md) |
| Escalonamento | Transforma a busca em caso, monta o chamado sem dado do cliente e usa a caixa de saída para o reenvio | [RN28](../../01-requisitos/regras-de-negocio.md#rn28) a [RN30a](../../01-requisitos/regras-de-negocio.md#rn30a) |
| Corpo | Corpo mascarado pelo MQD; bruto com justificativa, janela de 7 dias e acesso de 15 min | [RN43](../../01-requisitos/regras-de-negocio.md#rn43) a [RN45](../../01-requisitos/regras-de-negocio.md#rn45) |
| Configuração | Catálogo de itens com módulo dono e rota no módulo; aplicação na hora com `If-Match`, `X-Usuario` e `X-Motivo`; operações do Simulador (massa, consentimentos, receptoras) | [RN31](../../01-requisitos/regras-de-negocio.md#rn31), [RN32](../../01-requisitos/regras-de-negocio.md#rn32), [RN35](../../01-requisitos/regras-de-negocio.md#rn35) a [RN40a](../../01-requisitos/regras-de-negocio.md#rn40a) |
| Auditoria e acessos | Registro imutável de mudanças, de buscas, de casos e de corpo bruto | [RN16](../../01-requisitos/regras-de-negocio.md#rn16), [RN36](../../01-requisitos/regras-de-negocio.md#rn36) |
| Adaptadores de módulo | Cliente HTTP por módulo, com tempo máximo, disjuntor, `X-Correlation-Id`, `X-Usuario` e tradução de erro para `application/problem+json` | [T-02](../../01-requisitos/apis-necessarias-dos-modulos.md#t-02) a [T-05](../../01-requisitos/apis-necessarias-dos-modulos.md#t-05) |
| Ferramenta de chamados | Interface única; a implementação real depende do time de infra. No local, uma ferramenta falsa grava o chamado no MongoDB e devolve um número `LOCAL-nnnn` | [Q01](../../07-gerenciamento/perguntas.md#q01) |
