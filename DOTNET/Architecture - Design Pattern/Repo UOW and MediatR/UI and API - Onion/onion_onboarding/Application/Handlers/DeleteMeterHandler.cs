using Application.Commands;
using Domain.Entities;
using Domain.Interfaces;
using MediatR;
using System.Text.Json;

namespace Application.Handlers;

public class DeleteMeterHandler : IRequestHandler<DeleteMeterCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteMeterHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteMeterCommand request, CancellationToken cancellationToken)
    {
        var meter = await _unitOfWork.Meters.GetByIdAsync(request.Id);
        if (meter == null) return false;

        _unitOfWork.Meters.Delete(meter);

        var auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            TableName = "Meters",
            Action = "DELETE",
            UserId = request.UserId,
            Timestamp = DateTime.UtcNow,
            Details = JsonSerializer.Serialize(new { meter.Id, meter.SerialNumber })
        };

        await _unitOfWork.AuditLogs.AddAsync(auditLog);

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            Title = "Meter Deleted",
            Message = $"Meter '{meter.SerialNumber}' has been successfully deleted",
            CreatedAt = DateTime.UtcNow,
            UserId = request.UserId
        };
        await _unitOfWork.Notifications.AddAsync(notification);

        await _unitOfWork.CompleteAsync();

        return true;
    }
}