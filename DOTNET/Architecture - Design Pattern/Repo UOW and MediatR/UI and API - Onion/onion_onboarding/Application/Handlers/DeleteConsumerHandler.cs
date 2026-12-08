using Application.Commands;
using Domain.Entities;
using Domain.Interfaces;
using MediatR;
using System.Text.Json;

namespace Application.Handlers;

public class DeleteConsumerHandler : IRequestHandler<DeleteConsumerCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteConsumerHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteConsumerCommand request, CancellationToken cancellationToken)
    {
        var consumer = await _unitOfWork.Consumers.GetByIdAsync(request.Id);
        if (consumer == null) return false;

        _unitOfWork.Consumers.Delete(consumer);

        var auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            TableName = "Consumers",
            Action = "DELETE",
            UserId = request.UserId,
            Timestamp = DateTime.UtcNow,
            Details = JsonSerializer.Serialize(new { consumer.Id, consumer.Name })
        };

        await _unitOfWork.AuditLogs.AddAsync(auditLog);

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            Title = "Consumer Deleted",
            Message = $"Consumer '{consumer.Name}' has been successfully deleted",
            CreatedAt = DateTime.UtcNow,
            UserId = request.UserId
        };
        await _unitOfWork.Notifications.AddAsync(notification);

        await _unitOfWork.CompleteAsync();

        return true;
    }
}