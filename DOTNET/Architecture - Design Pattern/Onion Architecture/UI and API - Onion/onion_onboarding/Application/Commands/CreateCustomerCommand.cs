using Application.DTOs;
using MediatR;
using System;

namespace Application.Commands;

public record CreateCustomerCommand(CreateCustomerDto Dto) : IRequest<Guid>;
