namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class Estimation : Feature
    {
        internal Estimation(Feature feature) : base(feature) { }
        public uint WaitTimeBeforeEstimateInMins
        {
            get
            {
               return  GetAttribute<uint>("WaitTimeBeforeEstimateInMins", 240);
            }
            set
            {
                SetAttribute("WaitTimeBeforeEstimateInMins", value);
            }
       }

        public uint DataSetLength
        {
            get
            {
                return GetAttribute<uint>("DataSetLength", 2);
            }
            set
            {
                SetAttribute("DataSetLength", value);
            }
        }

        public uint BatchSize
        {
            get
            {
                return GetAttribute<uint>("BatchSize", 100);
            }
            set
            {
                SetAttribute("BatchSize", value);
            }
        }

        public decimal MinActualDataSetRequiredPercent
        {
            get
            {
                return GetAttribute<decimal>("MinActualDataSetRequiredPercent", 0);
            }
            set
            {
                SetAttribute("MinActualDataSetRequiredPercent", value);
            }
        }
    }
}

//{
//    "Name": "Estimation",
//  "IsEnabled": false,
//  "Attributes": {
//        "WaitTimeBeforeEstimateInMins": 340,
//    "DataSetLength": 4,
//    "BatchSize": 1000,
//    "MinActualDataSetRequiredPercent": 50
//  }
//}
