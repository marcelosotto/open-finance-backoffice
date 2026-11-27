#!/bin/bash
# Carga do ambiente local com o Coletor real: bancos fictícios, clientes, consentimentos e nomes das transmissoras.
# Pré-requisito: SIMULADOR_PORTA=18080 docker compose --profile coletor up -d --build --wait
# Roda num contêiner do Node ligado à rede do compose (o build local é bloqueado pelo Controle de Aplicativo).
#
# Uso, na raiz do repositório (Git Bash ou WSL): bash tools/carga-local.sh
# Variáveis: CARGA_CLIENTES (300), CARGA_CONSENTIMENTOS_POR_CLIENTE (2), CARGA_MAIS=1 (cria outro lote).
set -euo pipefail
rede="${REDE_DO_COMPOSE:-open-finance-backoffice_default}"

MSYS_NO_PATHCONV=1 docker run --rm --network "$rede" \
  -v "$(pwd)/tools:/tools:ro" \
  -e CARGA_CLIENTES -e CARGA_CONSENTIMENTOS_POR_CLIENTE -e CARGA_MAIS \
  node:22-bookworm \
  node /tools/carga-local.mjs
