using System;
using Newtonsoft.Json;

namespace BeatSaberPlus_SongOverlay.Models
{
    [Serializable]
    public class MapInfo
    {
        [JsonProperty] internal string artist = "N/A";
        [JsonProperty] internal float  BPM;
        [JsonProperty] internal string BSRKey         = "";
        [JsonProperty] internal string characteristic = "N/A";
        [JsonProperty] internal string coverRaw       = "";
        [JsonProperty] internal string difficulty     = "N/A";
        [JsonProperty] internal uint   duration;
        [JsonProperty] internal string level_id = "";
        [JsonProperty] internal string mapper   = "N/A";
        [JsonProperty] internal string name     = "N/A";
        [JsonProperty] internal float  PP;
        [JsonProperty] internal string sub_name = "N/A";
        [JsonProperty] internal float  time;
        [JsonProperty] internal float  timeMultiplier;
    }
}
