using System;
using System.Data;

namespace Genus.IoT.Essentials.Integration
{
    public interface IMeterDataProvider
    {
        DataSet GetInstantaneousReadData(long startingIDNotIncluded, int? batchSize = null);
        DataSet GetLoadSurveyData(long startingIDNotIncluded, int? batchSize = null);
        DataSet GetDailyEnergyData(long startingIDNotIncluded, int? batchSize = null);
        DataSet GetBillingData(long startingIDNotIncluded, int? batchSize = null);
        DataSet GetEventsData(long startingIDNotIncluded, int? batchSize = null);
    }
}
