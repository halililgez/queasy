# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the layer is cached until a project file changes.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/Queasy.Domain/Queasy.Domain.csproj src/Queasy.Domain/
COPY src/Queasy.Application/Queasy.Application.csproj src/Queasy.Application/
COPY src/Queasy.Infrastructure/Queasy.Infrastructure.csproj src/Queasy.Infrastructure/
COPY src/Queasy.Api/Queasy.Api.csproj src/Queasy.Api/
RUN dotnet restore src/Queasy.Api/Queasy.Api.csproj

COPY src/ src/
RUN dotnet publish src/Queasy.Api/Queasy.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Queasy.Api.dll"]
