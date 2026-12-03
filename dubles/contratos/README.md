# Contratos dos módulos para os dublês

Cópias, só para leitura, dos contratos publicados pelos módulos. O dublê (`tools/Backoffice.Dubles`)
responde cada operação com o exemplo dela ou com um exemplo montado do esquema
([contracts/dubles.md](../../specs/001-fundacao-e-perfis/contracts/dubles.md)).

| Arquivo | Módulo | Origem | Commit |
|---|---|---|---|
| `coletor-operacao.yaml` | Coletor | `openapi/coletor-operacao.yaml` | 0.7.0, spec 011 do Coletor |
| `validador-mqd.yaml` | Validador MQD | `openapi/validador-mqd.yaml` | `5fe0229` |
| `validador-pcm.yaml` | Validador PCM | `openapi/validador-pcm.yaml` | `30ca249` |

Para atualizar: copiar o arquivo do repositório do módulo e trocar o commit nesta tabela. Os
repositórios dos módulos não são editados daqui.

Na cópia da 0.7.0 do Coletor, a descrição de `resumirErros` foi reescrita com o verbo "contar"; o resto é igual ao original.
