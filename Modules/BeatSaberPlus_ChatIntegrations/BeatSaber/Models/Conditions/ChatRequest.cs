using BeatSaberPlus_ChatIntegrations.BeatSaber.Enums;
using ChatPlexMod_ChatIntegrations.Enums;
using ChatPlexMod_ChatIntegrations.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

namespace BeatSaberPlus_ChatIntegrations.BeatSaber.Models.Conditions
{
    public class ChatRequest_QueueDuration : Condition
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)] [JsonConverter(typeof(StringEnumConverter))]
        public Comparison.E Comparison = ChatPlexMod_ChatIntegrations.Enums.Comparison.E.GreaterOrEqual;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public uint Duration = 10 * 60;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public bool SendChatMessageOnFail = true;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override void OnDeserialized(JObject p_Serialized)
        {
            if (p_Serialized.ContainsKey("Comparison")
             || !p_Serialized.ContainsKey("IsGreaterThan"))
                return;

            if (p_Serialized["IsGreaterThan"].Value<bool>())
                Comparison = ChatPlexMod_ChatIntegrations.Enums.Comparison.E.Greater;
            else
                Comparison = ChatPlexMod_ChatIntegrations.Enums.Comparison.E.Less;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class ChatRequest_QueueSize : Condition
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)] [JsonConverter(typeof(StringEnumConverter))]
        public Comparison.E Comparison = ChatPlexMod_ChatIntegrations.Enums.Comparison.E.GreaterOrEqual;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public uint Count = 10;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public bool SendChatMessageOnFail = true;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override void OnDeserialized(JObject p_Serialized)
        {
            if (p_Serialized.ContainsKey("Comparison")
             || !p_Serialized.ContainsKey("IsGreaterThan"))
                return;

            if (p_Serialized["IsGreaterThan"].Value<bool>())
                Comparison = ChatPlexMod_ChatIntegrations.Enums.Comparison.E.Greater;
            else
                Comparison = ChatPlexMod_ChatIntegrations.Enums.Comparison.E.Less;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class ChatRequest_QueueStatus : Condition
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)] [JsonConverter(typeof(StringEnumConverter))]
        public QueueStatus.E Status = QueueStatus.E.Open;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public bool SendChatMessageOnFail = true;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override void OnDeserialized(JObject p_Serialized)
        {
            if (p_Serialized.ContainsKey("Status")
             || !p_Serialized.ContainsKey("IsOpen"))
                return;

            if (p_Serialized["IsOpen"].Value<bool>())
                Status = QueueStatus.E.Open;
            else
                Status = QueueStatus.E.Closed;
        }
    }
}
