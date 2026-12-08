using Application.Commands;
using Application.DTOs;
using Application.Queries;
using Domain.Entities;
using Domain.Interfaces;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Handlers;

public class CreateCustomerCommandHandler : IRequestHandler<CreateCustomerCommand, Guid>
{
    private readonly ICustomerRepository _repo;

    public CreateCustomerCommandHandler(ICustomerRepository repo)
    {
        _repo = repo;
    }

    public async Task<Guid> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Dto;
        var customer = new Customer(dto.ConsumerName, dto.MobileNumber);
        await _repo.AddAsync(customer, cancellationToken);
        return customer.Id;
    }
    // Query Handler: Get Customer by Id
    public class GetCustomerByIdHandler : IRequestHandler<GetCustomerByIdQuery, CustomerDto?>
    {
        private readonly ICustomerRepository _repo;
        public GetCustomerByIdHandler(ICustomerRepository repo) => _repo = repo;

        public async Task<CustomerDto?> Handle(GetCustomerByIdQuery request, CancellationToken cancellationToken)
        {
            var customer = await _repo.GetByIdAsync(request.Id, cancellationToken);
            if (customer == null) return null;

            return new CustomerDto
            {
                Id = customer.Id,
                ConsumerName = customer.ConsumerName,
                MobileNumber = customer.MobileNumber
            };
        }
    }
    public class GetAllCustomersHandler : IRequestHandler<GetAllCustomersQuery, List<CustomerDto>>
    {
        private readonly ICustomerRepository _repo;
        public GetAllCustomersHandler(ICustomerRepository repo) => _repo = repo;

        public async Task<List<CustomerDto>> Handle(GetAllCustomersQuery request, CancellationToken cancellationToken)
        {
            var customers = await _repo.GetAllAsync(cancellationToken);
            return customers.Select(c => new CustomerDto
            {
                Id = c.Id,
                ConsumerName = c.ConsumerName,
                MobileNumber = c.MobileNumber
            }).ToList();
        }
    }

}
