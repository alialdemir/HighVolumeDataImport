var builder = DistributedApplication.CreateBuilder(args);

// Fixed local credentials and port let VS Code's database extension (and psql)
// connect to the same database the Aspire projects use.
var postgresUser = builder.AddParameter("postgres-user", "postgres");
var postgresPassword = builder.AddParameter("postgres-password", "postgres", secret: true);

// Pin the cached image: the Aspire default is PostgreSQL 18, which cannot be
// pulled in this environment. Keep the tag before WithDataVolume so the data
// directory layout matches docker-compose.yml.
var postgres = builder.AddPostgres("postgres", postgresUser, postgresPassword, 5432)
    .WithImageTag("16-alpine")
    .WithDataVolume("highvolume-aspire-data");

// The database resource name becomes ConnectionStrings__HighVolumeDataImportDb
// in every referenced project, matching Shared.Services.Database.
var database = postgres.AddDatabase("HighVolumeDataImportDb");

// API and Worker must see the same uploaded files. Keep them under artifacts/
// so the folder is ignored by git and survives an AppHost-only rebuild.
var uploadRoot = Path.GetFullPath(Path.Combine(
    builder.AppHostDirectory, "..", "..", "artifacts", "aspire-uploads"));
Directory.CreateDirectory(uploadRoot);

// launchProfileName: null lets the AppHost own the endpoint configuration.
// The dashboard and its internal endpoints are pinned in Properties/launchSettings.json;
// pin the Web host port here so the API URL is stable across restarts.
var migrations = builder.AddProject<Projects.HighVolumeDataImport_MigrationService>(
        "migrations", launchProfileName: null)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("DOTNET_ENVIRONMENT", "Development")
    .WithReference(database)
    .WaitFor(database);

// Physical devices cannot reach a loopback-only endpoint. Bind the API proxy
// directly to all host interfaces so Expo Go can use the machine's LAN IP.
builder.AddProject<Projects.Web>("web", launchProfileName: null)
    .WithHttpEndpoint(name: "http", port: 64430, targetPort: 64430, isProxied: false)
    .WithEndpoint("http", endpoint => endpoint.TargetHost = "0.0.0.0")
    .WithHttpHealthCheck("/health")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("DOTNET_ENVIRONMENT", "Development")
    .WithEnvironment("ImportStorage__BasePath", uploadRoot)
    .WithReference(database)
    .WithReference(migrations)
    .WaitForCompletion(migrations);

builder.AddProject<Projects.HighVolumeDataImport_Worker>("worker", launchProfileName: null)
    .WithHttpEndpoint(name: "health")
    .WithHttpHealthCheck("/health", endpointName: "health")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("DOTNET_ENVIRONMENT", "Development")
    .WithEnvironment("ImportStorage__BasePath", uploadRoot)
    .WithReference(database)
    .WithReference(migrations)
    .WaitForCompletion(migrations);

builder.Build().Run();
