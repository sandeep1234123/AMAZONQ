using Genus.IoT.Essentials.Web.Views;
using Providers.Common.Data;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;

namespace BusinessIntelligence.MyProvider.Data
{
    public class DownloadView
    {
        public string? Title { get; set; } = null;
        public string? SubTitle { get; set; } = null;
        public DataTable Data { get; set; }
    }
}
