using System;
using System.Collections;
using System.Linq;
using ChatPlexMod_MenuMusic.Data;
using ChatPlexMod_MenuMusic.UI;
using CP_SDK;
using CP_SDK.Chat;
using CP_SDK.Chat.Interfaces;
using CP_SDK.Misc;
using CP_SDK.UI;
using CP_SDK.UI.Components;
using CP_SDK.Unity;
using IPA.Loader;
using UnityEngine;
using Random = UnityEngine.Random;
using Resources = UnityEngine.Resources;

namespace ChatPlexMod_MenuMusic
{
    /// <summary>
    /// Menu Music Module
    /// </summary>
    internal class MenuMusic : ModuleBase<MenuMusic>
    {
        public override EIModuleBaseType Type             => EIModuleBaseType.Integrated;
        public override string           Name             => "Menu Music";
        public override string           Description      => "Replace boring ambient noise by music!";
        public override string           DocumentationURL => "https://github.com/hardcpp/BeatSaberPlus/wiki#menu-music";
        public override bool             UseChatFeatures  => false;

        public override bool IsEnabled
        {
            get => MMConfig.Instance.Enabled;
            set
            {
                MMConfig.Instance.Enabled = value;
                MMConfig.Instance.Save();
            }
        }

        public override EIModuleBaseActivationType ActivationType => EIModuleBaseActivationType.OnMenuSceneLoaded;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private SettingsMainView m_SettingsMainView;
        private SettingsLeftView m_SettingsLeftView;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private CFloatingPanel      m_PlayerFloatingPanel;
        private PlayerFloatingPanel m_PlayerFloatingPanelView;

        private Coroutine m_CreateFloatingPlayerCoroutine;
        private Coroutine m_WaitAndPlayNextSongCoroutine;

        private bool              m_WantsToQuit;
        private SongPreviewPlayer m_PreviewPlayer;
        private AudioClip         m_OriginalMenuMusic;
        private Music             m_CurrentMusic;
        private AudioClip         m_CurrentMusicAudioClip;
        private AudioClip         m_BackupTimeClip;
        private float             m_BackupTime;
        private bool              m_IsPaused;

        private          IMusicProvider        m_MusicProvider;
        private          int                   m_CurrentSongIndex;
        private          Coroutine             m_WaitUntillReadyCoroutine;
        private readonly FastCancellationToken m_FastCancellationToken = new FastCancellationToken();

        private EGenericScene m_LastActiveScene;
        private bool          m_LastPlayingRescue = true;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Enable the Module
        /// </summary>
        protected override void OnEnable()
        {
            /// Bind event
            ChatPlexSDK.OnGenericSceneChange       += ChatPlexSDK_OnGenericSceneChange;
            Service.Discrete_OnTextMessageReceived += ChatService_Discrete_OnTextMessageReceived;
            Application.wantsToQuit                += Application_wantsToQuit;

            if (UpdateMusicProvider(true))
            {
                /// Enable at start if in menu
                if (ChatPlexSDK.ActiveGenericScene == EGenericScene.Menu)
                    ChatPlexSDK_OnGenericSceneChange(EGenericScene.Menu);
            }
        }

