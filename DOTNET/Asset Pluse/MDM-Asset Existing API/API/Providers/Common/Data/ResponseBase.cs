using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Providers.Common.Data
{
    public class ResponseBase
    {
        public ResponseBase()
        {
            Status = ResponseStatus.Success;
            Message = ResponseStatus.Success.ToString();
            ErrorDescription = string.Empty;
        }

        [Required]
        public ResponseStatus Status { get; set; }

        [Required]
        public string ErrorDescription { get; set; }

        public List<string> ErrorsDescription { get; set; }

        [Required]
        public string Message { get; set; }

        [Required]
        public string ErrorTransactionId { get; set; }
    }

    public class ApiResponses
    {
        public bool Success { get; set; }

        public string Message { get; set; } = string.Empty;

        public object? Data { get; set; }

        public static ApiResponses SuccessResponse(string message, object? data = null)
        {
            return new ApiResponses
            {
                Success = true,
                Message = message,
                Data = data
            };
        }

        public static ApiResponses Failure(string message)
        {
            return new ApiResponses
            {
                Success = false,
                Message = message
            };
        }
    }
}