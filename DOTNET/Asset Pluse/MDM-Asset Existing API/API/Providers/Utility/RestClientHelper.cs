using Providers.Repository.Data.DTOs.Response;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Serialization;
using System.Dynamic;
using Newtonsoft.Json;
using Providers.Repository.Data.DTOs.Request;
using JsonSerializer = System.Text.Json.JsonSerializer;



namespace Providers.Utility
{
    public class RestClientHelper
    {
        private readonly HttpClient _httpClient;

        public RestClientHelper(HttpClient httpClient)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        }

        public async Task<T> GetAsync<T>(string url)
        {
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode(); // Throw on error code

            string responseBody = await response.Content.ReadAsStringAsync();

            JsonSerializerOptions options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            return System.Text.Json.JsonSerializer.Deserialize<JsonResponse<T>>(responseBody, options).data;
        }
        public async Task<HttpResponseMessage> GetAsync(string requestUri)
        {
            Task<HttpResponseMessage> responseTask = _httpClient.GetAsync(requestUri);
            HttpResponseMessage response = await responseTask;
            return response;
        }

        public async Task<JsonResponse<T>> GetAsyncWithResponse<T>(string url)
        {
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode(); // Throw on error code

            string responseBody = await response.Content.ReadAsStringAsync();

            JsonSerializerOptions options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            return JsonSerializer.Deserialize<JsonResponse<T>>(responseBody, options);
        }

        public async Task<HttpResponseMessage> PostAsync(string url, string content)
        {
            return await _httpClient.PostAsync(url, new StringContent(content, Encoding.UTF8, "application/json"));
        }

        public async Task<T> PostAsync<T>(string url, string content)
        {
            var response = await _httpClient.PostAsync(url, new StringContent(content, Encoding.UTF8, "application/json"));
            response.EnsureSuccessStatusCode(); // Throw on error code

            string responseBody = await response.Content.ReadAsStringAsync();

            JsonSerializerOptions options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            return JsonSerializer.Deserialize<JsonResponse<T>>(responseBody, options).data;
        }

        //Handle 
        public async Task<TResponse> GetAsyncWithResponse<TRequest, TResponse>(string baseUrl, TRequest request)
        {
            var xmlSerializer = new XmlSerializer(typeof(TRequest));
            var requestBody = new StringBuilder();

            using (var stringWriter = new StringWriter(requestBody))
            {
                xmlSerializer.Serialize(stringWriter, request);
            }

            using (var httpClient = new HttpClient())
            {
                var httpContent = new StringContent(requestBody.ToString(), Encoding.UTF8, "application/xml");

                var response = await httpClient.PostAsync(baseUrl, httpContent);

                response.EnsureSuccessStatusCode(); // Throw on error code

                var responseStream = await response.Content.ReadAsStreamAsync();

                var responseSerializer = new XmlSerializer(typeof(TResponse));
                var result = (TResponse)responseSerializer.Deserialize(responseStream);

                return result;
            }
        }

        public async Task<JsonResponse<T>> GetAsyncWithResponse<T>(string baseUrl, string searchParameter, string searchParameterValue)
        {
            //?searchParameter={searchParameter}&searchParameterValue={searchParameterValue}
            string url = $"{baseUrl}";
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode(); // Throw on error code

            string responseBody = await response.Content.ReadAsStringAsync();

            JsonSerializerOptions options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            return JsonSerializer.Deserialize<JsonResponse<T>>(responseBody, options);
        }

