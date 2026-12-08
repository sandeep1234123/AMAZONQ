using Genus.IoT.Essentials.Web.Views;
using Providers.Common.Data;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;

namespace BusinessIntelligence.MyProvider.Data
{
    public class DashboardView : View
    {
        public DataTable MeterCountByStatus { get; set; }
        public DataTable MeterCountByMF { get; set; }
        public DataTable MeterCountByMeterType  { get; set; }
        public DataTable QuantityByMeterType { get; set; }
        public DataTable MeterCountByVendor { get; set; }
        public DataTable VendorCountByVendorType { get; set; }
    }
}
