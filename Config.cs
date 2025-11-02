using System;
using System.IO;

namespace FinRMM_Agent
{
    public static class Config
    {
        // PocketBase
        public const string PB_URL = "http://localhost:8090";
        public const string PB_API_URL = PB_URL + "/api";

        // Autenticación
        public const string AGENT_TOKEN = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJjb2xsZWN0aW9uSWQiOiJfcGJfdXNlcnNfYXV0aF8iLCJleHAiOjE3OTIyODk2NzUsImlkIjoiZXVpazJ0dnd0cG44NzBlIiwicmVmcmVzaGFibGUiOmZhbHNlLCJ0eXBlIjoiYXV0aCJ9.hLvqsoEDPb0ucn5HPVx3FZsSgKDLQ-tWkD1LM2GARlA";
        public const string AGENT_ID = "agent-uuid-1234";

        // Intervalos (segundos)
        public const int INVENTORY_INTERVAL = 5;
        public const int TASK_INTERVAL = 60;

        // Base de datos local temporal
        public static readonly string USER = Environment.UserName;
        public static readonly string DB_FILE =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Temp", "RMM.db");

        // AutoUpdate
        public const bool AUTO_UPDATE_ENABLED = true;
        public const string CURRENT_VERSION = "1.0.0";
    }
}
