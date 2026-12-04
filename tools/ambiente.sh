#!/bin/bash
# Ambiente local em cinco projetos compose, um por escopo, na rede comum open-finance-local (execucao-local.md):
#   of-simulador, of-mqd, of-pcm, of-coleta e of-backoffice.
#
# Uso, na raiz do repositório ou de qualquer lugar (Git Bash ou WSL):
#   bash tools/ambiente.sh up [leve|carga] [--dubles] [--env arquivo.env] [-- serviço...]
#   bash tools/ambiente.sh down                     # derruba tudo, sem apagar volumes
#   bash tools/ambiente.sh ps                       # o que está de pé, por projeto
#   bash tools/ambiente.sh consumo [--seguir N] [--csv arquivo.csv]
#   bash tools/ambiente.sh zerar-mqd                # apaga os dados do of-mqd (pede confirmação)
#
# Perfis em compose/perfis: "leve" (padrão, dia a dia) e "carga" (máximo da máquina). --env aplica um arquivo por cima.
# --dubles sobe os dublês do Coletor, do MQD e do PCM no lugar dos módulos de verdade.
# Um projeto só: PROJETOS="mqd" bash tools/ambiente.sh up.
set -euo pipefail
cd "$(dirname "$0")/.."

REDE=open-finance-local
ORDEM=(simulador mqd pcm coleta backoffice)
read -r -a PROJETOS <<< "${PROJETOS:-${ORDEM[*]}}"
# Volumes de antes da separação, mantidos com o nome antigo para não perder dados.
VOLUMES_EXTERNOS=(
  open-finance-backoffice_dados-mongo-bff
  open-finance-backoffice_dados-mongo-simulador
  open-finance-backoffice_dados-mongo-coletor
  open-finance-backoffice_dados-clickhouse-coletor
)

comando="${1:-}"
[ $# -gt 0 ] && shift
perfil=leve
modo=coletor
arquivos_env=()
servicos=()
seguir=0
csv=""
while [ $# -gt 0 ]; do
  case "$1" in
    leve|carga) perfil="$1" ;;
    --dubles) modo=dubles ;;
    --env) arquivos_env+=(--env-file "$2"); shift ;;
    --seguir) seguir="$2"; shift ;;
    --csv) csv="$2"; shift ;;
    --) shift; servicos=("$@"); break ;;
    *) echo "Opção desconhecida: $1" >&2; exit 2 ;;
  esac
  shift
done

compose() {
  local projeto="$1"; shift
  MSYS_NO_PATHCONV=1 docker compose -p "of-$projeto" -f "compose/$projeto.yml" \
    --env-file "compose/perfis/$perfil.env" ${arquivos_env[@]+"${arquivos_env[@]}"} --profile "$modo" "$@"
}

preparar() {
  docker network inspect "$REDE" >/dev/null 2>&1 || docker network create "$REDE" >/dev/null
  for volume in "${VOLUMES_EXTERNOS[@]}"; do
    docker volume inspect "$volume" >/dev/null 2>&1 || docker volume create "$volume" >/dev/null
  done
}

subir() {
  preparar
  for projeto in "${PROJETOS[@]}"; do
    echo "== of-$projeto ($perfil, $modo)"
    compose "$projeto" up -d --build --wait ${servicos[@]+"${servicos[@]}"}
  done
}

