using Application.DTOs;
using Domain.Entities;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Query
{
    public record GetAllMCOReportQuery(DateOnly FromDate, DateOnly ToDate) : IRequest<List<MCOReport>>;
}
