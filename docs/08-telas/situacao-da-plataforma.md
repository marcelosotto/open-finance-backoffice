# Situação da plataforma

A primeira tela de quem entra no portal. Responde em segundos: **a plataforma está de pé?** O atendente (N1) não é de engenharia, então tudo vira frase, sem nada técnico ([PR06](../00-visao-geral/premissas.md#pr06)). A Engenharia vê a mesma tela e, de cada bloco, abre o detalhe técnico.

Relacionados: [ADR-010](../05-adr/ADR-010-telas-proprias-em-react.md) · [estados comuns](estados-comuns.md) · [catálogo de frases](catalogo-de-frases.md) · [T30 Saúde do Coletor](menus-dos-modulos.md#t30)

## <a id="t00"></a>T00 — Situação da plataforma (A, E, C)
**Topo:** "Se cada parte da plataforma está funcionando agora. Atualiza a cada 30 segundos."

```
┌────────────────────────────────────────────────────────────────────────┐
│ Situação da plataforma                         atualizado às 10:42:30  │
│                                                                        │
│  ● Amarelo  Parte dos dados de outros bancos está chegando com atraso. │
│                                                                        │
│  ┌──────────────────────┐ ┌──────────────────────┐                     │
│  │ ● Coleta    Amarelo  │ │ ● Simulador   Verde  │                     │
│  │ O Banco Lento está   │ │ Os bancos simulados  │                     │
│  │ demorando para       │ │ estão respondendo.   │                     │
│  │ responder. Os dados  │ │                      │                     │
│  │ dele chegam com até  │ │                      │                     │
│  │ 2 horas de atraso.   │ │                      │                     │
│  │ desde 08:15          │ │                      │                     │
│  └──────────────────────┘ └──────────────────────┘                     │
│  ┌──────────────────────┐ ┌──────────────────────┐                     │
│  │ ○ Qualidade (MQD)    │ │ ○ Métricas (PCM)     │                     │
│  │ Ainda sem informação │ │ Ainda sem informação │                     │
│  └──────────────────────┘ └──────────────────────┘                     │
│                                                                        │
│  Bancos                                                                │
│  ● Banco Alfa     Verde     Tudo certo.                                │
│  ● Banco Lento    Amarelo   Os dados chegam com atraso.                │
│  ● Banco Beta     Vermelho  Paramos de buscar alguns dados deste banco.│
│                                                                        │
│  O que dizer ao cliente                                                │
│  "Os dados do Banco Lento podem demorar algumas horas para aparecer.   │
│   Não é preciso fazer nada."                                           │
│                                                                        │
│  [ Copiar resumo para a engenharia ]          [ Ver detalhe técnico ]  │
└────────────────────────────────────────────────────────────────────────┘
```

### Blocos
| Bloco | De onde vem | Cor |
|---|---|---|
| Coleta | Semáforo e motivo do Coletor ([C-05](../01-requisitos/apis-necessarias-dos-modulos.md#c-05)) e alertas abertos ([C-10](../01-requisitos/apis-necessarias-dos-modulos.md#c-10)) | A do Coletor, sem recalcular ([PR04](../00-visao-geral/premissas.md#pr04)) |
| Simulador | Se a administração do Simulador responde ([S-01](../01-requisitos/apis-necessarias-dos-modulos.md#s-01)). Só onde o Simulador existe ([RN40](../01-requisitos/regras-de-negocio.md#rn40)) | Verde se responde; vermelho se não responde |
| Qualidade (MQD) e Métricas (PCM) | Saúde de cada Validador, quando existir | Cinza enquanto o módulo não responder ([RN14](../01-requisitos/regras-de-negocio.md#rn14)) |
| Bancos | Tabela por transmissora da saúde do Coletor | A do Coletor para aquele banco |

- **Cor geral:** a pior dos blocos. Cinza não piora a cor, mas impede o verde geral: "verde, com informação faltando" ([RN19](../01-requisitos/regras-de-negocio.md#rn19)).
- **Frases:** saem prontas do BFF, do [catálogo](catalogo-de-frases.md) ([ADR-008](../05-adr/ADR-008-frases-do-atendimento-no-bff.md)). Nenhuma frase cita status HTTP, código de erro, nome de fluxo ou identificador.
- **"Copiar resumo para a engenharia":** copia um texto com a cor de cada bloco, as frases e a hora. Não grava nada; o atendente cola no canal que a equipe já usa.
- **"Ver detalhe técnico":** só para Engenharia. Leva à [T30](menus-dos-modulos.md#t30) do bloco escolhido.

### Estados
- **Carregando:** os blocos aparecem com o esqueleto, e a cor geral só sai quando todos responderem ou passarem os 3 s.
- **Um módulo fora do ar:** o bloco fica cinza com "Não conseguimos saber agora como está esta parte. Tente de novo em alguns minutos." O resto da tela continua ([PR12](../00-visao-geral/premissas.md#pr12)).
- **BFF fora do ar:** a tela inteira mostra o estado comum de erro ([estados comuns](estados-comuns.md)).
