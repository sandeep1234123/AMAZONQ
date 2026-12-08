using MediatR;
using Application.DTOs;
using System;

namespace Application.Queries;

public record GetCustomerByIdQuery(Guid Id) : IRequest<CustomerDto?>;
