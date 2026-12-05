# Build context: pasta Program/ (veja docker-compose.yml)
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Restore em camada separada para aproveitar o cache quando só o código muda
COPY Directory.Build.props ./
COPY src/Propostas.Domain/Propostas.Domain.csproj                 src/Propostas.Domain/
COPY src/Propostas.Application/Propostas.Application.csproj       src/Propostas.Application/
COPY src/Propostas.Infrastructure/Propostas.Infrastructure.csproj src/Propostas.Infrastructure/
COPY src/Propostas.Api/Propostas.Api.csproj                       src/Propostas.Api/
RUN dotnet restore src/Propostas.Api/Propostas.Api.csproj

COPY src/ src/
RUN dotnet publish src/Propostas.Api/Propostas.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Usuário não-root já existente na imagem oficial
USER $APP_UID

ENTRYPOINT ["dotnet", "Propostas.Api.dll"]