        public async Task<T> SPMPostAsync<T>(string url, string content)
        {
            var result = new OperationResults<T>();

            try
            {
                var response = await _httpClient.PostAsync(url, new StringContent(content, Encoding.UTF8, "application/json"));
                response.EnsureSuccessStatusCode(); // Throws an exception if the response is unsuccessful

                string responseBody = await response.Content.ReadAsStringAsync();

                JsonSerializerOptions options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                // Ensure correct deserialization for List<T>
                if (typeof(T).IsGenericType && typeof(T).GetGenericTypeDefinition() == typeof(List<>))
                {
                    var listData = JsonSerializer.Deserialize<T>(responseBody, options);
                    result.Data = listData;
                }
                else
                {
                    result.Data = JsonSerializer.Deserialize<T>(responseBody, options);
                }

                result.Success = true;
                result.StatusCode = (int)response.StatusCode;
            }
            catch (HttpRequestException httpRequestException)
            {
                Console.WriteLine($"Request error: {httpRequestException.Message}");

                result.Data = default;
                result.Success = false;
                result.ErrorMessage = $"Request error: {httpRequestException.Message}";
                result.StatusCode = 404;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");

                result.Data = default;
                result.Success = false;
                result.ErrorMessage = $"Unexpected error: {ex.Message}";
                result.StatusCode = 500;
            }

            return result.Data;
        }


        
        //public async Task<T> SPMPostAsync<T>(string url, string content)
        //{

        //    var result = new OperationResults<T>();

        //    try
        //    {
        //        var response = await _httpClient.PostAsync(url, new StringContent(content, Encoding.UTF8, "application/json"));
        //        response.EnsureSuccessStatusCode(); // Throw on error code

        //        string responseBody = await response.Content.ReadAsStringAsync();

        //        JsonSerializerOptions options = new JsonSerializerOptions
        //        {
        //            PropertyNameCaseInsensitive = true
        //        };

        //        result.Data = JsonSerializer.Deserialize<T>(responseBody, options);
        //        result.Success = true;
        //        result.StatusCode = (int)response.StatusCode;
        //    }
        //    catch (HttpRequestException httpRequestException)
        //    {
        //        // Log the exception or handle it as needed
        //        Console.WriteLine($"Request error: {httpRequestException.Message}");

        //        result.Data = default(T);
        //        result.Success = false;
        //        result.ErrorMessage = $"Request error: {httpRequestException.Message}";
        //        result.StatusCode = 404; // Internal Server Error
        //    }
        //    catch (Exception ex)
        //    {
        //        // Log the exception or handle it as needed
        //        Console.WriteLine($"Unexpected error: {ex.Message}");

        //        result.Data = default(T);
        //        result.Success = false;
        //        result.ErrorMessage = $"Unexpected error: {ex.Message}";
        //        result.StatusCode = 500; // Internal Server Error
        //    }

        //    return result.Data;
        //}



        public async Task<dynamic> RJPostAsync(string url, string content)
        {
            dynamic responseObject = new ExpandoObject();
            responseObject.Status = "Fail";
            responseObject.ErrorMessage = "Unexpected error occurred.";

            try
            {
                var response = await _httpClient.PostAsync(url, new StringContent(content, Encoding.UTF8, "application/json"));
                response.EnsureSuccessStatusCode(); // Throws exception if status code is not 2xx

                string responseBody = await response.Content.ReadAsStringAsync();

                JsonSerializerOptions options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                responseObject = JsonSerializer.Deserialize<ExpandoObject>(responseBody, options);
            }
            catch (HttpRequestException httpRequestException)
            {
                Console.WriteLine($"Request error: {httpRequestException.Message}");

                responseObject.ErrorMessage = $"Request error: {httpRequestException.Message}";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");

                responseObject.ErrorMessage = $"Unexpected error: {ex.Message}";
            }

            return responseObject;
        }




        //public async Task<T> SPMPostAsync<T>(string url, string content)
        //{
        //    try
        //    {
        //        var response = await _httpClient.PostAsync(url, new StringContent(content, Encoding.UTF8, "application/json"));

        //        response.EnsureSuccessStatusCode(); // Throw on error code

        //        string responseBody = await response.Content.ReadAsStringAsync();

        //        JsonSerializerOptions options = new JsonSerializerOptions
        //        {
        //            PropertyNameCaseInsensitive = true
        //        };

