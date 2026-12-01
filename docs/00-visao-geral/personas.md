# Personas

Nomes fictícios. As outras instituições também são fictícias (Banco Alfa, Banco Beta, Banco Gama). A instituição dona da plataforma é sempre "a instituição" ou "Instituição A".

| Persona | Perfil no portal | Código | O que quer | O que não pode ver |
|---|---|---|---|---|
| **Bruna**, atendente N1 | Atendimento | `atendimento` | Achar o cliente, entender em segundos o que aconteceu e saber o que dizer | JSON, status HTTP, nome de campo, identificador técnico, corpo da resposta |
| **Caio**, engenheiro de Open Finance que cuida da configuração | Engenharia | `engenharia` | Ajustar endpoints, instituições, metas, cota, alertas e o Simulador | Documento em claro. Corpo bruto sem justificativa |
| **Lívia**, engenheira de Open Finance que cuida da configuração | Engenharia | `engenharia` | Acompanhar pela auditoria o que mudou, quem mudou e por quê | O mesmo que Caio |
| **Igor**, engenheiro de Open Finance | Engenharia | `engenharia` | Do caso escalado pelo atendimento até a chamada, a regra quebrada e a evidência | Documento em claro. Corpo bruto sem justificativa |

Até 01/12/2026, Caio e Lívia tinham o perfil Configuração, que foi unificado na Engenharia ([ADR-011](../05-adr/ADR-011-configuracao-unificada-na-engenharia.md)).

## Cenários típicos

### Bruna atende um cliente
O cliente diz que o cartão do Banco Alfa não aparece no app há dois dias. Bruna busca pelo CPF. A tela mostra o Banco Alfa com o semáforo amarelo em "Cartão de crédito" e a frase "Ontem, o Banco Alfa pediu para esperarmos um pouco, porque recebeu pedidos demais ao mesmo tempo". O texto pronto diz o que falar. O cliente insiste, e Bruna clica em "Escalar para Engenharia".

### Igor recebe o caso
Bruna cola o texto pronto, com o código do caso, no canal da equipe. Igor abre o caso pelo código no portal. Igor vê a mesma tela de Bruna e, embaixo, as chamadas com `fapiInteractionId`, `statusCode`, `processTimespan`, `timeToFirstByte` e `errorCodes`. Uma das respostas do Banco Alfa está fora do schema. Igor vê o campo, o esperado e o recebido mascarado. Para ver o corpo bruto, registra a justificativa e o código do caso.

### Caio muda a margem amarela
Caio muda a margem amarela do SLA D+1 de 80% para 70% da folga e escreve o motivo. A mudança vale na hora no Validador PCM. O BFF grava quem mudou, quando, o antes, o depois e o motivo. Na semana seguinte, Lívia vê a mudança na auditoria.
