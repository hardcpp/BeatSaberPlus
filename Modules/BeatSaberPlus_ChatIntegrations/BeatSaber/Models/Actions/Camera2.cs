using ChatPlexMod_ChatIntegrations.Enums;
using ChatPlexMod_ChatIntegrations.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

namespace BeatSaberPlus_ChatIntegrations.BeatSaber.Models.Actions
{
    public class Camera2_SwitchToScene : Action
    {
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string SceneName = "";
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Camera2_ToggleCamera : Action
    {
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string CameraName = "";

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)] [JsonConverter(typeof(StringEnumConverter))]
        public Toggle.E ChangeType = Toggle.E.Toggle;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override void OnDeserialized(JObject p_Serialized)
        {
            if (p_Serialized.ContainsKey("ChangeType")
             || !p_Serialized.ContainsKey("ToggleType"))
                return;

            ChangeType = Toggle.ToEnum(p_Serialized["ToggleType"].Value<int>());
        }
    }
}
