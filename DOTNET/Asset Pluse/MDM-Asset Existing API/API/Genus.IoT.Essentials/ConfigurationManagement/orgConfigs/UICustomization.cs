namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class UICustomization : Feature
    {
        internal UICustomization(Feature feature) : base(feature) { }
        public uint[] NonCommunicationReportDays
        {
            get
            {
                return GetAttribute<uint[]>("NonCommunicationReportDays", new uint[] { 1, 3, 5, 7 });
            }
            set
            {
                SetAttribute("NonCommunicationReportDays", value);
            }
        }
        public int NotCommunicatingSinceXDays
        {
            get
            {
                return GetAttribute<int>("NotCommunicatingSinceXDays", 3);
            }
            set
            {
                SetAttribute("NotCommunicatingSinceXDays", value);
            }
        }
        public int CommunicatingWithinHours
        {
            get
            {
                return GetAttribute<int>("CommunicatingWithinHours", 24);
            }
            set
            {
                SetAttribute("CommunicatingWithinHours", value);
            }
        }
    }
}
