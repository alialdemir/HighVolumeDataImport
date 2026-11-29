using System.Net;
using System.Text.Json;
using Hangfire.Server;
using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;
using HighVolumeDataImport.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace HighVolumeDataImport.Web.IntegrationTests;

[TestFixture]
public sealed class ApiIntegrationTests : WebIntegrationTestBase
{
    [Test]
    public async Task Upload_ValidCsv_CreatesPendingJobAndEnqueuesHangfireJob()
    {
        using var factory = CreateApiFactory();
        using var client = factory.CreateClient();
        using var form = CreateUploadContent(ValidCsv(3));

        var response = await client.PostAsync("/api/imports/", form);

        var responseBody = await response.Content.ReadAsStringAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted, responseBody);
        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var id = Guid.Parse(payload.RootElement.GetProperty("importId").GetString()!);
        response.Headers.Location!.ToString().ShouldBe($"/api/imports/{id}");
        payload.RootElement.GetProperty("message").GetString().ShouldBe("Import işlemi kuyruğa alındı.");

        await using var db = CreateDb();
        var job = await db.ImportJobs.AsNoTracking().SingleAsync(j => j.Id == id);
        job.Status.ShouldBe(ImportStatus.Pending);
        job.HangfireJobId.ShouldNotBeNullOrWhiteSpace();
        job.FileSize.ShouldBeGreaterThan(0);
        File.Exists(job.FilePath).ShouldBeTrue();
    }

    [Test]
    public async Task Upload_InvalidHeader_ReturnsValidationProblemDetails()
    {
        using var factory = CreateApiFactory();
        using var client = factory.CreateClient();
        using var form = CreateUploadContent("Id,Name\n1,A\n");

        var response = await client.PostAsync("/api/imports/", form);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        problem.RootElement.GetProperty("title").GetString().ShouldBe("Validation failed.");
    }

    [Test]
    public async Task GetImportSummary_ReturnsProgressAndCounters()
    {
        var job = ImportJob.Create("customers.csv", "/storage/customers.csv", 128);
        await using (var seed = CreateDb())
        {
            job.Start();
            job.SetTotalRecords(10);
            job.RecordBatch(10, 9, 1, 0, 1);
            job.Complete(partiallyCompleted: true);
            seed.ImportJobs.Add(job);
            await seed.SaveChangesAsync();
        }

        using var factory = CreateApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"/api/imports/{job.Id}/summary");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var summary = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = summary.RootElement;
        root.GetProperty("status").GetInt32().ShouldBe((int)ImportStatus.PartiallyCompleted);
        root.GetProperty("totalRecords").GetInt32().ShouldBe(10);
        root.GetProperty("processedRecords").GetInt32().ShouldBe(10);
        root.GetProperty("successfulRecords").GetInt32().ShouldBe(9);
        root.GetProperty("failedRecords").GetInt32().ShouldBe(1);
        root.GetProperty("progressPercent").GetDouble().ShouldBe(100);
    }

    [Test]
    public async Task ErrorEndpoints_ReturnPaginatedDiagnosticsAndEscapedCsv()
    {
        var job = ImportJob.Create("customers.csv", "/storage/customers.csv", 128);
        await using (var seed = CreateDb())
        {
            seed.ImportJobs.Add(job);
            seed.ImportErrors.Add(ImportError.Create(job.Id, 2, ImportErrorType.Validation, "INVALID_EMAIL", "bad email", "raw,with,commas"));
            seed.ImportErrors.Add(ImportError.Create(job.Id, 1, ImportErrorType.Parse, "PARSE_ERROR", "bad row"));
            await seed.SaveChangesAsync();
        }

        using var factory = CreateApiFactory();
        using var client = factory.CreateClient();

        var jsonResponse = await client.GetAsync($"/api/imports/{job.Id}/errors?page=1&pageSize=10");
        jsonResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await jsonResponse.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("totalCount").GetInt32().ShouldBe(2);
        json.RootElement.GetProperty("items")[0].GetProperty("rowNumber").GetInt32().ShouldBe(1);

        var csvResponse = await client.GetAsync($"/api/imports/{job.Id}/errors/export");
        csvResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        csvResponse.Content.Headers.ContentType!.MediaType.ShouldBe("text/csv");
        var csv = await csvResponse.Content.ReadAsStringAsync();
        csv.ShouldStartWith("RowNumber,ErrorType,ErrorCode,ErrorMessage,RawData,CreatedAt");
        csv.ShouldContain("\"raw,with,commas\"");
    }

    [Test]
    public async Task UnknownImport_ReturnsNotFoundProblemDetails()
    {
        using var factory = CreateApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync($"/api/imports/{Guid.NewGuid()}");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        problem.RootElement.GetProperty("title").GetString().ShouldBe("The specified resource was not found.");
    }

    [Test]
    public async Task GetImportStats_ReturnsPersistedUserStatistics()
    {
        var pending = ImportJob.Create("pending.csv", "/storage/pending.csv", 10);

        var processing = ImportJob.Create("processing.csv", "/storage/processing.csv", 20);
        processing.Start();
        processing.SetTotalRecords(10);
        processing.RecordBatch(4, 3, 1, 0, 1);

        var completed = ImportJob.Create("completed.csv", "/storage/completed.csv", 30);
        completed.Start();
        completed.SetTotalRecords(6);
        completed.RecordBatch(6, 6, 0, 0, 1);
        completed.Complete();

        var failed = ImportJob.Create("failed.csv", "/storage/failed.csv", 40);
        failed.Start();
        failed.Fail("boom");

        await using (var seed = CreateDb())
        {
            seed.ImportJobs.AddRange(pending, processing, completed, failed);
            await new ImportStatisticsWriter(seed)
                .ApplyAndSaveAsync(ImportStatistics.LocalUserId, CancellationToken.None);
        }

        using var factory = CreateApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/imports/stats");
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.OK, body);

        using var payload = JsonDocument.Parse(body);
        var root = payload.RootElement;
        root.GetProperty("totalImports").GetInt32().ShouldBe(4);
        root.GetProperty("completedImports").GetInt32().ShouldBe(1);
        root.GetProperty("activeImports").GetInt32().ShouldBe(2);
        root.GetProperty("partiallyCompletedImports").GetInt32().ShouldBe(0);
        root.GetProperty("failedImports").GetInt32().ShouldBe(1);
        root.GetProperty("cancelledImports").GetInt32().ShouldBe(0);
        root.GetProperty("totalRecords").GetInt64().ShouldBe(16);
        root.GetProperty("processedRecords").GetInt64().ShouldBe(10);
        root.GetProperty("successfulRecords").GetInt64().ShouldBe(9);
        root.GetProperty("failedRecords").GetInt64().ShouldBe(1);
        root.GetProperty("duplicateRecords").GetInt64().ShouldBe(0);
    }

    [Test]
    public async Task GetImports_FiltersBySearchStatusAndDateRange()
    {
        var from = DateTimeOffset.UtcNow.AddMinutes(-1);
        var to = DateTimeOffset.UtcNow.AddMinutes(1);
        var alpha = ImportJob.Create("alpha.csv", "/storage/alpha.csv", 10);
        var beta = ImportJob.Create("beta.csv", "/storage/beta.csv", 20);
        beta.Start();
        beta.Fail("boom");
        var old = ImportJob.Create("alpha-old.csv", "/storage/alpha-old.csv", 30);

        await using (var seed = CreateDb())
        {
            seed.ImportJobs.AddRange(alpha, beta, old);
            await seed.SaveChangesAsync();
            old.Cancel();
            await seed.SaveChangesAsync();
        }

        using var factory = CreateApiFactory();
        using var client = factory.CreateClient();

        var query =
            $"page=1&pageSize=20&search={Uri.EscapeDataString("alpha")}" +
            $"&status={(int)ImportStatus.Pending}" +
            $"&from={Uri.EscapeDataString(from.ToString("O"))}" +
            $"&to={Uri.EscapeDataString(to.ToString("O"))}";
        var response = await client.GetAsync($"/api/imports/?{query}");
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.OK, body);

        using var payload = JsonDocument.Parse(body);
        payload.RootElement.GetProperty("totalCount").GetInt32().ShouldBe(1);
        var item = payload.RootElement.GetProperty("items")[0];
        item.GetProperty("fileName").GetString().ShouldBe("alpha.csv");
        item.GetProperty("status").GetInt32().ShouldBe((int)ImportStatus.Pending);

        var future = await client.GetAsync(
            $"/api/imports/?page=1&pageSize=20&from=" +
            Uri.EscapeDataString(DateTimeOffset.UtcNow.AddDays(1).ToString("O")));
        using var futurePayload = JsonDocument.Parse(await future.Content.ReadAsStringAsync());
        futurePayload.RootElement.GetProperty("totalCount").GetInt32().ShouldBe(0);
    }

    [Test]
    public async Task GetCustomers_FiltersBySearchAcrossNameIdAndEmail()
    {
        var job = ImportJob.Create("customers.csv", "/storage/customers.csv", 10);
        await using (var seed = CreateDb())
        {
            seed.ImportJobs.Add(job);
            await seed.SaveChangesAsync();

            seed.Customers.AddRange(
                Customer.Create(
                    "CUST-A", "Ayşe", "Yılmaz", "10000000146", "ayse@example.com",
                    "AYSE@EXAMPLE.COM", null, null, DateTimeOffset.UtcNow, job.Id, 1),
                Customer.Create(
                    "CUST-B", "Mehmet", "Demir", "10000000244", "mehmet@example.com",
                    "MEHMET@EXAMPLE.COM", null, null, DateTimeOffset.UtcNow, job.Id, 2));
            await seed.SaveChangesAsync();
        }

        using var factory = CreateApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(
            $"/api/customers/?page=1&pageSize=20&search={Uri.EscapeDataString("ayşe")}");
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.OK, body);

        using var payload = JsonDocument.Parse(body);
        payload.RootElement.GetProperty("totalCount").GetInt32().ShouldBe(1);
        payload.RootElement.GetProperty("items")[0]
            .GetProperty("customerId").GetString().ShouldBe("CUST-A");
    }

    [Test]
    public async Task ApiKey_WhenConfigured_IsEnforcedOnlyForApiRoutes()
    {
        Environment.SetEnvironmentVariable("Security__ApiKey", "secret");
        try
        {
            using var factory = CreateApiFactory();
            using var client = factory.CreateClient();

            var unauthorized = await client.GetAsync("/api/imports?page=1&pageSize=10");
            unauthorized.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

            var health = await client.GetAsync("/health");
            health.StatusCode.ShouldBe(HttpStatusCode.OK);

            client.DefaultRequestHeaders.Add("X-Api-Key", "secret");
            var authorized = await client.GetAsync("/api/imports?page=1&pageSize=10");
            authorized.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
        finally
        {
            Environment.SetEnvironmentVariable("Security__ApiKey", null);
        }
    }

    [Test]
    public void ApiHost_DoesNotRegisterHangfireServer()
    {
        using var factory = CreateApiFactory();

        factory.Services.GetService<IBackgroundProcessingServer>().ShouldBeNull();
    }

    [Test]
    public async Task HangfireDashboard_IsReachableForLocalRequests()
    {
        using var factory = CreateApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/hangfire");
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.OK, body);
        body.ShouldContain("Hangfire");
    }

    [Test]
    public async Task Worker_ProcessesQueuedImportEndToEnd()
    {
        Guid importId;
        using (var api = CreateApiFactory())
        {
            using var client = api.CreateClient();
            using var form = CreateUploadContent(ValidCsv(3));
            var upload = await client.PostAsync("/api/imports/", form);
            var uploadBody = await upload.Content.ReadAsStringAsync();
            upload.StatusCode.ShouldBe(HttpStatusCode.Accepted, uploadBody);
            using var payload = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
            importId = Guid.Parse(payload.RootElement.GetProperty("importId").GetString()!);
        }

        using var worker = CreateWorkerFactory();
        using var workerClient = worker.CreateClient();
        (await workerClient.GetAsync("/health/ready")).StatusCode.ShouldBe(HttpStatusCode.OK);

        var deadline = DateTimeOffset.UtcNow.AddSeconds(45);
        ImportStatus status;
        string? errorMessage;
        while (true)
        {
            await using var db = CreateDb();
            var job = await db.ImportJobs.AsNoTracking().SingleAsync(j => j.Id == importId);
            status = job.Status;
            errorMessage = job.ErrorMessage;
            if (status is ImportStatus.Completed or ImportStatus.PartiallyCompleted or ImportStatus.Failed or ImportStatus.Cancelled)
                break;
            if (errorMessage is not null || DateTimeOffset.UtcNow >= deadline)
                break;
            await Task.Delay(250);
        }

        await using var verify = CreateDb();
        var diagnostics = string.Join(
            " | ",
            await verify.ImportErrors.AsNoTracking()
                .Where(e => e.ImportJobId == importId)
                .Select(e => $"{e.RowNumber}:{e.ErrorCode}:{e.ErrorMessage}")
                .ToArrayAsync());
        errorMessage.ShouldBeNull();
        status.ShouldBe(ImportStatus.Completed, diagnostics);
        (await verify.Customers.CountAsync(c => c.ImportJobId == importId)).ShouldBe(3);
        (await verify.ImportErrors.CountAsync(e => e.ImportJobId == importId)).ShouldBe(0);
        (await verify.ImportBatches.CountAsync(b => b.ImportJobId == importId)).ShouldBe(2);
        var storedJob = await verify.ImportJobs.AsNoTracking().SingleAsync(j => j.Id == importId);
        storedJob.TotalRecords.ShouldBe(3);
        storedJob.SuccessfulRecords.ShouldBe(3);
        storedJob.CurrentBatch.ShouldBe(2);
    }
}
