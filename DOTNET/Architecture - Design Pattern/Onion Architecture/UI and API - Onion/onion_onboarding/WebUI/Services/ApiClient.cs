using System.Net.Http.Json;
using Newtonsoft.Json;

namespace WebUI.Services;

public class ApiClient : IApiClient
{
    private readonly HttpClient _http;

    public ApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<T?> GetAsync<T>(string endpoint)
    {
        var resp = await _http.GetAsync(endpoint);
        if (!resp.IsSuccessStatusCode) return default;
        var json = await resp.Content.ReadAsStringAsync();
        return JsonConvert.DeserializeObject<T>(json);
    }

    public async Task<T?> PostAsync<T>(string endpoint, object data)
    {
        var resp = await _http.PostAsJsonAsync(endpoint, data);
        if (!resp.IsSuccessStatusCode) return default;
        var json = await resp.Content.ReadAsStringAsync();
        return JsonConvert.DeserializeObject<T>(json);
    }

    public async Task<bool> PutAsync(string endpoint, object data)
    {
        var resp = await _http.PutAsJsonAsync(endpoint, data);
        return resp.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteAsync(string endpoint)
    {
        var resp = await _http.DeleteAsync(endpoint);
        return resp.IsSuccessStatusCode;
    }
}