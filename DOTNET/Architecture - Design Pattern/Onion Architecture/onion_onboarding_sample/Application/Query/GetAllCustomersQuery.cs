using MediatR;
using Application.DTOs;
using System.Collections.Generic;

namespace Application.Queries;

public record GetAllCustomersQuery() : IRequest<List<CustomerDto>>;
