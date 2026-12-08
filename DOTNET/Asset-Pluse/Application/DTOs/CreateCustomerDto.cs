using System;

namespace Application.DTOs;

//public record CreateCustomerDto(string ConsumerName, string MobileNumber);




public class CreateCustomerDto
{
    public string ConsumerName { get; set; } = string.Empty;
    public string MobileNumber { get; set; } = string.Empty;
}

public class CustomerDto
{
    public Guid Id { get; set; }
    public string ConsumerName { get; set; } = string.Empty;
    public string MobileNumber { get; set; } = string.Empty;
}
