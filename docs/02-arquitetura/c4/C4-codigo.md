# C4 — Código

Níveis: [C1 — Contexto](C1-contexto.md) · [C2 — Contêineres](C2-conteineres.md) · [C3 — Componentes](C3-componentes.md)

Proposta de organização para quando a implementação começar. Nada aqui é código de produção: é o mapa que as specs vão seguir.

## Projetos
```mermaid
flowchart LR
  api["<b>Backoffice.Bff.Api</b><br/><small>rotas /v1, identidade, matriz,<br/>Swagger UI, problem+json</small>"]
  app["<b>Backoffice.Bff.Aplicacao</b><br/><small>casos de uso: buscar, escalar,<br/>detalhar, propor, aprovar</small>"]
  dom["<b>Backoffice.Bff.Dominio</b><br/><small>perfis, semáforo, frases,<br/>proposta, auditoria</small>"]
  inf["<b>Backoffice.Bff.Infra</b><br/><small>MongoDB, adaptadores dos módulos,<br/>ferramenta de chamados, pseudonimizador</small>"]
  tst["<b>tests/</b><br/><small>domínio, contrato, Gherkin (Reqnroll),<br/>integração com Testcontainers</small>"]

  api --> app --> dom
  inf --> app
  api --> inf
  tst -.-> api & app & dom & inf
```

| Projeto | Pode depender de | Não pode depender de |
|---|---|---|
| `Dominio` | nada externo | HTTP, MongoDB, relógio do sistema |
| `Aplicacao` | `Dominio` | `Infra`, `Api` |
| `Infra` | `Aplicacao`, `Dominio` | `Api` |
| `Api` | todos | — |

## Domínio
```mermaid
classDiagram
  class Usuario {
    +string Id
    +string Nome
    +Perfil[] Perfis
    +Pode(Acao) bool
  }
  class Perfil {
    <<enum>>
    atendimento
    configuracao
    engenharia
  }
  class Busca {
    +string BuscaId
    +TipoDeCriterio Tipo
    +string CriterioMascarado
    +Pseudonimo[] Pseudonimos
    +string ConsentId
    +string FapiInteractionId
    +DateTime CriadaEm
    +DateTime ExpiraEm
  }
  class Pseudonimo {
    +string Hash
    +string HmacKeyVersion
    +string Tipo "documento ou conta"
  }
  class ResultadoDoCliente {
    +Cor CorGeral
    +BancoProduto[] Itens
    +Frase[] LinhaDoTempo
    +Frase OQueDizer
    +AvisoDeModulo[] Avisos
  }
  class BancoProduto {
    +string Banco
    +string Produto
    +string Direcao "trouxe ou levou"
    +Cor Cor
    +Frase Motivo
  }
  class Cor {
    <<enum>>
    verde
    amarelo
    vermelho
    cinza
  }
  class Frase {
    +string Codigo "FR-nn"
    +string VersaoDoCatalogo
    +string Texto
    +DateTime Quando
  }
  class Caso {
    +string CasoId
    +string BuscaId
    +Pseudonimo[] Pseudonimos
    +string EscaladoPor
  }
  class Chamado {
    +string ChamadoId
    +string CasoId
    +string NumeroExterno
    +SituacaoDoChamado Situacao
    +int Tentativas
  }
  class ItemDeConfiguracao {
    +string Chave
    +string Modulo
    +bool PedeSegundoAprovador
  }
  class Proposta {
    +string PropostaId
    +string Chave
    +string VersaoBase
    +json Antes
    +json Depois
    +string Motivo
    +string PropostoPor
    +SituacaoDaProposta Situacao
    +Aprovar(Usuario)
    +Recusar(Usuario, string)
  }
  class RegistroDeAuditoria {
    +string Id
    +string PropostoPor
    +string AprovadoPor
    +DateTime Quando
    +string Modulo
    +string Chave
    +json Antes
    +json Depois
    +string Motivo
    +string Resultado
  }
  class AcessoAoCorpo {
    +string AcessoId
    +string FapiInteractionId
    +string Usuario
    +Justificativa Justificativa
    +DateTime ExpiraEm
  }
  class Justificativa {
    +string Motivo
    +string Chamado
  }

  Usuario --> Perfil
  Busca --> Pseudonimo
  ResultadoDoCliente --> BancoProduto
  BancoProduto --> Cor
  ResultadoDoCliente --> Frase
  Caso --> Busca
  Chamado --> Caso
  Proposta --> ItemDeConfiguracao
  RegistroDeAuditoria --> Proposta
  AcessoAoCorpo --> Justificativa
```

## Portas (interfaces)
| Interface | Implementação | Usada por |
|---|---|---|
| `IClienteMqd` | HTTP para a API do Validador MQD | Busca, detalhe, corpo, menus, configuração |
| `IClientePcm` | HTTP para a API do Validador PCM | Busca, detalhe, menus, configuração, nomes dos bancos |
| `IClienteColetor` | HTTP para a API de operação do Coletor | Busca, menus, configuração |
| `IClienteSimulador` | HTTP para a administração do Simulador | Menu Simulador, configuração |
| `IPseudonimizador` | Componente de pseudônimo do Coletor ([C-02](../../01-requisitos/apis-necessarias-dos-modulos.md#c-02)); no local, chave falsa fixa | Busca |
| `IFerramentaDeChamados` | A definir pelo time de infra; no local, falsa | Escalonamento |
| `IRelogio` | Relógio do sistema; nos testes, fixo | Semáforo, vencimentos |
| `IRepositorio*` | MongoDB | Buscas, casos, chamados, propostas, auditoria, acessos |

## Estado das entidades
```mermaid
stateDiagram-v2
  [*] --> PENDENTE: proposta de item com segundo aprovador
  [*] --> APLICADA: item sem segundo aprovador, aceito pelo módulo
  PENDENTE --> APLICADA: aprovada e aceita pelo módulo
  PENDENTE --> RECUSADA: segundo aprovador recusa
  PENDENTE --> CANCELADA: quem propôs cancela
  PENDENTE --> VENCIDA: 7 dias sem decisão
  PENDENTE --> DESATUALIZADA: versão mudou antes de aplicar
  PENDENTE --> RECUSADA_PELO_MODULO: módulo responde 422
  APLICADA --> [*]
```

```mermaid
stateDiagram-v2
  [*] --> PENDENTE_DE_ENVIO: escalar
  PENDENTE_DE_ENVIO --> ABERTO: ferramenta aceitou
  PENDENTE_DE_ENVIO --> FALHOU: 24 h sem sucesso
  ABERTO --> FECHADO: ferramenta informa o fechamento
  FALHOU --> PENDENTE_DE_ENVIO: Engenharia pede nova tentativa
```
