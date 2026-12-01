# Glossário

| Termo | Significado |
|---|---|
| **Portal interno da instituição** | Front-end corporativo onde ficam as telas do back-office. Já tem login, perfis, permissões e menu. Construído com o design system corporativo (React) e a biblioteca de componentes corporativa |
| **BFF** (Backend for Frontend) | Serviço único do back-office na frente das APIs dos módulos. O portal só fala com ele ([ADR-001](../05-adr/ADR-001-bff-unico.md)) |
| **Perfil** | Papel do usuário no portal: `atendimento` ou `engenharia`. O antigo `configuracao` foi unificado na Engenharia ([ADR-011](../05-adr/ADR-011-configuracao-unificada-na-engenharia.md)) |
| **Matriz de permissões** | Tabela perfil × tela × ação aplicada pelo BFF ([matriz](matriz-de-permissoes.md)) |
| **Classe de campo** | `agregado`, `cliente`, `tecnico`, `corpo`, `corpo-bruto` ou `configuracao`: diz quem pode ver cada campo da resposta |
| **Busca registrada** | Resultado de uma busca do Atendimento guardado por 24 h com um `buscaId`, só com pseudônimos |
| **Caso** | Busca que foi escalada para a Engenharia. Tem um **código** curto, que vai no texto para copiar. Guarda os pseudônimos por até 90 dias depois de escalar |
| **Auditoria** | Registro imutável de toda mudança de configuração e de toda ação de operação: quem, quando, antes, depois, motivo (`X-Motivo`) e resultado. Não há segundo aprovador |
| **Massa do Simulador** | Clientes, contas e consentimentos fictícios dos bancos simulados. Não é dado de cliente |
| **Registro de acesso** | Registro interno de quem buscou ou abriu um cliente ou um corpo bruto. Sem tela nem exportação |
| **Justificativa de acesso** | Motivo e o código do caso ou o número do incidente, exigidos para ver o corpo bruto |
| **HMAC** / **pseudônimo** | HMAC-SHA256 do documento (`documentHash`) ou da conta (`accountHash`), com a chave única da plataforma e a versão em `hmacKeyVersion` |
| **Semáforo do cliente** | Cor por banco e produto na tela do Atendimento: verde, amarelo, vermelho ou cinza ([RN19](regras-de-negocio.md#rn19)) |
| **Produto** | Família da API do Open Finance com nome simples: Conta, Cartão de crédito, Empréstimo… ([produtos](regras-de-negocio.md#produtos)) |
| **Frase** | Texto do catálogo que traduz um fato técnico para o Atendimento, com código `FR-nn` ([catálogo](../08-telas/catalogo-de-frases.md)) |
| **Protocolo** | Nome dado ao `fapiInteractionId` na tela do Atendimento |
| **`role`** | Papel da instituição na chamada, com o valor oficial: `CLIENT` (receptora) ou `SERVER` (transmissora) |
| **`fapiInteractionId`** | Identificador da chamada, enviado no cabeçalho `x-fapi-interaction-id`. Chave da investigação |
| **`processTimespan`** | Duração da chamada pela definição oficial vigente (release 2026D: no `CLIENT`, até o último byte recebido) |
| **`timeToFirstByte`** | Campo próprio da plataforma: tempo até o primeiro byte da resposta |
| **`errorCodes`** | Código `errors[0].code` da resposta de erro, dentro de `additionalInfo` |
| **Duas pontas** | Os dois lados de uma chamada: o que a instituição mediu e reportou e o que se estima que a contraparte reporte |
| **Outras casas** | As outras instituições participantes, vistas pelos painéis do `role` `CLIENT` do MQD e pelas contrapartes do PCM |
| **Fornecedor de Open Finance** | Empresa que opera o proxy por onde passam as chamadas da instituição e envia os reportes à PCM oficial. Fica sem nome |
| **Modo local** | BFF com perfil fixo de teste por cabeçalho, só no ambiente `local` ([RN05](regras-de-negocio.md#rn05)) |
| **Dublê de módulo** | Servidor falso, gerado do OpenAPI de um módulo, usado no local e nos testes enquanto o módulo não existe |
