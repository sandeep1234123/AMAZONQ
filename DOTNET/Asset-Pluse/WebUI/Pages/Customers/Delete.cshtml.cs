using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebUI.Models;
using WebUI.Services;

public class DeleteModel : PageModel
{
    private readonly ICustomerService _service;
    public DeleteModel(ICustomerService service) => _service = service;

    public CustomerDto? Customer { get; set; }

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        Customer = await _service.GetByIdAsync(id);
        if (Customer == null) return RedirectToPage("./Index");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id)
    {
        await _service.DeleteAsync(id);
        return RedirectToPage("./Index");
    }
}
