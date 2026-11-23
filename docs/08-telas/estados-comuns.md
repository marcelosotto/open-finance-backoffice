# Estados comuns

Textos e comportamento que valem para todas as telas. O BFF manda a frase em `title` do `application/problem+json`; o portal mostra a frase como veio.

| Estado | Quando | O que a tela mostra | Ação |
|---|---|---|---|
| Carregando | Pedido em andamento | Esqueleto da tela, sem números falsos | — |
| Vazio | Nada a mostrar | Frase da própria tela (ver cada tela) | Sugestão do próximo passo |
| Sem permissão | 403 | "Seu perfil não tem acesso a esta tela." | Voltar |
| Sessão vencida | 401 | "Sua sessão terminou. Entre de novo no portal." | O portal refaz o login |
| Valor inválido | 422 | A frase do campo, embaixo dele | Corrigir |
| Alguém mudou antes | 412 | "Alguém mudou este item antes de você. Recarregue para ver o valor atual." | Recarregar |
| Muitas buscas | 429 | "Muitas buscas seguidas. Aguarde alguns minutos." | — |
| Módulo indisponível (parcial) | Aviso em `avisos[]` | Faixa amarela: "Parte das informações está indisponível agora. O que aparece abaixo pode estar incompleto." Os itens afetados ficam cinza | Tentar de novo |
| Módulo indisponível (total) | 503 | "Não conseguimos carregar esta tela agora. Tente de novo em alguns minutos." | Tentar de novo |
| Erro inesperado | 500 | "Algo deu errado do nosso lado. Tente de novo. Se continuar, avise a Engenharia." com o `X-Correlation-Id` em letra pequena (só para Configuração e Engenharia) | Tentar de novo |
| Busca vencida | 404 da busca | "Esta busca venceu. Faça a busca de novo." | Nova busca |

## Semáforo
| Cor | Ícone | Palavra | Significado |
|---|---|---|---|
| Verde | ✓ | Tudo certo | Sem problema na janela |
| Amarelo | ! | Atenção | Algo atrasou ou falhou em parte |
| Vermelho | ✕ | Problema | Não está funcionando ou a autorização não vale |
| Cinza | ? | Sem informação | Sem dado na janela ou módulo indisponível |
