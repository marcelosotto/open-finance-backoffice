# Contrato: dublês dos módulos

- Imagem `dubles-dos-modulos:local`, de `tools/Backoffice.Dubles`. Variável `Dubles__Contrato`
  com o caminho do contrato dentro do contêiner (`/contratos/coletor-operacao.yaml` etc.). Porta 8080.
- Para método e rota do contrato: responde o primeiro status 2xx declarado, com o `example`/`examples`
  da resposta ou um exemplo montado do esquema; resposta sem corpo sai vazia.
- Rota fora do contrato: 404 `problem+json` com `type` `urn:dubles:rota-ausente`.
- `/saude/vivo` e `/saude/pronto` respondem 200 mesmo fora do contrato.
- Os dublês não guardam estado nem validam corpo.

| Serviço | Contrato | Origem |
|---|---|---|
| `coletor` | `dubles/contratos/coletor-operacao.yaml` | Coletor, `openapi/coletor-operacao.yaml` |
| `mqd` | `dubles/contratos/validador-mqd.yaml` | Validador MQD, `openapi/validador-mqd.yaml` |
| `pcm` | `dubles/contratos/validador-pcm.yaml` | Validador PCM, `openapi/validador-pcm.yaml` |
