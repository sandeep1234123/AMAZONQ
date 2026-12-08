using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebUI.Models;
using WebUI.Services;

public class EditModel : PageModel
{
    private readonly ICustomerService _service;
    public EditModel(ICustomerService service) => _service = service;

    [BindProperty]
    public UpdateCustomerDto Input { get; set; } = new();

    public Guid Id { get; set; }

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        Id = id;
        var c = await _service.GetByIdAsync(id);
        if (c == null) return RedirectToPage("./Index");

        Input.ConsumerName = c.ConsumerName;
        Input.MobileNumber = c.MobileNumber;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id)
    {
        if (!ModelState.IsValid) return Page();

        var ok = await _service.UpdateAsync(id, Input);
        if (!ok) ModelState.AddModelError("", "Update failed.");

        return RedirectToPage("./Index");
    }
}
