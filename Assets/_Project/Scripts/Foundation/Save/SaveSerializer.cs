// ============================================================================
// SaveSerializer.cs — Last Metro Foundation
// ============================================================================
// Static JSON serialization/deserialization for save data.
// Uses Newtonsoft.Json with CamelCase keys, null-ignore, default-include.
// ADR-0002: Save System — Serialization Layer.
// ============================================================================

using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using UnityEngine;

namespace LastMetro.Foundation
{
    public static class SaveSerializer
    {
        private static readonly JsonSerializerSettings _settings = new()
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore,
            DefaultValueHandling = DefaultValueHandling.Include,
            ContractResolver = new CamelCasePropertyNamesContractResolver()
        };

        /// <summary>
        /// Serialize an object to JSON string.
        /// </summary>
        public static string Serialize<T>(T data)
        {
            return JsonConvert.SerializeObject(data, _settings);
        }

        /// <summary>
        /// Deserialize a JSON string to an object.
        /// Throws JsonException on invalid JSON.
        /// </summary>
        public static T Deserialize<T>(string json)
        {
            return JsonConvert.DeserializeObject<T>(json, _settings);
        }

        /// <summary>
        /// Try to deserialize a JSON string. Returns false on failure instead of throwing.
        /// </summary>
        public static bool TryDeserialize<T>(string json, out T data)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                data = default;
                return false;
            }

            try
            {
                data = JsonConvert.DeserializeObject<T>(json, _settings);
                return data != null;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"SaveSerializer.TryDeserialize failed: {ex.Message}");
                data = default;
                return false;
            }
        }
    }
}
