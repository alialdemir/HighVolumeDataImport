using HighVolumeDataImport.Domain.Entities;
using Shouldly;

namespace HighVolumeDataImport.Domain.UnitTests;

[TestFixture]
public class ImportStatisticsTests
{
    [Test]
    public void Apply_AddsDeltaAndRefreshesTimestamp()
    {
        var stats = ImportStatistics.Create(ImportStatistics.LocalUserId);
        var before = stats.UpdatedAt;
        var delta = new ImportStatisticsValues(1, 0, 1, 0, 0, 0, 20, 12, 8, 3, 1);

        stats.Apply(delta);

        stats.Snapshot().ShouldBe(delta);
        stats.UpdatedAt.ShouldBeGreaterThan(before);
    }

    [Test]
    public void Apply_WithZeroDelta_DoesNotTouchTimestamp()
    {
        var stats = ImportStatistics.Create(ImportStatistics.LocalUserId);
        var before = stats.UpdatedAt;

        stats.Apply(ImportStatisticsValues.Zero);

        stats.UpdatedAt.ShouldBe(before);
        stats.TotalImports.ShouldBe(0);
    }

    [Test]
    public void Apply_StatusChange_MovesCounterFromActiveToCompleted()
    {
        var stats = ImportStatistics.Create(ImportStatistics.LocalUserId);
        stats.Apply(new ImportStatisticsValues(1, 0, 1, 0, 0, 0, 5, 5, 4, 1, 0));

        var active = new ImportStatisticsValues(1, 0, 1, 0, 0, 0, 5, 5, 4, 1, 0);
        var completed = new ImportStatisticsValues(1, 1, 0, 0, 0, 0, 5, 5, 4, 1, 0);
        stats.Apply(completed.Minus(active));

        stats.ActiveImports.ShouldBe(0);
        stats.CompletedImports.ShouldBe(1);
        stats.TotalImports.ShouldBe(1);
    }

    [Test]
    public void Apply_NeverStoresNegativeCounters()
    {
        var stats = ImportStatistics.Create(ImportStatistics.LocalUserId);

        stats.Apply(new ImportStatisticsValues(-5, -5, -5, -5, -5, -5, -5, -5, -5, -5, -5));

        stats.Snapshot().ShouldBe(ImportStatisticsValues.Zero);
    }
}
