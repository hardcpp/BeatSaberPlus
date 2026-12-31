using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using CP_SDK;
using CP_SDK.Chat;
using CP_SDK.Chat.Interfaces;
using CP_SDK.Chat.Models.Twitch;
using CP_SDK.Chat.Services.Twitch;
using CP_SDK.XUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChatPlexMod_ChatIntegrations.Actions
{
    internal class TwitchRegistration
    {
        internal static void Register()
        {
            ChatIntegrations.RegisterActionType("Twitch_AddMarker",  () => new Twitch_AddMarker());
            ChatIntegrations.RegisterActionType("Twitch_CreateClip", () => new Twitch_CreateClip());
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Twitch_AddMarker
        : IAction<Twitch_AddMarker, Action>
    {
        private XUIText m_MarkerName;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Add a marker on the video";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Marker name",
                                         XUIText.Make(Model.BaseValue)
                                             .SetAlign(TextAlignmentOptions.Center)
                                             .SetWrapping(true)
                                             .Bind(ref m_MarkerName)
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
                m_MarkerName.SetText(Model.BaseValue);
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

            m_MarkerName.SetText(Model.BaseValue);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            string l_Message = Model.BaseValue;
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

            IChatService l_TwitchService = Service.Multiplexer.Services.FirstOrDefault(x => x is TwitchService);
            if (l_TwitchService != null)
            {
                TwitchHelix l_HelixAPI = (l_TwitchService as TwitchService).HelixAPI;
                l_HelixAPI.CreateMarker(new Helix_CreateMarker_Query(l_Message), null);
            }

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Twitch_CreateClip
        : IAction<Twitch_CreateClip, Action>
    {
        public override string Description
            => $"Create clip, and put the edit URL in {ChatPlexSDK.ProductName}Plus_TwitchClips.txt";

        public override string UIPlaceHolder
            => $"<b><i>Create clip, and put the edit URL in {ChatPlexSDK.ProductName}Plus_TwitchClips.txt</i></b>";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            IChatService l_TwitchService = Service.Multiplexer.Services.FirstOrDefault(x => x is TwitchService);
            if (l_TwitchService != null)
            {
                TwitchHelix l_HelixAPI = (l_TwitchService as TwitchService).HelixAPI;
                l_HelixAPI.CreateClip(
                    new Helix_CreateClip_Query(),
                    (p_Status, p_Result, p_Error) =>
                    {
                        if (p_Status != EHelixResult.OK)
                            return;

                        try
                        {
                            File.AppendAllLines($"{ChatPlexSDK.ProductName}Plus_TwitchClips.txt",
                                                new List<string> { p_Result?.edit_url ?? "invalid" });
                        }
                        catch
                        {
                        }
                    }
                );
            }

            yield return null;
        }
    }
}
