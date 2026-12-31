using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeatSaberPlus_NoteTweaker.Patches;
using BeatSaberPlus_NoteTweaker.UI;
using CP_SDK_BS.Game;
using CP_SDK;
using CP_SDK.UI;
using UnityEngine;

namespace BeatSaberPlus_NoteTweaker
{
    /// <summary>
    /// NoteTweaker Module
    /// </summary>
    public class NoteTweaker : ModuleBase<NoteTweaker>
    {
        internal const string IMPORT_FOLDER = "UserData/BeatSaberPlus/NoteTweaker/Import/";
        internal const string EXPORT_FOLDER = "UserData/BeatSaberPlus/NoteTweaker/Export/";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override EIModuleBaseType Type => EIModuleBaseType.Integrated;
        public override string Name => "Note Tweaker";
        public override string Description => "Customize base notes!";
        public override string DocumentationURL => "https://github.com/hardcpp/BeatSaberPlus/wiki#note-tweaker";
        public override bool UseChatFeatures => false;

        public override bool IsEnabled
        {
            get => NTConfig.Instance.Enabled;
            set
            {
                NTConfig.Instance.Enabled = value;
                NTConfig.Instance.Save();
            }
        }

        public override EIModuleBaseActivationType ActivationType => EIModuleBaseActivationType.OnMenuSceneLoaded;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private SettingsLeftView  m_SettingsLeftView;
        private SettingsMainView  m_SettingsMainView;
        private SettingsRightView m_SettingsRightView;

        private int? m_BackupProfileIndex;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Enable the Module
        /// </summary>
        protected override void OnEnable()
        {
            Logic.OnSceneChange += OnSceneChange;

            /// Trigger a Set config
            OnSceneChange(Logic.ESceneType.Menu);

            try
            {
                if (!Directory.Exists(IMPORT_FOLDER))
                    Directory.CreateDirectory(IMPORT_FOLDER);
                if (!Directory.Exists(EXPORT_FOLDER))
                    Directory.CreateDirectory(EXPORT_FOLDER);
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Disable the Module
        /// </summary>
        protected override void OnDisable()
        {
            Logic.OnSceneChange -= OnSceneChange;

            UISystem.DestroyUI(ref m_SettingsLeftView);
            UISystem.DestroyUI(ref m_SettingsMainView);
            UISystem.DestroyUI(ref m_SettingsRightView);

            /// Restore config
            PBombNoteController.SetFromConfig(true);
            PBombNoteController.SetTemp(false, 1f);
            PBurstSliderGameNoteController.SetFromConfig(true);
            PBurstSliderGameNoteController.SetTemp(false, 1f);
            PColorNoteVisuals.SetFromConfig(true);
            PColorNoteVisuals.SetBlockColorOverride(false, Color.black, Color.black);
            PGameNoteController.SetFromConfig(true);
            PGameNoteController.SetTemp(false, 1f);
            PSliderController.SetFromConfig(true);
            PSliderHapticFeedbackInteractionEffect.SetFromConfig(true);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Get Module settings UI
        /// </summary>
        protected override (IViewController, IViewController, IViewController)
            GetSettingsViewControllersImplementation()
        {
            if (m_SettingsLeftView  == null) m_SettingsLeftView  = UISystem.CreateViewController<SettingsLeftView>();
            if (m_SettingsMainView  == null) m_SettingsMainView  = UISystem.CreateViewController<SettingsMainView>();
            if (m_SettingsRightView == null) m_SettingsRightView = UISystem.CreateViewController<SettingsRightView>();

            /// Change main view
            return (m_SettingsMainView, m_SettingsLeftView, m_SettingsRightView);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// List available profiles
        /// </summary>
        /// <returns></returns>
        public List<string> GetAvailableProfiles()
            => NTConfig.Instance.Profiles.Select(x => x.Name).ToList();

        /// <summary>
        /// Switch to profile
        /// </summary>
        /// <param name="p_Index">Profile index</param>
        /// <param name="p_Temporary">Is a temporary change?</param>
        public void SwitchToProfile(int p_Index, bool p_Temporary)
        {
            if (p_Temporary)
                m_BackupProfileIndex = NTConfig.Instance.ActiveProfile;
            else
                m_BackupProfileIndex = null;

            NTConfig.Instance.ActiveProfile = Mathf.Clamp(p_Index, 0, NTConfig.Instance.Profiles.Count);

            PBombNoteController.SetFromConfig(true);
            PBurstSliderGameNoteController.SetFromConfig(true);
            PColorNoteVisuals.SetFromConfig(true);
            PGameNoteController.SetFromConfig(true);
            PSliderController.SetFromConfig(true);
            PSliderHapticFeedbackInteractionEffect.SetFromConfig(true);

            if (!p_Temporary)
                NTConfig.Instance.Save();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// When the active scene change
        /// </summary>
        /// <param name="p_Scene">New active scene</param>
        private void OnSceneChange(Logic.ESceneType p_Scene)
        {
            if (p_Scene == Logic.ESceneType.Playing && m_BackupProfileIndex.HasValue)
                NTConfig.Instance.ActiveProfile =
                    Mathf.Clamp(m_BackupProfileIndex.Value, 0, NTConfig.Instance.Profiles.Count);

            PBombNoteController.SetFromConfig(true);
            PBombNoteController.SetTemp(false, 1f);
            PBurstSliderGameNoteController.SetFromConfig(true);
            PBurstSliderGameNoteController.SetTemp(false, 1f);
            PColorNoteVisuals.SetFromConfig(true);
            PColorNoteVisuals.SetBlockColorOverride(false, Color.black, Color.black);
            PGameNoteController.SetFromConfig(true);
            PGameNoteController.SetTemp(false, 1f);
            PSliderController.SetFromConfig(true);
            PSliderHapticFeedbackInteractionEffect.SetFromConfig(true);
        }
    }
}
