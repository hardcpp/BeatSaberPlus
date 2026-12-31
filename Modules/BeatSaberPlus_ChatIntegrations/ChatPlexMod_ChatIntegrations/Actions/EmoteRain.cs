using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ChatPlexMod_ChatEmoteRain;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using CP_SDK.Chat;
using CP_SDK.Unity;
using CP_SDK.XUI;
using UnityEngine;
using Action = ChatPlexMod_ChatIntegrations.Models.Action;
using Random = UnityEngine.Random;

namespace ChatPlexMod_ChatIntegrations.Actions
{
    internal class EmoteRainRegistration
    {
        internal static void Register()
        {
            ChatIntegrations.RegisterActionType("EmoteRain_CustomRain",    () => new EmoteRain_CustomRain());
            ChatIntegrations.RegisterActionType("EmoteRain_EmoteBombRain", () => new EmoteRain_EmoteBombRain());
            ChatIntegrations.RegisterActionType("EmoteRain_SubRain",       () => new EmoteRain_SubRain());
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class EmoteRain_CustomRain
        : IAction<EmoteRain_CustomRain, Models.Actions.EmoteRain_CustomRain>
    {
        private XUIDropdown m_Dropdown;
        private XUISlider   m_Count;

        private EnhancedImage m_LoadedImage;
        private string        m_LoadedImageID   = "";
        private string        m_LoadedImageName = "";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Make rain custom emotes";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            string[] l_Files = Directory.GetFiles(ChatIntegrations.s_EMOTE_RAIN_ASSETS_PATH, "*.png")
                .Union(Directory.GetFiles(ChatIntegrations.s_EMOTE_RAIN_ASSETS_PATH, "*.gif"))
                .Union(Directory.GetFiles(ChatIntegrations.s_EMOTE_RAIN_ASSETS_PATH, "*.apng")).ToArray();

            string l_Selected = "<i>None</i>";
            var    l_Choices  = new List<string> { "<i>None</i>" };
            foreach (string l_CurrentFile in l_Files)
            {
                string l_Filtered = Path.GetFileName(l_CurrentFile);
                l_Choices.Add(l_Filtered);

                if (l_Filtered == Model.BaseValue)
                    l_Selected = l_Filtered;
            }

            XUIElements = new[]
            {
                Templates.SettingsHGroup("Custom emote",
                                         XUIDropdown.Make()
                                             .SetOptions(l_Choices).SetValue(l_Selected)
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_Dropdown)
                ),
                Templates.SettingsHGroup("Count per emote",
                                         XUISlider.Make()
                                             .SetMinValue(1.0f).SetMaxValue(100.0f).SetIncrements(1.0f).SetInteger(true)
                                             .SetValue(Model.Count).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Count)
                ),
                XUIPrimaryButton.Make("Test", OnTestButton)
            };

            BuildUIAuto(p_Parent);

