using Providers.Repository.Data.DTOs.Response;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Interfaces;

public interface IMICommunicationLogRepository
{
    void Save(MICommunicationLog log);
}