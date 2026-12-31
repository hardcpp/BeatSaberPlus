using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using ChatPlexMod_ChatIntegrations.Models.Actions;
using CP_SDK;
using CP_SDK.UI;
using CP_SDK.Unity;
using CP_SDK.XUI;
using UnityEngine;
using UnityEngine.Networking;
using Random = UnityEngine.Random;

namespace ChatPlexMod_ChatIntegrations.Actions
{
    internal class MiscRegistration
    {
        internal static void Register()
        {
            ChatIntegrations.RegisterActionType("Misc_Delay",            () => new Misc_Delay());
            ChatIntegrations.RegisterActionType("Misc_PlaySound",        () => new Misc_PlaySound());
            ChatIntegrations.RegisterActionType("Misc_WaitMenuScene",    () => new Misc_WaitMenuScene());
            ChatIntegrations.RegisterActionType("Misc_WaitPlayingScene", () => new Misc_WaitPlayingScene());
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Misc_Delay
        : IAction<Misc_Delay, Models.Actions.Misc_Delay>
    {
        private XUISlider m_Delay;
        private XUISlider m_DelayMs;
        private XUIToggle m_PreventNextActionsFailure;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Delay next actions";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsVGroup("Delay",
                                         XUISlider.Make()
                                             .SetMinValue(0.0f).SetMaxValue(1200.0f).SetIncrements(1.0f)
                                             .SetFormatter(ValueFormatters.TimeShortBaseSeconds)
                                             .SetValue(Model.Delay)
                                             .OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Delay),
                                         XUISlider.Make()
                                             .SetMinValue(0.0f).SetMaxValue(1000.0f).SetIncrements(1.0f)
                                             .SetFormatter(ValueFormatters.MillisecondsShort)
                                             .SetValue(Model.DelayMs)
                                             .OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_DelayMs)
                ),
                Templates.SettingsHGroup("Prevent next actions failure",
                                         XUIToggle.Make()
                                             .SetValue(Model.PreventNextActionFailure)
                                             .OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_PreventNextActionsFailure)
                ),
                XUIVLayout.Make(
                        XUIText.Make("This actions will delay next actions execution"),
                        XUIText.Make("If prevent next actions failure is enabled,"),
                        XUIText.Make("any failed action won't refund the user")
                    )
                    .SetBackground(true)
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.Delay                    = (uint)m_Delay.Element.GetValue();
            Model.DelayMs                  = (uint)m_DelayMs.Element.GetValue();
            Model.PreventNextActionFailure = m_PreventNextActionsFailure.Element.GetValue();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (Model.PreventNextActionFailure)
                p_Context.PreventNextActionFailure = true;

            yield return new WaitForSecondsRealtime(Model.Delay + (Model.DelayMs / 1000f));
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Misc_PlaySound
        : IAction<Misc_PlaySound, Models.Actions.Misc_PlaySound>
    {
        private XUIDropdown m_Dropdown;
        private XUISlider   m_Volume;
        private XUISlider   m_PitchMin;
        private XUISlider   m_PitchMax;
        private XUIToggle   m_KillOnSceneChange;

        private string      m_PathCache;
        private AudioClip   m_AudioClip;
        private AudioSource m_AudioSource;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Play a sound clip";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override void BuildUI(Transform p_Parent)
        {
            string[] l_Files    = Directory.GetFiles(ChatIntegrations.s_SOUND_CLIPS_ASSETS_PATH, "*.ogg");
            var      l_Choices  = new List<string> { "<i>None</i>" };
            string   l_Selected = "<i>None</i>";

            foreach (string l_CurrentFile in l_Files)
            {
                string l_Filtered = Path.GetFileName(l_CurrentFile);
                l_Choices.Add(l_Filtered);

                if (l_Filtered == Model.BaseValue)
                    l_Selected = l_Filtered;
            }

            XUIElements = new[]
            {
                Templates.SettingsHGroup("Sound clip",
                                         XUIDropdown.Make()
                                             .SetOptions(l_Choices).SetValue(l_Selected)
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_Dropdown)
                ),
                Templates.SettingsHGroup("Volume",
                                         XUISlider.Make()
                                             .SetMinValue(0.0f).SetMaxValue(1.0f).SetIncrements(0.01f)
                                             .SetFormatter(ValueFormatters.Percentage)
                                             .SetValue(Model.Volume).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Volume)
                ),
                Templates.SettingsHGroup("Pitch min/max",
                                         XUISlider.Make()
                                             .SetMinValue(0.0f).SetMaxValue(2.0f).SetIncrements(0.01f)
                                             .SetFormatter(ValueFormatters.Percentage)
                                             .SetValue(Model.PitchMin).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_PitchMin),
                                         XUISlider.Make()
                                             .SetMinValue(0.0f).SetMaxValue(2.0f).SetIncrements(0.01f)
                                             .SetFormatter(ValueFormatters.Percentage)
                                             .SetValue(Model.PitchMax).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_PitchMax)
                ),
                Templates.SettingsHGroup("Kill on scene switch?",
                                         XUIToggle.Make()
                                             .SetValue(Model.KillOnSceneSwitch).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_KillOnSceneChange)
                ),
                XUIPrimaryButton.Make("Test", OnTestButton)
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            if (Model.BaseValue != m_Dropdown.Element.GetValue())
            {
                m_PathCache = null;
                m_AudioClip = null;
            }

            Model.BaseValue         = m_Dropdown.Element.GetValue();
            Model.Volume            = m_Volume.Element.GetValue();
            Model.PitchMin          = m_PitchMin.Element.GetValue();
            Model.PitchMax          = m_PitchMax.Element.GetValue();
            Model.KillOnSceneSwitch = m_KillOnSceneChange.Element.GetValue();

            if (Model.BaseValue == "<i>None</i>")
                Model.BaseValue = "";
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnTestButton() => MTCoroutineStarter.Start(Eval(null));

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (Model.BaseValue != null)
            {
                if (m_PathCache == null)
                    m_PathCache = Path.Combine(Environment.CurrentDirectory, ChatIntegrations.s_SOUND_CLIPS_ASSETS_PATH,
                                               Model.BaseValue);

                yield return PlayAudioClip(m_PathCache);
            }
            else if (p_Context != null)
                p_Context.HasActionFailed = true;

            yield return null;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private IEnumerator PlayAudioClip(string p_File)
        {
            if (m_AudioClip == null && File.Exists(p_File))
            {
                UnityWebRequest l_Song = UnityWebRequestMultimedia.GetAudioClip(p_File, AudioType.OGGVORBIS);
                yield return l_Song.SendWebRequest();

                AudioClip l_Clip = null;
                try
                {
                    ((DownloadHandlerAudioClip)l_Song.downloadHandler).streamAudio = true;
                    l_Clip = DownloadHandlerAudioClip.GetContent(l_Song);

                    if (l_Clip == null)
                    {
                        Logger.Instance.Debug(
                            "[ChatPlexMod_ChatIntegrations.Actions][Misc_PlaySound.PlayAudioClip] No audio found!");
                        yield break;
                    }
                }
                catch (Exception p_Exception)
                {
                    Logger.Instance.Error(
                        "[ChatPlexMod_ChatIntegrations.Actions][Misc_PlaySound.PlayAudioClip] Can't load audio! Exception: ");
                    Logger.Instance.Error(p_Exception);

                    yield break;
                }

                yield return new WaitUntil(() => l_Clip);

                m_AudioClip = l_Clip;
            }

            if (m_AudioClip != null)
            {
                if (m_AudioSource == null || !m_AudioSource)
                {
                    m_AudioSource = new GameObject("BSP_CI_Misc_PlaySound").AddComponent<AudioSource>();
                    m_AudioSource.loop = false;
                    m_AudioSource.spatialize = false;
                    m_AudioSource.playOnAwake = false;
                    m_AudioSource.ignoreListenerPause = true;

                    if (!Model.KillOnSceneSwitch)
                        GameObject.DontDestroyOnLoad(m_AudioSource);
                }

                m_AudioSource.clip   = m_AudioClip;
                m_AudioSource.volume = Model.Volume;
                m_AudioSource.pitch  = Random.Range(Model.PitchMin, Model.PitchMax);
                m_AudioSource.Play();
            }
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Misc_WaitMenuScene
        : IAction<Misc_WaitMenuScene, WaitMenuScene>
    {
        private XUIToggle m_PreventNextActionsFailure;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Wait for menu scene";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Prevent next actions failure",
                                         XUIToggle.Make()
                                             .SetValue(Model.PreventNextActionFailure)
                                             .OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_PreventNextActionsFailure)
                ),
                XUIVLayout.Make(
                        XUIText.Make("This actions will delay next actions execution"),
                        XUIText.Make("until we reach the menu scene")
                    )
                    .SetBackground(true)
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
            => Model.PreventNextActionFailure = m_PreventNextActionsFailure.Element.GetValue();

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (Model.PreventNextActionFailure)
                p_Context.PreventNextActionFailure = true;

            yield return new WaitUntil(() => ChatPlexSDK.ActiveGenericScene == EGenericScene.Menu);
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Misc_WaitPlayingScene
        : IAction<Misc_WaitPlayingScene, WaitPlayingScene>
    {
        private XUIToggle m_PreventNextActionsFailure;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description   => "Wait for playing scene";
        public override string UIPlaceHolder => "Wait for playing scene";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Prevent next actions failure",
                                         XUIToggle.Make()
                                             .SetValue(Model.PreventNextActionFailure)
                                             .OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_PreventNextActionsFailure)
                ),
                XUIVLayout.Make(
                        XUIText.Make("This actions will delay next actions execution"),
                        XUIText.Make("until we reach the playing scene")
                    )
                    .SetBackground(true)
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
            => Model.PreventNextActionFailure = m_PreventNextActionsFailure.Element.GetValue();

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (Model.PreventNextActionFailure)
                p_Context.PreventNextActionFailure = true;

            yield return new WaitUntil(() => ChatPlexSDK.ActiveGenericScene == EGenericScene.Playing);
        }
    }
}
