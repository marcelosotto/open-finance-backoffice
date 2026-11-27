# syntax=docker/dockerfile:1.7
# Dublê dos módulos (contracts/dubles.md da spec 001): uma imagem para o Coletor, o Validador MQD e
# o Validador PCM; cada serviço do compose escolhe o contrato com Dubles__Contrato.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig nuget.config ./
COPY pacotes/ pacotes/
COPY openapi/ openapi/
COPY src/ src/
COPY tools/Backoffice.Dubles/ tools/Backoffice.Dubles/
RUN dotnet publish tools/Backoffice.Dubles/Backoffice.Dubles.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
COPY dubles/contratos/ /contratos/
COPY dubles/respostas/ /respostas/
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Backoffice.Dubles.dll"]
