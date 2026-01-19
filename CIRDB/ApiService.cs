using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;
using CIRDB.Models;

namespace CIRDB
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;
        private const string BaseUrl = "https://localhost:7211/WeatherForecast";

        public ApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // GET
        public async Task<DtoItem> GetItemAsync()
        {
            return await _httpClient.GetFromJsonAsync<DtoItem>($"{BaseUrl}/Get");
        }

        // POST
        public async Task CreateItemAsync(DtoItem item)
        {
            var response = await _httpClient.PostAsJsonAsync($"{BaseUrl}/Post", item);
        }

        // PUT
        public async Task UpdateItemAsync(DtoItem item)
        {
            await _httpClient.PatchAsJsonAsync($"{BaseUrl}/Edit", item);
        }

        // DELETE
        public async Task DeleteItemAsync()
        {
            await _httpClient.DeleteAsync($"{BaseUrl}/Delete");
        }
    }
}
