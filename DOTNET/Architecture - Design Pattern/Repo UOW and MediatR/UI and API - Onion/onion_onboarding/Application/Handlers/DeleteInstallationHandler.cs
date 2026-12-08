using Application.Commands;
using Domain.Entities;
using Domain.Interfaces;
using MediatR;
using System.Text.Json;

namespace Application.Handlers;

public class DeleteInstallationHandler : IRequestHandler<DeleteInstallationCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteInstallationHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteInstallationCommand request, CancellationToken cancellationToken)
    {
        var installation = await _unitOfWork.MeterInstallations.GetByIdAsync(request.Id);
        if (installation == null) return false;

        _unitOfWork.MeterInstallations.Delete(installation);

        var auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            TableName = "MeterInstallations",
            Action = "DELETE",
            UserId = request.UserId,
            Timestamp = DateTime.UtcNow,
            Details = JsonSerializer.Serialize(new { installation.Id, installation.MeterId, installation.ConsumerId })
        };

        await _unitOfWork.AuditLogs.AddAsync(auditLog);

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            Title = "Installation Deleted",
            Message = $"Meter installation has been successfully removed",
            CreatedAt = DateTime.UtcNow,
            UserId = request.UserId
        };
        await _unitOfWork.Notifications.AddAsync(notification);

        await _unitOfWork.CompleteAsync();

        return true;
    }
}