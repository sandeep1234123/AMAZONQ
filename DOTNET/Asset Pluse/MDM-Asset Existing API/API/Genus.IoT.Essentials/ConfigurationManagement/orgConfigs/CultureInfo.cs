namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class CultureInfo : Feature
    {
        Datetimeformats datetimeformats;

        public CultureInfo()
        {
            datetimeformats = new Datetimeformats(this);
        }
        internal CultureInfo(Feature feature)
            : base(feature)
        {
            datetimeformats = new Datetimeformats(this);
        }
        
        public string CultureName
        {
            get
            {
                return GetAttribute<string>("CultureName", "en-IN");
            }
            set
            {
                SetAttribute("CultureName", value);
            }
        }
        public Datetimeformats DateTimeFormats
        {
            get
            {
                return datetimeformats;
            }
        }
    }

    public class Datetimeformats
    {
        private readonly Feature feature;

        internal Datetimeformats(Feature feature)
        {
            this.feature = feature;
        }

        public string LongDatePattern
        {
            get
            {
                return feature.GetAttribute<string>("LongDatePattern", "dddd, MMMM dd, yyyy");
            }
            set
            {
                feature.SetAttribute("LongDatePattern", value);
            }
        }
        public string LongTimePattern
        {
            get
            {
                return feature.GetAttribute<string>("LongTimePattern", "HH:mm:ss");
            }
            set
            {
                feature.SetAttribute("LongTimePattern", value);
            }
        }
        public string ShortDatePattern
        {
            get
            {
                return feature.GetAttribute<string>("ShortDatePattern", "dd/MM/yyyy");
            }
            set
            {
                feature.SetAttribute("ShortDatePattern", value);
            }
        }
        public string ShortTimePattern
        {
            get
            {
                return feature.GetAttribute<string>("ShortTimePattern", "HH:mm");
            }
            set
            {
                feature.SetAttribute("ShortTimePattern", value);
            }
        }
        public string YearMonthPattern
        {
            get
            {
                return feature.GetAttribute<string>("YearMonthPattern", "MMM-yy");
            }
            set
            {
                feature.SetAttribute("YearMonthPattern", value);
            }
        }
        public string FullDateTimePattern
        {
            get
            {
                return feature.GetAttribute<string>("FullDateTimePattern", "dd/MM/yyyy HH:mm:ss");
            }
            set
            {
                feature.SetAttribute("FullDateTimePattern", value);
            }
        }
        public string LongDateShortTimePattern
        {
            get
            {
                return feature.GetAttribute<string>("LongDateShortTimePattern", "dd/MM/yyyy HH:mm");
            }
            set
            {
                feature.SetAttribute("LongDateShortTimePattern", value);
            }
        }
    }


    //"CultureInfo": {
    //   "Name": "CultureInfo",
    //   "IsEnabled": false,
    //   "Attributes": {
    //     "CultureName": "en-IN2",
    //     "LongDatePattern": "dddd, MMMM dd, yyyy2",
    //     "LongTimePattern": "HH:mm:ss2",
    //     "ShortDatePattern": "dd/MM/yyyy2",
    //     "ShortTimePattern": "HH:mm2",
    //     "YearMonthPattern": "MMM-yy2",
    //     "FullDateTimePattern": "dd/MM/yyyy HH:mm:ss2"
    //   }
    // }
}
