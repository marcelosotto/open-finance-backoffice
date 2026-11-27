# ADR-005: HMAC na busca pelo componente de pseudônimo do Coletor

**Status:** Proposto (muda o ADR-006 do Coletor; ver [C-02](../01-requisitos/apis-necessarias-dos-modulos.md#c-02))
**Data:** 2026-11-23

## Contexto
O documento do cliente só existe na plataforma como HMAC-SHA256 (`documentHash`), com a chave única da plataforma, versionada no cofre de segredos (`hmacKeyVersion`). Pelo ADR-006 do Coletor, só a biblioteca de captura lê a chave. O Atendimento busca por CPF, CNPJ e conta: o BFF precisa chegar ao mesmo HMAC que a biblioteca calculou, sem guardar nem registrar o valor em claro ([PR05](../00-visao-geral/premissas.md#pr05)).

## Decisão
- O BFF usa o **componente de pseudônimo do Coletor** (normalização, HMAC e leitura da chave), publicado como pacote separado da biblioteca ([C-02](../01-requisitos/apis-necessarias-dos-modulos.md#c-02)). A função é a mesma em todo lugar; só o componente lê a chave.
- O cofre libera a leitura da chave para a identidade do BFF.
- O BFF calcula o HMAC com **todas as versões válidas** da chave e busca por todas ([RN13](../01-requisitos/regras-de-negocio.md#rn13)).
- A conta segue a mesma regra, com o `accountHash` que a biblioteca passa a enviar ([C-01](../01-requisitos/apis-necessarias-dos-modulos.md#c-01)).
- O valor em claro chega no corpo de um `POST`, é descartado logo depois do cálculo e nunca vai para log, trace, banco, URL ou texto para copiar.
- No local, a chave falsa fixa da plataforma, versão `local-1`.

## Alternativas consideradas
- **Serviço de pseudônimo do Coletor, chamado pelo BFF:** o documento em claro passaria pela rede para outro serviço e para o log de acesso dele. Mais um ponto de exposição.
- **BFF com cópia própria da função:** duas implementações podem divergir na normalização, e a busca deixaria de achar o cliente sem ninguém perceber.
- **Guardar o documento cifrado no BFF:** contradiz a decisão "documento só em HMAC".

## Consequências
- O Coletor precisa publicar o componente e ajustar o ADR-006 dele: "só o componente de pseudônimo lê a chave, na biblioteca e no BFF".
- A rotação da chave precisa avisar o BFF das versões válidas. Uma versão retirada antes do fim da retenção deixa de achar registros antigos.
- Um teste de contrato garante que o BFF e a biblioteca dão o mesmo HMAC para os mesmos documentos de teste, CPF, CNPJ alfanumérico e conta incluídos.
