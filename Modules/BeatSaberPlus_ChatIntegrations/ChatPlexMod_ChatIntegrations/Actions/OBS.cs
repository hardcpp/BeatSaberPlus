using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using CP_SDK.Chat;
using CP_SDK.Chat.Interfaces;
using CP_SDK.OBS.Models;
using CP_SDK.XUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Action = ChatPlexMod_ChatIntegrations.Models.Action;
using OBSService = CP_SDK.OBS.Service;
using Scene = CP_SDK.OBS.Models.Scene;
using Time = CP_SDK.Misc.Time;
using Toggle = ChatPlexMod_ChatIntegrations.Enums.Toggle;

namespace ChatPlexMod_ChatIntegrations.Actions
{
    internal class OBSRegistration
    {
        internal static void Register()
        {
            ChatIntegrations.RegisterActionType("OBS_RenameLastRecord",        () => new OBS_RenameLastRecord());
            ChatIntegrations.RegisterActionType("OBS_StartRecording",          () => new OBS_StartRecording());
            ChatIntegrations.RegisterActionType("OBS_StartStreaming",          () => new OBS_StartStreaming());
            ChatIntegrations.RegisterActionType("OBS_SetRecordFilenameFormat", () => new OBS_SetRecordFilenameFormat());
            ChatIntegrations.RegisterActionType("OBS_StopRecording",           () => new OBS_StopRecording());
            ChatIntegrations.RegisterActionType("OBS_StopStreaming",           () => new OBS_StopStreaming());
            ChatIntegrations.RegisterActionType("OBS_SwitchPreviewToScene",    () => new OBS_SwitchPreviewToScene());
            ChatIntegrations.RegisterActionType("OBS_SwitchToScene",           () => new OBS_SwitchToScene());
            ChatIntegrations.RegisterActionType("OBS_ToggleStudioMode",        () => new OBS_ToggleStudioMode());
            ChatIntegrations.RegisterActionType("OBS_ToggleSource",            () => new OBS_ToggleSource());
            ChatIntegrations.RegisterActionType("OBS_ToggleSourceAudio",       () => new OBS_ToggleSourceAudio());
            ChatIntegrations.RegisterActionType("OBS_ToggleSourceFilter",      () => new OBS_ToggleSourceFilter());

            ChatIntegrations.RegisterActionType("OBS_Transition", () => new OBS_Transition());
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class OBS_RenameLastRecord
        : IAction<OBS_RenameLastRecord, Models.Actions.OBS_RenameLastRecord>
    {
        private XUIText m_Format;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Rename last record file";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new IXUIElement[]
            {
                XUIVLayout.Make(
                        XUIText.Make("Marker name")
                            .SetColor(Color.yellow),
                        XUIText.Make(Model.Format)
                            .Bind(ref m_Format)
                    )
                    .SetBackground(true),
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

            View.ShowKeyboardModal(Model.Format, p_Result =>
            {
                Model.Format = p_Result;
                m_Format.SetText(Model.Format);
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
            Model.Format                                       =  p_Message.Message;
            ChatIntegrations.Instance.OnBroadcasterChatMessage -= Instance_OnBroadcasterChatMessage;

            View.CloseLoadingModal();

            m_Format.SetText(Model.Format);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                yield break;
            }

            string l_ExistingFile = OBSService.LastRecordedFileName;
            if (string.IsNullOrEmpty(l_ExistingFile) || !File.Exists(l_ExistingFile))
            {
                p_Context.HasActionFailed = true;
                yield break;
            }

            string l_Path   = Path.GetDirectoryName(l_ExistingFile);
            string l_Result = Model.Format;
            List<(EValueType, string)> l_Variables =
                p_Context.GetValues(EValueType.String, EValueType.Integer, EValueType.Floating);
            l_Variables.Add((EValueType.String, "OriginalName"));

            for (int l_I = 0; l_I < l_Variables.Count; ++l_I)
            {
                (EValueType, string) l_Var          = l_Variables[l_I];
                string               l_Key          = "$" + l_Var.Item2;
                string               l_ReplaceValue = l_Var.Item1 == EValueType.String ? "" : "0";

                if (l_Var.Item1 == EValueType.String && l_Var.Item2 == "OriginalName")
                    l_ReplaceValue = !string.IsNullOrEmpty(l_ExistingFile)
                        ? Path.GetFileNameWithoutExtension(l_ExistingFile)
                        : "";
                else if (l_Var.Item1 == EValueType.Integer &&
                         p_Context.GetIntegerValue(l_Var.Item2, out long? l_IntegerVal))
                    l_ReplaceValue = l_IntegerVal.Value.ToString();
                else if (l_Var.Item1 == EValueType.Floating &&
                         p_Context.GetFloatingValue(l_Var.Item2, out float? l_FloatVal))
                    l_ReplaceValue = l_FloatVal.Value.ToString();
                else if (l_Var.Item1 == EValueType.String &&
                         p_Context.GetStringValue(l_Var.Item2, out string l_StringVal))
                    l_ReplaceValue = string.Join("_", l_StringVal.Split(Path.GetInvalidFileNameChars()));

                l_Result = l_Result.Replace(l_Key, l_ReplaceValue);
            }

            string l_NewFile = Path.Combine(l_Path, l_Result + Path.GetExtension(l_ExistingFile));

            Task.Run(async () =>
            {
                /// Wait for OBS to finish IO
                await Task.Delay(TimeSpan.FromSeconds(10)).ConfigureAwait(false);

                try
                {
                    if (File.Exists(l_NewFile))
                    {
                        l_NewFile = Path.Combine(
                            l_Path, l_Result + Time.UnixTimeNow() + Path.GetExtension(l_ExistingFile));
                        File.Move(l_ExistingFile, l_NewFile);
                    }
                    else
                        File.Move(l_ExistingFile, l_NewFile);
                }
                catch (Exception)
                {
                }
            }).ConfigureAwait(false);

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class OBS_StartRecording
        : IAction<OBS_StartRecording, Action>
    {
        public override string Description             => "Start recording";
        public override string UIPlaceHolder           => "Start recording";
        public override bool   UIPlaceHolderTestButton => true;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        protected override void OnUIPlaceholderTestButton()
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                return;
            }

            OBSService.StartRecording();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                yield break;
            }

            OBSService.StartRecording();

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class OBS_StartStreaming
        : IAction<OBS_StartStreaming, Action>
    {
        public override string Description             => "Start streaming";
        public override string UIPlaceHolder           => "Start streaming";
        public override bool   UIPlaceHolderTestButton => true;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        protected override void OnUIPlaceholderTestButton()
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                return;
            }

            OBSService.StartStream();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                yield break;
            }

            OBSService.StartStream();

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class OBS_SetRecordFilenameFormat
        : IAction<OBS_SetRecordFilenameFormat, Models.Actions.OBS_SetRecordFilenameFormat>
    {
        private XUIText m_MarkerName;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Set record filename format";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new IXUIElement[]
            {
                XUIVLayout.Make(
                        XUIText.Make("Marker name")
                            .SetColor(Color.yellow),
                        XUIText.Make(Model.Format)
                            .Bind(ref m_MarkerName)
                    )
                    .SetBackground(true),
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

            View.ShowKeyboardModal(Model.Format, p_Result =>
            {
                Model.Format = p_Result;
                m_MarkerName.SetText(Model.Format);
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
            Model.Format                                       =  p_Message.Message;
            ChatIntegrations.Instance.OnBroadcasterChatMessage -= Instance_OnBroadcasterChatMessage;

            View.CloseLoadingModal();

            m_MarkerName.SetText(Model.Format);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                yield break;
            }

            string l_Result = Model.Format;
            List<(EValueType, string)> l_Variables =
                p_Context.GetValues(EValueType.String, EValueType.Integer, EValueType.Floating);

            for (int l_I = 0; l_I < l_Variables.Count; ++l_I)
            {
                (EValueType, string) l_Var          = l_Variables[l_I];
                string               l_Key          = "$" + l_Var.Item2;
                string               l_ReplaceValue = l_Var.Item1 == EValueType.String ? "" : "0";

                if (l_Var.Item1 == EValueType.Integer && p_Context.GetIntegerValue(l_Var.Item2, out long? l_IntegerVal))
                    l_ReplaceValue = l_IntegerVal.Value.ToString();
                else if (l_Var.Item1 == EValueType.Floating &&
                         p_Context.GetFloatingValue(l_Var.Item2, out float? l_FloatVal))
                    l_ReplaceValue = l_FloatVal.Value.ToString();
                else if (l_Var.Item1 == EValueType.String &&
                         p_Context.GetStringValue(l_Var.Item2, out string l_StringVal))
                    l_ReplaceValue = string.Join("_", l_StringVal.Split(Path.GetInvalidFileNameChars()));

                l_Result = l_Result.Replace(l_Key, l_ReplaceValue);
            }

            OBSService.SetProfileParameter_Output_FilenameFormatting(l_Result);

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class OBS_StopRecording
        : IAction<OBS_StopRecording, Action>
    {
        public override string Description             => "Stop recording";
        public override string UIPlaceHolder           => "Stop recording";
        public override bool   UIPlaceHolderTestButton => true;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        protected override void OnUIPlaceholderTestButton()
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                return;
            }

            OBSService.StopRecording();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                yield break;
            }

            OBSService.StopRecording();

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class OBS_StopStreaming
        : IAction<OBS_StopStreaming, Action>
    {
        public override string Description             => "Stop streaming";
        public override string UIPlaceHolder           => "Stop streaming";
        public override bool   UIPlaceHolderTestButton => true;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        protected override void OnUIPlaceholderTestButton()
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                return;
            }

            OBSService.StopStream();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                yield break;
            }

            OBSService.StopStream();

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class OBS_SwitchPreviewToScene
        : IAction<OBS_SwitchPreviewToScene, Models.Actions.OBS_SwitchPreviewToScene>
    {
        private XUIDropdown m_Scene;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Change active preview scene in OBS";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            string l_Selected = "";
            var    l_Choices  = new List<string> { "<i>None</i>" };

            if (OBSService.Status == OBSService.EStatus.Connected)
                l_Choices.AddRange(OBSService.Scenes.Values.Select(x => x.sceneName));
            else
            {
                XUIElements = new IXUIElement[]
                {
                    XUIText.Make("OBS is not connected!")
                        .SetColor(Color.red)
                        .SetAlign(TextAlignmentOptions.Center)
                };

                BuildUIAuto(p_Parent);
                return;
            }

            for (int l_I = 0; l_I < l_Choices.Count; ++l_I)
            {
                if (l_Choices[l_I] != Model.SceneName)
                    continue;

                l_Selected = l_Choices[l_I];
                break;
            }

            XUIElements = new IXUIElement[]
            {
                XUIText.Make(Description), XUIDropdown.Make().SetOptions(l_Choices).SetValue(l_Selected)
                    .OnValueChanged((_, __) => OnSettingChanged()).Bind(ref m_Scene),
                XUISecondaryButton.Make("Select active scene", OnSelectActiveSceneButton),
                XUIPrimaryButton.Make("Test", OnTestButton)
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            /// Do not saved if OBS is not connected
            if (OBSService.Status != OBSService.EStatus.Connected)
                return;

            Model.SceneName = m_Scene.Element.GetValue();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSelectActiveSceneButton()
            => m_Scene.SetValue(OBSService.ActiveProgramScene?.sceneName);

        private void OnTestButton()
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                return;
            }

            if (OBSService.TryGetSceneByName(Model.SceneName, out Scene l_Scene))
                l_Scene.SetCurrentPreview();
            else
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_SwitchPreviewToScene Scene:{Model.SceneName} not found!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                yield break;
            }

            if (OBSService.TryGetSceneByName(Model.SceneName, out Scene l_Scene))
                l_Scene.SetCurrentPreview();
            else
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_SwitchPreviewToScene Scene:{Model.SceneName} not found!");
            }

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class OBS_SwitchToScene
        : IAction<OBS_SwitchToScene, Models.Actions.OBS_SwitchToScene>
    {
        private XUIDropdown m_Scene;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Change active scene in OBS";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            string l_Selected = "";
            var    l_Choices  = new List<string> { "<i>None</i>" };

            if (OBSService.Status == OBSService.EStatus.Connected)
                l_Choices.AddRange(OBSService.Scenes.Values.Select(x => x.sceneName));
            else
            {
                XUIElements = new IXUIElement[]
                {
                    XUIText.Make("OBS is not connected!")
                        .SetColor(Color.red)
                        .SetAlign(TextAlignmentOptions.Center)
                };

                BuildUIAuto(p_Parent);
                return;
            }

            for (int l_I = 0; l_I < l_Choices.Count; ++l_I)
            {
                if (l_Choices[l_I] != Model.SceneName)
                    continue;

                l_Selected = l_Choices[l_I];
                break;
            }

            XUIElements = new IXUIElement[]
            {
                XUIText.Make(Description), XUIDropdown.Make().SetOptions(l_Choices).SetValue(l_Selected)
                    .OnValueChanged((_, __) => OnSettingChanged()).Bind(ref m_Scene),
                XUISecondaryButton.Make("Select active scene", OnSelectActiveSceneButton),
                XUIPrimaryButton.Make("Test", OnTestButton)
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            /// Do not saved if OBS is not connected
            if (OBSService.Status != OBSService.EStatus.Connected)
                return;

            Model.SceneName = m_Scene.Element.GetValue();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSelectActiveSceneButton()
            => m_Scene.SetValue(OBSService.ActiveProgramScene?.sceneName);

        private void OnTestButton()
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                return;
            }

            if (OBSService.TryGetSceneByName(Model.SceneName, out Scene l_Scene))
                l_Scene.SetCurrentProgram();
            else
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_SwitchToScene Scene:{Model.SceneName} not found!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                yield break;
            }

            if (OBSService.TryGetSceneByName(Model.SceneName, out Scene l_Scene))
                l_Scene.SetCurrentProgram();
            else
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_SwitchToScene Scene:{Model.SceneName} not found!");
            }

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class OBS_ToggleStudioMode : IAction<OBS_ToggleStudioMode, Models.Actions.OBS_ToggleStudioMode>
    {
        private XUIDropdown m_ChangeType;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Enable or disable studio mode";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new IXUIElement[]
            {
                XUIText.Make("Change type"), XUIDropdown.Make().SetOptions(Toggle.S)
                    .SetValue(Toggle.ToStr(Model.ChangeType))
                    .OnValueChanged((_, __) => OnSettingChanged()).Bind(ref m_ChangeType),
                XUIPrimaryButton.Make("Test", OnTestButton)
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
            => Model.ChangeType = Toggle.ToEnum(m_ChangeType.Element.GetValue());

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnTestButton()
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                return;
            }

            switch (Model.ChangeType)
            {
                case Toggle.E.Toggle:
                    if (OBSService.IsInStudioMode)
                        OBSService.DisableStudioMode();
                    else
                        OBSService.EnableStudioMode();
                    break;
                case Toggle.E.Enable:
                    OBSService.EnableStudioMode();
                    break;
                case Toggle.E.Disable:
                    OBSService.DisableStudioMode();
                    break;
            }
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                yield break;
            }

            switch (Model.ChangeType)
            {
                case Toggle.E.Toggle:
                    if (OBSService.IsInStudioMode)
                        OBSService.DisableStudioMode();
                    else
                        OBSService.EnableStudioMode();
                    break;
                case Toggle.E.Enable:
                    OBSService.EnableStudioMode();
                    break;
                case Toggle.E.Disable:
                    OBSService.DisableStudioMode();
                    break;
            }

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class OBS_ToggleSource
        : IAction<OBS_ToggleSource, Models.Actions.OBS_ToggleSource>
    {
        private XUIDropdown m_ChangeType;
        private XUIDropdown m_Scene;
        private XUIDropdown m_Source;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private List<string>    m_SourceChoicesText;
        private List<SceneItem> m_SourceChoicesItem;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Toggle source visibility";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                XUIElements = new IXUIElement[]
                {
                    XUIText.Make("OBS is not connected!")
                        .SetColor(Color.red)
                        .SetAlign(TextAlignmentOptions.Center)
                };

                BuildUIAuto(p_Parent);
                return;
            }

            var    l_SceneChoices  = new List<string> { "<i>None</i>" };
            string l_SelectedScene = "<i>None</i>";

            if (OBSService.Status == OBSService.EStatus.Connected)
                l_SceneChoices.AddRange(OBSService.Scenes.Values.Select(x => x.sceneName));

            for (int l_I = 0; l_I < l_SceneChoices.Count; ++l_I)
            {
                if (l_SceneChoices[l_I] != Model.SceneName)
                    continue;

                l_SelectedScene = l_SceneChoices[l_I];
                break;
            }

            XUIElements = new IXUIElement[]
            {
                XUIText.Make("Change type").SetColor(Color.yellow), XUIDropdown.Make()
                    .SetOptions(Toggle.S).SetValue(Toggle.ToStr(Model.ChangeType))
                    .OnValueChanged((_, __) => OnSettingChanged())
                    .Bind(ref m_ChangeType),
                XUIText.Make("Scene").SetColor(Color.yellow), XUIDropdown.Make()
                    .SetOptions(l_SceneChoices).SetValue(l_SelectedScene).OnValueChanged((_, __) => OnSettingChanged())
                    .Bind(ref m_Scene),
                XUIText.Make("Source").SetColor(Color.yellow), XUIDropdown.Make()
                    .OnValueChanged((_, __) => OnSettingChangedSrc())
                    .Bind(ref m_Source),
                XUIHLayout.Make(
                    XUIPrimaryButton.Make("Select active scene", OnSelectActiveSceneButton),
                    XUIPrimaryButton.Make("Test",                OnTestButton)
                )
            };

            BuildUIAuto(p_Parent);

            UpdateSourceSelection();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            /// Do not saved if OBS is not connected
            if (OBSService.Status != OBSService.EStatus.Connected)
                return;

            bool l_SceneChanged = Model.SceneName != m_Scene.Element.GetValue();

            Model.ChangeType = Toggle.ToEnum(m_ChangeType.Element.GetValue());
            Model.SceneName  = m_Scene.Element.GetValue();

            if (l_SceneChanged)
                UpdateSourceSelection();
        }

