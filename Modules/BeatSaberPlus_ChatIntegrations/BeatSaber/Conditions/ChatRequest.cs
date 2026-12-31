using BeatSaberPlus_ChatIntegrations.BeatSaber.Enums;
using BeatSaberPlus_ChatRequest;
using ChatPlexMod_ChatIntegrations.Enums;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using CP_SDK.Chat;
using CP_SDK.UI;
using CP_SDK.XUI;
using UnityEngine;

namespace BeatSaberPlus_ChatIntegrations.BeatSaber.Conditions
{
    public class ChatRequest_QueueDuration
        : ICondition<ChatRequest_QueueDuration, Models.Conditions.ChatRequest_QueueDuration>
    {
        private XUIDropdown m_Comparison;
        private XUISlider   m_Duration;
        private XUIToggle   m_SendMessageOnFail;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Add conditions on chat request queue duration!";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Comparison",
                                         XUIDropdown.Make()
                                             .SetOptions(Comparison.S).SetValue(Comparison.ToStr(Model.Comparison))
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_Comparison)
                ),
                Templates.SettingsHGroup("Duration",
                                         XUISlider.Make()
                                             .SetMinValue(1.0f).SetMaxValue(10800.0f).SetIncrements(1.0f)
                                             .SetInteger(true).SetFormatter(ValueFormatters.TimeShortBaseSeconds)
                                             .SetValue(Model.Duration).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Duration)
                ),
                Templates.SettingsHGroup("Send chat message on fail",
                                         XUIToggle.Make()
                                             .SetValue(Model.SendChatMessageOnFail)
                                             .OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_SendMessageOnFail)
                )
            };

            BuildUIAuto(p_Parent);

            if (!ModulePresence.ChatRequest)
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Condition failed, ChatRequest module is missing or disabled!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.Comparison            = Comparison.ToEnum(m_Comparison.Element.GetValue());
            Model.Duration              = (uint)m_Duration.Element.GetValue();
            Model.SendChatMessageOnFail = m_SendMessageOnFail.Element.GetValue();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override bool Eval(EventContext p_Context)
        {
            if (!ModulePresence.ChatRequest)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Condition failed, ChatRequest module is missing or disabled!");
                return false;
            }

            ChatRequest l_ChatRequest = ChatRequest.Instance;
            if (l_ChatRequest == null || !l_ChatRequest.IsEnabled)
            {
                if (Model.SendChatMessageOnFail && p_Context.ChatService != null && p_Context.Channel != null &&
                    p_Context.User                                       != null)
                    p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                          $"! @{p_Context.User.DisplayName} chat request is not enabled");

                return false;
            }

            if (Comparison.Evaluate(Model.Comparison, l_ChatRequest.QueueDuration, (int)Model.Duration))
                return true;

            if (Model.SendChatMessageOnFail && p_Context.ChatService != null && p_Context.Channel != null &&
                p_Context.User                                       != null)
            {
                if (Model.Comparison <= Comparison.E.Equal)
                    p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                          $"! @{p_Context.User.DisplayName} queue is too short");
                else
                    p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                          $"! @{p_Context.User.DisplayName} queue is too long");
            }

            return false;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class ChatRequest_QueueSize
        : ICondition<ChatRequest_QueueSize, Models.Conditions.ChatRequest_QueueSize>
    {
        private XUIDropdown m_Comparison;
        private XUISlider   m_Count;
        private XUIToggle   m_SendMessageOnFail;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Add conditions on chat request queue size!";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Comparison",
                                         XUIDropdown.Make()
                                             .SetOptions(Comparison.S).SetValue(Comparison.ToStr(Model.Comparison))
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_Comparison)
                ),
                Templates.SettingsHGroup("Count",
                                         XUISlider.Make()
                                             .SetMinValue(1.0f).SetMaxValue(200.0f).SetIncrements(1.0f).SetInteger(true)
                                             .SetFormatter(ValueFormatters.TimeShortBaseSeconds)
                                             .SetValue(Model.Count).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Count)
                ),
                Templates.SettingsHGroup("Send chat message on fail",
                                         XUIToggle.Make()
                                             .SetValue(Model.SendChatMessageOnFail)
                                             .OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_SendMessageOnFail)
                )
            };

            BuildUIAuto(p_Parent);

            if (!ModulePresence.ChatRequest)
                Service.Multiplexer?.InternalBroadcastSystemMessage("ChatIntegrations: ChatRequest module is missing!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////
        private void OnSettingChanged()
        {
            Model.Comparison            = Comparison.ToEnum(m_Comparison.Element.GetValue());
            Model.Count                 = (uint)m_Count.Element.GetValue();
            Model.SendChatMessageOnFail = m_SendMessageOnFail.Element.GetValue();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override bool Eval(EventContext p_Context)
        {
            if (!ModulePresence.ChatRequest)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Condition failed, ChatRequest module is missing or disabled!");
                return false;
            }

            ChatRequest l_ChatRequest = ChatRequest.Instance;
            if (l_ChatRequest == null || !l_ChatRequest.IsEnabled)
            {
                if (Model.SendChatMessageOnFail && p_Context.ChatService != null && p_Context.Channel != null &&
                    p_Context.User                                       != null)
                    p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                          $"! @{p_Context.User.DisplayName} chat request is not enabled");

                return false;
            }

            if (Comparison.Evaluate(Model.Comparison, l_ChatRequest.SongQueueCount, (int)Model.Count))
                return true;

            if (Model.SendChatMessageOnFail && p_Context.ChatService != null && p_Context.Channel != null &&
                p_Context.User                                       != null)
            {
                if (Model.Comparison <= Comparison.E.Equal)
                    p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                          $"! @{p_Context.User.DisplayName} queue is too small");
                else
                    p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                          $"! @{p_Context.User.DisplayName} queue is too big");
            }

            return false;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class ChatRequest_QueueStatus
        : ICondition<ChatRequest_QueueStatus, Models.Conditions.ChatRequest_QueueStatus>
    {
        private XUIDropdown m_Status;
        private XUIToggle   m_SendMessageOnFail;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Add conditions on chat request queue!";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Status",
                                         XUIDropdown.Make()
                                             .SetOptions(QueueStatus.S).SetValue(QueueStatus.ToStr(Model.Status))
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_Status)
                ),
                Templates.SettingsHGroup("Send chat message on fail",
                                         XUIToggle.Make()
                                             .SetValue(Model.SendChatMessageOnFail)
                                             .OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_SendMessageOnFail)
                )
            };

            BuildUIAuto(p_Parent);

            if (!ModulePresence.ChatRequest)
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Condition failed, ChatRequest module is missing or disabled!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.Status                = QueueStatus.ToEnum(m_Status.Element.GetValue());
            Model.SendChatMessageOnFail = m_SendMessageOnFail.Element.GetValue();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override bool Eval(EventContext p_Context)
        {
            if (!ModulePresence.ChatRequest)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Condition failed, ChatRequest module is missing or disabled!");
                return false;
            }

            ChatRequest l_ChatRequest = ChatRequest.Instance;
            if (l_ChatRequest == null || !l_ChatRequest.IsEnabled)
            {
                if (Model.SendChatMessageOnFail && p_Context.ChatService != null && p_Context.Channel != null &&
                    p_Context.User                                       != null)
                    p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                          $"! @{p_Context.User.DisplayName} chat request is not enabled");

                return false;
            }

            if (Model.Status == QueueStatus.E.Open && !l_ChatRequest.QueueOpen)
            {
                if (Model.SendChatMessageOnFail && p_Context.ChatService != null && p_Context.Channel != null &&
                    p_Context.User                                       != null)
                    p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                          $"! @{p_Context.User.DisplayName} queue is closed");

                return false;
            }

            if (Model.Status == QueueStatus.E.Closed && l_ChatRequest.QueueOpen)
            {
                if (Model.SendChatMessageOnFail && p_Context.ChatService != null && p_Context.Channel != null &&
                    p_Context.User                                       != null)
                    p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                          $"! @{p_Context.User.DisplayName} queue is open");

                return false;
            }

            return true;
        }
    }
}