            if (!ModulePresence.ChatEmoteRain)
                View.ShowMessageModal("ChatEmoteRain module is missing!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.BaseValue = m_Dropdown.Element.GetValue();
            Model.Count     = (uint)m_Count.Element.GetValue();

            if (m_Dropdown.Element.GetValue() == "<i>None</i>")
                Model.BaseValue = "";
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnTestButton()
        {
            if (ChatEmoteRain.Instance == null || !ChatEmoteRain.Instance.IsEnabled)
            {
                View.ShowMessageModal("ChatEmoteRain is not enabled!");
                return;
            }

            MakeItRain();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (!ModulePresence.ChatEmoteRain)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, ChatEmoteRain module is missing!");
                yield break;
            }

            if (ChatEmoteRain.Instance != null && ChatEmoteRain.Instance.IsEnabled)
                MakeItRain();
            else
                p_Context.HasActionFailed = true;

            yield return null;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void MakeItRain()
        {
            EnsureLoaded(p_Loaded =>
            {
                if (m_LoadedImage == null)
                    return;

                MTMainThreadInvoker.Enqueue(() => ChatEmoteRain.Instance.EmitEnhancedImage(m_LoadedImage, Model.Count));
            });
        }

        private void EnsureLoaded(Action<bool> p_Callback)
        {
            MTThreadInvoker.EnqueueOnThread(() =>
            {
                if (Model.BaseValue == "None")
                {
                    p_Callback?.Invoke(false);
                    return;
                }

                if (m_LoadedImageName != Model.BaseValue)
                {
                    m_LoadedImageName = Model.BaseValue;

                    string l_Path = Path.Combine(ChatIntegrations.s_EMOTE_RAIN_ASSETS_PATH, Model.BaseValue);
                    if (File.Exists(l_Path))
                    {
                        m_LoadedImageID = "$CPM$CI$_" + Model.BaseValue;
                        EnhancedImage.FromFile(l_Path, m_LoadedImageID, p_Result =>
                        {
                            m_LoadedImage = p_Result;
                            p_Callback?.Invoke(m_LoadedImage != null);
                        });
                    }
                    else
                        p_Callback?.Invoke(false);
                }

                p_Callback?.Invoke(true);
            });
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class EmoteRain_EmoteBombRain
        : IAction<EmoteRain_EmoteBombRain, Models.Actions.EmoteRain_EmoteBombRain>
    {
        private XUISlider m_EmoteKind;
        private XUISlider m_CountPerEmote;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Trigger a massive emote bomb rain";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Emote kind",
                                         XUISlider.Make()
                                             .SetMinValue(1.0f).SetMaxValue(100.0f).SetIncrements(1.0f).SetInteger(true)
                                             .SetValue(Model.EmoteKindCount).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_EmoteKind)
                ),
                Templates.SettingsHGroup("Count per emote",
                                         XUISlider.Make()
                                             .SetMinValue(1.0f).SetMaxValue(100.0f).SetIncrements(1.0f).SetInteger(true)
                                             .SetValue(Model.CountPerEmote).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_CountPerEmote)
                ),
                XUIPrimaryButton.Make("Test", OnTestButton)
            };

            BuildUIAuto(p_Parent);

            if (!ModulePresence.ChatEmoteRain)
                View.ShowMessageModal("ChatEmoteRain module is missing!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.EmoteKindCount = (uint)m_EmoteKind.Element.GetValue();
            Model.CountPerEmote  = (uint)m_CountPerEmote.Element.GetValue();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnTestButton()
        {
            if (ChatEmoteRain.Instance == null || !ChatEmoteRain.Instance.IsEnabled)
            {
                View.ShowMessageModal("ChatEmoteRain is not enabled!");
                return;
            }

            MTCoroutineStarter.Start(Eval(null));
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (!ModulePresence.ChatEmoteRain)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, ChatEmoteRain module is missing!");
                yield break;
            }

            if (ChatEmoteRain.Instance != null && ChatEmoteRain.Instance.IsEnabled)
            {
                MTThreadInvoker.EnqueueOnThread(() =>
                {
                    IEnumerable<EnhancedImage> l_Emotes =
                        ChatImageProvider.CachedEmoteInfo.Values.OrderBy(_ => Random.Range(0, 1000))
                            .Take((int)Model.EmoteKindCount);

                    foreach (EnhancedImage l_Emote in l_Emotes)
                        ChatEmoteRain.Instance.EmitEnhancedImage(l_Emote, Model.CountPerEmote);
                });
            }
            else if (p_Context != null)
                p_Context.HasActionFailed = true;

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class EmoteRain_SubRain : IAction<EmoteRain_SubRain, Action>
    {
        public override string Description   => "Trigger a subscription rain";
        public override string UIPlaceHolder => "Will trigger a subscription emote rain";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (!ModulePresence.ChatEmoteRain)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, ChatEmoteRain module is missing!");
                yield break;
            }

            if (ChatEmoteRain.Instance != null && ChatEmoteRain.Instance.IsEnabled)
                ChatEmoteRain.Instance.StartSubRain();
            else
                p_Context.HasActionFailed = true;

            yield return null;
        }
    }
}
