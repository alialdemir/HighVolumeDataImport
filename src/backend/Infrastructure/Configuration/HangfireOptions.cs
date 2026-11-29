namespace HighVolumeDataImport.Infrastructure.Configuration;

public sealed class HangfireOptions
{
    public const string SectionName = "Hangfire";

    public string QueueName { get; set; } = "imports";

    public string[] Queues { get; set; } = ["imports", "default"];

    public int WorkerCount { get; set; } = 4;

    public int PollingIntervalSeconds { get; set; } = 5;

    public int InvisibilityTimeoutMinutes { get; set; } = 30;
}
