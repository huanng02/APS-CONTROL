using System;
using System.IO;
using System.Text.Json;

namespace QuanLyGiuXe.Services
{
    // Minimal configuration reader for appsettings.json and appsettings.Development.json
    public static class ConfigService
    {
        private static JsonDocument _devDoc;
        private static JsonDocument _doc;

        static ConfigService()
        {
            try
            {
                if (File.Exists("appsettings.Development.json"))
                {
                    _devDoc = JsonDocument.Parse(File.ReadAllText("appsettings.Development.json"));
                }
            }
            catch { }

            try
            {
                if (File.Exists("appsettings.json"))
                {
                    _doc = JsonDocument.Parse(File.ReadAllText("appsettings.json"));
                }
            }
            catch { }
        }

        // key format: Section:SubKey e.g. ConnectionStrings:DefaultConnection or Api:Endpoint
        public static string GetValue(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return null;

            var parts = key.Split(':');

            string value = GetFromDoc(_devDoc, parts);
            if (!string.IsNullOrEmpty(value)) return value;

            value = GetFromDoc(_doc, parts);
            return value;
        }

        private static string GetFromDoc(JsonDocument doc, string[] parts)
        {
            if (doc == null) return null;

            try
            {
                JsonElement elem = doc.RootElement;
                foreach (var p in parts)
                {
                    if (elem.ValueKind != JsonValueKind.Object) return null;
                    if (!elem.TryGetProperty(p, out JsonElement next)) return null;
                    elem = next;
                }

                if (elem.ValueKind == JsonValueKind.String)
                    return elem.GetString();

                return elem.ToString();
            }
            catch
            {
                return null;
            }
        }
    }
}
