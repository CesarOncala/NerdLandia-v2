# syntax=docker/dockerfile:1

# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first (cached while only sources change)
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/NerdLandia.Domain/NerdLandia.Domain.csproj src/NerdLandia.Domain/
COPY src/NerdLandia.Application/NerdLandia.Application.csproj src/NerdLandia.Application/
COPY src/NerdLandia.Infrastructure/NerdLandia.Infrastructure.csproj src/NerdLandia.Infrastructure/
COPY src/NerdLandia.Api/NerdLandia.Api.csproj src/NerdLandia.Api/
RUN dotnet restore src/NerdLandia.Api/NerdLandia.Api.csproj

COPY src/ src/
RUN dotnet publish src/NerdLandia.Api/NerdLandia.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_RUNNING_IN_CONTAINER=true
EXPOSE 8080
COPY --from=build /app/publish .
# Built-in non-root user of the official .NET images
USER $APP_UID
ENTRYPOINT ["dotnet", "NerdLandia.Api.dll"]
