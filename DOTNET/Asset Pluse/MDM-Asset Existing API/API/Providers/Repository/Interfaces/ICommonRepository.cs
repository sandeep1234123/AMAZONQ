using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dapper;

namespace Providers.Repository.Interfaces;

public interface ICommonRepository
{

    (List<int> hierarchyIds, string networkHierarchy) GetOffAndNetworkHierarchyOfUser();

    //For Adapter Repository
    Task<List<OnboardingData>> GetOnboardingDataAsync();
    Task<string> GetConsumerNoByMeterAsync(string meterNo);
}
