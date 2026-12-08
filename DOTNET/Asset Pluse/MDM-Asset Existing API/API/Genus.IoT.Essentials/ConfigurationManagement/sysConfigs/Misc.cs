namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class Misc : Feature
    {
        internal Misc(Feature feature) : base(feature) { }
        public string DefaultMeterState
        {
            get
            {
                return GetAttribute<string>("DefaultMeterState", "Inventory");
            }
            set
            {
                SetAttribute("DefaultMeterState", value);
            }
        }
    }
}
