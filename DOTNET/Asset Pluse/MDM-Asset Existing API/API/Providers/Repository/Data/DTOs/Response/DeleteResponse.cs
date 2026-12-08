using Providers.Common.Data;

namespace Providers.Repository.Data.DTOs.Response
{
    public class DeleteResponse
    {
        public bool CanDelete { get; set; }
        public string Message { get; set; }
    }
}