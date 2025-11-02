using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace FinRMM_Agent.PocketBase
{
    public class PocketBaseClient
    {
        private readonly HttpClient _http;
        private readonly string _baseUrl;
        private string _authToken;

        public PocketBaseClient(string baseUrl)
        {
            _baseUrl = baseUrl.TrimEnd('/');
            _http = new HttpClient();
        }

        // Autenticación como admin
        public async Task<bool> AuthAdminAsync(string email, string password)
        {
            var payload = new { email, password };
            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await _http.PostAsync($"{_baseUrl}/api/admins/auth-with-password", content);

            if (!response.IsSuccessStatusCode) return false;

            using var stream = await response.Content.ReadAsStreamAsync();
            var json = await JsonSerializer.DeserializeAsync<JsonElement>(stream);
            _authToken = json.GetProperty("token").GetString();

            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _authToken);
            return true;
        }

        // Obtener registros de una colección
        public async Task<JsonElement?> GetCollectionRecordsAsync(string collection, int page = 1, int perPage = 20, string filter = "")
        {
            var url = $"{_baseUrl}/api/collections/{collection}/records?page={page}&perPage={perPage}";
            if (!string.IsNullOrEmpty(filter)) url += $"&filter={Uri.EscapeDataString(filter)}";

            var resp = await _http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return null;

            using var stream = await resp.Content.ReadAsStreamAsync();
            var json = await JsonSerializer.DeserializeAsync<JsonElement>(stream);
            return json;
        }

        // Actualizar registro
        public async Task<bool> UpdateRecordAsync(string collection, string recordId, object data)
        {
            var content = new StringContent(JsonSerializer.Serialize(data), Encoding.UTF8, "application/json");
            var resp = await _http.PatchAsync($"{_baseUrl}/api/collections/{collection}/records/{recordId}", content);
            return resp.IsSuccessStatusCode;
        }
    }
}
