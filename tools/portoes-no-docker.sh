#!/bin/bash
# Portões na máquina (constituição, "Fluxo de trabalho e portões"): formatação, build com avisos como
# erro, testes com cobertura e 100% de linhas e ramos no domínio. O CI do GitHub não é portão.
#
# Roda num contêiner do SDK do .NET, porque o Controle de Aplicativo do Windows bloqueia o build
# direto. Os testes de integração usam o Docker do host pelo socket montado (Testcontainers).
#
# Uso, na raiz do repositório (Git Bash ou WSL):
#   bash tools/portoes-no-docker.sh             # tudo
#   bash tools/portoes-no-docker.sh --so-build  # só restaurar e compilar
set -euo pipefail

if [ "${1:-}" != "--dentro" ]; then
  MSYS_NO_PATHCONV=1 docker run --rm \
    -v "$(pwd):/repo:ro" \
    -v backoffice-nuget:/root/.nuget/packages \
    -v /var/run/docker.sock:/var/run/docker.sock \
    -e TESTCONTAINERS_HOST_OVERRIDE=host.docker.internal \
    -e DOTNET_NOLOGO=1 \
    -e DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    mcr.microsoft.com/dotnet/sdk:10.0 \
    bash /repo/tools/portoes-no-docker.sh --dentro "${1:-}"
  echo "== Portões verdes"
  exit 0
fi

# Dentro do contêiner: copia o código sem bin/ e obj/ do Windows, com fim de linha LF.
mkdir -p /src
cd /repo
tar --exclude='./.git' --exclude='./.claude' --exclude='*/bin' --exclude='*/obj' --exclude='*/TestResults' -cf - . | (cd /src && tar xf -)
cd /src
find . -type f \( -name '*.cs' -o -name '*.csproj' -o -name '*.props' -o -name '*.slnx' -o -name '*.json' \
  -o -name '*.feature' -o -name '*.yaml' -o -name '*.yml' -o -name '.editorconfig' \) -print0 | xargs -0 -r sed -i 's/\r$//'

echo "== Restaurar"
dotnet restore Backoffice.slnx -v q
echo "== Build e análise estática"
dotnet build Backoffice.slnx --no-restore -warnaserror -v q
[ "${2:-}" = "--so-build" ] && exit 0
echo "== Formatação"
dotnet format Backoffice.slnx --verify-no-changes --no-restore
echo "== Testes"
dotnet test tests/Backoffice.Bff.Dominio.Testes --no-build --collect:"XPlat Code Coverage" --results-directory /src/TestResults/dominio -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.ExcludeByFile="**/obj/**"
dotnet test tests/Backoffice.Bff.Testes --no-build --collect:"XPlat Code Coverage" --results-directory /src/TestResults/bff -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.ExcludeByFile="**/obj/**"
echo "== Cobertura do domínio (100% de linhas e ramos, só pelos testes do domínio)"
relatorio=$(find /src/TestResults/dominio -name coverage.cobertura.xml | head -1)
linha=$(grep -o '<package name="Backoffice.Bff.Dominio" line-rate="[0-9.]*" branch-rate="[0-9.]*"' "$relatorio")
echo "$linha"
if ! echo "$linha" | grep -q 'line-rate="1" branch-rate="1"'; then
  echo "Cobertura do domínio abaixo de 100%. Linhas sem cobertura completa:"
  sed -n '/<package name="Backoffice.Bff.Dominio"/,/<\/package>/p' "$relatorio" \
    | grep -E '<class |hits="0"|condition-coverage="[0-9]+% \([0-9]+/[0-9]+\)"' \
    | grep -E 'filename|hits="0"|condition-coverage="([0-9]|[1-9][0-9])%' | sed 's/^ *//' | head -60
  exit 1
fi
