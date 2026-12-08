using Microsoft.AspNetCore.Http;
using System;

namespace Providers.Repository.Data.DTOs.Request
{
    public class UploadedFile
    {
        public string Photo { get; set; }
        public string FileName { get; set; }
        public string FileType { get; set; }
        public string FilePath { get; set; }
        public bool? IsTemporary { get; set; }
    }

    public class UploadedFileWithUpdatedFileName : UploadedFile
    {
        public string UpdatedFileName { get; set; }
    }

    public class TempUploadedFiles
    {
        public IFormFileCollection Files { get; set; }
        public string FileType { get; set; }
    }
}
