# syntax=docker/dockerfile:1.7
# Imagem do BFF do back-office (spec 001). O contrato openapi/bff.yaml vai embutido.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig nuget.config ./
COPY pacotes/ pacotes/
COPY openapi/ openapi/
COPY src/ src/
RUN dotnet publish src/Backoffice.Bff.Api/Backoffice.Bff.Api.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8090
EXPOSE 8090
USER $APP_UID
ENTRYPOINT ["dotnet", "Backoffice.Bff.Api.dll"]
