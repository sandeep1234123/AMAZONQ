using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Genus.IoT.Essentials.Web.Helper
{
    public static class ResponseHelper
    {
        public static DefaultResponse Response(
            string title,
            object requestDetails,
            object data,
            OperationStatus status = OperationStatus.Success,
            string[] messages = null,
            DateTime? date = null)
        {
            return new DefaultResponse
            {
                Title = title,
                RequestDetails = requestDetails,
                Data = data,
                Operation = new OperationDetails
                {
                    Status = status,
                    Messages = messages,
                    Date = date ?? DateTime.Now
                }
            };
        }
    }
}
