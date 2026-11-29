var builder = DistributedApplication.CreateBuilder(args);

// Pin the cached image: the Aspire default is PostgreSQL 18, which cannot be
// pulled in this environment. Keep the tag before WithDataVolume so the data
// directory layout matches docker-compose.yml.
var postgres = builder.AddPostgres("postgres")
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

// launchProfileName: null is deliberate: project launchSettings.json files
// define fixed ports for standalone `dotnet run`. Aspire allocates dynamic
// ports instead, so two AppHost sessions cannot collide on 5145/8081.
var migrations = builder.AddProject<Projects.HighVolumeDataImport_MigrationService>(
        "migrations", launchProfileName: null)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("DOTNET_ENVIRONMENT", "Development")
    .WithReference(database)
    .WaitFor(database);

builder.AddProject<Projects.Web>("web", launchProfileName: null)
    .WithHttpEndpoint(name: "http")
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
