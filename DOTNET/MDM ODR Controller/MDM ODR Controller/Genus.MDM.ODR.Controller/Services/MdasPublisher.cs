using Genus.Message.Broker.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Genus.MDM.ODR.Controller.Services;

public sealed class MdasPublisher
{
    private readonly IMessageBroker _messageBroker;

    public MdasPublisher(
        IMessageBroker messageBroker)
    {
        _messageBroker = messageBroker;
    }

    public async Task<(bool Success, string Message)>
        PublishDisconnectAsync(
            MeterJobRequest request)
    {
        try
        {
            var response =
                await _messageBroker.AddMeterJob(
                    request,
                    isSaveEnabled: false);

            return
            (
                response.StatusCode is 200 or 201,
                response.Message ?? string.Empty
            );
        }
        catch (Exception ex)
        {
            return
            (
                false,
                ex.Message
            );
        }
    }
}
