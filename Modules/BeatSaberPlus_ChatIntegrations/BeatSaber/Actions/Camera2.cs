using System.Collections;
using System.Collections.Generic;
using ChatPlexMod_ChatIntegrations.Enums;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using CP_SDK.Chat;
using CP_SDK.XUI;
using UnityEngine;

namespace BeatSaberPlus_ChatIntegrations.BeatSaber.Actions
{
    public class Camera2_SwitchToDefaultScene
        : IAction<Camera2_SwitchToDefaultScene, Action>
    {
        public override string Description             => "Switch to default camera2 scene";
        public override string UIPlaceHolder           => "Switch to default camera2 scene";
        public override bool   UIPlaceHolderTestButton => true;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        protected override void OnUIPlaceholderTestButton()
        {
            if (!ModPresence.Camera2)
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, Camera2 mod is missing!");

#if !NO_CAMERA2
            Camera2.SDK.Scenes.ShowNormalScene();
#endif
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (!ModPresence.Camera2)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, Camera2 mod is missing!");
                yield break;
            }

#if !NO_CAMERA2
            Camera2.SDK.Scenes.ShowNormalScene();
#endif

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Camera2_SwitchToScene
        : IAction<Camera2_SwitchToScene, Models.Actions.Camera2_SwitchToScene>
    {
        private XUIDropdown m_Scene;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Change active Camera2 scene";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            var    l_Choices        = new List<string> { "<i>None</i>" };
            string l_SelectedChoice = "<i>None</i>";

            if (ModPresence.Camera2)
            {
#if !NO_CAMERA2
                l_Choices = Camera2.SDK.Scenes.customScenes.Select(x => x.Key).ToList<string>();
#endif

                if (l_Choices.Count == 0)
                    l_Choices.Add("<i>None</i>");
            }
            else if (!ModPresence.Camera2)
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, Camera2 mod is missing!");

            for (int l_I = 0; l_I < l_Choices.Count; ++l_I)
            {
                if (l_Choices[l_I] != Model.SceneName)
                    continue;

                l_SelectedChoice = l_Choices[l_I];
                break;
            }

            XUIElements = new[]
            {
                Templates.SettingsHGroup("Scene",
                                         XUIDropdown.Make()
                                             .SetOptions(l_Choices).SetValue(l_SelectedChoice)
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_Scene)
                ),
                XUIPrimaryButton.Make("Test", OnTestButton)
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged() => Model.SceneName = m_Scene.Element.GetValue();

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnTestButton()
        {
            if (!ModPresence.Camera2)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, Camera2 mod is missing!");
                return;
            }

#if !NO_CAMERA2
            if (Camera2.SDK.Scenes.customScenes.ContainsKey(Model.SceneName))
                Camera2.SDK.Scenes.SwitchToCustomScene(Model.SceneName);
            else
#endif
            Service.Multiplexer?.InternalBroadcastSystemMessage(
                $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:Camera2_SwitchToScene Scene:{Model.SceneName} not found!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (!ModPresence.Camera2)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, Camera2 mod is missing!");
                yield break;
            }

#if !NO_CAMERA2
            if (Camera2.SDK.Scenes.customScenes.ContainsKey(Model.SceneName))
                Camera2.SDK.Scenes.SwitchToCustomScene(Model.SceneName);
            else
#endif
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:Camera2_SwitchToScene Scene:{Model.SceneName} not found!");
            }

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Camera2_ToggleCamera
        : IAction<Camera2_ToggleCamera, Models.Actions.Camera2_ToggleCamera>
    {
        private XUIDropdown m_Camera;
        private XUIDropdown m_ChangeType;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Toggle Camera2 camera visibility";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            var    l_Choices        = new List<string> { "<i>None</i>" };
            string l_SelectedChoice = "<i>None</i>";
#if !NO_CAMERA2
            if (ModPresence.Camera2)
                l_Choices = Camera2.SDK.Cameras.available.ToList<string>();
            else
#endif
            Service.Multiplexer?.InternalBroadcastSystemMessage(
                "ChatIntegrations: Action failed, Camera2 mod is missing!");

            for (int l_I = 0; l_I < l_Choices.Count; ++l_I)
            {
                if (l_Choices[l_I] != Model.CameraName)
                    continue;

                l_SelectedChoice = l_Choices[l_I];
                break;
            }

            XUIElements = new[]
            {
                Templates.SettingsHGroup("Camera",
                                         XUIDropdown.Make()
                                             .SetOptions(l_Choices).SetValue(l_SelectedChoice)
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_Camera)
                ),
                Templates.SettingsHGroup("Change type",
                                         XUIDropdown.Make()
                                             .SetOptions(Toggle.S).SetValue(Toggle.ToStr(Model.ChangeType))
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_ChangeType)
                ),
                XUIPrimaryButton.Make("Test", OnTestButton)
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.CameraName = m_Camera.Element.GetValue();
            Model.ChangeType = Toggle.ToEnum(m_ChangeType.Element.GetValue());
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnTestButton()
        {
            if (!ModPresence.Camera2)
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, Camera2 mod is missing!");
                return;
            }

#if !NO_CAMERA2
            if (Camera2.SDK.Cameras.available.Contains(Model.CameraName))
            {
                switch (Model.ChangeType)
                {
                    case ChatPlexMod_ChatIntegrations.Enums.Toggle.E.Toggle:
                        Camera2.SDK.Cameras.SetCameraActive(Model.CameraName, !Camera2.SDK.Cameras.active.Contains(Model.CameraName));
                        break;
                    case ChatPlexMod_ChatIntegrations.Enums.Toggle.E.Enable:
                        Camera2.SDK.Cameras.SetCameraActive(Model.CameraName, true);
                        break;
                    case ChatPlexMod_ChatIntegrations.Enums.Toggle.E.Disable:
                        Camera2.SDK.Cameras.SetCameraActive(Model.CameraName, false);
                        break;
                }
            }
            else
#endif
            {
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:Camera2_ToggleCamera Camera:{Model.CameraName} not found!");
            }
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (!ModPresence.Camera2)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, Camera2 mod is missing!");
                yield break;
            }

#if !NO_CAMERA2
            if (Camera2.SDK.Cameras.available.Contains(Model.CameraName))
            {
                switch (Model.ChangeType)
                {
                    case ChatPlexMod_ChatIntegrations.Enums.Toggle.E.Toggle:
                        Camera2.SDK.Cameras.SetCameraActive(Model.CameraName, !Camera2.SDK.Cameras.active.Contains(Model.CameraName));
                        break;
                    case ChatPlexMod_ChatIntegrations.Enums.Toggle.E.Enable:
                        Camera2.SDK.Cameras.SetCameraActive(Model.CameraName, true);
                        break;
                    case ChatPlexMod_ChatIntegrations.Enums.Toggle.E.Disable:
                        Camera2.SDK.Cameras.SetCameraActive(Model.CameraName, false);
                        break;
                }
            }
            else
#endif
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    $"ChatIntegrations: Event:{Event.GenericModel.Name} Action:Camera2_ToggleCamera Camera:{Model.CameraName} not found!");
            }

            yield return null;
        }
    }
}
