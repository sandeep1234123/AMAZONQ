using DocumentFormat.OpenXml.Bibliography;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.AdapterServiceLayer;

//Introduce a Data Service Layer
public interface IAdapterDataService
{
    //Step 3: Implement ConsumerKnoAdapter Properly
    Task<OnboardingRequest> GetOnboardingData(string status);
  
    Task<string> GetConsumerNoByMeter(string meterNo);
    //Step 4: Source Update Logic(Important)
    Task<string> UpdateSourceRemark(string existingSource, string newSource);
}