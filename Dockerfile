# --- Build stage ---
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY QueryPilot.sln .
COPY src/QueryPilot.Api/QueryPilot.Api.csproj src/QueryPilot.Api/
COPY src/QueryPilot.Application/QueryPilot.Application.csproj src/QueryPilot.Application/
COPY src/QueryPilot.Domain/QueryPilot.Domain.csproj src/QueryPilot.Domain/
COPY src/QueryPilot.Infrastructure/QueryPilot.Infrastructure.csproj src/QueryPilot.Infrastructure/
COPY tests/QueryPilot.UnitTests/QueryPilot.UnitTests.csproj tests/QueryPilot.UnitTests/
COPY tests/QueryPilot.IntegrationTests/QueryPilot.IntegrationTests.csproj tests/QueryPilot.IntegrationTests/

RUN dotnet restore src/QueryPilot.Api/QueryPilot.Api.csproj

COPY src/ src/
RUN dotnet publish src/QueryPilot.Api/QueryPilot.Api.csproj -c Release -o /app

# --- Runtime stage ---
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:10000
EXPOSE 10000

COPY --from=build /app .

ENTRYPOINT ["dotnet", "QueryPilot.Api.dll"]
