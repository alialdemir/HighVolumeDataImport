using HighVolumeDataImport.Application.Common.Interfaces;

namespace HighVolumeDataImport.Application.Imports.Commands.ProcessImport;

/// <summary>Application command invoked by the Hangfire job running inside the Worker.</summary>
public sealed record ProcessImportCommand(Guid ImportId) : IRequest;

public sealed class ProcessImportCommandHandler : IRequestHandler<ProcessImportCommand>
{
    private readonly IImportProcessor _processor;

    public ProcessImportCommandHandler(IImportProcessor processor) => _processor = processor;

    public Task Handle(ProcessImportCommand request, CancellationToken cancellationToken) =>
        _processor.ProcessAsync(request.ImportId, cancellationToken);
}
