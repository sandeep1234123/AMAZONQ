using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.Extensions.Configuration;
using Providers.Repository.Data.DTOs.Response;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
namespace API.CustomeFilter
{

    public interface IAuthService
    {
        Task<TokenResponseDto> GetAccessTokenAsync();
    }

    public class AuthService : IAuthService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _config;
        private static TokenResponseDto _cachedToken;
        private static DateTime _tokenExpiry;
        private static readonly SemaphoreSlim _tokenLock = new SemaphoreSlim(1, 1);

        public AuthService(HttpClient httpClient, IConfiguration config)
        {

            _httpClient = httpClient;
            _config = config;
        }

     
        public async Task<TokenResponseDto> GetAccessTokenAsync()
        {
            //  If we have a token and it's still valid, return it
            if (_cachedToken != null && DateTime.UtcNow < _tokenExpiry)
            {
                return _cachedToken;
            }

            await _tokenLock.WaitAsync();
            try
            {
                // Double-check after waiting for lock (another thread may have refreshed it)
                if (_cachedToken != null && DateTime.UtcNow < _tokenExpiry)
                {
                    return _cachedToken;
                }

                var tokenUrl = _config["OAuth:TokenUrl"];
                var clientId = _config["OAuth:ClientId"];
                var clientSecret = _config["OAuth:ClientSecret"];
                var username = _config["OAuth:Username"];
                var password = _config["OAuth:Password"];
                var scope = _config["OAuth:Scope"];

                var requestBody = new List<KeyValuePair<string, string>>
                {
                    new("grant_type", "password"),
                    new("username", username),
                    new("password", password),
                    new("scope", scope)
                };

                var basicAuth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{clientId}:{clientSecret}"));
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", basicAuth);

                using var request = new HttpRequestMessage(HttpMethod.Post, tokenUrl)
                {
                    Content = new FormUrlEncodedContent(requestBody)
                };

                using var response = await _httpClient.SendAsync(request);
                response.EnsureSuccessStatusCode();

                var content = await response.Content.ReadAsStringAsync();
                var tokenData = System.Text.Json.JsonSerializer.Deserialize<TokenResponseDto>(content);

                // Save token & expiry (minus a buffer to refresh early)
                _cachedToken = tokenData;
                _tokenExpiry = DateTime.UtcNow.AddSeconds(tokenData.ExpiresIn - 60);

                return tokenData;
            }
            finally
            {
                _tokenLock.Release();
            }
        }

    }
}
