using System;
using Newtonsoft.Json;

namespace ChatPlexMod_ChatIntegrations.Models
{
    /// <summary>
    /// Event data modal
    /// </summary>
    [Serializable]
    public class Event
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public string GUID = "";

        [JsonProperty]
        public string Name = "?";

        [JsonProperty]
        public string Type = "?";

        [JsonProperty]
        public bool Enabled;

        [JsonProperty]
        public ulong UsageCount;

        [JsonProperty]
        public long CreationDate;

        [JsonProperty]
        public long LastUsageDate;
    }
}
