# Contratos dos módulos para os dublês

Cópias, só para leitura, dos contratos publicados pelos módulos. O dublê (`tools/Backoffice.Dubles`)
responde cada operação com o exemplo dela ou com um exemplo montado do esquema
([contracts/dubles.md](../../specs/001-fundacao-e-perfis/contracts/dubles.md)).

| Arquivo | Módulo | Origem | Commit |
|---|---|---|---|
| `coletor-operacao.yaml` | Coletor | `openapi/coletor-operacao.yaml` | `ccd2fcc`, com a `periodicidade` e os filtros `atrasados`, `consentId`, `resourceId` e `ordem` da lista de fluxos, combinados em 30/11/2026 e ainda não publicados pelo Coletor |
| `validador-mqd.yaml` | Validador MQD | `openapi/validador-mqd.yaml` | `92de47d` |
| `validador-pcm.yaml` | Validador PCM | `openapi/validador-pcm.yaml` | `30ca249` |

Para atualizar: copiar o arquivo do repositório do módulo e trocar o commit nesta tabela. Os
repositórios dos módulos não são editados daqui.
