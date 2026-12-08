using Genus.IoT.Essentials.Integration;
using Microsoft.Extensions.DependencyInjection;
using Providers.AdapterSource;
using Providers.Repository.Data.DTOs.Request;
using System;


namespace Providers.AdapterFactory;


public class AdapterFactory : IAdapterFactory
{
    private readonly IServiceProvider _provider;

    public AdapterFactory(IServiceProvider provider)
    {
        _provider = provider;
    }

    public IRequestAdapter GetAdapter(string source, string serviceType)
    {
        return (source, serviceType) switch
        {
            ("Consumer", "0") =>
                _provider.GetRequiredService<ConsumerknoAdapter>(),

            ("ConsumerOnboarded", "0" or "1") =>
                _provider.GetRequiredService<ConsumerOnboardedAdapter>(),

            ("Meter", "0" or "1") =>
                _provider.GetRequiredService<MeterAdapter>(),

            ("WFMKnoUpdate", "0") =>
                _provider.GetRequiredService<WFMKnoUpdateAdapter>(),

            ("MeterInstallation", "0" or "1") =>
            _provider.GetRequiredService<MeterInstallationSyncAdapter>(),

            _ => throw new ArgumentException(
                $"No adapter found for Source: {source}, ServiceType: {serviceType}")
        };
    }

    public IRequestWFMAdapter GetWFMAdapter(string source)
    {
        return (source) switch
        {
            //UPPCL
            ("UPPCL") =>
                _provider.GetRequiredService<UPPCLCommonAdapter>(),
            ("CSPDCL") =>
                _provider.GetRequiredService<UPPCLCommonAdapter>(),
            _ => throw new ArgumentException(
                $"No adapter found for Source: {source}")
        };
    }

    public IRequestWFMAdapter GetWFMknoUpdate(string source)
    {
        return (source) switch
        {
            //UPPCL
            ("UPPCL") =>
                _provider.GetRequiredService<UPPCLCommonAdapter>(),
            _ => throw new ArgumentException(
                $"No adapter found for Source: {source}")
        };
    }
}
