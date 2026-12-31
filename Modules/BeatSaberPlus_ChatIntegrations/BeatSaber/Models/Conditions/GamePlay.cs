using BeatSaberPlus_ChatIntegrations.BeatSaber.Enums;
using ChatPlexMod_ChatIntegrations.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace BeatSaberPlus_ChatIntegrations.BeatSaber.Models.Conditions
{
    public class GamePlay_LevelEndType : Condition
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public bool Pass = true;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public bool Fail = true;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public bool Quit = true;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public bool Restart = true;
    }

    public class GamePlay_PlayingMap : Condition
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)] [JsonConverter(typeof(StringEnumConverter))]
        public LevelType.E LevelType = Enums.LevelType.E.Solo;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)] [JsonConverter(typeof(StringEnumConverter))]
        public BeatmapModType.E BeatmapModType = Enums.BeatmapModType.E.All;
    }
}
