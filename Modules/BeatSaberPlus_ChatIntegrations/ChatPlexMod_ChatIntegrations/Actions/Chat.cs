using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ChatPlexMod_Chat;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using CP_SDK.Chat;
using CP_SDK.Chat.Interfaces;
using CP_SDK.Chat.Models.Twitch;
using CP_SDK.XUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Toggle = ChatPlexMod_ChatIntegrations.Enums.Toggle;

namespace ChatPlexMod_ChatIntegrations.Actions
{
    internal class ChatRegistration
    {
        internal static void Register()
        {
            ChatIntegrations.RegisterActionType("Chat_SendMessage",      () => new Chat_SendMessage());
            ChatIntegrations.RegisterActionType("Chat_InternalMessage",  () => new Chat_InternalMessage());
            ChatIntegrations.RegisterActionType("Chat_ToggleEmoteOnly",  () => new Chat_ToggleEmoteOnly());
            ChatIntegrations.RegisterActionType("Chat_ToggleVisibility", () => new Chat_ToggleVisibility());
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Chat_SendMessage
        : IAction<Chat_SendMessage, Models.Actions.Chat_SendMessage>
    {
        private XUIText   m_Message;
        private XUIToggle m_AddTTSPrefix;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Send a message in the chat";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Message",
                                         XUIText.Make(Model.BaseValue)
                                             .SetAlign(TextAlignmentOptions.Center)
                                             .SetWrapping(true)
                                             .Bind(ref m_Message)
                ),
                Templates.SettingsHGroup("Add TTS prefix",
                                         XUIToggle.Make()
                                             .SetValue(Model.AddTTSPefix).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_AddTTSPrefix)
                ),
                XUIHLayout.Make(
                        XUIPrimaryButton.Make("Set from game", OnSetFromGameButton),
                        XUIPrimaryButton.Make("Set from chat", OnSetFromChatButton)
                    )
                    .SetPadding(0)
                    .OnReady(x => x.CSizeFitter.enabled = false)
                    .ForEachDirect<XUIPrimaryButton>(y =>
                    {
                        y.OnReady(x => x.CSizeFitter.horizontalFit =
                                      ContentSizeFitter.FitMode.Unconstrained);
                    })
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
            => Model.AddTTSPefix = m_AddTTSPrefix.Element.GetValue();

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSetFromGameButton()
        {
            (EValueType, string)[] l_Variables = Event.ProvidedValues
                .Where(x => x.Item1 == EValueType.String || x.Item1 == EValueType.Integer ||
                            x.Item1 == EValueType.Floating).ToArray();
            var l_Keys = new List<(string, System.Action, string)>();

            foreach ((EValueType, string) l_Var in l_Variables)
                l_Keys.Add(("$" + l_Var.Item2, () => View.KeyboardModal_Append("$" + l_Var.Item2), null));

            View.ShowKeyboardModal(Model.BaseValue, p_Result =>
            {
                Model.BaseValue = p_Result;
                m_Message.SetText(Model.BaseValue);
            }, null, l_Keys);
        }

