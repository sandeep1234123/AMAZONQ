using Application.Commands;
using Domain.Entities;
using Domain.Interfaces;
using MediatR;
using System.Text.Json;

namespace Application.Handlers;

public class CreateConsumerHandler : IRequestHandler<CreateConsumerCommand, Guid>
{
    private readonly IUnitOfWork _unitOfWork;

    public CreateConsumerHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateConsumerCommand request, CancellationToken cancellationToken)
    {
        var consumer = new Consumer
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Address = request.Address,
            Mobile = request.Mobile
        };

        await _unitOfWork.Consumers.AddAsync(consumer);

        var auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            TableName = "Consumers",
            Action = "CREATE",
            UserId = request.UserId,
            Details = JsonSerializer.Serialize(new { consumer.Id, consumer.Name, consumer.Address, consumer.Mobile })
        };

        await _unitOfWork.AuditLogs.AddAsync(auditLog);

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            Title = "New Consumer Added",
            Message = $"Consumer '{consumer.Name}' has been successfully registered",
            CreatedAt = DateTime.UtcNow,
            UserId = request.UserId
        };
        await _unitOfWork.Notifications.AddAsync(notification);

        await _unitOfWork.CompleteAsync();

        return consumer.Id;
    }
}
