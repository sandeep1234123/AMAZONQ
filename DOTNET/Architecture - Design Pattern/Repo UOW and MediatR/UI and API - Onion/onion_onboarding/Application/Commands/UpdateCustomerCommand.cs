using Application.DTOs;
using MediatR;
using System;

namespace Application.Commands;

public record UpdateCustomerCommand(Guid Id, UpdateCustomerDto Dto) : IRequest<bool>;
