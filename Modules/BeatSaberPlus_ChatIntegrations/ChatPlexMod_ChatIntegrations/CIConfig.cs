using System.IO;
using CP_SDK;
using CP_SDK.Config;
using Newtonsoft.Json;

namespace ChatPlexMod_ChatIntegrations
{
    internal class CIConfig : JsonConfig<CIConfig>
    {
        [JsonProperty] internal bool Enabled;

        [JsonProperty] internal string DataLocation =
            Path.Combine(ChatPlexSDK.BasePath, $"UserData/{ChatPlexSDK.ProductName}Plus/ChatIntegrations/");

        [JsonProperty] internal string LastBackup = "";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Get relative config path
        /// </summary>
        /// <returns></returns>
        public override string GetRelativePath()
            => $"{ChatPlexSDK.ProductName}Plus/ChatIntegrations/Config";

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
