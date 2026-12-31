using System.Collections.Generic;
using System.IO;
using System.Linq;
using ChatPlexMod_ChatEmoteRain.UI;
using CP_SDK;
using CP_SDK.Chat;
using CP_SDK.Chat.Interfaces;
using CP_SDK.UI;
using CP_SDK.Unity;
using CP_SDK.Unity.Components;
using UnityEngine;
using EmitterConfig = CP_SDK.Unity.Components.EnhancedImageParticleEmitter.EmitterConfig;

namespace ChatPlexMod_ChatEmoteRain
{
    /// <summary>
    /// Chat Emote Rain instance
    /// </summary>
    public class ChatEmoteRain : ModuleBase<ChatEmoteRain>
    {
        private static readonly int    POOL_SIZE_PER_SCENE = 50;
        private static readonly string CUSTOM_RAIN_PATH    = Path.Combine(ChatPlexSDK.BasePath, "CustomSubRain");

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override EIModuleBaseType Type => EIModuleBaseType.Integrated;
        public override string Name => "Chat Emote Rain";
        public override string Description => "Make chat emotes rain in game!";
        public override string DocumentationURL => "https://github.com/hardcpp/BeatSaberPlus/wiki#chat-emote-rain";
        public override bool UseChatFeatures => true;

        public override bool IsEnabled
        {
            get => CERConfig.Instance.Enabled;
            set
            {
                CERConfig.Instance.Enabled = value;
                CERConfig.Instance.Save();
            }
        }

        public override EIModuleBaseActivationType ActivationType => EIModuleBaseActivationType.OnMenuSceneLoaded;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private SettingsLeftView  m_SettingsLeftView;
        private SettingsMainView  m_SettingsMainView;
        private SettingsRightView m_SettingsRightView;

        private bool m_ChatCoreAcquired;

        private AssetBundle m_PreviewMateralAssetBundle = null;
        private Material    m_PreviewMaterial           = null;

        private          EnhancedImageParticleEmitterManager m_MenuManager;
        private          EnhancedImageParticleEmitterManager m_PlayingManager;
        private readonly List<EnhancedImage>                 m_SubRainTextures = new List<EnhancedImage>();
        private          bool                                m_TempDisable;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Enable the Module
        /// </summary>
        protected override void OnEnable()
        {
            /// Bind events
            ChatPlexSDK.OnGenericSceneChange += ChatPlexSDK_OnGenericSceneChange;

            /// Create CustomMenuSongs directory if not existing
            if (!Directory.Exists(CUSTOM_RAIN_PATH))
                Directory.CreateDirectory(CUSTOM_RAIN_PATH);

            m_MenuManager = new GameObject("[ChatPlexMod_ChatEmoteRain.MenuManager]")
                .AddComponent<EnhancedImageParticleEmitterManager>();
            m_PlayingManager = new GameObject("[ChatPlexMod_ChatEmoteRain.PlayingManager]")
                .AddComponent<EnhancedImageParticleEmitterManager>();

            GameObject.DontDestroyOnLoad(m_MenuManager.gameObject);
            GameObject.DontDestroyOnLoad(m_PlayingManager.gameObject);

            UpdateTemplateFor(EGenericScene.Menu);
            UpdateTemplateFor(EGenericScene.Playing);

            /// Load SubRain files
            LoadSubRainFiles();

            if (!m_ChatCoreAcquired)
            {
                /// Init chat core
                m_ChatCoreAcquired = true;
                Service.Acquire();

                /// Run all services
                Service.Multiplexer.OnTextMessageReceived += ChatCoreMutiplixer_OnTextMessageReceived;
            }
        }

