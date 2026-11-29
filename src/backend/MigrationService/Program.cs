using HighVolumeDataImport.Infrastructure.Data;
using HighVolumeDataImport.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// One-shot resource used by the Aspire AppHost. Applying migrations here keeps
// startup deterministic: Web and Worker wait for this process to exit cleanly.
var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString(Services.Database)
    ?? throw new InvalidOperationException(
        $"Connection string '{Services.Database}' is missing.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString, sql => sql.EnableRetryOnFailure()));

using var host = builder.Build();
using var scope = host.Services.CreateScope();
var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
var strategy = db.Database.CreateExecutionStrategy();

await strategy.ExecuteAsync(() => db.Database.MigrateAsync());

Console.WriteLine("Database migrations applied successfully.");
