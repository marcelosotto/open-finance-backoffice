# Plano de implementação: Configuração do Coletor

**Branch**: `005-configuracao-do-coletor` | **Data**: 2026-11-28 | **Spec**: [spec.md](spec.md)

## Contexto técnico
- C# / .NET 10; nenhuma dependência nova. A auditoria reaproveita a coleção `auditoria` da spec 004.
- Coletor (`openapi/coletor-operacao.yaml`): `GET`/`PUT /api/v1/configuracao/{secao}`, `GET`/`POST
  /api/v1/transmissoras`, `GET`/`PATCH /api/v1/transmissoras/{organisationId}`, com `ETag` e `If-Match`.

## Constitution Check
| Princípio | Como o plano atende | Situação |
|---|---|---|
| IV. Regra no módulo | O Coletor decide; o BFF só confere cedo os limites da tela e repassa a versão | Ok |
| VII. Auditoria | Antes, depois, quem, quando, motivo, versões e resultado; só inserção | Ok |
| XI. Testes primeiro | Gherkin novo e domínio 100% | Ok |
| XIII. Simplicidade | Sem dependência nova; o `ETag` do Coletor é a versão | Ok |

## Estrutura
```text
src/Backoffice.Bff.Dominio/Configuracao/   ItemDoColetor (chaves, nomes, limites da T32 e da T33)
src/Backoffice.Bff.Infra/Modulos/          ClienteDosModulos.EnviarComVersao (devolve o ETag)
src/Backoffice.Bff.Api/Rotas/              RotasDaConfiguracaoDoColetor; RotasDaConfiguracao despacha
tests/…/Aceitacao/ConfiguracaoDoColetorPassos.cs   configuracao-do-coletor.feature
tests/…/Infra/ModulosFalsos.cs             Coletor falso com versão, 412, 428, 409 e 422
```

## Decisões
- **R1**: a versão é o `ETag` do Coletor; o BFF não calcula versão para o Coletor.
- **R2**: antes de mudar, o BFF lê o item (o "antes" da auditoria) e manda o `If-Match` da tela; quem decide o 412 é o
  Coletor.
- **R3**: recusa do Coletor (422) vira 422 com `detail` e `errors` (campo com o prefixo `valor.`); 409, 409; 5xx ou
  rede, 503 sem auditoria.
- **R4**: o motivo vai ao Coletor codificado por percentual.
