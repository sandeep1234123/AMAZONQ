using Application.Commands;
using Domain.Entities;
using Domain.Interfaces;
using MediatR;
using System.Text.Json;

namespace Application.Handlers;

public class CreateMeterHandler : IRequestHandler<CreateMeterCommand, Guid>
{
    private readonly IUnitOfWork _unitOfWork;

    public CreateMeterHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateMeterCommand request, CancellationToken cancellationToken)
    {
        var meter = new Meter
        {
            Id = Guid.NewGuid(),
            SerialNumber = request.SerialNumber,
            Model = request.Model
        };

        await _unitOfWork.Meters.AddAsync(meter);

        var auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            TableName = "Meters",
            Action = "CREATE",
            UserId = request.UserId,
            Details = JsonSerializer.Serialize(new { meter.Id, meter.SerialNumber, meter.Model })
        };

        await _unitOfWork.AuditLogs.AddAsync(auditLog);

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            Title = "New Meter Added",
            Message = $"Meter '{meter.SerialNumber}' ({meter.Model}) has been successfully created",
            CreatedAt = DateTime.UtcNow,
            UserId = request.UserId
        };
        await _unitOfWork.Notifications.AddAsync(notification);

        await _unitOfWork.CompleteAsync();

        return meter.Id;
    }
}
