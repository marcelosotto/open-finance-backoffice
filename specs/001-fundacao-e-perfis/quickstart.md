# Quickstart: Fundação e perfis

## Pré-requisitos
- Docker Desktop ligado.
- O repositório do Simulador ao lado deste (`../open-finance-simulator`).

## Portões (testes) na máquina
```bash
bash tools/portoes-no-docker.sh
```
Esperado: formatação, build, testes e cobertura do domínio verdes; termina com "Portões verdes".

## Ambiente local
```bash
docker compose --profile dubles up --build -d
```
Com a porta 8080 da máquina ocupada, troque a porta das APIs do Simulador: `SIMULADOR_PORTA=18080 docker compose --profile dubles up --build -d` (o BFF usa a rede do compose e não depende dela).

1. `curl http://localhost:8090/saude/pronto` → 200.
2. `curl -H "X-Perfil-Teste: atendimento" -H "X-Usuario-Teste: bruna.teste" http://localhost:8090/v1/eu`
   → menus só "Atendimento".
3. `curl -i -H "X-Perfil-Teste: atendimento" http://localhost:8090/v1/engenharia/chamadas/8f2b6d1e-4c3a-4b8e-9f5d-2a1c7e9b0d34`
   → 403 `application/problem+json`.
4. Abrir `http://localhost:8090/swagger`, preencher `X-Perfil-Teste` em "Authorize" e chamar `GET /v1/eu`.
5. `curl "http://localhost:8081/admin/proxy/consentimentos?pagina=1&tamanho=1"` → 200 pelo Simulador; os dublês (`coletor`, `mqd`, `pcm`) respondem só na rede do compose.

Para desligar: `docker compose --profile dubles down`.
