using DocumentFormat.OpenXml.Office2016.Excel;
using Genus.IoT.Essentials.Integration;
using Providers.AdapterFactory;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.Mapper;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using System;
using System.Threading.Tasks;

namespace Providers.AdapterSource;

public class ConsumerknoAdapter : IRequestAdapter
{
    private readonly ICommonRepository _repo;

    public ConsumerknoAdapter(ICommonRepository repo)
    {
        _repo = repo;
    }

    public async Task<CommonParameterRequest> ConvertAsync(object input)
    {

        if (input is not OnboardingRequest request)
            throw new Exception("Invalid input type for ConsumerAdapter");

        var source = input as OnboardingRequest;

        if (source == null)
            throw new Exception("Invalid input type for ConsumerAdapter");
        //var source = SourceHelper.AppendSource(request.Source, "Consumer");

        var consumerNo = await _repo.GetConsumerNoByMeterAsync(request.MeterNumber);


        var result = new CommonParameterRequest
        {
            kNo = request.AccountNo,
            MeterNo = request.MeterNumber,
            ConsumerNo = consumerNo,
            Source = "Consumer"
        };

        return result;

    }
}


