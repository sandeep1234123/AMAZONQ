using BusinessIntelligence.MyProvider.Data.Assets;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface IBulkDataProcessor
    {
        DateTime startDate { get; set; }
        List<string> ValidateFileDetails(AssetsRequest request);
        string ImportFileData(AssetsRequest request);
    }
}
