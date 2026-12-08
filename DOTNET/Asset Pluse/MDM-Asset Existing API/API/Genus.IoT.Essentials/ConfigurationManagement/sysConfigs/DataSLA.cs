namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class DataSLA : Feature
    {
        internal DataSLA(Feature feature) : base(feature) { }
        public uint DailyEnergyDataAvailability
        {
            get
            {
                return GetAttribute<uint>("DailyEnergyDataAvailability", 86400);
            }
            set
            {
                SetAttribute("DailyEnergyDataAvailability", value);
            }
        }

        public uint DailyEnergyProcessingTime
        {
            get
            {
                return GetAttribute<uint>("DailyEnergyProcessingTime", 86400);
            }
            set
            {
                SetAttribute("DailyEnergyProcessingTime", value);
            }
        }

        public uint DailyEnergyMaxRequestSizeInDays
        {
            get
            {
                return GetAttribute<uint>("DailyEnergyMaxRequestSizeInDays", 45);
            }
            set
            {
                SetAttribute("DailyEnergyMaxRequestSizeInDays", value);
            }
        }
        public uint LoadSurveyDataAvailability
        {
            get
            {
                return GetAttribute<uint>("LoadSurveyDataAvailability", 86400);
            }
            set
            {
                SetAttribute("LoadSurveyDataAvailability", value);
            }
        }
        public uint LoadSurveyProcessingTime
        {
            get
            {
                return GetAttribute<uint>("LoadSurveyProcessingTime", 86400);
            }
            set
            {
                SetAttribute("LoadSurveyProcessingTime", value);
            }
        }

        public uint LoadProfileMaxRequestSizeInHours
        {
            get
            {
                return GetAttribute<uint>("LoadProfileMaxRequestSizeInHours", 24);
            }
            set
            {
                SetAttribute("LoadProfileMaxRequestSizeInHours", value);
            }
        }

        public uint BillingDataAvailability
        {
            get
            {
                return GetAttribute<uint>("BillingDataAvailability", 432000);
            }
            set
            {
                SetAttribute("BillingDataAvailability", value);
            }
        }

        public System.DateTime SystemStartDateddMMyyyy
        {
            get
            {
                return GetAttribute<System.DateTime>("SystemStartDateddMMyyyy", System.DateTime.Now);
            }
            set
            {
                SetAttribute("SystemStartDateddMMyyyy", value);
            }
        }

        public System.DateTime SystemStartDate
        {
            get
            {
                return GetAttribute<System.DateTime>("SystemStartDate", System.DateTime.Now);
            }
            set
            {
                SetAttribute("SystemStartDate", value);
            }
        }

        public int DataRetentionPeriodInDays
        {
            get
            {
                return GetAttribute<int>("DataRetentionPeriodInDays", 90);
            }
            set
            {
                SetAttribute("DataRetentionPeriodInDays", value);
            }
        }
        public int OnlineCriteriaInMins
        {
            get
            {
                return GetAttribute<int>("OnlineCriteriaInMins", 20);
            }
            set
            {
                SetAttribute("OnlineCriteriaInMins", value);
            }
        }
        public int MeterRtcDriftThresholdInSeconds
        {
            get
            {
                return GetAttribute<int>("MeterRtcDriftThresholdInSeconds", 300);
            }
            set
            {
                SetAttribute("MeterRtcDriftThresholdInSeconds", value);
            }
        }
    }
}

//{
//    "Name": "DataSLA",
//  "IsEnabled": false,
//  "Attributes": {
//        "DailyEnergyDataAvailability": 1000,
//    "DailyEnergyProcessingTime": 2000,
//    "DailyEnergyProcessingTime": 3000,
//    "DailyEnergyMaxRequestSizeInDays": 4000,
//    "LoadSurveyDataAvailability": 5000,
//    "LoadSurveyProcessingTime": 6000,
//    "LoadProfileMaxRequestSizeInHours": 7000
//  }
//}
