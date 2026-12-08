using Application.Commands;
using Domain.Entities;
using Domain.Interfaces;
using MediatR;
using System.Text.Json;

namespace Application.Handlers;

public class UpdateMeterHandler : IRequestHandler<UpdateMeterCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;

    public UpdateMeterHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(UpdateMeterCommand request, CancellationToken cancellationToken)
    {
        var meter = await _unitOfWork.Meters.GetByIdAsync(request.Id);
        if (meter == null) return false;

        meter.SerialNumber = request.SerialNumber;
        meter.Model = request.Model;

        _unitOfWork.Meters.Update(meter);

        var auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            TableName = "Meters",
            Action = "UPDATE",
            UserId = request.UserId,
            Timestamp = DateTime.UtcNow,
            Details = JsonSerializer.Serialize(new { meter.Id, meter.SerialNumber, meter.Model })
        };

        await _unitOfWork.AuditLogs.AddAsync(auditLog);
        await _unitOfWork.CompleteAsync();

        return true;
    }
}