        /// <summary>
        /// Disable the Module
        /// </summary>
        protected override void OnDisable()
        {
            /// Unbind event
            Application.wantsToQuit                -= Application_wantsToQuit;
            Service.Discrete_OnTextMessageReceived -= ChatService_Discrete_OnTextMessageReceived;
            ChatPlexSDK.OnGenericSceneChange       -= ChatPlexSDK_OnGenericSceneChange;
            CancelPendingPlayback();
            if (m_WaitUntillReadyCoroutine != null)
            {
                MTCoroutineStarter.Stop(m_WaitUntillReadyCoroutine);
                m_WaitUntillReadyCoroutine = null;
            }

            /// Destroy floating window
            DestroyFloatingPlayer();

            UISystem.DestroyUI(ref m_SettingsLeftView);
            UISystem.DestroyUI(ref m_SettingsMainView);

            /// Restore original settings
            if (!m_WantsToQuit && m_PreviewPlayer != null && m_OriginalMenuMusic != null)
            {
                // 1.47 reads the user's ambient volume from SettingsManager on crossfade.
                m_PreviewPlayer._defaultAudioClip = m_OriginalMenuMusic;
                m_PreviewPlayer.CrossfadeToDefault();
            }
            else if (m_WantsToQuit && m_PreviewPlayer)
                m_PreviewPlayer.PauseCurrentChannel();

            m_PreviewPlayer     = null;
            m_OriginalMenuMusic = null;
            m_MusicProvider     = null;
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

            /// Change main view
            return (m_SettingsMainView, m_SettingsLeftView, null);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// When the active scene change
        /// </summary>
        /// <param name="p_Scene">Scene type</param>
        private void ChatPlexSDK_OnGenericSceneChange(EGenericScene p_Scene)
        {
            /// Skip if it's not the menu
            if (p_Scene != EGenericScene.Menu)
            {
                CancelPendingPlayback();
                if (m_PreviewPlayer != null && m_PreviewPlayer && m_OriginalMenuMusic != null && m_OriginalMenuMusic)
                    m_PreviewPlayer._defaultAudioClip = m_OriginalMenuMusic;

                DestroyFloatingPlayer();
                m_LastActiveScene = p_Scene;
                return;
            }

            /// Create player window
            if (MMConfig.Instance.ShowPlayer)
                CreateFloatingPlayer();

            /// Start a new music
            if (p_Scene != m_LastActiveScene && MMConfig.Instance.StartANewMusicOnSceneChange)
                StartNewMusic(false, true);
            else
                LoadNextMusic(true);

            m_LastActiveScene = p_Scene;
        }

        /// <summary>
        /// On text message received
        /// </summary>
        /// <param name="p_Service">Chat service</param>
        /// <param name="p_Message">Chat message</param>
        private void ChatService_Discrete_OnTextMessageReceived(IChatService p_Service, IChatMessage p_Message)
        {
            if (p_Message.Message.Length < 2 || p_Message.Message[0] != '!')
                return;

            string l_LMessage = p_Message.Message.ToLower();
            if (l_LMessage.StartsWith("!menumusic"))
                p_Service.SendTextMessage(p_Message.Channel,
                                          $"!: @{p_Message.Sender.DisplayName} current song: {m_CurrentMusic?.GetSongArtist().Replace(".", " . ")} - {m_CurrentMusic?.GetSongName().Replace(".", " . ")}");
        }

        /// <summary>
        /// Application wants to quit
        /// </summary>
        /// <returns></returns>
        private bool Application_wantsToQuit()
        {
            m_WantsToQuit = true;
            if (m_PreviewPlayer)
                m_PreviewPlayer.PauseCurrentChannel();
            return true;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Update the music provider
        /// </summary>
        /// <param name="p_SkipIfAlreadySet">Skip if a music provider already exist</param>
        /// <returns>True if a new music provider is set</returns>
        internal bool UpdateMusicProvider(bool p_SkipIfAlreadySet = false)
        {
            if (p_SkipIfAlreadySet && m_MusicProvider != null)
                return false;

            CancelPendingPlayback();
            switch (MMConfig.Instance.MusicProvider)
            {
                case MusicProviderType.E.CustomMusic:
                    m_MusicProvider = new CustomMusicProvider();
                    break;

                default:
                    m_MusicProvider = new GameMusicProvider();
                    break;
            }

            StartNewMusic();
            return true;
        }

        /// <summary>
        /// Apply the slider after a crossfade without changing the map's mixer gain.
        /// </summary>
        internal void ApplyPlaybackVolume(SongPreviewPlayer p_Player)
        {
            if (!IsEnabled                           || ChatPlexSDK.ActiveGenericScene != EGenericScene.Menu
                                                     || !p_Player || p_Player._activeChannel        < 0)
                return;

            bool l_IsMenuMusic = p_Player == m_PreviewPlayer && m_CurrentMusicAudioClip
                                                             && p_Player.activeAudioClip == m_CurrentMusicAudioClip;
            if (!l_IsMenuMusic && !IsSongListPreview(p_Player))
                return;

            if (ChatPlexSDK.GetModules().Any(x => x.Name == "Audio Tweaker"))
                return;

            float l_Volume = Mathf.Clamp01(MMConfig.Instance.PlaybackVolume);
            // The controller divides by maxVolume. Silence it before reducing its target to zero.
            if (l_Volume == 0f)
                p_Player._audioSourceControllers[p_Player._activeChannel].volume = 0f;
            p_Player._volumeScale = l_Volume;
        }

        private static bool IsSongListPreview(SongPreviewPlayer p_Player)
        {
            // The song list supplies a callback to release the preview clip. Results and
            // practice also use this player, but their sounds must keep the game's volume.
            if (!p_Player._transitionAfterDelay
             || !p_Player._channelToFadeOutCallbackDictionary.TryGetValue(
                    p_Player._activeChannel, out Action l_Release))
                return false;

            Type l_Owner = l_Release?.Method.DeclaringType;
            return l_Owner                == typeof(LevelCollectionViewController) ||
                   l_Owner?.DeclaringType == typeof(LevelCollectionViewController);
        }

        /// <summary>
        /// Update playback volume
        /// </summary>
        /// <param name="p_FromConfig">From config?</param>
        internal void UpdatePlaybackVolume(bool p_FromConfig)
        {
            if (TryGetPreviewPlayer())
                ApplyPlaybackVolume(m_PreviewPlayer);

            if (p_FromConfig && m_PlayerFloatingPanelView != null && m_PlayerFloatingPanelView)
                m_PlayerFloatingPanelView.UpdateVolume();

            if (!p_FromConfig && m_SettingsMainView && SettingsMainView.CanBeUpdated)
                m_SettingsMainView.UpdateVolume();

            MMConfig.Instance.Save();
        }

        /// <summary>
        /// Update player
        /// </summary>
        internal void UpdatePlayer()
        {
            if (MMConfig.Instance.ShowPlayer && (m_PlayerFloatingPanel == null || !m_PlayerFloatingPanel))
                CreateFloatingPlayer();
            else if (!MMConfig.Instance.ShowPlayer && m_PlayerFloatingPanel != null && m_PlayerFloatingPanel)
                DestroyFloatingPlayer();
        }

        /// <summary>
        /// Toggle pause status
        /// </summary>
        internal void TogglePause()
        {
            m_IsPaused = !m_IsPaused;

            if (m_PlayerFloatingPanelView)
                m_PlayerFloatingPanelView.SetIsPaused(m_IsPaused);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Create floating player window
        /// </summary>
        private void CreateFloatingPlayer()
        {
            if ((m_PlayerFloatingPanel != null && m_PlayerFloatingPanel) || m_CreateFloatingPlayerCoroutine != null)
                return;

            m_CreateFloatingPlayerCoroutine = MTCoroutineStarter.Start(CreateFloatingPlayer_Coroutine());
        }

        /// <summary>
        /// Create floating player window
        /// </summary>
        private IEnumerator CreateFloatingPlayer_Coroutine()
        {
            if (m_PlayerFloatingPanel != null)
            {
                m_CreateFloatingPlayerCoroutine = null;
                yield break;
            }

            GameObject l_ScreenContainer = null;

            var l_Waiter = new WaitForSeconds(0.25f);
            while (true)
            {
                l_ScreenContainer = Resources.FindObjectsOfTypeAll<GameObject>()
                    .FirstOrDefault(x => x.name                           == "ScreenContainer" && x.activeInHierarchy &&
                                         x.transform.parent?.parent?.name == "UI");

                if (l_ScreenContainer != null && l_ScreenContainer)
                    break;

                yield return l_Waiter;
            }

            var l_PlayerPosition = new Vector3(-140.0f, 55.0f, 0f);
            if (PluginManager.GetPluginFromId("BetterSongSearch") != null)
                l_PlayerPosition.y = 62;

            try
            {
                m_PlayerFloatingPanel =
                    UISystem.FloatingPanelFactory.Create("ChatPlexMod_MenuMusic", l_ScreenContainer.transform);
                m_PlayerFloatingPanel.SetSize(new Vector2(90.0f, 20.0f));
                m_PlayerFloatingPanel.SetRadius(140.0f);
                m_PlayerFloatingPanel.SetTransformDirect(l_PlayerPosition, new Vector3(0.0f, 0.0f, 0.0f));
                m_PlayerFloatingPanel.SetBackground(false);
                m_PlayerFloatingPanel.RTransform.localScale = Vector3.one;

                m_PlayerFloatingPanelView = UISystem.CreateViewController<PlayerFloatingPanel>();
                m_PlayerFloatingPanel.SetViewController(m_PlayerFloatingPanelView);
                m_PlayerFloatingPanel.SetGearIcon(CFloatingPanel.ECorner.TopRight);
                m_PlayerFloatingPanel.OnGearIcon(_ =>
                {
                    (IViewController, IViewController, IViewController) l_Items = GetSettingsViewControllers();
                    CP_SDK.UI.FlowCoordinators.MainFlowCoordinator.Instance().Present();
                    CP_SDK.UI.FlowCoordinators.MainFlowCoordinator.Instance()
                        .ChangeViewControllers(l_Items.Item1, l_Items.Item2, l_Items.Item3);
                });

                m_PlayerFloatingPanelView.OnMusicChanged(m_CurrentMusic);
                m_PlayerFloatingPanelView.SetIsPaused(m_IsPaused);
            }
            catch (Exception l_Exception)
            {
                Logger.Instance.Error("[MenuMusic] Failed to CreateFloatingPlayer");
                Logger.Instance.Error(l_Exception);
            }

            m_CreateFloatingPlayerCoroutine = null;
        }

        /// <summary>
        /// Destroy floating player window
        /// </summary>
        private void DestroyFloatingPlayer()
        {
            try
            {
                if (m_CreateFloatingPlayerCoroutine != null)
                {
                    MTCoroutineStarter.Stop(m_CreateFloatingPlayerCoroutine);
                    m_CreateFloatingPlayerCoroutine = null;
                }

                UISystem.DestroyUI(ref m_PlayerFloatingPanel, ref m_PlayerFloatingPanelView);
            }
            catch (Exception l_Exception)
            {
                Logger.Instance.Error("[MenuMusic] Failed to DestroyFloatingPlayer");
                Logger.Instance.Error(l_Exception);
            }
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Start a previous music
        /// </summary>
        internal void StartPreviousMusic()
        {
            if (!m_MusicProvider.IsReady)
            {
                if (m_WaitUntillReadyCoroutine != null)
                    MTCoroutineStarter.Stop(m_WaitUntillReadyCoroutine);

                m_WaitUntillReadyCoroutine =
                    MTCoroutineStarter.Start(Coroutine_WaitUntilReady(() => StartPreviousMusic()));
                return;
            }

            /// Decrement for next song
            m_CurrentSongIndex--;

            /// Handle overflow
            if (m_CurrentSongIndex < 0) m_CurrentSongIndex = m_MusicProvider.Musics.Count - 1;
            if (m_CurrentSongIndex >= m_MusicProvider.Musics.Count) m_CurrentSongIndex = 0;

            /// Load and play audio clip
            LoadNextMusic(false);
        }

        /// <summary>
        /// Start a new music
        /// </summary>
        /// <param name="p_Random">Pick a random song?</param>
        /// <param name="p_OnSceneTransition">On scene transition?</param>
        internal void StartNewMusic(bool p_Random = false, bool p_OnSceneTransition = false)
        {
            if (!m_MusicProvider.IsReady)
            {
                if (m_WaitUntillReadyCoroutine != null)
                    MTCoroutineStarter.Stop(m_WaitUntillReadyCoroutine);

                m_WaitUntillReadyCoroutine =
                    MTCoroutineStarter.Start(
                        Coroutine_WaitUntilReady(() => StartNewMusic(p_Random, p_OnSceneTransition)));
                return;
            }

            if (p_Random)
                m_MusicProvider.Shuffle();

            m_CurrentSongIndex++;

            if (m_LastPlayingRescue)
            {
                int l_SongIndex =
                    m_MusicProvider.Musics.FindIndex(x => x.GetSongPath() == MMConfig.Instance.LastPlayingSongPath);
                if (l_SongIndex != -1)
                    m_CurrentSongIndex = l_SongIndex;

                m_LastPlayingRescue = false;
            }

            /// Load and play audio clip
            LoadNextMusic(p_OnSceneTransition);
        }

        /// <summary>
        /// Start a next music
        /// </summary>
        internal void StartNextMusic()
        {
            if (!m_MusicProvider.IsReady)
            {
                if (m_WaitUntillReadyCoroutine != null)
                    MTCoroutineStarter.Stop(m_WaitUntillReadyCoroutine);

                m_WaitUntillReadyCoroutine = MTCoroutineStarter.Start(Coroutine_WaitUntilReady(() => StartNextMusic()));
                return;
            }

            /// Increment for next song
            m_CurrentSongIndex++;

            /// Load and play audio clip
            LoadNextMusic(false);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Load the next music
        /// </summary>
        /// <param name="p_OnSceneTransition">Is on scene transition?</param>
        private void LoadNextMusic(bool p_OnSceneTransition)
        {
            if (m_MusicProvider.Musics.Count == 0)
                return;

            /// Handle overflow
            if (m_CurrentSongIndex < 0) m_CurrentSongIndex = m_MusicProvider.Musics.Count - 1;
            if (m_CurrentSongIndex >= m_MusicProvider.Musics.Count) m_CurrentSongIndex = 0;

            Music l_MusicToLoad = m_MusicProvider.Musics[m_CurrentSongIndex];

            /// Save
            MMConfig.Instance.LastPlayingSongPath = l_MusicToLoad.GetSongPath();
            MMConfig.Instance.Save();

            CancelPendingPlayback();
            int l_StartSerial = m_FastCancellationToken.Serial;
            l_MusicToLoad.GetAudioAsync(m_FastCancellationToken, p_AudioClip =>
            {
                if (IsCurrentLoad(l_StartSerial))
                    MTCoroutineStarter.EnqueueFromThread(
                        Coroutine_LoadAudioClip(p_OnSceneTransition, l_MusicToLoad, p_AudioClip, l_StartSerial));
            }, () =>
            {
                if (IsCurrentLoad(l_StartSerial))
                    StartNextMusic();
            });
        }

        private void CancelPendingPlayback()
        {
            m_FastCancellationToken.Cancel();
            if (m_WaitAndPlayNextSongCoroutine != null)
            {
                MTCoroutineStarter.Stop(m_WaitAndPlayNextSongCoroutine);
                m_WaitAndPlayNextSongCoroutine = null;
            }
        }

        private bool IsCurrentLoad(int p_StartSerial)
            => !m_FastCancellationToken.IsCancelled(p_StartSerial)
            && IsEnabled && ChatPlexSDK.ActiveGenericScene == EGenericScene.Menu;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Wait until music provider is ready
        /// </summary>
        /// <param name="p_Callback">Callback action</param>
        /// <returns></returns>
        private IEnumerator Coroutine_WaitUntilReady(Action p_Callback)
        {
            yield return new WaitUntil(() => m_MusicProvider != null && m_MusicProvider.IsReady);
            p_Callback?.Invoke();
        }

        /// <summary>
        /// Menu scenes can create a new player after the scene change notification.
        /// </summary>
        private bool TryGetPreviewPlayer()
        {
            if (m_PreviewPlayer && m_PreviewPlayer.isActiveAndEnabled)
                return true;

            SongPreviewPlayer l_Player = Resources.FindObjectsOfTypeAll<SongPreviewPlayer>()
                .FirstOrDefault(x => x.isActiveAndEnabled);
            if (!l_Player)
                return false;

            m_PreviewPlayer     = l_Player;
            m_OriginalMenuMusic = l_Player._defaultAudioClip;
            return true;
        }

        /// <summary>
        /// Load the song into the preview player
        /// </summary>
        /// <param name="p_OnSceneTransition">On scene transition?</param>
        /// <returns></returns>
        private IEnumerator Coroutine_LoadAudioClip(
            bool      p_OnSceneTransition,
            Music     p_Music,
            AudioClip p_AudioClip,
            int       p_StartSerial)
        {
            yield return new WaitUntil(() => !IsCurrentLoad(p_StartSerial) || TryGetPreviewPlayer());
            if (!IsCurrentLoad(p_StartSerial))
                yield break;

            if (p_OnSceneTransition)
            {
                if (m_PreviewPlayer)
                    m_PreviewPlayer.FadeOut(m_PreviewPlayer._crossFadeToDefaultSpeed);

                yield return new WaitForSeconds(2f);
                if (!IsCurrentLoad(p_StartSerial))
                    yield break;
            }

            if (m_PreviewPlayer && p_AudioClip)
            {
                /// Wait that the song is loaded in background
                while (p_AudioClip.loadState != AudioDataLoadState.Loaded
                    && p_AudioClip.loadState != AudioDataLoadState.Failed)
                {
                    yield return null;
                    if (!IsCurrentLoad(p_StartSerial) || !m_PreviewPlayer || !p_AudioClip)
                        yield break;
                }

                if (p_AudioClip.loadState == AudioDataLoadState.Loaded)
                {
                    bool l_Failed = false;

                    try
                    {
                        m_CurrentMusic                    = p_Music;
                        m_CurrentMusicAudioClip           = p_AudioClip;
                        m_PreviewPlayer._defaultAudioClip = m_CurrentMusicAudioClip;

                        float l_StartTime =
                            MMConfig.Instance.StartSongFromBeginning || m_CurrentMusicAudioClip.length < 60
                                ? 0f
                                : Mathf.Max(
                                    Random.Range(m_CurrentMusicAudioClip.length * 0.2f,
                                                 m_CurrentMusicAudioClip.length * 0.8f), 0.0f);

                        // CrossfadeTo takes mixer gain in dB and resets the player's linear scale.
                        m_PreviewPlayer.CrossfadeTo(m_CurrentMusicAudioClip, AudioManager.kDefaultMusicVolume,
                                                    l_StartTime, -1f, null);

                        m_BackupTimeClip = m_CurrentMusicAudioClip;
                        m_BackupTime     = l_StartTime;

                        if (m_PlayerFloatingPanelView != null)
                            m_PlayerFloatingPanelView.OnMusicChanged(p_Music);

                        m_WaitAndPlayNextSongCoroutine =
                            MTCoroutineStarter.Start(Coroutine_WaitAndPlayNextMusic(m_CurrentMusicAudioClip.length));
                    }
                    catch (Exception p_Exception)
                    {
                        Logger.Instance.Error("Can't play audio! Exception: ");
                        Logger.Instance.Error(p_Exception);

                        l_Failed = true;
                    }

                    if (l_Failed)
                    {
                        /// Wait until next try
                        yield return new WaitForSeconds(2f);

                        /// Try next music if loading failed
                        if (IsCurrentLoad(p_StartSerial))
                            StartNextMusic();
                    }
                }
                /// Try next music if loading failed
                else
                    StartNextMusic();
            }
        }

        /// <summary>
        /// Wait and play next music
        /// </summary>
        /// <param name="p_WaitTime">Time to wait</param>
        /// <returns></returns>
        private IEnumerator Coroutine_WaitAndPlayNextMusic(float p_EndTime)
        {
            float l_Interval = 1f / 16f;
            var   l_Waiter   = new WaitForSeconds(l_Interval);

            do
            {
                /// Skip if it's not the menu
                if (ChatPlexSDK.ActiveGenericScene != EGenericScene.Menu || !m_PreviewPlayer)
                {
                    m_WaitAndPlayNextSongCoroutine = null;
                    yield break;
                }

                // Fading or muted channels can still hold the previous track during a map preview.
                int l_ActiveChannel = m_PreviewPlayer._activeChannel;
                if (l_ActiveChannel >= 0 && m_PreviewPlayer.activeAudioClip == m_CurrentMusicAudioClip)
                {
                    AudioSource l_Channel = m_PreviewPlayer._audioSourceControllers[l_ActiveChannel].audioSource;
                    if (!m_IsPaused && !l_Channel.isPlaying)
                        l_Channel.UnPause();

                    if (l_Channel.isPlaying)
                    {
                        if (m_BackupTimeClip == null || m_BackupTimeClip != m_CurrentMusicAudioClip)
                        {
                            m_BackupTimeClip = m_CurrentMusicAudioClip;
                            m_BackupTime     = l_Channel.time;
                        }
                        else if (Mathf.Abs(l_Channel.time - m_BackupTime) > 1f)
                            l_Channel.time = m_BackupTime;
                        else
                            m_BackupTime = l_Channel.time;

                        if (m_IsPaused)
                            l_Channel.Pause();

                        if (Mathf.Abs(p_EndTime - l_Channel.time) <
                            (MMConfig.Instance.LoopCurrentMusic ? l_Interval : 3f))
                        {
                            if (MMConfig.Instance.LoopCurrentMusic && l_Channel.clip.length >= 10f)
                            {
                                l_Channel.time = 0f;
                                m_BackupTime   = 0f;
                            }
                            else
                            {
                                m_WaitAndPlayNextSongCoroutine = null;
                                StartNextMusic();
                                yield break;
                            }
                        }
                    }
                }

                yield return l_Waiter;
            } while (true);
        }
    }
}
