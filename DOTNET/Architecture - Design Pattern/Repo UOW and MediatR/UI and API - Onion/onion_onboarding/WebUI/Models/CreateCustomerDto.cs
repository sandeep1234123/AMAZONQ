

using System.ComponentModel.DataAnnotations;

namespace WebUI.Models;

public class CreateCustomerDto
{
    [Required, StringLength(30)]
    public string ConsumerName { get; set; } = string.Empty;

    [Required, RegularExpression(@"^\d{10}$")]
    public string MobileNumber { get; set; } = string.Empty;
}
