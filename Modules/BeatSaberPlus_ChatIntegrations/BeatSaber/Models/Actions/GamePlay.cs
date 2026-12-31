using BeatSaberPlus_ChatIntegrations.BeatSaber.Enums;
using ChatPlexMod_ChatIntegrations.Enums;
using ChatPlexMod_ChatIntegrations.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

namespace BeatSaberPlus_ChatIntegrations.BeatSaber.Models.Actions
{
    public class GamePlay_ChangeBombColor : Action
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)] [JsonConverter(typeof(StringEnumConverter))]
        public ValueSource.E ValueSource = Enums.ValueSource.E.Random;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public string Color = "#CCCCCC";

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public bool SendChatMessage = true;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override void OnDeserialized(JObject p_Serialized)
        {
            if (p_Serialized.ContainsKey("ValueSource")
             || !p_Serialized.ContainsKey("ValueType"))
                return;

            switch (p_Serialized["ValueType"].Value<int>())
            {
                case 0: ValueSource = Enums.ValueSource.E.Config; break;
                case 1: ValueSource = Enums.ValueSource.E.User; break;
                case 2: ValueSource = Enums.ValueSource.E.Event; break;
            }
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_ChangeBombScale : Action
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)] [JsonConverter(typeof(StringEnumConverter))]
        public ValueSource.E ValueSource = Enums.ValueSource.E.Random;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public float UserValue = 0.5f;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public float Min = 0.4f;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public float Max = 1.5f;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public bool SendChatMessage = true;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override void OnDeserialized(JObject p_Serialized)
        {
            if (p_Serialized.ContainsKey("ValueSource")
             || !p_Serialized.ContainsKey("ValueType"))
                return;

            ValueSource = Enums.ValueSource.ToEnum(p_Serialized["ValueType"].Value<int>());
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_ChangeDebris : Action
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public bool Debris;
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_ChangeLightIntensity : Action
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)] [JsonConverter(typeof(StringEnumConverter))]
        public ValueSource.E ValueSource = Enums.ValueSource.E.Random;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public float UserValue = 0.5f;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public float Min = 0.5f;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public float Max = 2f;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public bool SendChatMessage = true;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override void OnDeserialized(JObject p_Serialized)
        {
            if (p_Serialized.ContainsKey("ValueSource")
             || !p_Serialized.ContainsKey("ValueType"))
                return;

            ValueSource = Enums.ValueSource.ToEnum(p_Serialized["ValueType"].Value<int>());
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_ChangeMusicVolume : Action
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)] [JsonConverter(typeof(StringEnumConverter))]
        public ValueSource.E ValueSource = Enums.ValueSource.E.Random;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public float UserValue = 0.5f;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public float Min = 0.5f;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public float Max = 2f;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public bool SendChatMessage = true;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override void OnDeserialized(JObject p_Serialized)
        {
            if (p_Serialized.ContainsKey("ValueSource")
             || !p_Serialized.ContainsKey("ValueType"))
                return;

            ValueSource = Enums.ValueSource.ToEnum(p_Serialized["ValueType"].Value<int>());
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_ChangeNoteColors : Action
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)] [JsonConverter(typeof(StringEnumConverter))]
        public ValueSource.E ValueSource = Enums.ValueSource.E.Random;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public string Left = "#FF0000";

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public string Right = "#0000FF";

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public bool SendChatMessage = true;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override void OnDeserialized(JObject p_Serialized)
        {
            if (p_Serialized.ContainsKey("ValueSource")
             || !p_Serialized.ContainsKey("ValueType"))
                return;

            switch (p_Serialized["ValueType"].Value<int>())
            {
                case 0: ValueSource = Enums.ValueSource.E.Config; break;
                case 1: ValueSource = Enums.ValueSource.E.User; break;
                case 2: ValueSource = Enums.ValueSource.E.Event; break;
            }
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_ChangeNoteScale : Action
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)] [JsonConverter(typeof(StringEnumConverter))]
        public ValueSource.E ValueSource = Enums.ValueSource.E.Random;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public float UserValue = 0.5f;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public float Min = 0.4f;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public float Max = 1.5f;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public bool SendChatMessage = true;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override void OnDeserialized(JObject p_Serialized)
        {
            if (p_Serialized.ContainsKey("ValueSource")
             || !p_Serialized.ContainsKey("ValueType"))
                return;

            ValueSource = Enums.ValueSource.ToEnum(p_Serialized["ValueType"].Value<int>());
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_Pause : Action
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public bool HideUI;
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_SpawnSquatWalls : Action
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public float Interval = 2f;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public int Count = 10;
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_SpawnBombPatterns : Action
    {
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public float Interval = 2f;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public int Count = 1;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public byte L0 = 0b00000111;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public byte L1 = 0b00000111;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public byte L2 = 0b00000111;

        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Include)]
        public byte L3 = 0b00000111;
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_ToggleHUD : Action
    {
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
