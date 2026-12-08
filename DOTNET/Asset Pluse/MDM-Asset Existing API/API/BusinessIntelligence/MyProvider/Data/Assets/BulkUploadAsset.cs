using Providers.Common.Data;
using Providers.Repository.Data;
using System.Collections.Generic;

namespace BusinessIntelligence.MyProvider.Data.Assets
{
    public class BulkUploadAsset
    {
        public string AssetType { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }
    }
}