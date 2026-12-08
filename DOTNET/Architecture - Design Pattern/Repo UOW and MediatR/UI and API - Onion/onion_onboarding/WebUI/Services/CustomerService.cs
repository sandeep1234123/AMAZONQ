using System.Net.Http.Json;
using WebUI.Models;
namespace WebUI.Services;


public class CustomerService : ICustomerService
{
    private readonly HttpClient _http;

    public CustomerService(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<CustomerDto>> GetAllAsync()
        => await _http.GetFromJsonAsync<List<CustomerDto>>("customers") ?? new();

    public async Task<CustomerDto?> GetByIdAsync(Guid id)
        => await _http.GetFromJsonAsync<CustomerDto>($"customers/{id}");

    public async Task<Guid?> CreateAsync(CreateCustomerDto dto)
    {
        var response = await _http.PostAsJsonAsync("customers", dto);
        if (!response.IsSuccessStatusCode) return null;
        var created = await response.Content.ReadFromJsonAsync<Dictionary<string, Guid>>();
        if (created != null && created.TryGetValue("id", out var id)) return id;
        return null;
    }

    public async Task<bool> UpdateAsync(Guid id, UpdateCustomerDto dto)
    {
        var response = await _http.PutAsJsonAsync($"customers/{id}", dto);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var response = await _http.DeleteAsync($"customers/{id}");
        return response.IsSuccessStatusCode;
    }
}