derrubar() {
  local i
  for (( i=${#PROJETOS[@]}-1; i>=0; i-- )); do
    echo "== of-${PROJETOS[$i]}"
    # Os dois perfis, para não sobrar contêiner de um modo anterior. Sem -v: os volumes ficam.
    MSYS_NO_PATHCONV=1 docker compose -p "of-${PROJETOS[$i]}" -f "compose/${PROJETOS[$i]}.yml" \
      --env-file "compose/perfis/$perfil.env" --profile coletor --profile dubles down
  done
}

listar() {
  docker ps -a --filter "name=^of-" --format '{{.Label "com.docker.compose.project"}}\t{{.Names}}\t{{.Status}}' | sort
}

# Uma leitura: CPU (% de um núcleo), memória (MiB) e disco dos volumes (MiB), por projeto e por contêiner.
medir() {
  local agora estatisticas discos
  agora="$(date '+%Y-%m-%dT%H:%M:%S')"
  estatisticas="$(docker stats --no-stream --format '{{.Name}}\t{{.CPUPerc}}\t{{.MemUsage}}' | grep -E '^of-' || true)"
  discos="$(docker system df -v --format '{{range .Volumes}}{{.Name}} {{.Size}};{{end}}' 2>/dev/null | tr ';' '\n' | tr ' ' '\t' || true)"
  printf '%s\n--\n%s\n' "$estatisticas" "$discos" | awk -F'\t' -v agora="$agora" -v csv="$csv" '
    function mib(valor,   numero, unidade) {
      numero = valor; sub(/[A-Za-z]+$/, "", numero); unidade = valor; sub(/^[0-9.]+/, "", unidade)
      if (unidade == "GiB" || unidade == "GB") return numero * 1024
      if (unidade == "MiB" || unidade == "MB") return numero
      if (unidade == "KiB" || unidade == "kB" || unidade == "KB") return numero / 1024
      return numero / 1048576
    }
    function projeto_do_volume(nome) {
      if (nome ~ /^of-mqd_/) return "of-mqd"
      if (nome ~ /dados-mongo-bff$/) return "of-backoffice"
      if (nome ~ /dados-mongo-simulador$/) return "of-simulador"
      if (nome ~ /dados-(mongo|clickhouse)-coletor$/) return "of-coleta"
      return ""
    }
    $0 == "--" { discos = 1; next }
    !discos && NF >= 3 {
      nome = $1; cpu = $2; sub(/%/, "", cpu); split($3, partes, " / "); mem = mib(partes[1])
      p = nome; sub(/^of-/, "", p); sub(/-.*/, "", p); p = "of-" p
      linhas[nome] = sprintf("  %-42s %8.1f%% %10.0f MiB", nome, cpu, mem)
      dono[nome] = p; cpu_p[p] += cpu; mem_p[p] += mem; projetos[p] = 1
      if (csv != "") print agora ",conteiner," nome "," cpu "," mem ",0" >> csv
    }
    discos && NF >= 2 {
      p = projeto_do_volume($1); if (p == "") next
      disco_p[p] += mib($2); projetos[p] = 1
    }
    END {
      printf "%s\n%-44s %9s %14s %14s\n", agora, "projeto / contêiner", "CPU", "memória", "disco"
      n = asorti(projetos, ordem)
      for (i = 1; i <= n; i++) {
        p = ordem[i]
        printf "%-44s %8.1f%% %10.0f MiB %10.0f MiB\n", p, cpu_p[p], mem_p[p], disco_p[p]
        for (c in linhas) if (dono[c] == p) print linhas[c]
        tc += cpu_p[p]; tm += mem_p[p]; td += disco_p[p]
        if (csv != "") print agora ",projeto," p "," cpu_p[p]+0 "," mem_p[p]+0 "," disco_p[p]+0 >> csv
      }
      printf "%-44s %8.1f%% %10.0f MiB %10.0f MiB\n", "total", tc, tm, td
    }'
}

consumo() {
  if [ -n "$csv" ] && [ ! -s "$csv" ]; then
    echo "instante,tipo,nome,cpu_pct,memoria_mib,disco_mib" > "$csv"
  fi
  medir
  if [ "$seguir" -gt 0 ]; then
    while sleep "$seguir"; do echo; medir; done
  fi
}

zerar_mqd() {
  echo "Isto apaga os dados do of-mqd (Redpanda, ClickHouse e MongoDB do MQD). Os outros projetos não mudam."
  read -r -p "Digite zerar para confirmar: " resposta
  [ "$resposta" = "zerar" ] || { echo "Nada foi apagado."; exit 1; }
  MSYS_NO_PATHCONV=1 docker compose -p of-mqd -f compose/mqd.yml --env-file "compose/perfis/$perfil.env" \
    --profile coletor --profile dubles down -v
}

case "$comando" in
  up) subir ;;
  down) derrubar ;;
  ps) listar ;;
  consumo) consumo ;;
  zerar-mqd) zerar_mqd ;;
  *) sed -n '2,15p' "$0" | sed 's/^# \{0,1\}//'; exit 2 ;;
esac
