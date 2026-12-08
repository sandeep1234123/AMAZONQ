namespace WebUI.Models;

public class CustomerDto
{
    public Guid Id { get; set; }
    public string ConsumerName { get; set; } = string.Empty;
    public string MobileNumber { get; set; } = string.Empty;
    public DateTime CreatedOn { get; set; }   // used only for dashboard
}