        private void OnSettingChangedSrc()
        {
            /// Do not saved if OBS is not connected
            if (OBSService.Status != OBSService.EStatus.Connected)
                return;

            Model.SourceName = m_Source.Element.GetValue();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void RebuildSourceList()
        {
            var l_SourceChoicesText = new List<string> { "<i>None</i>" };
            var l_SourceChoicesItem = new List<SceneItem> { null };

            if (OBSService.Status == OBSService.EStatus.Connected)
            {
                if (!OBSService.TryGetSceneByName(Model.SceneName, out Scene l_Scene))
                {
                    if (Model.SceneName != "<i>None</i>")
                        Service.Multiplexer?.InternalBroadcastSystemMessage(
                            $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_ToggleSource Scene:{Model.SceneName} not found!");

                    return;
                }

                for (int l_I = 0; l_I < l_Scene.sceneItems.Count; ++l_I)
                {
                    SceneItem l_Source = l_Scene.sceneItems[l_I];
                    l_SourceChoicesText.Add(l_Source.sourceName);
                    l_SourceChoicesItem.Add(l_Source);

                    if (l_Source.SubItems?.Count > 0)
                    {
                        for (int l_Y = 0; l_Y < l_Source.SubItems.Count; ++l_Y)
                        {
                            SceneItem l_SubSource = l_Source.SubItems[l_Y];
                            l_SourceChoicesText.Add($"⟼{l_SubSource.sourceName}");
                            l_SourceChoicesItem.Add(l_SubSource);
                        }
                    }
                }
            }
            else
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");

            m_SourceChoicesText = l_SourceChoicesText;
            m_SourceChoicesItem = l_SourceChoicesItem;
        }

        private void UpdateSourceSelection()
        {
            if (m_SourceChoicesItem == null)
                RebuildSourceList();

            string l_SelectedSource = "<i>None</i>";
            for (int l_I = 0; l_I < m_SourceChoicesText.Count; ++l_I)
            {
                if (m_SourceChoicesText[l_I] != Model.SourceName)
                    continue;

                l_SelectedSource = m_SourceChoicesText[l_I];
                break;
            }

            m_Source.SetOptions(m_SourceChoicesText).SetValue(l_SelectedSource);
        }

        private SceneItem FindSource()
        {
            if (m_SourceChoicesItem == null)
                RebuildSourceList();

            var l_SceneItem = null as SceneItem;
            for (int l_I = 0; l_I < m_SourceChoicesText.Count; ++l_I)
            {
                if (m_SourceChoicesText[l_I] != Model.SourceName)
                    continue;

                l_SceneItem = m_SourceChoicesItem[l_I];
                break;
            }

            return l_SceneItem;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSelectActiveSceneButton()
        {
            Model.SceneName = OBSService.ActiveProgramScene?.sceneName;
            m_Scene.SetValue(OBSService.ActiveProgramScene?.sceneName);
        }

        private void OnTestButton()
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                return;
            }

            if (!OBSService.TryGetSceneByName(Model.SceneName, out Scene l_Scene))
            {
                if (Model.SceneName != "<i>None</i>")
                    Service.Multiplexer?.InternalBroadcastSystemMessage(
                        $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_ToggleSource Scene:{Model.SceneName} not found!");

                return;
            }

            SceneItem l_Source = FindSource();
            if (l_Source != null)
                l_Source.SetEnabled(Model.ChangeType == Toggle.E.Toggle
                                        ? !l_Source.sceneItemEnabled
                                        : Model.ChangeType == Toggle.E.Enable);
            else if (Model.SourceName != "<i>None</i>")
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_ToggleSource Source:{Model.SourceName} not found!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                yield break;
            }

            if (!OBSService.TryGetSceneByName(Model.SceneName, out Scene l_Scene))
            {
                p_Context.HasActionFailed = true;

                if (Model.SceneName != "<i>None</i>")
                    Service.Multiplexer?.InternalBroadcastSystemMessage(
                        $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_ToggleSource Scene:{Model.SceneName} not found!");

                yield return null;
            }

            SceneItem l_Source = FindSource();
            if (l_Source != null)
                l_Source.SetEnabled(Model.ChangeType == Toggle.E.Toggle
                                        ? !l_Source.sceneItemEnabled
                                        : Model.ChangeType == Toggle.E.Enable);
            else
            {
                p_Context.HasActionFailed = true;

                if (Model.SourceName != "<i>None</i>")
                    Service.Multiplexer?.InternalBroadcastSystemMessage(
                        $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_ToggleSource Source:{Model.SceneName} not found!");
            }

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class OBS_ToggleSourceAudio
        : IAction<OBS_ToggleSourceAudio, Models.Actions.OBS_ToggleSourceAudio>
    {
        private XUIDropdown m_ChangeType;
        private XUIDropdown m_Scene;
        private XUIDropdown m_Source;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private List<string>    m_SourceChoicesText;
        private List<SceneItem> m_SourceChoicesItem;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Toggle source audio";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                XUIElements = new IXUIElement[]
                {
                    XUIText.Make("OBS is not connected!")
                        .SetColor(Color.red)
                        .SetAlign(TextAlignmentOptions.Center)
                };

                BuildUIAuto(p_Parent);
                return;
            }

            var    l_SceneChoices  = new List<string> { "<i>None</i>" };
            string l_SelectedScene = "<i>None</i>";

            if (OBSService.Status == OBSService.EStatus.Connected)
                l_SceneChoices.AddRange(OBSService.Scenes.Values.Select(x => x.sceneName));

            for (int l_I = 0; l_I < l_SceneChoices.Count; ++l_I)
            {
                if (l_SceneChoices[l_I] != Model.SceneName)
                    continue;

                l_SelectedScene = l_SceneChoices[l_I];
                break;
            }

            XUIElements = new IXUIElement[]
            {
                XUIText.Make("Change type").SetColor(Color.yellow), XUIDropdown.Make()
                    .SetOptions(Toggle.S).SetValue(Toggle.ToStr(Model.ChangeType))
                    .OnValueChanged((_, __) => OnSettingChanged())
                    .Bind(ref m_ChangeType),
                XUIText.Make("Scene").SetColor(Color.yellow), XUIDropdown.Make()
                    .SetOptions(l_SceneChoices).SetValue(l_SelectedScene).OnValueChanged((_, __) => OnSettingChanged())
                    .Bind(ref m_Scene),
                XUIText.Make("Source").SetColor(Color.yellow), XUIDropdown.Make()
                    .OnValueChanged((_, __) => OnSettingChangedSrc())
                    .Bind(ref m_Source),
                XUIHLayout.Make(
                    XUIPrimaryButton.Make("Select active scene", OnSelectActiveSceneButton),
                    XUIPrimaryButton.Make("Test",                OnTestButton)
                )
            };

            BuildUIAuto(p_Parent);

            UpdateSourceSelection();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            /// Do not saved if OBS is not connected
            if (OBSService.Status != OBSService.EStatus.Connected)
                return;

            bool l_SceneChanged = Model.SceneName != m_Scene.Element.GetValue();

            Model.ChangeType = Toggle.ToEnum(m_ChangeType.Element.GetValue());
            Model.SceneName  = m_Scene.Element.GetValue();

            if (l_SceneChanged)
                UpdateSourceSelection();
        }

        private void OnSettingChangedSrc()
        {
            /// Do not saved if OBS is not connected
            if (OBSService.Status != OBSService.EStatus.Connected)
                return;

            Model.SourceName = m_Source.Element.GetValue();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void RebuildSourceList()
        {
            var l_SourceChoicesText = new List<string> { "<i>None</i>" };
            var l_SourceChoicesItem = new List<SceneItem> { null };

            if (OBSService.Status == OBSService.EStatus.Connected)
            {
                if (!OBSService.TryGetSceneByName(Model.SceneName, out Scene l_Scene))
                {
                    if (Model.SceneName != "<i>None</i>")
                        Service.Multiplexer?.InternalBroadcastSystemMessage(
                            $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_ToggleSourceAudio Scene:{Model.SceneName} not found!");

                    return;
                }

                for (int l_I = 0; l_I < l_Scene.sceneItems.Count; ++l_I)
                {
                    SceneItem l_Source = l_Scene.sceneItems[l_I];
                    l_SourceChoicesText.Add(l_Source.sourceName);
                    l_SourceChoicesItem.Add(l_Source);

                    if (l_Source.SubItems?.Count > 0)
                    {
                        for (int l_Y = 0; l_Y < l_Source.SubItems.Count; ++l_Y)
                        {
                            SceneItem l_SubSource = l_Source.SubItems[l_Y];
                            l_SourceChoicesText.Add($"⟼{l_SubSource.sourceName}");
                            l_SourceChoicesItem.Add(l_SubSource);
                        }
                    }
                }
            }
            else
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");

            m_SourceChoicesText = l_SourceChoicesText;
            m_SourceChoicesItem = l_SourceChoicesItem;
        }

        private void UpdateSourceSelection()
        {
            if (m_SourceChoicesItem == null)
                RebuildSourceList();

            string l_SelectedSource = "<i>None</i>";
            for (int l_I = 0; l_I < m_SourceChoicesText.Count; ++l_I)
            {
                if (m_SourceChoicesText[l_I] != Model.SourceName)
                    continue;

                l_SelectedSource = m_SourceChoicesText[l_I];
                break;
            }

            m_Source.SetOptions(m_SourceChoicesText).SetValue(l_SelectedSource);
        }

        private SceneItem FindSource()
        {
            if (m_SourceChoicesItem == null)
                RebuildSourceList();

            var l_SceneItem = null as SceneItem;
            for (int l_I = 0; l_I < m_SourceChoicesText.Count; ++l_I)
            {
                if (m_SourceChoicesText[l_I] != Model.SourceName)
                    continue;

                l_SceneItem = m_SourceChoicesItem[l_I];
                break;
            }

            return l_SceneItem;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSelectActiveSceneButton()
        {
            Model.SceneName = OBSService.ActiveProgramScene?.sceneName;
            m_Scene.SetValue(OBSService.ActiveProgramScene?.sceneName);
        }

        private void OnTestButton()
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                return;
            }

            if (!OBSService.TryGetSceneByName(Model.SceneName, out Scene l_Scene))
            {
                if (Model.SceneName != "<i>None</i>")
                    Service.Multiplexer?.InternalBroadcastSystemMessage(
                        $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_ToggleSourceAudio Scene:{Model.SceneName} not found!");

                return;
            }

            SceneItem l_Source = FindSource();
            if (l_Source != null)
            {
                if (Model.ChangeType == Toggle.E.Toggle)
                    l_Source.ToggleMute();
                else
                    l_Source.SetMuted(Model.ChangeType != Toggle.E.Enable);
            }
            else if (Model.SourceName != "<i>None</i>")
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_ToggleSourceAudio Source:{Model.SourceName} not found!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                yield break;
            }

            if (!OBSService.TryGetSceneByName(Model.SceneName, out Scene l_Scene))
            {
                p_Context.HasActionFailed = true;

                if (Model.SceneName != "<i>None</i>")
                    Service.Multiplexer?.InternalBroadcastSystemMessage(
                        $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_ToggleSourceAudio Scene:{Model.SceneName} not found!");

                yield return null;
            }

            SceneItem l_Source = FindSource();
            if (l_Source != null)
            {
                if (Model.ChangeType == Toggle.E.Toggle)
                    l_Source.ToggleMute();
                else
                    l_Source.SetMuted(Model.ChangeType != Toggle.E.Enable);
            }
            else
            {
                p_Context.HasActionFailed = true;

                if (Model.SourceName != "<i>None</i>")
                    Service.Multiplexer?.InternalBroadcastSystemMessage(
                        $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_ToggleSourceAudio Source:{Model.SourceName} not found!");
            }

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class OBS_ToggleSourceFilter
        : IAction<OBS_ToggleSourceFilter, Models.Actions.OBS_ToggleSourceFilter>
    {
        private XUIDropdown m_SceneDropdown;
        private XUIDropdown m_SourceDropdown;
        private XUIDropdown m_FilterDropdown;
        private XUIDropdown m_ChangeTypeDropdown;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private List<string> m_SceneChoicesText;

        private List<string>    m_SourceChoicesText;
        private List<SceneItem> m_SourceChoicesItem;

        private List<string>          m_FilterChoicesText;
        private List<SceneItemFilter> m_FilterChoicesItem;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Toggle source filter";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                XUIElements = new IXUIElement[]
                {
                    XUIText.Make("OBS is not connected!")
                        .SetColor(Color.red)
                        .SetAlign(TextAlignmentOptions.Center)
                };

                BuildUIAuto(p_Parent);
                return;
            }

            XUIElements = new IXUIElement[]
            {
                XUIVLayout.Make(
                        XUIHLayout.Make(
                                XUIVLayout.Make(
                                        XUIText.Make("Scene").SetColor(Color.yellow),
                                        XUIDropdown.Make()
                                            .OnValueChanged((_, __) => OnSettingChangedScene())
                                            .Bind(ref m_SceneDropdown)
                                    )
                                    .SetPadding(0),
                                XUIVLayout.Make(
                                        XUIText.Make("Source").SetColor(Color.yellow),
                                        XUIDropdown.Make()
                                            .OnValueChanged((_, __) => OnSettingChangedSource())
                                            .Bind(ref m_SourceDropdown)
                                    )
                                    .SetPadding(0)
                            )
                            .SetPadding(0)
                            .OnReady(x => x.CSizeFitter.enabled = false)
                            .ForEachDirect<XUIPrimaryButton>(y =>
                            {
                                y.OnReady(x => x.CSizeFitter.horizontalFit =
                                              ContentSizeFitter.FitMode.Unconstrained);
                            })
                    )
                    .SetBackground(true)
                    .OnReady(x =>
                    {
                        x.CSizeFitter.horizontalFit             = ContentSizeFitter.FitMode.Unconstrained;
                        x.HOrVLayoutGroup.childForceExpandWidth = true;
                    }),
                XUIVLayout.Make(
                        XUIHLayout.Make(
                                XUIVLayout.Make(
                                        XUIText.Make("Filter").SetColor(Color.yellow),
                                        XUIDropdown.Make()
                                            .OnValueChanged((_, __) => OnSettingChangedFilter())
                                            .Bind(ref m_FilterDropdown)
                                    )
                                    .SetPadding(0),
                                XUIVLayout.Make(
                                        XUIText.Make("Change type").SetColor(Color.yellow),
                                        XUIDropdown.Make()
                                            .SetOptions(Toggle.S).SetValue(Toggle.ToStr(Model.ChangeType))
                                            .OnValueChanged((_, __) => OnSettingChangedFilter())
                                            .Bind(ref m_ChangeTypeDropdown)
                                    )
                                    .SetPadding(0)
                            )
                            .SetPadding(0)
                            .OnReady(x => x.CSizeFitter.enabled = false)
                            .ForEachDirect<XUIPrimaryButton>(y =>
                            {
                                y.OnReady(x => x.CSizeFitter.horizontalFit =
                                              ContentSizeFitter.FitMode.Unconstrained);
                            })
                    )
                    .SetBackground(true)
                    .OnReady(x =>
                    {
                        x.CSizeFitter.horizontalFit             = ContentSizeFitter.FitMode.Unconstrained;
                        x.HOrVLayoutGroup.childForceExpandWidth = true;
                    }),
                XUIHLayout.Make(
                    XUIPrimaryButton.Make("Test", OnTestButton)
                )
            };

            BuildUIAuto(p_Parent);

            RebuildLists();
            UpdateSelections();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void RebuildLists()
        {
            var l_SceneChoicesText = new List<string> { "<i>None</i>" };

            var l_SourceChoicesText = new List<string> { "<i>None</i>" };
            var l_SourceChoicesItem = new List<SceneItem> { null };

            var l_FilterChoicesText = new List<string> { "<i>None</i>" };
            var l_FilterChoicesItem = new List<SceneItemFilter> { null };

            if (OBSService.Status == OBSService.EStatus.Connected)
            {
                l_SceneChoicesText.AddRange(OBSService.Scenes.Values.Select(x => x.sceneName));

                if (OBSService.TryGetSceneByName(Model.SceneName, out Scene l_Scene))
                {
                    var l_ActiveSource = null as SceneItem;

                    /// Sources
                    for (int l_I = 0; l_I < l_Scene.sceneItems.Count; ++l_I)
                    {
                        SceneItem l_Source = l_Scene.sceneItems[l_I];
                        l_SourceChoicesText.Add(l_Source.sourceName);
                        l_SourceChoicesItem.Add(l_Source);

                        if (l_Source.sourceName == Model.SourceName)
                            l_ActiveSource = l_Source;

                        if (l_Source.SubItems?.Count > 0)
                        {
                            for (int l_Y = 0; l_Y < l_Source.SubItems.Count; ++l_Y)
                            {
                                SceneItem l_SubSource = l_Source.SubItems[l_Y];
                                l_SourceChoicesText.Add($"⟼{l_SubSource.sourceName}");
                                l_SourceChoicesItem.Add(l_SubSource);

                                if (l_Source.sourceName == Model.SourceName)
                                    l_ActiveSource = l_Source;
                            }
                        }
                    }

                    /// Filters
                    if (l_ActiveSource != null)
                    {
                        for (int l_I = 0; l_I < l_ActiveSource.Filters?.Count; ++l_I)
                        {
                            SceneItemFilter l_Filter = l_ActiveSource.Filters[l_I];
                            l_FilterChoicesText.Add(l_Filter.filterName);
                            l_FilterChoicesItem.Add(l_Filter);
                        }
                    }
                }
            }
            else
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");

            m_SceneChoicesText = l_SceneChoicesText;

            m_SourceChoicesText = l_SourceChoicesText;
            m_SourceChoicesItem = l_SourceChoicesItem;

            m_FilterChoicesText = l_FilterChoicesText;
            m_FilterChoicesItem = l_FilterChoicesItem;
        }

        private void UpdateSelections()
        {
            m_SceneDropdown.SetOptions(m_SceneChoicesText, false);
            int l_SceneIdx = m_SceneChoicesText.IndexOf(Model.SceneName);
            if (l_SceneIdx != -1)
                m_SceneDropdown.SetValue(m_SceneChoicesText[l_SceneIdx]);

            m_SourceDropdown.SetOptions(m_SourceChoicesText, false);
            int l_SourceIdx = m_SourceChoicesText.IndexOf(Model.SourceName);
            if (l_SourceIdx != -1)
                m_SourceDropdown.SetValue(m_SourceChoicesText[l_SourceIdx]);

            m_FilterDropdown.SetOptions(m_FilterChoicesText, false);
            int l_FilterIdx = m_FilterChoicesText.IndexOf(Model.FilterName);
            if (l_FilterIdx != -1)
                m_FilterDropdown.SetValue(m_FilterChoicesText[l_FilterIdx]);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChangedScene()
        {
            /// Do not saved if OBS is not connected
            if (OBSService.Status != OBSService.EStatus.Connected)
                return;

            if (Model.SceneName != m_SceneDropdown.Element.GetValue())
            {
                Model.SceneName = m_SceneDropdown.Element.GetValue();
                RebuildLists();
                UpdateSelections();
            }
        }

        private void OnSettingChangedSource()
        {
            /// Do not saved if OBS is not connected
            if (OBSService.Status != OBSService.EStatus.Connected)
                return;

            if (Model.SourceName != m_SourceDropdown.Element.GetValue())
            {
                Model.SourceName = m_SourceDropdown.Element.GetValue();
                RebuildLists();
                UpdateSelections();
            }
        }

        private void OnSettingChangedFilter()
        {
            /// Do not saved if OBS is not connected
            if (OBSService.Status != OBSService.EStatus.Connected)
                return;

            Model.FilterName = m_FilterDropdown.Element.GetValue();
            Model.ChangeType = Toggle.ToEnum(m_ChangeTypeDropdown.Element.GetValue());
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private SceneItemFilter FindSceneItemFilter()
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                return null;
            }

            if (!OBSService.TryGetSceneByName(Model.SceneName, out Scene l_Scene))
            {
                if (Model.SceneName != "<i>None</i>")
                    Service.Multiplexer?.InternalBroadcastSystemMessage(
                        $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_ToggleSource Scene:{Model.SceneName} not found!");

                return null;
            }

            SceneItem l_Source = l_Scene.GetSourceItemByName(Model.SourceName);
            if (l_Source == null)
            {
                IEnumerable<SceneItem> l_Sub =
                    l_Scene.sceneItems.Where(x => x.SubItems != null &&
                                                  x.SubItems.Any(y => y.sourceName == Model.SourceName));
                l_Source = l_Sub.FirstOrDefault()?.SubItems.FirstOrDefault(x => x.sourceName == Model.SourceName) ??
                           null;
            }

            if (l_Source == null)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_ToggleSource Source:{Model.SceneName} not found!");
                return null;
            }

            SceneItemFilter l_Filter = l_Source.Filters?.FirstOrDefault(x => x.filterName == Model.FilterName);
            if (l_Filter == null)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_ToggleSource Filter:{Model.FilterName} not found!");
                return null;
            }

            return l_Filter;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnTestButton()
        {
            SceneItemFilter l_Filter = FindSceneItemFilter();
            if (l_Filter == null)
                return;

            l_Filter.SetEnabled(Model.ChangeType == Toggle.E.Toggle
                                    ? !l_Filter.filterEnabled
                                    : Model.ChangeType == Toggle.E.Enable);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            SceneItemFilter l_Filter = FindSceneItemFilter();
            if (l_Filter == null)
            {
                p_Context.HasActionFailed = true;
                yield break;
            }

            l_Filter.SetEnabled(Model.ChangeType == Toggle.E.Toggle
                                    ? !l_Filter.filterEnabled
                                    : Model.ChangeType == Toggle.E.Enable);

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class OBS_Transition
        : IAction<OBS_Transition, Models.Actions.OBS_Transition>
    {
        private XUIToggle   m_OverrideDuration;
        private XUISlider   m_Duration;
        private XUIToggle   m_OverrideTransition;
        private XUIDropdown m_Transition;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Transition between preview to active";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            var    l_TransitionChoices  = new List<string> { "<i>None</i>" };
            string l_SelectedTransition = "<i>None</i>";

            if (OBSService.Status == OBSService.EStatus.Connected)
                l_TransitionChoices.AddRange(OBSService.Transitions.Values.Select(x => x.transitionName));
            else
            {
                XUIElements = new IXUIElement[]
                {
                    XUIText.Make("OBS is not connected!")
                        .SetColor(Color.red)
                        .SetAlign(TextAlignmentOptions.Center)
                };

                BuildUIAuto(p_Parent);
                return;
            }

            for (int l_I = 0; l_I < l_TransitionChoices.Count; ++l_I)
            {
                if (l_TransitionChoices[l_I] != Model.Transition)
                    continue;

                l_SelectedTransition = l_TransitionChoices[l_I];
                break;
            }

            XUIElements = new IXUIElement[]
            {
                XUIText.Make("Override duration"), XUIToggle.Make()
                    .SetValue(Model.OverrideDuration).OnValueChanged(_ => OnSettingChanged())
                    .Bind(ref m_OverrideDuration),
                XUIText.Make("Duration"), XUISlider.Make()
                    .SetMinValue(0.0f).SetMaxValue(10000.0f).SetIncrements(1.0f).SetInteger(true)
                    .SetValue(Model.Duration).OnValueChanged(_ => OnSettingChanged())
                    .Bind(ref m_Duration),
                XUIText.Make("Override transition"), XUIToggle.Make()
                    .SetValue(Model.OverrideTransition).OnValueChanged(_ => OnSettingChanged())
                    .Bind(ref m_OverrideTransition),
                XUIText.Make("Transition"), XUIDropdown.Make()
                    .SetOptions(l_TransitionChoices).SetValue(l_SelectedTransition)
                    .OnValueChanged((_, __) => OnSettingChanged())
                    .Bind(ref m_Transition),
                XUIPrimaryButton.Make("Test", OnTestButton)
            };

            BuildUIAuto(p_Parent);
            OnSettingChanged();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            /// Do not saved if OBS is not connected
            if (OBSService.Status != OBSService.EStatus.Connected)
                return;

            Model.OverrideDuration   = m_OverrideDuration.Element.GetValue();
            Model.Duration           = (int)m_Duration.Element.GetValue();
            Model.OverrideTransition = m_OverrideTransition.Element.GetValue();
            Model.Transition         = m_Transition.Element.GetValue();

            m_Duration.SetInteractable(Model.OverrideDuration);
            m_Transition.SetInteractable(Model.OverrideTransition);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnTestButton()
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                return;
            }

            var l_Transition = null as Transition;
            if (Model.OverrideTransition && !OBSService.TryGetTransitionByName(Model.Transition, out l_Transition))
            {
                if (Model.Transition != "<i>None</i>")
                    Service.Multiplexer?.InternalBroadcastSystemMessage(
                        $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_Transition Transition:{Model.Transition} not found!");

                return;
            }

            if (Model.OverrideDuration && Model.OverrideTransition)
                OBSService.CustomStudioModeTransition(Model.Duration, l_Transition);
            else if (Model.OverrideDuration)
                OBSService.CustomStudioModeTransition(Model.Duration);
            else if (Model.OverrideTransition)
                OBSService.CustomStudioModeTransition(-1, l_Transition);
            else
                OBSService.CustomStudioModeTransition();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (OBSService.Status != OBSService.EStatus.Connected)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, not connected to OBS!");
                yield break;
            }

            var l_Transition = null as Transition;
            if (Model.OverrideTransition && !OBSService.TryGetTransitionByName(Model.Transition, out l_Transition))
            {
                p_Context.HasActionFailed = true;

                if (Model.Transition != "<i>None</i>")
                    Service.Multiplexer?.InternalBroadcastSystemMessage(
                        $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:OBS_Transition Transition:{Model.Transition} not found!");

                yield return null;
            }

            if (Model.OverrideDuration && Model.OverrideTransition)
                OBSService.CustomStudioModeTransition(Model.Duration, l_Transition);
            else if (Model.OverrideDuration)
                OBSService.CustomStudioModeTransition(Model.Duration);
            else if (Model.OverrideTransition)
                OBSService.CustomStudioModeTransition(-1, l_Transition);
            else
                OBSService.CustomStudioModeTransition();

            yield return null;
        }
    }
}
