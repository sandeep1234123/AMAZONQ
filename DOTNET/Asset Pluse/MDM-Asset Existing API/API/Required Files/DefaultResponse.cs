using System;

using Genus.IoT.Essentials.Web.Views;

namespace Genus.IoT.Essentials.Web
{
    public class DefaultResponse
    {
        public string Title { get; set; }
        public Object LastLoadTime { get; set; } = DateTime.Now;
        public object RequestDetails { get; set; }
        public object CultureInfo { get; set; }
        public object Data { get; set; }
        public View View { get; set; }
        public OperationDetails Operation { get; set; }
    }
   
}