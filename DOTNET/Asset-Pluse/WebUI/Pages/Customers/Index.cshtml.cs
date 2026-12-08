using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebUI.Models;
using WebUI.Services;

namespace WebUI.Pages.Customers;


public class IndexModel : PageModel
{
    private readonly ICustomerService _service;
    public IndexModel(ICustomerService service) => _service = service;

    public List<CustomerDto> Customers { get; set; } = new();

    public async Task OnGetAsync()
    {
        Customers = await _service.GetAllAsync();
    }
}