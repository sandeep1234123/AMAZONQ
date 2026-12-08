namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class Gateway : Feature
    {
        internal Gateway(Feature feature) : base(feature) { }
        public bool RequiresExplicitCommissioning //TODO
        {
            get
            {
               return  GetAttribute<bool>("RequiresExplicitCommissioning", false);
            }
            set
            {
                SetAttribute("RequiresExplicitCommissioning", value);
            }
       }
    }
}
