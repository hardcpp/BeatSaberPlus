using System;
using System.Reflection;
using CP_SDK.Logging;
using HarmonyLib;
using IPA;
using IPA.Logging;

namespace BeatSaberPlus_MenuMusic
{
    /// <summary>
    /// Main plugin class
    /// </summary>
    [Plugin(RuntimeOptions.SingleStartInit)]
    public class BSIPA
    {
        internal const string HarmonyID = "com.github.hardcpp.beatsaberplus_menumusic";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private static Harmony m_Harmony;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Called when the plugin is first loaded by IPA (either when the game starts or when the plugin is enabled if it starts
        /// disabled).
        /// </summary>
        /// <param name="p_Logger">Logger instance</param>
        [Init]
        public BSIPA(Logger p_Logger)
        {
            /// Setup logger
            ChatPlexMod_MenuMusic.Logger.Instance = new IPALogger(p_Logger);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        [OnStart]
        public void OnApplicationStart()
        {
            try
            {
                ChatPlexMod_MenuMusic.Logger.Instance.Debug("Applying Harmony patches.");

                // Setup harmony
                m_Harmony = new Harmony(HarmonyID);
                m_Harmony.PatchAll(Assembly.GetExecutingAssembly());
            }
            catch (Exception exception)
            {
                ChatPlexMod_MenuMusic.Logger.Instance.Error("[Plugin.OnEnabled] Error:");
                ChatPlexMod_MenuMusic.Logger.Instance.Error(exception);
            }
        }

        [OnExit]
        public void OnApplicationQuit()
        {
            try
            {
                m_Harmony.UnpatchSelf();
            }
            catch (Exception exception)
            {
                ChatPlexMod_MenuMusic.Logger.Instance.Error("[Plugin.OnApplicationQuit] Error:");
                ChatPlexMod_MenuMusic.Logger.Instance.Error(exception);
            }
        }
    }
}
