using System;
using System.Collections;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using BeatSaberPlus_ChatRequest.Models;
using BeatSaberPlus_ChatRequest.UI;
using CP_SDK_BS.Game;
using CP_SDK;
using CP_SDK.Chat;
using CP_SDK.UI;
using CP_SDK.Unity;
using HMUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeatSaberPlus_ChatRequest
{
    /// <summary>
    /// Chat Request instance
    /// </summary>
    public partial class ChatRequest : ModuleBase<ChatRequest>
    {
        public override EIModuleBaseType Type => EIModuleBaseType.Integrated;
        public override string Name => "Chat Request";
        public override string Description => "Take song request from your chat!";
        public override string DocumentationURL => "https://github.com/hardcpp/BeatSaberPlus/wiki#chat-request";
        public override bool UseChatFeatures => true;

        public override bool IsEnabled
        {
            get => CRConfig.Instance.Enabled;
            set
            {
                CRConfig.Instance.Enabled = value;
                CRConfig.Instance.Save();
            }
        }

        public override EIModuleBaseActivationType ActivationType => EIModuleBaseActivationType.OnMenuSceneLoaded;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private SettingsLeftView  m_SettingsLeftView;
        private SettingsMainView  m_SettingsMainView;
        private SettingsRightView m_SettingsRightView;

        /// <summary>
        /// Create button coroutine
        /// </summary>
        private Coroutine m_CreateButtonCoroutine;

        /// <summary>
        /// Manager button
        /// </summary>
        private Button m_ManagerButtonP;

        /// <summary>
        /// Manager button
        /// </summary>
        private Button m_ManagerButtonS;

        /// <summary>
        /// Manager flow coordinator
        /// </summary>
        private ManagerViewFlowCoordinator m_ManagerViewFlowCoordinator = null;

        /// <summary>
        /// Chat core instance
        /// </summary>
        private bool m_ChatCoreAcquired;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Enable the Module
        /// </summary>
        protected override void OnEnable()
        {
            /// Create directory
            try
            {
                string l_Path = Path.GetDirectoryName(m_DBFilePath);
                if (!Directory.Exists(l_Path))
                    Directory.CreateDirectory(l_Path);
            }
            catch (Exception l_Exception)
            {
                Logger.Instance.Error(
                    $"[ChatRequest][ChatRequest.OnEnable] Failed to create directory \"{Path.GetDirectoryName(m_DBFilePath)}\"");
                Logger.Instance.Error(l_Exception);
            }

            /// Try to load DB
            LoadDatabase();
            OnQueueChanged();

            /// Build command table
            BuildCommandTable();

            /// Bind events
            Logic.OnMenuSceneLoaded += OnMenuSceneLoaded;
            Logic.OnSceneChange     += OnSceneChange;

            if (!m_ChatCoreAcquired)
            {
                /// Init chat core
                m_ChatCoreAcquired = true;
                Service.Acquire();

                /// Run all services
                Service.Multiplexer.OnTextMessageReceived += ChatCoreMutiplixer_OnTextMessageReceived;
            }

            /// Add button
            if (m_CreateButtonCoroutine == null)
                m_CreateButtonCoroutine = MTCoroutineStarter.Start(CreateButtonCoroutine());

            /// Set queue status
            QueueOpen = CRConfig.Instance.QueueOpen;
        }

        /// <summary>
        /// Disable the Module
        /// </summary>
        protected override void OnDisable()
        {
            /// Save database
            SaveDatabase();

            /// Unbind events
            Logic.OnMenuSceneLoaded -= OnMenuSceneLoaded;
            Logic.OnSceneChange     -= OnSceneChange;

            /// Un-init chat core
            if (m_ChatCoreAcquired)
            {
                /// Unbind services
                Service.Multiplexer.OnTextMessageReceived -= ChatCoreMutiplixer_OnTextMessageReceived;

                /// Stop all chat services
                Service.Release();
                m_ChatCoreAcquired = false;
            }

            /// Stop coroutine
            if (m_CreateButtonCoroutine != null)
            {
                MTCoroutineStarter.Stop(m_CreateButtonCoroutine);
                m_CreateButtonCoroutine = null;
            }

            /// Destroy manager button
            if (m_ManagerButtonP != null)
            {
                GameObject.Destroy(m_ManagerButtonP.gameObject);
                m_ManagerButtonP = null;
            }

            if (m_ManagerButtonS != null)
            {
                GameObject.Destroy(m_ManagerButtonS.gameObject);
                m_ManagerButtonS = null;
            }

            UISystem.DestroyUI(ref m_SettingsLeftView);
            UISystem.DestroyUI(ref m_SettingsMainView);
            UISystem.DestroyUI(ref m_SettingsRightView);

            ManagerViewFlowCoordinator.Destroy();

            /// Clear database
            SongQueue.Clear();
            SongHistory.Clear();
            SongAllowlist.Clear();
            SongBlocklist.Clear();
            BannedUsers.Clear();
            BannedMappers.Clear();
            Remaps.Clear();
            m_RequestedThisSessionID = new ConcurrentBag<string>();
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

            return (m_SettingsMainView, m_SettingsLeftView, m_SettingsRightView);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// When the menu loaded
        /// </summary>
        private void OnMenuSceneLoaded()
        {
            if (m_ManagerButtonP == null || !m_ManagerButtonP || m_ManagerButtonS == null || !m_ManagerButtonS)
            {
                ManagerViewFlowCoordinator.Destroy();

                /// Stop coroutine
                if (m_CreateButtonCoroutine != null)
                {
                    MTCoroutineStarter.Stop(m_CreateButtonCoroutine);
                    m_CreateButtonCoroutine = null;
                }

                /// Destroy manager button
                if (m_ManagerButtonP != null)
                {
                    GameObject.Destroy(m_ManagerButtonP.gameObject);
                    m_ManagerButtonP = null;
                }

                if (m_ManagerButtonS != null)
                {
                    GameObject.Destroy(m_ManagerButtonS.gameObject);
                    m_ManagerButtonS = null;
                }

                /// Add button
                if (m_CreateButtonCoroutine == null)
                    m_CreateButtonCoroutine = MTCoroutineStarter.Start(CreateButtonCoroutine());
            }
        }

        /// <summary>
        /// When the active scene is changed
        /// </summary>
        /// <param name="p_Scene">New scene</param>
        private void OnSceneChange(Logic.ESceneType p_Scene)
        {
            if (p_Scene == Logic.ESceneType.Menu)
                UpdateButton();
            else if (p_Scene == Logic.ESceneType.Playing)
            {
                try
                {
                    BeatmapLevel l_CurrentMap = Logic.LevelData?.Data?.beatmapLevel;
                    string       l_Mapper     = l_CurrentMap?.allMappers?.FirstOrDefault();

                    if (m_LastPlayingLevel != l_CurrentMap)
                    {
                        m_LastPlayingLevel = l_CurrentMap;

                        if (CRConfig.Instance.SafeMode2)
                            m_LastPlayingLevelResponse = " ";
                        else
                            m_LastPlayingLevelResponse = $"{l_CurrentMap.songName} by {l_Mapper}";

                        m_LastPlayingLevelResponseLink = "";

                        if (Levels.LevelID_IsCustom(l_CurrentMap.levelID) &&
                            Levels.TryGetHashFromLevelID(l_CurrentMap.levelID, out string l_Hash))
                        {
                            var l_CachedEntry = null as SongEntry;

                            lock (SongHistory)
                                l_CachedEntry = SongHistory.FirstOrDefault(x => x.GetLevelHash() == l_Hash);

                            if (l_CachedEntry == null)
                            {
                                BeatMapsClient.GetOnlineByHash(l_Hash, (p_Valid, p_BeatMap) =>
                                {
                                    if (!p_Valid
                                     || p_BeatMap    == null
                                     || l_CurrentMap != (Logic.LevelData?.Data?.beatmapLevel ?? null)
                                       )
                                        return;

                                    m_LastPlayingLevelResponseLink = "https://beatsaver.com/maps/" + p_BeatMap.id;
                                });
                            }
                            else if (l_CachedEntry.BeatSaver_Map != null)
                                m_LastPlayingLevelResponseLink =
                                    "https://beatsaver.com/maps/" + l_CachedEntry.BeatSaver_Map.id;
                        }
                    }
                }
                catch (Exception p_Exception)
                {
                    Logger.Instance.Error("ChatRequest OnSceneChange");
                    Logger.Instance.Error(p_Exception);
                }
            }
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Create button coroutine
        /// </summary>
        /// <returns></returns>
        private IEnumerator CreateButtonCoroutine()
        {
            var l_LevelSelectionNavigationController = null as LevelSelectionNavigationController;
            var l_Waiter                             = new WaitForSeconds(0.25f);
            while (true)
            {
                if (!l_LevelSelectionNavigationController)
                    l_LevelSelectionNavigationController = Resources
                        .FindObjectsOfTypeAll<LevelSelectionNavigationController>().LastOrDefault();

                if (l_LevelSelectionNavigationController                                 != null &&
                    l_LevelSelectionNavigationController.gameObject.transform.childCount >= 2)
                    break;

                yield return l_Waiter;
            }

            m_ManagerButtonP = CP_SDK_BS.UI.Button.CreatePrimary(l_LevelSelectionNavigationController.transform,
                                                                 "Chat\nRequest",
                                                                 () => ManagerViewFlowCoordinator.Instance().Present());
            m_ManagerButtonP.transform.localPosition = new Vector3(72.50f, 41.50f - 3, 2.6f);
            m_ManagerButtonP.transform.localScale    = new Vector3(0.8f,   0.6f,       0.8f);
            m_ManagerButtonP.transform.SetAsFirstSibling();
            m_ManagerButtonP.gameObject.SetActive(false);
            m_ManagerButtonP.GetComponentInChildren<TextMeshProUGUI>().fontStyle = FontStyles.Normal;

            m_ManagerButtonS = CP_SDK_BS.UI.Button.Create(l_LevelSelectionNavigationController.transform,
                                                          "Chat\nRequest",
                                                          () => ManagerViewFlowCoordinator.Instance().Present());
            m_ManagerButtonS.transform.localPosition = new Vector3(72.50f, 38.50f - 3, 2.6f);
            m_ManagerButtonS.transform.localScale    = new Vector3(0.8f,   0.6f,       0.8f);
            m_ManagerButtonS.transform.SetAsFirstSibling();
            m_ManagerButtonS.gameObject.SetActive(true);
            m_ManagerButtonS.GetComponentInChildren<TextMeshProUGUI>().fontStyle = FontStyles.Normal;
            m_ManagerButtonS.GetComponentInChildren<TextMeshProUGUI>().margin    = new Vector4(0, 4, 0, 0);

            ImageView[] l_Images = m_ManagerButtonP.GetComponentsInChildren<ImageView>();
            foreach (ImageView l_Image in l_Images)
            {
                l_Image._skew = 0f;
                l_Image.SetAllDirty();
            }

            l_Images = m_ManagerButtonS.GetComponentsInChildren<ImageView>();
            foreach (ImageView l_Image in l_Images)
            {
                l_Image._skew = 0f;
                l_Image.SetAllDirty();
            }

            UpdateButton();

            m_CreateButtonCoroutine = null;
        }

        /// <summary>
        /// Update button text
        /// </summary>
        internal void UpdateButton()
        {
            if (m_ManagerButtonP == null || m_ManagerButtonS == null)
                return;

            m_ManagerButtonP.transform.localPosition = new Vector3(72.50f, 41.50f - 3, 2.6f);
            m_ManagerButtonP.transform.localScale    = new Vector3(0.8f,   0.6f,       0.8f);

            m_ManagerButtonS.transform.localPosition = new Vector3(72.50f, 38.50f - 3, 2.6f);
            m_ManagerButtonS.transform.localScale    = new Vector3(0.8f,   0.6f,       0.8f);

            m_ManagerButtonP.gameObject.SetActive(SongQueue.Count != 0);
            m_ManagerButtonS.gameObject.SetActive(SongQueue.Count == 0);
        }
    }
}
