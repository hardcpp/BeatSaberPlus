using System.Collections;
using System.Collections.Generic;
using BeatSaberPlus_SongOverlay.Network;
using BeatSaberPlus_SongOverlay.UI;
using CP_SDK;
using CP_SDK.Chat;
using CP_SDK.UI;
using CP_SDK.Unity;
using IPA.Loader;
using UnityEngine;

namespace BeatSaberPlus_SongOverlay
{
    /// <summary>
    /// Song Overlay instance
    /// </summary>
    public class SongOverlay : ModuleBase<SongOverlay>
    {
        public override EIModuleBaseType Type => EIModuleBaseType.Integrated;
        public override string Name => "Song Overlay";
        public override string Description => "Song overlay server for your stream!";
        public override string DocumentationURL => "https://github.com/hardcpp/BeatSaberPlus/wiki#song-overlay";
        public override bool UseChatFeatures => false;

        public override bool IsEnabled
        {
            get => SOConfig.Instance.Enabled;
            set
            {
                SOConfig.Instance.Enabled = value;
                SOConfig.Instance.Save();
            }
        }

        public override EIModuleBaseActivationType ActivationType => EIModuleBaseActivationType.OnStart;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private SettingsLeftView m_SettingsLeftView;
        private SettingsMainView m_SettingsMainView;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Disable the Module
        /// </summary>
        protected override void OnEnable()
        {
            OverlayServer.Start();

            MTCoroutineStarter.Start(Coroutine_CheckCompatibility());
        }

        /// <summary>
        /// Enable the Module
        /// </summary>
        protected override void OnDisable()
        {
            UISystem.DestroyUI(ref m_SettingsLeftView);
            UISystem.DestroyUI(ref m_SettingsMainView);

            OverlayServer.Stop();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Get Module settings UI
        /// </summary>
        protected override (IViewController, IViewController, IViewController)
            GetSettingsViewControllersImplementation()
        {
            if (m_SettingsMainView == null) m_SettingsMainView = UISystem.CreateViewController<SettingsMainView>();
            if (m_SettingsLeftView == null) m_SettingsLeftView = UISystem.CreateViewController<SettingsLeftView>();

            return (m_SettingsMainView, m_SettingsLeftView, null);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Check compatibility coroutine
        /// </summary>
        /// <returns></returns>
        private static IEnumerator Coroutine_CheckCompatibility()
        {
            yield return new WaitForSeconds(10f);

            var l_OverlaysMods = new List<string> { "BeatSaberPlus_SongOverlay" };

            if (PluginManager.GetPluginFromId("BeatSaberHTTPStatus") != null)
                l_OverlaysMods.Add("BeatSaberHTTPStatus");

            if (PluginManager.GetPluginFromId("DataPuller") != null)
                l_OverlaysMods.Add("DataPuller");

            if (l_OverlaysMods.Count > 1)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "<color=red>Warning you are running multiple song overlay mods (<color=yellow>" +
                    string.Join(", ", l_OverlaysMods)                                               + "</color>). "
                  + "It's recommended to only use 1 of these mods for performance reasons");
            }
        }
    }
}
