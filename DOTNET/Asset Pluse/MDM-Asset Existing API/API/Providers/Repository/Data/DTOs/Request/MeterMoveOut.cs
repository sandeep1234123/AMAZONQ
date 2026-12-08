using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class MeterMoveOut 
    {
        public string MeterNumber { get; set; }
        public DateTime MoveOutLastReadingDate { get; set; }
        public string ReasonToMoveOut { get; set; }
        public DateTime MoveOutDate { get; set; }
        public List<MeterReading>? MoveOutLastReadings { get; set; }
        public List<MeterSealDetails>? MoveOutMeterSeales { get; set; }
        public Dictionary<string, UploadedFile>? MoveOutMeterImages { get; set; }
        public UploadedFile MoveOutMeterVideo { get; set; }
        public string MoveOutBy { get; set; }
        public string MoveOutRmk { get; set; }
    }
}
