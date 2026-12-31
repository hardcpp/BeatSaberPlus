using System;
using Newtonsoft.Json;

namespace BeatSaberPlus_SongOverlay.Models
{
    [Serializable]
    public class Event
    {
        [JsonProperty] internal string _event = "";
        [JsonProperty] internal string _type  = "event";

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        internal string gameStateChanged;

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        internal MapInfo mapInfoChanged;

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        internal float? pauseTime;

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        internal float? resumeTime;

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        internal Score scoreEvent;

        internal void FeedEvent()
        {
            if (mapInfoChanged   != null) _event = "mapInfo";
            if (gameStateChanged != null) _event = "gameState";
            if (scoreEvent       != null) _event = "score";
            if (pauseTime.HasValue) _event       = "pause";
            if (resumeTime.HasValue) _event      = "resume";
        }
    }
}
