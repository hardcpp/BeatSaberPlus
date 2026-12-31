using System;
using Newtonsoft.Json;

namespace BeatSaberPlus_SongOverlay.Models
{
    [Serializable]
    public class Score
    {
        [JsonProperty] internal float accuracy;
        [JsonProperty] internal uint  combo;
        [JsonProperty] internal float currentHealth;
        [JsonProperty] internal uint  missCount;
        [JsonProperty] internal uint  score;
        [JsonProperty] internal float time;
    }
}
