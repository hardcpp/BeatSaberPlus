using BeatSaberPlus_ChatIntegrations.BeatSaber;
using CP_SDK.Logging;
using IPA;
using IPA.Logging;

namespace BeatSaberPlus_ChatIntegrations
{
    /// <summary>
    /// Main plugin class
    /// </summary>
    [Plugin(RuntimeOptions.SingleStartInit)]
    public class BSIPA
    {
        /// <summary>
        /// Called when the plugin is first loaded by IPA (either when the game starts or when the plugin is enabled if it starts
        /// disabled).
        /// </summary>
        /// <param name="p_Logger">Logger instance</param>
        [Init]
        public BSIPA(Logger p_Logger)
        {
            /// Setup logger
            ChatPlexMod_ChatIntegrations.Logger.Instance = new IPALogger(p_Logger);
            Manager.Init();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On BeatSaberPlus enable
        /// </summary>
        [OnEnable]
        public void OnEnable()
        {
        }

        /// <summary>
        /// On BeatSaberPlus disable
        /// </summary>
        [OnDisable]
        public void OnDisable()
        {
        }
    }
}
