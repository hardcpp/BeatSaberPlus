using BeatSaberPlus_ChatIntegrations.BeatSaber.Enums;
using ChatPlexMod_ChatIntegrations.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace BeatSaberPlus_ChatIntegrations.BeatSaber.Models.Actions
{
    public class ChatRequest_AddToQueue : Action
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)] [JsonConverter(typeof(StringEnumConverter))]
        public ValueSource.E ValueSource = Enums.ValueSource.E.User;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public string TitlePrefix = "[ChatIntegrations]";

        [JsonProperty]
        public bool AsModerator;

        [JsonProperty]
        public bool AddToTop;

        [JsonProperty]
        public bool SendChatMessage = true;
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class ChatRequest_ToggleQueue : Action
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)] [JsonConverter(typeof(StringEnumConverter))]
        public EChatRequestQueueToggle.E ChangeType = EChatRequestQueueToggle.E.Toggle;
    }
}
