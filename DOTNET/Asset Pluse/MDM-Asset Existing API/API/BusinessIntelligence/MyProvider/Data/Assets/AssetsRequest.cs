using System;

namespace BusinessIntelligence.MyProvider.Data.Assets
{
    public class AssetsRequest
    {
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public string AssetType { get; set; }
        public int bulkUploadId { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}