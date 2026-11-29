# Build context is the repository root:
#   docker build -f src/backend/Web/Dockerfile -t hvdi-api .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props Directory.Packages.net10.0.props global.json ./
COPY src/backend/ src/backend/
RUN dotnet restore src/backend/Web/Web.csproj
RUN dotnet publish src/backend/Web/Web.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "HighVolumeDataImport.Web.dll"]
