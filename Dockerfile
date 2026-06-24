# Multi-stage build for the WagerLedger API.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore against the solution first so layers cache on dependency changes only.
COPY WagerLedger.sln Directory.Build.props ./
COPY src/ ./src/
COPY tests/ ./tests/
RUN dotnet restore WagerLedger.sln

RUN dotnet publish src/WagerLedger.Api/WagerLedger.Api.csproj \
    -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "WagerLedger.Api.dll"]
