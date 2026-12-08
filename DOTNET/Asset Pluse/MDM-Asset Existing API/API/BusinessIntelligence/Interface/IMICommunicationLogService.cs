using Providers.Repository.Data.DTOs.Response;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface IMICommunicationLogService
    {
        void Save(MICommunicationLog log);
    }
}
