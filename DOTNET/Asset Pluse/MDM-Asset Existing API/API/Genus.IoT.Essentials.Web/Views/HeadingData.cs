namespace Genus.IoT.Essentials.Web.Views
{
    public class HeadingData
    {
        public string Name { get; set; }
        public bool Visible { get; set; }
        public string ColumnName { get; set; }
        public bool? NeedHover { get; set; }
        public string Format { get; set; }
        public string Unit { get; set; }
        public bool? IsLink { get; set; }
        public string LinkDisplay { get; set; }
        public string Route { get; set; }
        public bool? IsPopUp { get; set; }
        public bool? IsFileDownload { get; set; }
        public HeadingData()
        {
        }
        public HeadingData(string name, bool visible = true)
        {
            this.Name = name;
            this.Visible = visible;
        }
    }
}
