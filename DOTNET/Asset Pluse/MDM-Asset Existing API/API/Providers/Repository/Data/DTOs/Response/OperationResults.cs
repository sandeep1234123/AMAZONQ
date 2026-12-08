using System;

namespace Providers.Repository.Data.DTOs.Response
{
    public class OperationResults<T>
    {
        public T Data { get; set; }
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }
        public int StatusCode { get; set; }
    }
}
