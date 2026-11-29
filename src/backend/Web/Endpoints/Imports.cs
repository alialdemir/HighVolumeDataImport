using System.Text;
using HighVolumeDataImport.Application.Imports;
using HighVolumeDataImport.Application.Imports.Commands.CancelImport;
using HighVolumeDataImport.Application.Imports.Commands.RetryImport;
using HighVolumeDataImport.Application.Imports.Commands.UploadImport;
using HighVolumeDataImport.Application.Imports.Queries.GetImportById;
using HighVolumeDataImport.Application.Imports.Queries.GetImportErrors;
using HighVolumeDataImport.Application.Imports.Queries.GetImportStats;
using HighVolumeDataImport.Application.Imports.Queries.GetImportSummary;
using HighVolumeDataImport.Application.Imports.Queries.GetImports;
using HighVolumeDataImport.Domain.Enums;

namespace HighVolumeDataImport.Web.Endpoints;

public sealed class Imports : IEndpointGroup
{
    public static string RoutePrefix => "/api/imports";

    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/", async Task<IResult> (HttpContext context, ISender sender, CancellationToken cancellationToken) =>
            {
                var file = context.Request.Form.Files.GetFile("file");
                if (file is null || file.Length == 0)
                {
                    throw new Application.Common.Exceptions.ValidationException(new Dictionary<string, string[]>
                    {
                        ["file"] = ["CSV dosyası zorunludur."]
                    });
                }

                await using var content = file.OpenReadStream();
                var result = await sender.Send(
                    new UploadImportCommand(content, Path.GetFileName(file.FileName), file.Length),
                    cancellationToken);

                return Results.Accepted($"/api/imports/{result.ImportId}", result);
            })
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<UploadImportResult>(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status400BadRequest)
            .WithName("UploadImport");

        group.MapGet("/", async Task<IResult> (
                ISender sender,
                int page,
                int pageSize,
                ImportStatus? status,
                string? search,
                DateTimeOffset? from,
                DateTimeOffset? to,
                CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new GetImportsQuery(
                    page == 0 ? 1 : page,
                    pageSize == 0 ? 50 : pageSize,
                    status,
                    search,
                    from,
                    to), cancellationToken);
                return Results.Ok(result);
            })
            .Produces(StatusCodes.Status200OK)
            .WithName("GetImports");

        group.MapGet("/stats", async Task<IResult> (ISender sender, CancellationToken cancellationToken) =>
            {
                return Results.Ok(await sender.Send(new GetImportStatsQuery(), cancellationToken));
            })
            .Produces<ImportStatsDto>()
            .WithName("GetImportStats");

        group.MapGet("/{id:guid}", async Task<IResult> (Guid id, ISender sender, CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new GetImportByIdQuery(id), cancellationToken);
                return Results.Ok(result);
            })
            .Produces<ImportDto>()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("GetImportById");

        group.MapGet("/{id:guid}/summary", async Task<IResult> (Guid id, ISender sender, CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new GetImportSummaryQuery(id), cancellationToken);
                return Results.Ok(result);
            })
            .Produces<ImportSummaryDto>()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("GetImportSummary");

        group.MapGet("/{id:guid}/errors", async Task<IResult> (
            Guid id, ISender sender, int page, int pageSize, CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new GetImportErrorsQuery(
                    id, page == 0 ? 1 : page, pageSize == 0 ? 50 : pageSize), cancellationToken);
                return Results.Ok(result);
            })
            .Produces(StatusCodes.Status200OK)
            .WithName("GetImportErrors");

        group.MapGet("/{id:guid}/errors/export", async Task<IResult> (
            Guid id, HttpContext context, ISender sender, CancellationToken cancellationToken) =>
            {
                var errors = await sender.Send(new GetImportErrorsExportQuery(id), cancellationToken);
                context.Response.ContentType = "text/csv; charset=utf-8";
                context.Response.Headers.ContentDisposition = $"attachment; filename=\"import-errors-{id}.csv\"";

                await using var writer = new StreamWriter(context.Response.Body, new UTF8Encoding(false), 64 * 1024, leaveOpen: true);
                await writer.WriteLineAsync("RowNumber,ErrorType,ErrorCode,ErrorMessage,RawData,CreatedAt");

                await foreach (var error in errors.WithCancellation(cancellationToken))
                {
                    await writer.WriteLineAsync(string.Join(',',
                        Escape(error.RowNumber.ToString()),
                        Escape(error.ErrorType.ToString()),
                        Escape(error.ErrorCode),
                        Escape(error.ErrorMessage),
                        Escape(error.RawData ?? string.Empty),
                        Escape(error.CreatedAt.ToString("O"))));
                }

                await writer.FlushAsync(cancellationToken);
                return Results.Empty;
            })
            .Produces(StatusCodes.Status200OK, contentType: "text/csv")
            .WithName("ExportImportErrors");

        group.MapPost("/{id:guid}/retry", async Task<IResult> (Guid id, ISender sender, CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new RetryImportCommand(id), cancellationToken);
                return Results.Ok(result);
            })
            .Produces<ImportDto>()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("RetryImport");

        group.MapPost("/{id:guid}/cancel", async Task<IResult> (Guid id, ISender sender, CancellationToken cancellationToken) =>
            {
                var result = await sender.Send(new CancelImportCommand(id), cancellationToken);
                return Results.Ok(result);
            })
            .Produces<ImportDto>()
            .Produces(StatusCodes.Status404NotFound)
            .WithName("CancelImport");
    }

    private static string Escape(string value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        var needsQuotes = value.Any(c => c is ',' or '"' or '\n' or '\r');
        var escaped = value.Replace("\"", "\"\"");
        return needsQuotes ? $"\"{escaped}\"" : escaped;
    }
}
