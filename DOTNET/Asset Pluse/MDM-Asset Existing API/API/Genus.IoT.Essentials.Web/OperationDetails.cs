using System;

namespace Genus.IoT.Essentials.Web
{
    public class OperationDetails
    {
        public OperationStatus Status { get; set; }
        public string[] Messages { get; set; }
        public DateTime Date { get; set; }
    }
}