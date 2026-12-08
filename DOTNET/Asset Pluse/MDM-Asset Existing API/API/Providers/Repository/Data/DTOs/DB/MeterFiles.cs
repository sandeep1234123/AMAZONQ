using System;

namespace Providers.Repository.Data.DTOs.DB
{
    public class MeterFiles
    {
        public int Id { get; set; }
        public string DlvryChlnNo { get; set; }
        public string DsptchInstrctnNo { get; set; }
        public string InspctnRpt { get; set; }
        public DateTime CreatedDate { get; set; }
        public int CreatedBy { get; set; }
    }
}
