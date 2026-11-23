# Riscos

| ID | Risco | Efeito | Resposta |
|---|---|---|---|
| R01 | Documento ou conta em claro vazam por log, trace ou chamado | Incidente de LGPD | Valor só no corpo do `POST`, descartado depois do HMAC; redação de log; observação conferida; varredura no CI ([PR05](../00-visao-geral/premissas.md#pr05), [RNF02](../01-requisitos/requisitos.md#rnf02)) |
| R02 | O BFF calcula um HMAC diferente do da biblioteca | A busca não acha o cliente, sem erro aparente | Componente de pseudônimo único do Coletor e teste de igualdade ([ADR-005](../05-adr/ADR-005-pseudonimo-na-busca.md)) |
| R03 | A biblioteca não consegue o HMAC da conta em parte das chamadas `CLIENT` | Busca por conta incompleta | Pedido [C-01](../01-requisitos/apis-necessarias-dos-modulos.md#c-01); a tela diz "a busca por conta pode não trazer tudo; prefira o CPF ou o CNPJ" até a cobertura ser medida ([Q10](perguntas.md#q10)) |
| R04 | Configuração enxerga dado de cliente por um campo novo sem `x-classe` | Quebra de [PR07](../00-visao-geral/premissas.md#pr07) | CI falha sem `x-classe`; teste de corte por perfil em toda rota ([ADR-004](../05-adr/ADR-004-perfis-e-matriz.md)) |
| R05 | Frase errada ou que promete o que não se cumpre | Cliente mal informado, reclamação | Catálogo versionado com revisão; textos sem prazo que a regra oficial não garanta ([ADR-008](../05-adr/ADR-008-frases-do-atendimento-no-bff.md)) |
| R06 | Um módulo lento derruba a tela do Atendimento | Atendimento parado | Paralelo com 3 s por módulo, disjuntor e resposta parcial ([RN14](../01-requisitos/regras-de-negocio.md#rn14)) |
| R07 | Mudança errada vale na hora, sem segunda pessoa ([Q06](perguntas.md#q06)) | Meta, cota ou alerta errados até alguém perceber | Limites conferidos no BFF e no módulo ([RN38](../01-requisitos/regras-de-negocio.md#rn38)); antes e depois na tela antes de salvar; motivo obrigatório; auditoria com o antes para desfazer ([RN36](../01-requisitos/regras-de-negocio.md#rn36)) |
| R08 | Duas pessoas mudam o mesmo item ao mesmo tempo | Uma mudança apaga a outra | `ETag`/`If-Match`: a segunda recebe 412 ([RN31](../01-requisitos/regras-de-negocio.md#rn31)). No Simulador, melhor esforço até [S-05](../01-requisitos/apis-necessarias-dos-modulos.md#s-05) |
| R09 | Acesso ao corpo bruto usado sem necessidade | Exposição de dado pessoal | Desligado até o jurídico; justificativa com chamado; 15 min por chamada; registro no BFF e no MQD ([RN44](../01-requisitos/regras-de-negocio.md#rn44)) |
| R10 | O modo local liga em homologação ou produção | Qualquer um escolhe o perfil por cabeçalho | O BFF não sobe com modo local fora do ambiente `local`; cabeçalho de teste recusado fora dele ([RN05](../01-requisitos/regras-de-negocio.md#rn05)) |
| R11 | Ferramenta de chamados indefinida | Botão "Escalar" sem destino na produção | Interface única com ferramenta falsa no local; caixa de saída; decisão do time de infra ([Q01](perguntas.md#q01)) |
| R12 | Os módulos demoram a oferecer as APIs pedidas | Telas sem dado | Dublês gerados do OpenAPI; a [sequência de specs](sequencia-de-specs.md) marca a dependência de cada spec |
| R13 | Varredura de clientes pelo Atendimento | Uso indevido de dado pessoal | Limite de buscas por usuário e registro de acesso ([RN16](../01-requisitos/regras-de-negocio.md#rn16), [RN17](../01-requisitos/regras-de-negocio.md#rn17)) |
| R14 | O BFF vira ponto único de falha do back-office | Nenhuma tela funciona | Sem estado em memória, várias instâncias, saúde em `/saude/pronto` ([RNF06](../01-requisitos/requisitos.md#rnf06)) |
| R15 | Perfis combinados juntam alterar e ver cliente na mesma pessoa ([Q05](perguntas.md#q05)) | Menos separação de funções | Decisão do usuário; a auditoria de mudanças e o registro de acessos ficam ligados ao mesmo usuário |
| R16 | Credencial de teste da receptora do Simulador vaza pelo BFF | Acesso indevido ao Simulador de homologação | Só na resposta da criação; nunca em auditoria, log ou lista ([RN40a](../01-requisitos/regras-de-negocio.md#rn40a)) |
