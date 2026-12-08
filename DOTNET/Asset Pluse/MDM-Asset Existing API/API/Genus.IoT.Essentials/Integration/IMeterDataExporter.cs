using System.Data;

namespace Genus.IoT.Essentials.Integration
{
    public interface IMeterDataExporter
    {
        string ExtractBillingData(ExternalRequestContext context, DataSet billPushData);
        string ExtractDailyEnergyData(ExternalRequestContext context, DataSet dailyEnergyPushData);
        string ExtractEventsData(ExternalRequestContext context, DataSet eventsPushData);
        string ExtractInstantaneousReadData(ExternalRequestContext context, DataSet instantData);
        string ExtractLoadSurveyData(ExternalRequestContext context, DataSet loadSurveyPushData);
    }
}


