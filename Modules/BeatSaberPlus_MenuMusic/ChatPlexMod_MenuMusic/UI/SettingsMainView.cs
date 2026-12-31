using System.Linq;
using ChatPlexMod_MenuMusic.Data;
using CP_SDK;
using CP_SDK.UI;
using CP_SDK.XUI;
using TMPro;
using UnityEngine;

namespace ChatPlexMod_MenuMusic.UI
{
    /// <summary>
    /// Settings main view
    /// </summary>
    internal sealed class SettingsMainView : ViewController<SettingsMainView>
    {
        private XUIToggle   m_LoopCurrentMusic;
        private XUIDropdown m_MusicProvider;
        private XUISlider   m_PlaybackVolume;
        private XUIText     m_PlaybackVolumeLabel;

        private XUIToggle m_PlaySongsFromBeginning;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private bool      m_PreventChanges;
        private XUIToggle m_ShowPlayerInterface;
        private XUIToggle m_StartANewMusicOnSceneChange;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On view creation
        /// </summary>
        protected override void OnViewCreation()
        {
            MMConfig l_Config = MMConfig.Instance;

            Templates.FullRectLayoutMainView(
                    Templates.TitleBar("Menu Music | Settings"),
                    XUIHLayout.Make(
                        XUIVLayout.Make(
                                XUIText.Make("Music provider"),
                                XUIDropdown.Make()
                                    .SetOptions(MusicProviderType.S)
                                    .SetValue(MusicProviderType.ToStr(l_Config.MusicProvider))
                                    .OnValueChanged((_, __) => OnSettingChanged())
                                    .Bind(ref m_MusicProvider),
                                XUIText.Make("Show player interface"),
                                XUIToggle.Make().SetValue(l_Config.ShowPlayer).Bind(ref m_ShowPlayerInterface),
                                XUIText.Make("Playback volume").Bind(ref m_PlaybackVolumeLabel),
                                XUISlider.Make()
                                    .SetMinValue(0.0f).SetMaxValue(1.0f).SetIncrements(0.01f)
                                    .SetFormatter(ValueFormatters.Percentage)
                                    .SetValue(l_Config.PlaybackVolume).Bind(ref m_PlaybackVolume)
                            )
                            .SetSpacing(1)
                            .SetWidth(60.0f)
                            .OnReady(x => x.HOrVLayoutGroup.childAlignment = TextAnchor.UpperCenter)
                            .ForEachDirect<XUIText>(x => x.SetAlign(TextAlignmentOptions.Center))
                            .ForEachDirect<XUIToggle>(x => x.OnValueChanged(_ => OnSettingChanged()))
                            .ForEachDirect<XUISlider>(x => x.OnValueChanged(_ => OnSettingChanged())),
                        XUIVLayout.Make(
                                XUIText.Make("Play songs from beginning"),
                                XUIToggle.Make().SetValue(l_Config.StartSongFromBeginning)
                                    .Bind(ref m_PlaySongsFromBeginning),
                                XUIText.Make("Start a new song on scene change"),
                                XUIToggle.Make().SetValue(l_Config.StartANewMusicOnSceneChange)
                                    .Bind(ref m_StartANewMusicOnSceneChange),
                                XUIText.Make("Loop current song"),
                                XUIToggle.Make().SetValue(l_Config.LoopCurrentMusic).Bind(ref m_LoopCurrentMusic)
                            )
                            .SetSpacing(1)
                            .SetWidth(60.0f)
                            .OnReady(x => x.HOrVLayoutGroup.childAlignment = TextAnchor.UpperCenter)
                            .ForEachDirect<XUIText>(x => x.SetAlign(TextAlignmentOptions.Center))
                            .ForEachDirect<XUIToggle>(x => x.OnValueChanged(_ => OnSettingChanged()))
                    )
                )
                .SetBackground(true, null, true)
                .BuildUI(transform);

            if (ChatPlexSDK.GetModules().Any(x => x.Name == "Audio Tweaker"))
            {
                m_PlaybackVolumeLabel.SetActive(false);
                m_PlaybackVolume.SetActive(false);
            }
        }

        /// <summary>
        /// On view activation
        /// </summary>
        protected override void OnViewActivation()
        {
            m_PreventChanges = true;
            m_PlaybackVolume.SetValue(MMConfig.Instance.PlaybackVolume);
            m_PreventChanges = false;
        }

        /// <summary>
        /// On view deactivation
        /// </summary>
        protected override void OnViewDeactivation()
            => MMConfig.Instance.Save();

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// When settings are changed
        /// </summary>
        private void OnSettingChanged()
        {
            if (m_PreventChanges)
                return;

            MMConfig            l_Config           = MMConfig.Instance;
            MusicProviderType.E l_OldMusicProvider = l_Config.MusicProvider;
            l_Config.MusicProvider  = MusicProviderType.ToEnum(m_MusicProvider.Element.GetValue());
            l_Config.ShowPlayer     = m_ShowPlayerInterface.Element.GetValue();
            l_Config.PlaybackVolume = m_PlaybackVolume.Element.GetValue();

            l_Config.StartSongFromBeginning      = m_PlaySongsFromBeginning.Element.GetValue();
            l_Config.StartANewMusicOnSceneChange = m_StartANewMusicOnSceneChange.Element.GetValue();
            l_Config.LoopCurrentMusic            = m_LoopCurrentMusic.Element.GetValue();

            /// Update playback volume & player
            MenuMusic.Instance.UpdatePlaybackVolume(true);
            MenuMusic.Instance.UpdatePlayer();

            if (l_OldMusicProvider != l_Config.MusicProvider)
                MenuMusic.Instance.UpdateMusicProvider();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Update volume
        /// </summary>
        internal void UpdateVolume()
            => m_PlaybackVolume?.SetValue(MMConfig.Instance.PlaybackVolume, false);

        /// <summary>
        /// Reset settings
        /// </summary>
        internal void OnResetButton()
        {
            m_PreventChanges = true;

            MMConfig l_Config = MMConfig.Instance;
            m_MusicProvider.SetValue(MusicProviderType.ToStr(l_Config.MusicProvider));
            m_ShowPlayerInterface.SetValue(l_Config.ShowPlayer);
            m_PlaybackVolume.SetValue(l_Config.PlaybackVolume);

            m_PlaySongsFromBeginning.SetValue(l_Config.StartSongFromBeginning);
            m_StartANewMusicOnSceneChange.SetValue(l_Config.StartANewMusicOnSceneChange);
            m_LoopCurrentMusic.SetValue(l_Config.LoopCurrentMusic);

            m_PreventChanges = false;

            /// Update playback volume & player
            MenuMusic.Instance.UpdatePlaybackVolume(true);
            MenuMusic.Instance.UpdatePlayer();
            MenuMusic.Instance.UpdateMusicProvider();
        }
    }
}
