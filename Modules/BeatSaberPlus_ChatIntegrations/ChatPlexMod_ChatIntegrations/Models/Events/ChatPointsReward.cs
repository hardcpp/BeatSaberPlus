using CP_SDK.Misc;
using Newtonsoft.Json;

namespace ChatPlexMod_ChatIntegrations.Models.Events
{
    /// <summary>
    /// Chat points reward event model
    /// </summary>
    public class ChatPointsReward : Event
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        internal string RewardID = "";

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        internal string Title = "";

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        internal string Prompt = "Description";

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        internal int Cost = 50;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        internal bool RequireInput;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        internal int MaxPerStream;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        internal int MaxPerUserPerStream;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        internal int Cooldown;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        internal bool AutoFullfillRefund = true;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Constructor
        /// </summary>
        public ChatPointsReward()
        {
            Name  = "New chat points reward event";
            Title = "New reward " + Time.UnixTimeNow();
        }
    }
}
