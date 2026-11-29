# Build context is the repository root:
#   docker build -f src/backend/Worker/Dockerfile -t hvdi-worker .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props Directory.Packages.net10.0.props global.json ./
COPY src/backend/ src/backend/
RUN dotnet restore src/backend/Worker/HighVolumeDataImport.Worker.csproj
RUN dotnet publish src/backend/Worker/HighVolumeDataImport.Worker.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# The Worker exposes only health endpoints; it never serves the import API.
ENV ASPNETCORE_HTTP_PORTS=8081
EXPOSE 8081
ENTRYPOINT ["dotnet", "HighVolumeDataImport.Worker.dll"]
