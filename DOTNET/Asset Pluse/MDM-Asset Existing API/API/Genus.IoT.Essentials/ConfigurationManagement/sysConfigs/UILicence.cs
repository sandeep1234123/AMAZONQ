namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class UILicence : Feature
    {
        internal UILicence(Feature feature) : base(feature) { }
        public bool DcuShowConnectionLog
        {
            get
            {
                return GetAttribute<bool>("DcuShowConnectionLog", false);
            }
            set
            {
                SetAttribute("DcuShowConnectionLog", value);
            }
        }

        public bool DcuShowDiagnostic
        {
            get
            {
                return GetAttribute<bool>("DcuShowDiagnostic", false);
            }
            set
            {
                SetAttribute("DcuShowDiagnostic", value);
            }
        }

        public bool PrepaymentShowPrediction
        {
            get
            {
                return GetAttribute<bool>("PrepaymentShowPrediction", false);
            }
            set
            {
                SetAttribute("PrepaymentPredictionEnabled", value);
            }
        }
        public bool ShowNonAvailabilityHyperLink
        {
            get
            {
                return GetAttribute<bool>("ShowNonAvailabilityHyperLink", false);
            }
            set
            {
                SetAttribute("ShowNonAvailabilityHyperLink", value);
            }
        }
    }
}
