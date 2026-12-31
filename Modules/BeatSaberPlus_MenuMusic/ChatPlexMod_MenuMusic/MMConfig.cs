using ChatPlexMod_MenuMusic.Data;
using CP_SDK;
using CP_SDK.Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace ChatPlexMod_MenuMusic
{
    internal class MMConfig : JsonConfig<MMConfig>
    {
        [JsonProperty] internal bool Enabled;

        [JsonProperty] [JsonConverter(typeof(StringEnumConverter))]
        internal MusicProviderType.E MusicProvider = MusicProviderType.E.GameMusic;

        [JsonProperty] internal bool ShowPlayer = true;

        [JsonProperty] internal bool   StartSongFromBeginning;
        [JsonProperty] internal bool   StartANewMusicOnSceneChange = true;
        [JsonProperty] internal bool   LoopCurrentMusic;
        [JsonProperty] internal bool   UseOnlyCustomMenuSongsFolder;
        [JsonProperty] internal float  PlaybackVolume      = 0.5f;
        [JsonProperty] internal string LastPlayingSongPath = "";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Get relative config path
        /// </summary>
        /// <returns></returns>
        public override string GetRelativePath()
            => $"{ChatPlexSDK.ProductName}Plus/MenuMusic/Config";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On config init
        /// </summary>
        /// <param name="p_OnCreation">On creation</param>
        protected override void OnInit(bool p_OnCreation)
        {
        }
    }
}
