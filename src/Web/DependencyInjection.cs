using HighVolumeDataImport.Infrastructure.Data;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static void AddWebServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddOpenApi();
        builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
            policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

        var maxFileSize = builder.Configuration.GetSection("ImportProcessing").GetValue<long?>("MaxFileSizeBytes") ?? 512L * 1024 * 1024;
        builder.Services.Configure<FormOptions>(options =>
        {
            options.MultipartBodyLengthLimit = maxFileSize;
            options.MemoryBufferThreshold = 64 * 1024;
        });

        builder.Services.AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>("database", HealthStatus.Unhealthy, tags: ["ready"]);
    }
}
