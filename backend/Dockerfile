# syntax=docker/dockerfile:1
#
# Imagem da API para a Render (que não tem runtime .NET nativo: usa runtime: docker).
# Build local:  docker build -t brunamolina-api ./backend
#
# ATENÇÃO: o .NET 8 saiu de suporte em 10/11/2026. Para migrar para o .NET 10 (LTS):
# troque TargetFramework para net10.0 (Directory.Build.props), atualize os pacotes
# para 10.0.x, o global.json e DOTNET_VERSION abaixo — ver docs/AUDITORIA.md.
ARG DOTNET_VERSION=8.0

FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
WORKDIR /src

# Restore em camada própria (cache): só os arquivos de projeto.
COPY global.json Directory.Build.props ./
COPY BrunaMolina.Domain/BrunaMolina.Domain.csproj BrunaMolina.Domain/
COPY BrunaMolina.Application/BrunaMolina.Application.csproj BrunaMolina.Application/
COPY BrunaMolina.Infrastructure/BrunaMolina.Infrastructure.csproj BrunaMolina.Infrastructure/
COPY BrunaMolina.Api/BrunaMolina.Api.csproj BrunaMolina.Api/
RUN dotnet restore BrunaMolina.Api/BrunaMolina.Api.csproj

COPY BrunaMolina.Domain/ BrunaMolina.Domain/
COPY BrunaMolina.Application/ BrunaMolina.Application/
COPY BrunaMolina.Infrastructure/ BrunaMolina.Infrastructure/
COPY BrunaMolina.Api/ BrunaMolina.Api/
RUN dotnet publish BrunaMolina.Api/BrunaMolina.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS runtime
WORKDIR /app
# A Render encaminha para a porta 10000 por padrão (variável PORT).
ENV ASPNETCORE_HTTP_PORTS=10000 \
    DOTNET_EnableDiagnostics=0 \
    DOTNET_NOLOGO=1
COPY --from=build /app/publish .
# Usuário sem privilégios que já existe nas imagens oficiais do .NET 8+.
USER $APP_UID
EXPOSE 10000
ENTRYPOINT ["dotnet", "BrunaMolina.Api.dll"]
