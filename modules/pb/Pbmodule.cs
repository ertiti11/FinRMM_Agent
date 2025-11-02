using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

namespace FinRMM_Agent.PocketBase
{
    public class PBModule
    {
        private readonly PocketBaseClient _client;
        private readonly string _agentId;
        private bool TryGetProperty(JsonElement? element, string propertyName, out JsonElement value)
        {
            if (element.HasValue && element.Value.TryGetProperty(propertyName, out value))
            {
                return true;
            }
            value = default;
            return false;
        }
        public PBModule(string baseUrl, string agentId)
        {
            _client = new PocketBaseClient(baseUrl);
            _agentId = agentId;
        }

        public async Task<bool> AuthAdminAsync(string email, string password)
        {
            return await _client.AuthAdminAsync(email, password);
        }

        public async Task<bool> SendInventoryAsync(Dictionary<string, object> inventory)
        {
            return await _client.UpdateRecordAsync("agents", _agentId, inventory);
        }

        public async Task<List<JsonElement>> FetchTasksAsync()
        {
            var filter = $"agent_id = '{_agentId}' && status = 'pending'";
            var resp = await _client.GetCollectionRecordsAsync("tasks", page: 1, perPage: 50, filter: filter);
            var list = new List<JsonElement>();

            if (resp.HasValue && resp.Value.TryGetProperty("items", out var items))
            {
                foreach (var item in items.EnumerateArray())
                {
                    list.Add(item);
                }
            }

            return list;
        }

        public async Task<bool> UpdateTaskStatusAsync(string taskId, string status)
        {
            var data = new Dictionary<string, object> { { "status", status } };
            return await _client.UpdateRecordAsync("tasks", taskId, data);
        }

        public async Task<bool> SendTaskLogAsync(string taskId, string message, string status)
        {
            var data = new Dictionary<string, object>
            {
                { "log", message },
                { "status", status }
            };
            return await _client.UpdateRecordAsync("tasks", taskId, data);
        }
    }
}
