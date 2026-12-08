using System;

namespace Application.DTOs;

public class UpdateCustomerDto
{
    public string ConsumerName { get; set; } = null!;
    public string MobileNumber { get; set; } = null!;
}