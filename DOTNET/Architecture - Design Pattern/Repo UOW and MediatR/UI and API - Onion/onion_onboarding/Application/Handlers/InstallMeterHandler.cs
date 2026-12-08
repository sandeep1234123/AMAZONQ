using Application.Commands;
using Domain.Entities;
using Domain.Interfaces;
using MediatR;
using System.Text.Json;

namespace Application.Handlers;

public class InstallMeterHandler : IRequestHandler<InstallMeterCommand, Guid>
{
    private readonly IUnitOfWork _unitOfWork;

    public InstallMeterHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(InstallMeterCommand request, CancellationToken cancellationToken)
    {
        var meter = await _unitOfWork.Meters.GetByIdAsync(request.MeterId);
        if (meter == null)
            throw new InvalidOperationException($"Meter with ID {request.MeterId} not found");

        var consumer = await _unitOfWork.Consumers.GetByIdAsync(request.ConsumerId);
        if (consumer == null)
            throw new InvalidOperationException($"Consumer with ID {request.ConsumerId} not found");

        var installation = new MeterInstallation
        {
            Id = Guid.NewGuid(),
            MeterId = request.MeterId,
            ConsumerId = request.ConsumerId,
            InstalledOn = request.InstalledOn.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(request.InstalledOn, DateTimeKind.Utc) : request.InstalledOn.ToUniversalTime()
        };

        await _unitOfWork.MeterInstallations.AddAsync(installation);

        var auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            TableName = "MeterInstallations",
            Action = "CREATE",
            UserId = request.UserId,
            Timestamp = DateTime.UtcNow,
            Details = JsonSerializer.Serialize(new { installation.Id, installation.MeterId, installation.ConsumerId, installation.InstalledOn })
        };

        await _unitOfWork.AuditLogs.AddAsync(auditLog);

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            Title = "Meter Installation Complete",
            Message = $"Meter installed successfully for Consumer ID: {consumer.Name}",
            CreatedAt = DateTime.UtcNow,
            UserId = request.UserId
        };
        await _unitOfWork.Notifications.AddAsync(notification);

        await _unitOfWork.CompleteAsync();

        return installation.Id;
    }
}
