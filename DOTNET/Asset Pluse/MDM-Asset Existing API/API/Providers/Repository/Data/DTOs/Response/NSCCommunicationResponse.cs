using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Response;

public class NSCCommunicationResponse
{
    public string Status { get; set; }
    public string Message { get; set; }
    public string AppId { get; set; }
}