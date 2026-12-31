using System;
using System.Collections;
using System.Collections.Generic;
using BeatSaberPlus_ChatIntegrations.BeatSaber.Enums;
using BeatSaberPlus_ChatRequest;
using BeatSaberPlus_ChatRequest.Models;
using ChatPlexMod_ChatIntegrations;
using ChatPlexMod_ChatIntegrations.Events;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using CP_SDK.Chat;
using CP_SDK.Chat.Interfaces;
using CP_SDK.XUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeatSaberPlus_ChatIntegrations.BeatSaber.Actions
{
    public class ChatRequest_AddToQueue
        : IAction<ChatRequest_AddToQueue, Models.Actions.ChatRequest_AddToQueue>
    {
        private XUIDropdown      m_ValueSource;
        private XUIText          m_BSRKey;
        private XUITextInput     m_TitlePrefix;
        private XUIToggle        m_AsModerator;
        private XUIToggle        m_AddToTop;
        private XUIToggle        m_SendMessage;
        private XUIPrimaryButton m_SetFromGameButton;
        public  XUIPrimaryButton m_SetFromChatButton;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Add a song to Chat Request queue";


        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform parent)
        {
            var l_Choices = new List<string>(ValueSource.S);
            if (Event.GetType() != typeof(ChatCommand)
             && Event.GetType() != typeof(ChatPointsReward))
                l_Choices.Remove(ValueSource.ToStr(ValueSource.E.Event));

            l_Choices.Remove(ValueSource.ToStr(ValueSource.E.Config));
            l_Choices.Remove(ValueSource.ToStr(ValueSource.E.Random));

            XUIElements = new[]
            {
                Templates.SettingsHGroup("Value source",
                                         XUIDropdown.Make()
                                             .SetOptions(l_Choices).SetValue(ValueSource.ToStr(Model.ValueSource))
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_ValueSource)
                ),
                Templates.SettingsVGroup("BSR Key",
                                         XUIText.Make(Model.BaseValue)
                                             .SetAlign(TextAlignmentOptions.Center)
                                             .SetWrapping(true)
                                             .Bind(ref m_BSRKey),
                                         XUIHLayout.Make(
                                                 XUIPrimaryButton.Make("Set from game", OnSetFromGameButton)
                                                     .Bind(ref m_SetFromGameButton),
                                                 XUIPrimaryButton.Make("Set from chat", OnSetFromChatButton)
                                                     .Bind(ref m_SetFromChatButton)
                                             )
                                             .SetPadding(0)
                                             .OnReady(x => x.CSizeFitter.enabled = false)
                                             .ForEachDirect<XUIPrimaryButton>(y =>
                                             {
                                                 y.OnReady(x => x.CSizeFitter
                                                                   .horizontalFit =
                                                               ContentSizeFitter.FitMode
                                                                   .Unconstrained);
                                             })
                ),
                Templates.SettingsHGroup("Options",
                                         XUIVLayout.Make(
                                                 XUIText.Make("Title Prefix"),
                                                 XUIText.Make("As moderator?"),
                                                 XUIText.Make("Add to top?"),
                                                 XUIText.Make("Send chat message?")
                                             )
                                             .SetSpacing(1)
                                             .SetPadding(0)
                                             .OnReady(x => x.HOrVLayoutGroup.childForceExpandWidth = true)
                                             .ForEachDirect<XUIText>(x => x.SetAlign(TextAlignmentOptions.CaplineLeft)),
                                         XUIVLayout.Make(
                                                 XUITextInput.Make(string.Empty)
                                                     .SetValue(Model.TitlePrefix)
                                                     .Bind(ref m_TitlePrefix),
                                                 XUIToggle.Make()
                                                     .SetValue(Model.AsModerator)
                                                     .OnValueChanged(_ => OnSettingChanged())
                                                     .Bind(ref m_AsModerator),
                                                 XUIToggle.Make()
                                                     .SetValue(Model.AddToTop).OnValueChanged(_ => OnSettingChanged())
                                                     .Bind(ref m_AddToTop),
                                                 XUIToggle.Make()
                                                     .SetValue(Model.SendChatMessage)
                                                     .OnValueChanged(_ => OnSettingChanged())
                                                     .Bind(ref m_SendMessage)
                                             )
                                             .SetSpacing(1)
                                             .SetPadding(0)
                                             .OnReady(x => x.VLayoutGroup.childAlignment = TextAnchor.MiddleLeft)
                )
            };

            BuildUIAuto(parent);

            OnSettingChanged();

            if (!ModulePresence.ChatRequest)
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, ChatRequest module is missing or disabled!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.ValueSource     = ValueSource.ToEnum(m_ValueSource.Element.GetValue());
            Model.BaseValue       = m_BSRKey.Element.GetText();
            Model.TitlePrefix     = m_TitlePrefix.Element.GetValue();
            Model.AsModerator     = m_AsModerator.Element.GetValue();
            Model.AddToTop        = m_AddToTop.Element.GetValue();
            Model.SendChatMessage = m_SendMessage.Element.GetValue();

            m_BSRKey.SetActive(Model.ValueSource                  == ValueSource.E.User);
            m_SetFromGameButton.SetInteractable(Model.ValueSource == ValueSource.E.User);
            m_SetFromChatButton.SetInteractable(Model.ValueSource == ValueSource.E.User);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSetFromGameButton()
        {
            View.ShowKeyboardModal(Model.BaseValue, p_Result =>
            {
                Model.BaseValue = p_Result;

                m_BSRKey.SetText(Model.BaseValue);
                OnSettingChanged();
            });
        }

        private void OnSetFromChatButton()
        {
            ChatIntegrations.Instance.OnBroadcasterChatMessage += Instance_OnBroadcasterChatMessage;

            string l_Message = "Please input a message in chat with your streaming account.";
            View.ShowLoadingModal(l_Message, true,
                                  () =>
                                  {
                                      ChatIntegrations.Instance.OnBroadcasterChatMessage -=
                                          Instance_OnBroadcasterChatMessage;
                                  });
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void Instance_OnBroadcasterChatMessage(IChatMessage message)
        {
            Model.BaseValue                                    =  message.Message;
            ChatIntegrations.Instance.OnBroadcasterChatMessage -= Instance_OnBroadcasterChatMessage;

            View.CloseLoadingModal();

            m_BSRKey.SetText(Model.BaseValue);
            OnSettingChanged();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext context)
        {
            if (!ModulePresence.ChatRequest)
            {
                context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, ChatRequest module is missing or disabled!");
                yield break;
            }

            string l_BSRKey = Model.BaseValue;
            if (Model.ValueSource == ValueSource.E.Event &&
                (context.Message != null || context.PointsEvent != null)) /// Event user input
            {
                string   l_Src   = (context.Message?.Message ?? context.PointsEvent?.UserInput) ?? "";
                string[] l_Parts = l_Src.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (l_Parts.Length >= 1)
                    l_BSRKey = l_Parts[0];
                else
                {
                    context.HasActionFailed = true;
                    if (Model.SendChatMessage && context.ChatService != null && context.Channel != null &&
                        context.User                                 != null)
                        context.ChatService.SendTextMessage(context.Channel,
                                                            $"! @{context.User.DisplayName} the syntax is: #BSRKey");

                    yield break;
                }
            }

            AddToQueueResult l_Result = null;
            ChatRequest.Instance.AddToQueueFromBSRKey(
                l_BSRKey,
                context.User,
                "$ChatIntegrations",
                Model.TitlePrefix,
                Model.AsModerator,
                Model.AddToTop,
                x => l_Result = x
            );

            while (l_Result == null)
                yield return null;

            if (l_Result.Result == EAddToQueueResult.OK)
            {
                if (Model.SendChatMessage && context.ChatService != null && context.Channel != null &&
                    context.User                                 != null)
                    context.ChatService.SendTextMessage(context.Channel,
                                                        $"! @{context.User.DisplayName} Added to queue!");
            }
            else
            {
                context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    $"ChatIntegrations: Action ChatRequest.AddToQueue failed: {l_Result.Result}!");

                if (Model.SendChatMessage && context.ChatService != null && context.Channel != null &&
                    context.User                                 != null)
                    context.ChatService.SendTextMessage(context.Channel,
                                                        $"! @{context.User.DisplayName} Error: {l_Result.GetFormattedError()}");

                yield break;
            }

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class ChatRequest_ToggleQueue
        : IAction<ChatRequest_ToggleQueue, Models.Actions.ChatRequest_ToggleQueue>
    {
        private XUIDropdown m_ChangeType;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Open or close ChatRequest queue";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Change type",
                                         XUIDropdown.Make()
                                             .SetOptions(EChatRequestQueueToggle.S)
                                             .SetValue(EChatRequestQueueToggle.ToStr(Model.ChangeType))
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_ChangeType)
                )
            };

            BuildUIAuto(parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
            => Model.ChangeType = EChatRequestQueueToggle.ToEnum(m_ChangeType.Element.GetValue());

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext context)
        {
            if (!ModulePresence.ChatRequest)
            {
                context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, ChatRequest module is missing or disabled!");
                yield break;
            }

            ChatRequest l_Instance = ChatRequest.Instance;
            switch (Model.ChangeType)
            {
                case EChatRequestQueueToggle.E.Toggle:
                    l_Instance.ToggleQueueStatus();
                    break;
                case EChatRequestQueueToggle.E.Open:
                    if (!l_Instance.QueueOpen)
                        l_Instance.ToggleQueueStatus();
                    break;
                case EChatRequestQueueToggle.E.Close:
                    if (l_Instance.QueueOpen)
                        l_Instance.ToggleQueueStatus();
                    break;
            }

            yield return null;
        }
    }
}