        private void OnSetFromChatButton()
        {
            ChatIntegrations.Instance.OnBroadcasterChatMessage += Instance_OnBroadcasterChatMessage;

            (EValueType, string)[] l_Variables = Event.ProvidedValues
                .Where(x => x.Item1 == EValueType.String || x.Item1 == EValueType.Integer ||
                            x.Item1 == EValueType.Floating).ToArray();
            string l_Message = "Please input a message in chat with your streaming account.\nProvided values:\n";
            l_Message += string.Join(", ", l_Variables.Select(x => "$" + x.Item2).ToArray());

            View.ShowLoadingModal(l_Message, true,
                                  () =>
                                  {
                                      ChatIntegrations.Instance.OnBroadcasterChatMessage -=
                                          Instance_OnBroadcasterChatMessage;
                                  });
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void Instance_OnBroadcasterChatMessage(IChatMessage p_Message)
        {
            Model.BaseValue                                    =  p_Message.Message;
            ChatIntegrations.Instance.OnBroadcasterChatMessage -= Instance_OnBroadcasterChatMessage;

            View.CloseLoadingModal();

            m_Message.SetText(Model.BaseValue);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            string l_Message = (Model.AddTTSPefix ? "! " : "") + Model.BaseValue;
            List<(EValueType, string)> l_Variables =
                p_Context.GetValues(EValueType.String, EValueType.Integer, EValueType.Floating);

            foreach ((EValueType, string) l_Var in l_Variables)
            {
                string l_Key          = "$" + l_Var.Item2;
                string l_ReplaceValue = l_Var.Item1 == EValueType.String ? "" : "0";

                if (l_Var.Item1 == EValueType.Integer && p_Context.GetIntegerValue(l_Var.Item2, out long? l_IntegerVal))
                    l_ReplaceValue = l_IntegerVal.Value.ToString();
                else if (l_Var.Item1 == EValueType.Floating &&
                         p_Context.GetFloatingValue(l_Var.Item2, out float? l_FloatVal))
                    l_ReplaceValue = l_FloatVal.Value.ToString();
                else if (l_Var.Item1 == EValueType.String &&
                         p_Context.GetStringValue(l_Var.Item2, out string l_StringVal))
                    l_ReplaceValue = l_StringVal;

                l_Message = l_Message.Replace(l_Key, l_ReplaceValue);
            }

            if (p_Context.ChatService != null && p_Context.Channel != null)
                p_Context.ChatService.SendTextMessage(p_Context.Channel, l_Message);
            else
                Service.BroadcastMessage(l_Message);

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Chat_InternalMessage
        : IAction<Chat_InternalMessage, Action>
    {
        private XUIText m_Message;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Display a internal message in the chat";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Message",
                                         XUIText.Make(Model.BaseValue)
                                             .SetAlign(TextAlignmentOptions.Center)
                                             .SetWrapping(true)
                                             .Bind(ref m_Message)
                ),
                XUIHLayout.Make(
                        XUIPrimaryButton.Make("Set from game", OnSetFromGameButton),
                        XUIPrimaryButton.Make("Set from chat", OnSetFromChatButton)
                    )
                    .SetPadding(0)
                    .OnReady(x => x.CSizeFitter.enabled = false)
                    .ForEachDirect<XUIPrimaryButton>(y =>
                    {
                        y.OnReady(x => x.CSizeFitter.horizontalFit =
                                      ContentSizeFitter.FitMode.Unconstrained);
                    })
            };

            BuildUIAuto(parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSetFromGameButton()
        {
            (EValueType, string)[] l_Variables = Event.ProvidedValues
                .Where(x => x.Item1 == EValueType.String || x.Item1 == EValueType.Integer ||
                            x.Item1 == EValueType.Floating).ToArray();
            var l_Keys = new List<(string, System.Action, string)>();

            foreach ((EValueType, string) l_Var in l_Variables)
                l_Keys.Add(("$" + l_Var.Item2, () => View.KeyboardModal_Append("$" + l_Var.Item2), null));

            View.ShowKeyboardModal(Model.BaseValue, result =>
            {
                Model.BaseValue = result;
                m_Message.SetText(Model.BaseValue);
            }, null, l_Keys);
        }

        private void OnSetFromChatButton()
        {
            ChatIntegrations.Instance.OnBroadcasterChatMessage += Instance_OnBroadcasterChatMessage;

            (EValueType, string)[] l_Variables = Event.ProvidedValues
                .Where(x => x.Item1 == EValueType.String || x.Item1 == EValueType.Integer ||
                            x.Item1 == EValueType.Floating).ToArray();
            string l_Message = "Please input a message in chat with your streaming account.\nProvided values:\n";
            l_Message += string.Join(", ", l_Variables.Select(x => "$" + x.Item2).ToArray());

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

            m_Message.SetText(Model.BaseValue);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext context)
        {
            string l_Message = Model.BaseValue;
            List<(EValueType, string)> l_Variables =
                context.GetValues(EValueType.String, EValueType.Integer, EValueType.Floating);

            foreach ((EValueType, string) l_Var in l_Variables)
            {
                string l_Key          = "$" + l_Var.Item2;
                string l_ReplaceValue = l_Var.Item1 == EValueType.String ? "" : "0";

                if (l_Var.Item1 == EValueType.Integer && context.GetIntegerValue(l_Var.Item2, out long? l_IntegerVal))
                    l_ReplaceValue = l_IntegerVal.Value.ToString();
                else if (l_Var.Item1 == EValueType.Floating &&
                         context.GetFloatingValue(l_Var.Item2, out float? l_FloatVal))
                    l_ReplaceValue = l_FloatVal.Value.ToString();
                else if (l_Var.Item1 == EValueType.String &&
                         context.GetStringValue(l_Var.Item2, out string l_StringVal))
                    l_ReplaceValue = l_StringVal;

                l_Message = l_Message.Replace(l_Key, l_ReplaceValue);
            }

            Service.Multiplexer?.InternalBroadcastSystemMessage(l_Message);

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Chat_ToggleEmoteOnly
        : IAction<Chat_ToggleEmoteOnly, Action>
    {
        public override string Description   => "Enable or disable emote only in the chat";
        public override string UIPlaceHolder => "Enable or disable emote only in the chat";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            (IChatService, IChatChannel) l_Channel = Service.Multiplexer.Channels.First();
            if (l_Channel.Item2 is TwitchChannel l_TwitchChannel)
            {
                if (l_TwitchChannel.Roomstate.EmoteOnly)
                    l_Channel.Item1.SendTextMessage(l_Channel.Item2, "/emoteonlyoff");
                else
                    l_Channel.Item1.SendTextMessage(l_Channel.Item2, "/emoteonly");
            }
            else
                p_Context.HasActionFailed = true;

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Chat_ToggleVisibility
        : IAction<Chat_ToggleVisibility, Models.Actions.Chat_ToggleVisibility>
    {
        private XUIDropdown m_ChangeType;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Show or hide the chat ingame";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Change type",
                                         XUIDropdown.Make()
                                             .SetOptions(Toggle.S).SetValue(Toggle.ToStr(Model.ToggleType))
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_ChangeType)
                )
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
            => Model.ToggleType = Toggle.ToInt(m_ChangeType.Element.GetValue());

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (!ModulePresence.Chat)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage("Chat: Action failed, Chat module is missing!");
                yield break;
            }

            switch ((Toggle.E)Model.ToggleType)
            {
                case Toggle.E.Toggle:
                    Chat.Instance?.ToggleVisibility();
                    break;
                case Toggle.E.Enable:
                    Chat.Instance?.SetVisible(true);
                    break;
                case Toggle.E.Disable:
                    Chat.Instance?.SetVisible(false);
                    break;
            }

            yield return null;
        }
    }
}
