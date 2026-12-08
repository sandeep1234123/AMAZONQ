

using System;

namespace Providers.Utility
{
    public class JsonResponse<T>
    {
        public T data { get; set; }

        public ApiStatus operation { get; set; }
    }

    public class ApiStatus
    {
        public string Status { get; set; }
        // Property to check if the status is successful
        public bool Success => Status != null && Status.Equals("Success", StringComparison.OrdinalIgnoreCase);
    }
}