        /// <summary>
        /// Disable the Module
        /// </summary>
        protected override void OnDisable()
        {
            /// Un-init chat core
            if (m_ChatCoreAcquired)
            {
                /// Unbind services
                Service.Multiplexer.OnTextMessageReceived -= ChatCoreMutiplixer_OnTextMessageReceived;

                /// Stop all chat services
                Service.Release();
                m_ChatCoreAcquired = false;
            }

            if (m_MenuManager    != null) GameObject.DestroyImmediate(m_MenuManager.gameObject);
            if (m_PlayingManager != null) GameObject.DestroyImmediate(m_PlayingManager.gameObject);

            UISystem.DestroyUI(ref m_SettingsLeftView);
            UISystem.DestroyUI(ref m_SettingsMainView);
            UISystem.DestroyUI(ref m_SettingsRightView);

            /// Unload SubRain emotes
            m_SubRainTextures.Clear();

            /// Unbind events
            ChatPlexSDK.OnGenericSceneChange -= ChatPlexSDK_OnGenericSceneChange;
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
        /// On game scene change
        /// </summary>
        /// <param name="p_Scene">New scene</param>
        private void ChatPlexSDK_OnGenericSceneChange(EGenericScene p_Scene)
        {
            if (m_TempDisable)
            {
                SendChatMessage("Emotes rains are now enabled!", null, null);
                m_TempDisable = false;
            }

            if (p_Scene != EGenericScene.Menu)
                m_MenuManager.Clear();

            if (p_Scene != EGenericScene.Playing)
                m_PlayingManager.Clear();

#if DANCEDASH
            var l_Player =
 Component.FindObjectsOfType<GameObject>().FirstOrDefault(x => x.activeSelf && x.transform.parent == null && x.name == "Player");
            if (l_Player)
            {
                m_MenuManager.transform.position = l_Player.transform.position;
                m_PlayingManager.transform.position = l_Player.transform.position;
            }
#endif
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On settings changed
        /// </summary>
        internal void OnSettingsChanged()
        {
            m_MenuManager.Size  = CERConfig.Instance.MenuSize;
            m_MenuManager.Speed = CERConfig.Instance.MenuSpeed;
            m_MenuManager.Delay = CERConfig.Instance.EmoteDelay;
            m_MenuManager.UpdateFromConfig();

            m_PlayingManager.Size  = CERConfig.Instance.SongSize;
            m_PlayingManager.Speed = CERConfig.Instance.SongSpeed;
            m_PlayingManager.Delay = CERConfig.Instance.EmoteDelay;
            m_PlayingManager.UpdateFromConfig();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Update templates from config
        /// </summary>
        /// <param name="p_Scene"></param>
        internal void UpdateTemplateFor(EGenericScene p_Scene)
        {
            if (p_Scene == EGenericScene.Menu)
                m_MenuManager.Configure(POOL_SIZE_PER_SCENE, CERConfig.Instance.MenuEmitters,
                                        CERConfig.Instance.MenuSize, CERConfig.Instance.MenuSpeed,
                                        CERConfig.Instance.EmoteDelay);
            else if (p_Scene == EGenericScene.Playing)
                m_PlayingManager.Configure(POOL_SIZE_PER_SCENE, CERConfig.Instance.SongEmitters,
                                           CERConfig.Instance.SongSize, CERConfig.Instance.SongSpeed,
                                           CERConfig.Instance.EmoteDelay);
        }

        internal void SetTemplatesPreview(EGenericScene p_Scene, bool p_Enabled, EmitterConfig p_Focus)
        {
            if (p_Scene      == EGenericScene.Menu) m_MenuManager.SetPreview(p_Enabled, p_Focus);
            else if (p_Scene == EGenericScene.Playing) m_PlayingManager.SetPreview(p_Enabled, p_Focus);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Load SubRain emotes
        /// </summary>
        internal void LoadSubRainFiles()
        {
            m_SubRainTextures.Clear();

            string[] l_Files = Directory.GetFiles(CUSTOM_RAIN_PATH, "*.png")
                .Union(Directory.GetFiles(CUSTOM_RAIN_PATH, "*.gif"))
                .Union(Directory.GetFiles(CUSTOM_RAIN_PATH, "*.apng")).ToArray();

            foreach (string l_CurrentFile in l_Files)
            {
                string l_EmoteName = Path.GetFileNameWithoutExtension(l_CurrentFile);
                l_EmoteName = "$CPM$CER$SR$_" + l_EmoteName.Substring(l_EmoteName.LastIndexOf('\\') + 1);

                EnhancedImage.FromFile(l_CurrentFile, l_EmoteName, p_Result =>
                {
                    if (p_Result != null)
                    {
                        lock (m_SubRainTextures)
                            m_SubRainTextures.Add(p_Result);
                    }
                });
            }
        }

        /// <summary>
        /// Start a SubRain
        /// </summary>
        public void StartSubRain()
        {
            if (!CERConfig.Instance.SubRain)
                return;

            if ((ChatPlexSDK.ActiveGenericScene == EGenericScene.Menu    && CERConfig.Instance.EnableMenu)
             || (ChatPlexSDK.ActiveGenericScene == EGenericScene.Playing && CERConfig.Instance.EnableSong))
            {
                uint l_EmitCount = (uint)CERConfig.Instance.SubRainEmoteCount;
                lock (m_SubRainTextures)
                {
                    for (int l_I = 0; l_I < m_SubRainTextures.Count; ++l_I)
                    {
                        EnhancedImage l_Emote = m_SubRainTextures[l_I];
                        MTMainThreadInvoker.Enqueue(() => EmitEnhancedImage(l_Emote, l_EmitCount));
                    }
                }
            }
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On text message received
        /// </summary>
        /// <param name="p_ChatService">Chat service</param>
        /// <param name="p_Message">ID of the message</param>
        private void ChatCoreMutiplixer_OnTextMessageReceived(IChatService p_Service, IChatMessage p_Message)
        {
            if (p_Message.Channel.IsTemp)
                return;

            if (!string.IsNullOrEmpty(p_Message.Message) && p_Message.Message.Length > 2 && p_Message.Message[0] == '!')
            {
                string l_LMessage = p_Message.Message.ToLower();
                if (l_LMessage.StartsWith("!er toggle"))
                {
                    if (HasPower(p_Message.Sender))
                    {
                        m_TempDisable = !m_TempDisable;

                        if (m_TempDisable)
                            SendChatMessage(
                                $"@{p_Message.Sender.UserName} emotes rains are disabled until next scene change!",
                                p_Service, p_Message);
                        else
                            SendChatMessage($"@{p_Message.Sender.UserName} emotes rains are now enabled!", p_Service,
                                            p_Message);
                    }
                    else
                        SendChatMessage($"@{p_Message.Sender.UserName} You have no power here!", p_Service, p_Message);
                }
                else if (l_LMessage.StartsWith("!er rain "))
                {
                    if (HasPower(p_Message.Sender))
                    {
                        l_LMessage = l_LMessage.Substring("!er rain ".Length);
                        string[] l_Parts = l_LMessage.Split(' ');

                        if (p_Message.Emotes == null || p_Message.Emotes.Length == 0 || l_Parts.Length < 2 ||
                            !uint.TryParse(l_Parts[0], out uint l_Count))
                        {
                            SendChatMessage(
                                $"@{p_Message.Sender.UserName} bad syntax, the command is \"!er rain #COUNT #EMOTES \"!",
                                p_Service, p_Message);
                            return;
                        }

                        for (int l_EmoteI = 0; l_EmoteI < p_Message.Emotes.Length; ++l_EmoteI)
                            EnqueueEmote(p_Message.Emotes[l_EmoteI], l_Count);

                        SendChatMessage($"@{p_Message.Sender.UserName} Let em' rain!", p_Service, p_Message);
                    }
                    else
                        SendChatMessage($"@{p_Message.Sender.UserName} You have no power here!", p_Service, p_Message);
                }
                else if (l_LMessage.StartsWith("!er clear"))
                {
                    if (HasPower(p_Message.Sender))
                    {
                        MTMainThreadInvoker.Enqueue(() =>
                        {
                            if (ChatPlexSDK.ActiveGenericScene == EGenericScene.Menu)
                                m_MenuManager.Clear();
                            else if (ChatPlexSDK.ActiveGenericScene == EGenericScene.Playing)
                                m_PlayingManager.Clear();
                        });
                    }
                    else
                        SendChatMessage($"@{p_Message.Sender.UserName} You have no power here!", p_Service, p_Message);
                }
            }

            if (m_TempDisable)
                return;

            if (p_Message.IsSystemMessage && CERConfig.Instance.SubRain &&
                (p_Message.Message.StartsWith("⭐") || p_Message.Message.StartsWith("👑")))
                StartSubRain();

            IChatEmote[] l_Emotes = p_Message.Emotes;
            if (l_Emotes != null && l_Emotes.Length > 0)
            {
                var l_EmotesToRain =
                (
                    from iChatEmote in l_Emotes
                    group iChatEmote by iChatEmote.Id
                    into emoteGrouping
                    select new
                    {
                        emote = emoteGrouping.First(),
                        count = (byte)emoteGrouping.Count()
                    }
                ).ToArray();

                for (int l_I = 0; l_I < l_EmotesToRain.Length; ++l_I)
                    EnqueueEmote(l_EmotesToRain[l_I].emote, l_EmotesToRain[l_I].count);
            }
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Enqueue a emote for display
        /// </summary>
        /// <param name="p_Emote">Emote to enqueue</param>
        /// <param name="p_Count">Display count</param>
        /// <returns></returns>
        private void EnqueueEmote(IChatEmote p_Emote, uint p_Count)
        {
            if ((ChatPlexSDK.ActiveGenericScene == EGenericScene.Menu    && CERConfig.Instance.EnableMenu)
             || (ChatPlexSDK.ActiveGenericScene == EGenericScene.Playing && CERConfig.Instance.EnableSong))
            {
                if (!ChatImageProvider.CachedImageInfo.TryGetValue(p_Emote.Id, out EnhancedImage l_EnhancedImageInfo))
                {
                    ChatImageProvider.TryCacheSingleImage(EChatResourceCategory.Emote, p_Emote.Id, p_Emote.Uri,
                                                          p_Emote.Animation,
                                                          l_Info =>
                                                          {
                                                              MTMainThreadInvoker.Enqueue(() => EmitEnhancedImage(
                                                                  l_Info, p_Count));
                                                          });
                }
                else
                    MTMainThreadInvoker.Enqueue(() => EmitEnhancedImage(l_EnhancedImageInfo, p_Count));
            }
        }

        /// <summary>
        /// Start particle system or update existing one for an Emote
        /// </summary>
        /// <param name="p_EmoteID">ID of the emote</param>
        /// <param name="p_Count">Display count</param>
        /// <returns></returns>
        public void EmitEnhancedImage(EnhancedImage p_EnhancedImage, uint p_Count)
        {
            if (p_EnhancedImage == null)
                return;

            if (ChatPlexSDK.ActiveGenericScene == EGenericScene.Menu)
                m_MenuManager.Emit(p_EnhancedImage, p_Count);
            else if (ChatPlexSDK.ActiveGenericScene == EGenericScene.Playing)
                m_PlayingManager.Emit(p_EnhancedImage, p_Count);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Send message to chat
        /// </summary>
        /// <param name="p_Message">Messages to send</param>
        /// <param name="p_Service">Source channel</param>
        /// <param name="p_SourceMessage">Context message</param>
        internal void SendChatMessage(string p_Message, IChatService p_Service, IChatMessage p_SourceMessage)
        {
            if (p_Service == null && p_SourceMessage == null)
                Service.BroadcastMessage("! " + p_Message);
            else
                p_Service.SendTextMessage(p_SourceMessage.Channel, "! " + p_Message);
        }

        /// <summary>
        /// Has privileges
        /// </summary>
        /// <param name="p_User">Source user</param>
        /// <returns></returns>
        private bool HasPower(IChatUser p_User)
        {
            if (CERConfig.Instance.ChatCommands.UserPower)
                return true;

            return p_User.IsBroadcaster
                || (CERConfig.Instance.ChatCommands.ModeratorPower  && p_User.IsModerator)
                || (CERConfig.Instance.ChatCommands.VIPPower        && p_User.IsVip)
                || (CERConfig.Instance.ChatCommands.SubscriberPower && p_User.IsSubscriber);
        }
    }
}