        //        return JsonSerializer.Deserialize<T>(responseBody, options);
        //    }
        //    catch (HttpRequestException httpRequestException)
        //    {
        //        // Log the exception or handle it as needed
        //        Console.WriteLine($"Request error: {httpRequestException.Message}");
        //    }
        //    catch (Exception ex)
        //    {
        //        // Log the exception or handle it as needed
        //        Console.WriteLine($"Unexpected error: {ex.Message}");
        //    }

        //    // Return a default value of T
        //    return default(T);
        //}


        //public async Task<HttpResponseMessage> SendAsync(string uri,
        //    string jsonContent, Dictionary<string,string> autheticationHeaders)
        //{
        //    var requestMessage = new HttpRequestMessage(HttpMethod.Post, uri);
        //    requestMessage.Content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

        //    if(autheticationHeaders?.Count>0)
        //    {
        //        foreach (var autheticationHeader in autheticationHeaders)
        //        {
        //            requestMessage.Headers.Authorization = new AuthenticationHeaderValue(autheticationHeader.Key, autheticationHeader.Value);
        //        }
        //    }

        //    return await _httpClient.SendAsync(requestMessage);
        //}
        public async Task<HttpResponseMessage> SendAsync(
    string uri,
    string jsonContent,
    Dictionary<string, string> headers)
        {
            var requestMessage = new HttpRequestMessage(HttpMethod.Post, uri);

            requestMessage.Content = new StringContent(jsonContent ?? "", Encoding.UTF8, "application/json");

            if (headers != null && headers.Count > 0)
            {
                foreach (var header in headers)
                {
                    if (header.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase))
                    {
                        var auth = header.Value.Split(' ');
                        requestMessage.Headers.Authorization =
                            new AuthenticationHeaderValue(auth[0], auth.Length > 1 ? auth[1] : "");
                    }
                    else
                    {
                        requestMessage.Headers.Add(header.Key, header.Value);
                    }
                }
            }

            return await _httpClient.SendAsync(requestMessage);
        }

        public async Task<HttpResponseMessage> SendAsync(
    string uri,
    HttpMethod method,
    string jsonContent,
    Dictionary<string, string> headers)
        {
            var requestMessage = new HttpRequestMessage(method, uri);

            if (!string.IsNullOrEmpty(jsonContent))
            {
                requestMessage.Content = new StringContent(jsonContent, Encoding.UTF8, "application/json");
            }

            if (headers != null && headers.Count > 0)
            {
                foreach (var header in headers)
                {
                    if (header.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase))
                    {
                        var auth = header.Value.Split(' ');

                        requestMessage.Headers.Authorization =
                            new AuthenticationHeaderValue(auth[0], auth.Length > 1 ? auth[1] : "");
                    }
                    else
                    {
                        requestMessage.Headers.Add(header.Key, header.Value);
                    }
                }
            }

            return await _httpClient.SendAsync(requestMessage);
        }

        public async Task<HttpResponseMessage> SendAsyncWithBaiscAuthentication(string uri,
    string jsonContent, Dictionary<string, string> authenticationHeaders)
        {
            var requestMessage = new HttpRequestMessage(HttpMethod.Post, uri);
            requestMessage.Content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            if (authenticationHeaders?.Count > 0)
            {
                foreach (var header in authenticationHeaders)
                {
                    if (header.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase))
                    {
                        // header.Value should be "Basic base64encodedstring"
                        var parts = header.Value.Split(' ', 2);
                        if (parts.Length == 2)
                        {
                            requestMessage.Headers.Authorization =
                                new AuthenticationHeaderValue(parts[0], parts[1]);
                        }
                    }
                    else
                    {
                        requestMessage.Headers.TryAddWithoutValidation(header.Key, header.Value);
                    }
                }
            }

            return await _httpClient.SendAsync(requestMessage);
        }


    }
}