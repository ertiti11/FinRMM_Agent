using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace FinRMM_Agent
{
    public static class Network
    {
        private static readonly HttpClient _http = new HttpClient();
        private static readonly string _pbUrl = Config.PB_URL;
        private static readonly string _agentToken = Config.AGENT_TOKEN;
        private static readonly string _agentId = Config.AGENT_ID;

        static Network()
        {
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _agentToken);
            _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        public static async Task<(int statusCode, JsonElement? data)> SendInventoryAsync(Dictionary<string, object> inventory)
        {
            var url = $"{_pbUrl}/api/collections/agents/records/{_agentId}";
            try
            {
                var content = new StringContent(JsonSerializer.Serialize(inventory), Encoding.UTF8, "application/json");
                var resp = await _http.PatchAsync(url, content);
                resp.EnsureSuccessStatusCode();

                using var stream = await resp.Content.ReadAsStreamAsync();
                var json = await JsonSerializer.DeserializeAsync<JsonElement>(stream);
                return ((int)resp.StatusCode, json);
            }
            catch (HttpRequestException e)
            {
                return (0, null);
            }
        }

        public static async Task<List<JsonElement>> FetchTasksAsync()
        {
            var url = $"{_pbUrl}/api/collections/tasks/records?page=1&perPage=20&filter=agent_id='{_agentId}' && status='pending'";
            try
            {
                var resp = await _http.GetAsync(url);
                resp.EnsureSuccessStatusCode();

                using var stream = await resp.Content.ReadAsStreamAsync();
                var json = await JsonSerializer.DeserializeAsync<JsonElement>(stream);

                var tasks = new List<JsonElement>();
                if (json.TryGetProperty("items", out var items))
                {
                    foreach (var item in items.EnumerateArray())
                        tasks.Add(item);
                }

                Console.WriteLine($"Fetched {tasks.Count} pending tasks for agent {_agentId}");
                return tasks;
            }
            catch (HttpRequestException e)
            {
                Console.WriteLine("Error fetching tasks: " + e.Message);
                return new List<JsonElement>();
            }
        }

        public static async Task<(int statusCode, JsonElement? data)> UpdateTaskStatusAsync(string taskId, string status)
        {
            var url = $"{_pbUrl}/api/collections/tasks/records/{taskId}";
            var payload = new { status };
            try
            {
                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                var resp = await _http.PatchAsync(url, content);
                resp.EnsureSuccessStatusCode();

                using var stream = await resp.Content.ReadAsStreamAsync();
                var json = await JsonSerializer.DeserializeAsync<JsonElement>(stream);
                return ((int)resp.StatusCode, json);
            }
            catch (HttpRequestException e)
            {
                return (0, null);
            }
        }

        public static async Task<(int statusCode, JsonElement? data)> SendLogAsync(string taskId, string message, string status)
        {
            var url = $"{_pbUrl}/api/collections/tasks/records/{taskId}";
            var payload = new { log = message, status };
            try
            {
                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                var resp = await _http.PatchAsync(url, content);
                resp.EnsureSuccessStatusCode();

                using var stream = await resp.Content.ReadAsStreamAsync();
                var json = await JsonSerializer.DeserializeAsync<JsonElement>(stream);
                return ((int)resp.StatusCode, json);
            }
            catch (HttpRequestException e)
            {
                return (0, null);
            }
        }
    }
}
