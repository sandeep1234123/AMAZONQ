using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.AdapterServiceLayer;

public class AdapterDataService : IAdapterDataService
{
    private readonly AppDbContext _context;

    public AdapterDataService(AppDbContext context)
    {
        _context = context;
    }

    //Get onboarding data
    public async Task<OnboardingData> GetOnboardingDataAsync(string status)
    {
        return await _context.OnboardingData
            .Where(x => x.Status == status)
            .OrderByDescending(x => x.CreatedDate)
            .FirstOrDefaultAsync();
    }

    // 🔹 Get ConsumerNo using MeterNo
    public async Task<string> GetConsumerNoByMeterAsync(string meterNo)
    {
        var data = await _context.MeterInstallation
            .Where(x => x.MeterNo == meterNo)
            .Select(x => x.ConsumerNo)
            .FirstOrDefaultAsync();

        return data;
    }

    // 🔹 Append source logic
    public async Task<string> UpdateSourceRemarkAsync(string existingSource, string newSource)
    {
        if (string.IsNullOrWhiteSpace(existingSource))
            return newSource;

        var sources = existingSource.Split(',')
            .Select(x => x.Trim())
            .ToList();

        if (sources.Contains(newSource))
            return existingSource;

        return $"{existingSource},{newSource}";
    }
}