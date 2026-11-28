using System.Reflection;
using HighVolumeDataImport.Application.Common.Behaviours;
using HighVolumeDataImport.Application.Common.Interfaces;
using HighVolumeDataImport.Application.Common.Models;
using HighVolumeDataImport.Application.Common.Validation;
using HighVolumeDataImport.Application.Imports.Services;
using Microsoft.Extensions.Hosting;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        var assembly = Assembly.GetExecutingAssembly();

        builder.Services.Configure<ImportOptions>(builder.Configuration.GetSection(ImportOptions.SectionName));

        builder.Services.AddValidatorsFromAssembly(assembly);

        builder.Services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddOpenRequestPreProcessor(typeof(LoggingBehaviour<>));
            cfg.AddOpenBehavior(typeof(UnhandledExceptionBehaviour<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehaviour<,>));
            cfg.AddOpenBehavior(typeof(PerformanceBehaviour<,>));
        });

        builder.Services.AddSingleton<ICsvRowValidator, CustomerCsvRowValidator>();
        builder.Services.AddSingleton<ImportConcurrencyLimiter>();
        builder.Services.AddTransient<IImportProcessor, ImportProcessor>();
        builder.Services.AddScoped<ImportReconciliationService>();
    }
}
