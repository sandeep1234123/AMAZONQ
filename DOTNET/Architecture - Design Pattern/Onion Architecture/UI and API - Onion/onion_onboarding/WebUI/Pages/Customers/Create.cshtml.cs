using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using WebUI.Models;
using WebUI.Services;

//namespace WebUI.Pages.Customers;

public class CreateModel : PageModel
{
    private readonly ICustomerService _service;
    public CreateModel(ICustomerService service) => _service = service;

    [BindProperty]
    public CreateCustomerDto Input { get; set; } = new();

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        var id = await _service.CreateAsync(Input);
        if (id == null) ModelState.AddModelError("", "Unable to create customer.");

        return RedirectToPage("./Index");
    }
}
