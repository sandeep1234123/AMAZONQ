using Application.Commands;
using Domain.Entities;
using Domain.Interfaces;
using MediatR;
using System.Text.Json;

namespace Application.Handlers;

public class UpdateConsumerHandler : IRequestHandler<UpdateConsumerCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;

    public UpdateConsumerHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(UpdateConsumerCommand request, CancellationToken cancellationToken)
    {
        var consumer = await _unitOfWork.Consumers.GetByIdAsync(request.Id);
        if (consumer == null) return false;

        consumer.Name = request.Name;
        consumer.Address = request.Address;
        consumer.Mobile = request.Mobile;

        _unitOfWork.Consumers.Update(consumer);

        var auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            TableName = "Consumers",
            Action = "UPDATE",
            UserId = request.UserId,
            Timestamp = DateTime.UtcNow,
            Details = JsonSerializer.Serialize(new { consumer.Id, consumer.Name, consumer.Address, consumer.Mobile })
        };

        await _unitOfWork.AuditLogs.AddAsync(auditLog);
        await _unitOfWork.CompleteAsync();

        return true;
    }
}