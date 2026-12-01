# Contrato: matriz e identidade

> **Nota de 01/12/2026:** o perfil Configuração (`configuracao`) foi unificado na Engenharia ([ADR-011](../../../docs/05-adr/ADR-011-configuracao-unificada-na-engenharia.md)). Esta spec guarda o texto da época; onde ela diz que a Configuração altera e a Engenharia só vê, hoje a Engenharia vê e altera, e o código `configuracao` é ignorado como perfil desconhecido.

O contrato HTTP é o [`openapi/bff.yaml`](../../../openapi/bff.yaml). Aqui fica o comportamento comum
a toda rota, que o contrato descreve só em texto.

## Ordem de cada pedido
1. `X-Correlation-Id`: aceito (até 100 caracteres) ou gerado; vai na resposta.
2. Fora do modo local, `X-Perfil-Teste` ou `X-Usuario-Teste` presentes → **400**.
3. Rota fora do contrato → **404**.
4. Operação com `x-perfis: []` → segue sem identidade (`/saude/*`).
5. Sem identidade válida → **401**.
6. Usuário sem nenhum perfil conhecido → **403**.
7. Nenhum perfil do usuário em `x-perfis` → **403**.
8. Operação sem implementação → **501**.
9. Resposta 2xx JSON → corte por classe, salvo `x-sem-corte: true`.

## Identidade
| Modo | De onde vem | Regras |
|---|---|---|
| Portal | `Authorization: Bearer <JWT>` | Assinatura, `iss`, `aud`, `exp`/`nbf` (30 s de folga); `sub`, `name`, `perfis` |
| Local | `X-Perfil-Teste: engenharia,configuracao` e `X-Usuario-Teste: igor.teste` | Só com `Bff:ModoLocal=true` e `Bff:Ambiente=local`; sem `X-Usuario-Teste`, o id é `usuario.teste`; sem `X-Perfil-Teste`, vale o token |

Subir com `Bff:ModoLocal=true` e `Bff:Ambiente` diferente de `local` → o processo para com erro.

## Erros (`application/problem+json`)
| Status | `type` | `title` |
|---|---|---|
| 400 | `urn:backoffice:cabecalho-de-teste-fora-do-local` | Este pedido usa cabeçalhos de teste fora do ambiente local. |
| 401 | `urn:backoffice:nao-autenticado` | Sua sessão terminou. Entre de novo no portal. |
| 403 | `urn:backoffice:sem-permissao` | Seu perfil não tem acesso a esta tela. |
| 404 | `urn:backoffice:nao-encontrado` | Não encontramos o que você pediu. |
| 500 | `urn:backoffice:erro-inesperado` | Algo deu errado do nosso lado. Tente de novo. Se continuar, avise a Engenharia. |
| 501 | `urn:backoffice:nao-implementada` | Esta tela ainda não está disponível. |

Todo problema traz `status` e `correlationId`. Nenhum traz pilha nem mensagem interna.

## `GET /v1/eu`
```json
{
  "usuario": { "id": "igor.teste", "nome": "igor.teste" },
  "perfis": ["engenharia"],
  "modoLocal": true,
  "menus": [
    { "codigo": "atendimento", "nome": "Atendimento",
      "telas": [ { "codigo": "T01", "nome": "Busca do cliente", "acoes": ["fazer"] } ] }
  ]
}
```

## Swagger UI
`/swagger` lê `/openapi/bff.yaml` (servido pelo BFF). "Try it out" só no modo local.
