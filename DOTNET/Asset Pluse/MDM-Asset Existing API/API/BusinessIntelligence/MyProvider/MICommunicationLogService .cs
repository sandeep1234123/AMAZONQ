using BusinessIntelligence.Interface;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.MyProvider;


public class MICommunicationLogService : IMICommunicationLogService
{
    private readonly IMICommunicationLogRepository _repository;

    public MICommunicationLogService(
        IMICommunicationLogRepository repository)
    {
        _repository = repository;
    }

    public void Save(MICommunicationLog log)
    {
        _repository.Save(log);
    }
}