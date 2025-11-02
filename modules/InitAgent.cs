using System;
using System.Data;
using Microsoft.Data.Sqlite;
using System.Net.Http;
using System.Net;
using System.Text.Json;
using System.Text;
using System.Threading.Tasks;

class AgentInit
{
    private static readonly string PB_URL = "http://127.0.0.1:8090";
    private static readonly string AGENT_TOKEN = "tu_token_aqui";
    private static readonly string DB_FILE = "agent.db";
    private static readonly HttpClient http = new HttpClient();

    public static async Task RegisterAgentAsync()
    {
        http.DefaultRequestHeaders.Clear();
        http.DefaultRequestHeaders.Add("Authorization", $"Bearer {AGENT_TOKEN}");
        http.DefaultRequestHeaders.Add("Content-Type", "application/json");

        using var conn = InitDb();
        var record = GetAgentRecord(conn);

        string localId, pbId;
        if (record != null)
        {
            localId = record.Item1;
            pbId = record.Item2;
            Console.WriteLine($"Usando agente local: {localId} (PB_ID: {pbId})");
        }
        else
        {
            localId = Dns.GetHostName();
            pbId = null;
            Console.WriteLine($"No hay registro local. Usando: {localId}");
        }

        if (pbId != null)
        {
            var resp = await http.GetAsync($"{PB_URL}/api/collections/agents/records/{pbId}");
            if (resp.IsSuccessStatusCode)
            {
                Console.WriteLine("Agente ya registrado en PocketBase.");
                return;
            }
            else
            {
                Console.WriteLine("No se encuentra PB_ID, se intentará crear de nuevo.");
            }
        }

        var payload = new { hostname = Dns.GetHostName(), status = "online" };
        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            var resp = await http.PostAsync($"{PB_URL}/api/collections/agents/records", content);
            var body = await resp.Content.ReadAsStringAsync();

            if (resp.IsSuccessStatusCode)
            {
                var doc = JsonDocument.Parse(body);
                pbId = doc.RootElement.GetProperty("id").GetString();
                Console.WriteLine($"Agente registrado correctamente con PB_ID: {pbId}");
                SaveAgentRecord(conn, localId, pbId);
            }
            else
            {
                Console.WriteLine("Error al crear agente: " + body);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }

    // --- Métodos de DB ---
    static SqliteConnection InitDb()
    {
        var conn = new SqliteConnection($"Data Source={DB_FILE}");
        conn.Open();
        var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS agent (
                local_id TEXT PRIMARY KEY,
                pb_id TEXT
            )
        ";
        cmd.ExecuteNonQuery();
        return conn;
    }

    static Tuple<string, string>? GetAgentRecord(SqliteConnection conn)
    {
        var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT local_id, pb_id FROM agent LIMIT 1";
        using var reader = cmd.ExecuteReader();
        if (reader.Read())
            return Tuple.Create(reader.GetString(0), reader.GetString(1));
        return null;
    }

    static void SaveAgentRecord(SqliteConnection conn, string localId, string pbId)
    {
        var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT OR REPLACE INTO agent (local_id, pb_id) VALUES ($id, $pbid)";
        cmd.Parameters.AddWithValue("$id", localId);
        cmd.Parameters.AddWithValue("$pbid", pbId);
        cmd.ExecuteNonQuery();
    }
}
