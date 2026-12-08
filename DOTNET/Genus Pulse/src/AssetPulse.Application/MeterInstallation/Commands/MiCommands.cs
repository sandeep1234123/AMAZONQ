using AssetPulse.Application.Common.Interfaces;
using AssetPulse.Application.MeterInstallation.DTOs;
using MediatR;

namespace AssetPulse.Application.MeterInstallation.Commands;

public record RetrySyncCommand(
    string MiId,
    string TargetSystem,
    string Operation,
    string RetriedBy
) : IRequest<RetryResultDto>;

public class RetrySyncCommandHandler(ICommunicationLogRepository repo)
    : IRequestHandler<RetrySyncCommand, RetryResultDto>
{
    public async Task<RetryResultDto> Handle(RetrySyncCommand req, CancellationToken ct)
    {
        // Calls sp_retry_sync stored procedure via repository
        var retryLogId = await repo.RetrySyncAsync(
            req.MiId, req.TargetSystem, req.Operation, req.RetriedBy);

        return new RetryResultDto(retryLogId, "pending", "Retry accepted. Cell moved to pending.");
    }
}
