using System;
using System.Collections.Generic;

namespace Providers.Repository.Data.Model
{
    public class JioRequestDto
    {
        public string RequestId { get; set; }
        public string AccountId { get; set; }
        public string ConsumerName { get; set; }
        public string metersrno { get; set; }
        public string mobilenumber { get; set; }
        public string prepaidpostpaidflag { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? lastattemptonboardsyncdate { get; set; }
        public string SyncStatus { get; set; }
        public string jioonboardconsumerremark { get; set; }
        public int totalrecords { get; set; }
        public string validationerror { get; set; }
    }

}
