using System.Collections.Generic;

namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class OrganisationConfiguration : ApplicationConfiguration
    {
        private class OrgFeature
        {
            public const string CultureInfo = "CultureInfo";
            public const string Preference = "Preference";
            public const string UICustomization = "UICustomization";
        }
        public Dictionary<string, Feature> Features { get; set; }

        public CultureInfo CultureInfo
        {
            get
            {
                return new CultureInfo(Features[OrgFeature.CultureInfo]);
            }
        }
        public Preference Preference
        {
            get
            {
                return new Preference(Features[OrgFeature.Preference]);
            }
        }
        public UICustomization UICustomization
        {
            get
            {
                return new UICustomization(Features[OrgFeature.UICustomization]);
            }
        }

        public DTAnalysisConfiguration DTAnalysisConfiguration { get; set; }
        public FeederAnalysisConfiguration FeederAnalysisConfiguration { get; set; }

    }
}

/*//System 
 * 
 * 
 * 
 * "GatewayCommissioning": true, ------Replace with RequiresExplicitCommissioning
  "IsGroupMeterSupported": true, ----- Replace with IsEnabled
User Interface
 "ShowGatewayConnectionLog": true,------ShowConnectionLog
  "ShowDiagnostic": true,



"PredictDisconnectDate": true,-----------PredictDisconnectDate
"batchSizeForLedgerProcessing": 30,-----------------LedgerProcessingBatchSize
  "ledgerProcessingBatchDelayInSeconds": 120, --------------LedgerProcessingBatchGapInSeconds
  "ledgerProcessingLockDurationInSeconds": 130,-------------LedgerProcessingLockDurationInSeconds
  "ledgerProcessingEnabled": false,------------------IsLedgerProcessingEnabled

User Interface
"IsPredictionOn": true,--------------IsPredictionEnabled
* 
 *  "MaxArrearPercentage": 50,------------MaxArrearPercentage--------------Pending
  "MinRechargeAmount": 500,-----------MaxArrearPercentage--------------Pending
 */




/*//Org 
 
 * 
 * "Estimation": {
    "PercentageMinActualInterval": 0,----------------Not required
    "WaitTimeBeforeEstimateInMins": 240,----------------WaitTimeBeforeEstimateInMins
    "DataSetLenghtForEstimation": 6,----------------DataSetLength
    "BatchSizeForEstimation": 100,-----------------Batch Size
    "MinActualDataSetRequiredPercent": 0,-------------MinActualDataSetRequiredInPercent
    "LoadSurveyIntegrationPeriod": 30,----------------Not required

 "NonCommunicationReportDays": {
    "TargetDays": [ 2, 5, 10, 30 ]
  },
 */

