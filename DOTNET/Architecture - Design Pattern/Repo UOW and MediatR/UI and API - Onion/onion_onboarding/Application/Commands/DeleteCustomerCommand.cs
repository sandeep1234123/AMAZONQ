using Application.DTOs;
using MediatR;
using System;

namespace Application.Commands;

public record DeleteCustomerCommand(Guid Id) : IRequest<bool>;
