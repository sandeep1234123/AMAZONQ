using Application.DTOs;
using Application.Query;
using Domain.Entities;
using Domain.Interfaces;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Handlers
{
    public class GetAllMCOReportQueryHandler
    : IRequestHandler<GetAllMCOReportQuery, List<MCOReport>>
    {
        private readonly IMCOReportRepository _repository;

        public GetAllMCOReportQueryHandler(IMCOReportRepository repository)
        {
            _repository = repository;
        }

        public async Task<List<MCOReport>> Handle(
            GetAllMCOReportQuery request,
            CancellationToken cancellationToken)
        {
            return await _repository.GetAllAsync(
                request.FromDate,
                request.ToDate,
                cancellationToken);
        }
    }
}
