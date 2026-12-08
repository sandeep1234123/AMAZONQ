using Providers.Common.Data;

namespace Providers.Repository.Data.DTOs.Response
{
    public class SuccessResponse
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; }
    }
    //public class NotFoundResponse
    //{
    //    public bool CannotFound { get; set; }
    //    public string Message { get; set; }
    //}
}