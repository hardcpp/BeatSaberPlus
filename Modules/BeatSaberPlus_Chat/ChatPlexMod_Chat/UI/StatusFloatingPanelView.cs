using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using CP_SDK.Chat;
using CP_SDK.Chat.Interfaces;
using CP_SDK.UI;
using CP_SDK.Unity;
using CP_SDK.XUI;
using UnityEngine;
using Resources = CP_SDK.Misc.Resources;

namespace ChatPlexMod_Chat.UI
{
    /// <summary>
    /// Status floating panel view
    /// </summary>
    internal sealed class StatusFloatingPanelView : ViewController<StatusFloatingPanelView>
    {
        public static Vector2 SIZE = new Vector2(25, 8);

        private readonly ConcurrentDictionary<string, (bool, int)> m_ChannelsLiveStatuses =
            new ConcurrentDictionary<string, (bool, int)>();

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private XUIText m_Text;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On view creation
        /// </summary>
        protected override void OnViewCreation()
        {
            var l_Assembly = Assembly.GetExecutingAssembly();
            Sprite l_ViewerIconSprite =
                SpriteU.CreateFromRaw(Resources.FromRelPath(l_Assembly, "ChatPlexMod_Chat.Resources.ViewerIcon.png"));

            XUIHLayout.Make(
                    XUIImage.Make(l_ViewerIconSprite)
                        .SetWidth(8f).SetHeight(8f),
                    XUIText.Make("Offline")
                        .SetFontSize(5f)
                        .Bind(ref m_Text)
                )
                .SetPadding(0).SetSpacing(0)
                .OnReady(x =>
                {
                    x.CSizeFitter.enabled         = false;
                    x.HLayoutGroup.childAlignment = TextAnchor.MiddleLeft;
                })
                .BuildUI(transform);

            Service.Acquire();
            Service.Multiplexer.OnLiveStatusUpdated += Mutiplixer_OnLiveStatusUpdated;
        }

        /// <summary>
        /// On view activation
        /// </summary>
        protected override void OnViewActivation()
        {
            m_ChannelsLiveStatuses.Clear();
            UpdateViewerCount(false, 0);
        }

        /// <summary>
        /// On view destruction
        /// </summary>
        protected override void OnViewDestruction()
        {
            if (Service.Multiplexer != null)
                Service.Multiplexer.OnLiveStatusUpdated -= Mutiplixer_OnLiveStatusUpdated;
            Service.Release();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On room video playback updated
        /// </summary>
        /// <param name="p_ChatService">Chat service</param>
        /// <param name="p_Channel">Channel instance</param>
        /// <param name="p_StreamUP">Is the stream up</param>
        /// <param name="p_ViewerCount">Viewer count</param>
        private void Mutiplixer_OnLiveStatusUpdated(
            IChatService p_ChatService,
            IChatChannel p_Channel,
            bool         p_StreamUP,
            int          p_ViewerCount)
        {
            string l_Key = "[" + p_ChatService.DisplayName + "]_" + p_Channel.Name.ToLower();

            if (!m_ChannelsLiveStatuses.ContainsKey(l_Key))
                m_ChannelsLiveStatuses.TryAdd(l_Key, (p_StreamUP, p_ViewerCount));
            else
                m_ChannelsLiveStatuses[l_Key] = (p_StreamUP, p_ViewerCount);

            bool l_ShowUp     = false;
            int  l_SumViewers = 0;

            foreach (KeyValuePair<string, (bool, int)> l_KVP in m_ChannelsLiveStatuses)
            {
                if (!l_KVP.Value.Item1)
                    continue;

                l_ShowUp     =  true;
                l_SumViewers += l_KVP.Value.Item2;
            }

            MTMainThreadInvoker.Enqueue(() => UpdateViewerCount(l_ShowUp, l_SumViewers));
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Update viewer count
        /// </summary>
        /// <param name="p_IsUp">Is up?</param>
        /// <param name="p_Viewers">Viewers count</param>
        private void UpdateViewerCount(bool p_IsUp, int p_Viewers)
        {
            if (p_IsUp) m_Text.SetText(p_Viewers.ToString());
            else m_Text.SetText("<color=red>Offline");
        }
    }
}
