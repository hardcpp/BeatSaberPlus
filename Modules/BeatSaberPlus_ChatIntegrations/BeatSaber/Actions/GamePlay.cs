using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BeatSaberPlus_ChatIntegrations.BeatSaber.Enums;
using BeatSaberPlus_GameTweaker.Patches;
using BeatSaberPlus_GameTweaker.Patches.Lights;
using BeatSaberPlus_NoteTweaker.Patches;
using ChatPlexMod_ChatIntegrations.Enums;
using ChatPlexMod_ChatIntegrations.Events;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using CP_SDK_BS.Game;
using CP_SDK.Chat;
using CP_SDK.UI;
using CP_SDK.Unity.Extensions;
using CP_SDK.XUI;
using UnityEngine;
using Action = ChatPlexMod_ChatIntegrations.Models.Action;
using Random = UnityEngine.Random;

namespace BeatSaberPlus_ChatIntegrations.BeatSaber.Actions
{
    public class GamePlay_ChangeBombColor
        : IAction<GamePlay_ChangeBombColor, Models.Actions.GamePlay_ChangeBombColor>
    {
        private XUIDropdown   m_ValueSource;
        private XUIColorInput m_Color;
        private XUIToggle     m_SendMessage;

        private Color? m_ColorCache;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Change bomb color";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            var l_Choices = new List<string>(ValueSource.S);
            if (Event.GetType() != typeof(ChatCommand)
             && Event.GetType() != typeof(ChatPointsReward))
                l_Choices.Remove(ValueSource.ToStr(ValueSource.E.Event));

            XUIElements = new[]
            {
                Templates.SettingsHGroup("Value source",
                                         XUIDropdown.Make()
                                             .SetOptions(l_Choices).SetValue(ValueSource.ToStr(Model.ValueSource))
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_ValueSource)
                ),
                Templates.SettingsHGroup("User color",
                                         XUIColorInput.Make()
                                             .SetValue(ColorU.ToUnityColor(Model.Color))
                                             .OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Color)
                ),
                Templates.SettingsHGroup("Send chat message?",
                                         XUIToggle.Make()
                                             .SetValue(Model.SendChatMessage).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_SendMessage)
                )
            };

            BuildUIAuto(p_Parent);

            OnSettingChanged();

            if (!ModulePresence.NoteTweaker)
                Service.Multiplexer?.InternalBroadcastSystemMessage("ChatIntegrations: NoteTweaker module is missing!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            m_ColorCache = m_Color.Element.GetValue();

            Model.ValueSource     = ValueSource.ToEnum(m_ValueSource.Element.GetValue());
            Model.Color           = ColorU.ToHexRGB(m_ColorCache.Value);
            Model.SendChatMessage = m_SendMessage.Element.GetValue();

            m_Color.SetInteractable(Model.ValueSource == ValueSource.E.User);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (!ModulePresence.NoteTweaker)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, NoteTweaker module is missing!");
                yield break;
            }

            bool l_Failed = true;
            if (Logic.ActiveScene == Logic.ESceneType.Playing
             || Model.ValueSource == ValueSource.E.Config)
            {
                if (Model.ValueSource == ValueSource.E.Config)
                {
                    PBombNoteController.SetBombColorOverride(false, Color.black);

                    if (Model.SendChatMessage && p_Context.ChatService != null && p_Context.Channel != null &&
                        p_Context.User                                 != null)
                        p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                              $"! @{p_Context.User.DisplayName} bomb color is back to default!");

                    l_Failed = false;
                }
                else
                {
                    string l_Hex = Model.Color;

                    if (Model.ValueSource == ValueSource.E.Random)
                    {
                        m_ColorCache = Random.ColorHSV();
                        l_Hex        = ColorU.ToHexRGB(m_ColorCache.Value);
                    }
                    else if (Model.ValueSource == ValueSource.E.Event &&
                             (p_Context.Message != null || p_Context.PointsEvent != null)) /// Event user input
                    {
                        string   l_Src   = (p_Context.Message?.Message ?? p_Context.PointsEvent?.UserInput) ?? "";
                        string[] l_Parts = l_Src.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (l_Parts.Length >= 1
                         && ColorU.TryToUnityColor(l_Parts[l_Parts.Length - 1], out Color l_LeftColor))
                        {
                            m_ColorCache = l_LeftColor;
                            l_Hex        = l_Parts[l_Parts.Length - 2];
                            l_Failed     = false;
                        }
                        else if (p_Context.ChatService != null && p_Context.Channel != null && p_Context.User != null)
                            p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                                  $"! @{p_Context.User.DisplayName} the syntax is: #HEXCOLOR");
                    }
                    else if (Model.ValueSource == ValueSource.E.User)
                    {
                        l_Failed = false;
                        EnsureColorCache();
                    }

                    if (!l_Failed)
                    {
                        PBombNoteController.SetBombColorOverride(true, m_ColorCache.Value);

                        if (Model.SendChatMessage && p_Context.ChatService != null && p_Context.Channel != null &&
                            p_Context.User                                 != null)
                            p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                                  $"! @{p_Context.User.DisplayName} bomb color is changed to {l_Hex}");
                    }
                }
            }

            if (l_Failed)
                p_Context.HasActionFailed = true;

            yield return null;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void EnsureColorCache()
        {
            if (m_ColorCache.HasValue)
                return;

            m_ColorCache = ColorU.ToUnityColor(Model.Color);
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_ChangeBombScale
        : IAction<GamePlay_ChangeBombScale, Models.Actions.GamePlay_ChangeBombScale>
    {
        private XUIDropdown m_ValueSource;
        private XUISlider   m_UserValue;
        private XUISlider   m_Min;
        private XUISlider   m_Max;
        private XUIToggle   m_SendMessage;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Choose a random bomb scale";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Value source",
                                         XUIDropdown.Make()
                                             .SetOptions(ValueSource.S).SetValue(ValueSource.ToStr(Model.ValueSource))
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_ValueSource)
                ),
                Templates.SettingsHGroup("User value",
                                         XUISlider.Make()
                                             .SetMinValue(0.4f).SetMaxValue(1.5f).SetIncrements(0.01f)
                                             .SetFormatter(ValueFormatters.Percentage)
                                             .SetValue(Model.UserValue).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_UserValue)
                ),
                Templates.SettingsHGroup("Random/Event value min/max",
                                         XUISlider.Make()
                                             .SetMinValue(0.4f).SetMaxValue(1.5f).SetIncrements(0.01f)
                                             .SetFormatter(ValueFormatters.Percentage)
                                             .SetValue(Model.Min).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Min),
                                         XUISlider.Make()
                                             .SetMinValue(0.4f).SetMaxValue(1.5f).SetIncrements(0.01f)
                                             .SetFormatter(ValueFormatters.Percentage)
                                             .SetValue(Model.Max).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Max)
                ),
                Templates.SettingsHGroup("Send chat message?",
                                         XUIToggle.Make()
                                             .SetValue(Model.SendChatMessage).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_SendMessage)
                )
            };

            BuildUIAuto(p_Parent);

            OnSettingChanged();

            if (!ModulePresence.GameTweaker)
                Service.Multiplexer?.InternalBroadcastSystemMessage("ChatIntegrations: GameTweaker module is missing!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.ValueSource     = ValueSource.ToEnum(m_ValueSource.Element.GetValue());
            Model.UserValue       = m_UserValue.Element.GetValue();
            Model.Min             = m_Min.Element.GetValue();
            Model.Max             = m_Max.Element.GetValue();
            Model.SendChatMessage = m_SendMessage.Element.GetValue();

            m_UserValue.SetInteractable(Model.ValueSource == ValueSource.E.User);
            m_Min.SetInteractable(Model.ValueSource == ValueSource.E.Random ||
                                  Model.ValueSource == ValueSource.E.Event);
            m_Max.SetInteractable(Model.ValueSource == ValueSource.E.Random ||
                                  Model.ValueSource == ValueSource.E.Event);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (!ModulePresence.NoteTweaker)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, NoteTweaker module is missing!");
                yield break;
            }

            bool l_Failed = true;
            if (Logic.ActiveScene == Logic.ESceneType.Playing
             || Model.ValueSource == ValueSource.E.Config)
            {
                if (Model.ValueSource == ValueSource.E.Config)
                {
                    PBombNoteController.SetTemp(false, 0f);

                    if (Model.SendChatMessage && p_Context.ChatService != null && p_Context.Channel != null &&
                        p_Context.User                                 != null)
                        p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                              $"! @{p_Context.User.DisplayName} note scale was set to default");
                }
                else
                {
                    float l_NewValue = 0f;

                    /// Random
                    if (Model.ValueSource == ValueSource.E.Random)
                        l_NewValue = Random.Range(Model.Min, Model.Max);
                    /// User input
                    else if (Model.ValueSource == ValueSource.E.User)
                        l_NewValue = Model.UserValue;
                    /// Event input
                    else if (Model.ValueSource == ValueSource.E.Event)
                    {
                        (EValueType, string) l_FirstInteger = p_Context.GetFirstValueOfType(EValueType.Integer);
                        float                l_EventInput   = 1f;

                        if (l_FirstInteger != default &&
                            p_Context.GetIntegerValue(l_FirstInteger.Item2, out long? l_ContextVar))
                        {
                            l_EventInput = l_ContextVar.Value / 100.0f;
                            l_EventInput = Mathf.Max(Model.Min, l_EventInput);
                            l_EventInput = Mathf.Min(Model.Max, l_EventInput);
                        }

                        l_NewValue = l_EventInput;
                    }

                    PBombNoteController.SetTemp(true, l_NewValue);

                    if (Model.SendChatMessage && p_Context.ChatService != null && p_Context.Channel != null &&
                        p_Context.User                                 != null)
                        p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                              $"! @{p_Context.User.DisplayName} bomb scale was set to {Mathf.RoundToInt(l_NewValue * 100f)}%");
                }

                l_Failed = false;
            }

            if (l_Failed)
            {
                if (Model.SendChatMessage && p_Context.ChatService != null && p_Context.Channel != null &&
                    p_Context.User                                 != null)
                    p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                          $"! @{p_Context.User.DisplayName} no map is currently played!");

                p_Context.HasActionFailed = true;
            }

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_ChangeDebris
        : IAction<GamePlay_ChangeDebris, Models.Actions.GamePlay_ChangeDebris>
    {
        private XUIToggle m_Debris;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Turn on or off debris";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Enable debris",
                                         XUIToggle.Make()
                                             .SetValue(Model.Debris).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Debris)
                )
            };

            BuildUIAuto(p_Parent);

            if (!ModulePresence.GameTweaker)
                View.ShowMessageModal("GameTweaker module is missing!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
            => Model.Debris = m_Debris.Element.GetValue();

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (!ModulePresence.GameTweaker)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, GameTweaker module is missing!");
                yield break;
            }

            if (Logic.ActiveScene == Logic.ESceneType.Playing)
                PNoteDebrisSpawner.SetTemp(!Model.Debris);
            else
                p_Context.HasActionFailed = true;

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_ChangeLightIntensity
        : IAction<GamePlay_ChangeLightIntensity, Models.Actions.GamePlay_ChangeLightIntensity>
    {
        private XUIDropdown m_ValueSource;
        private XUISlider   m_UserValue;
        private XUISlider   m_Min;
        private XUISlider   m_Max;
        private XUIToggle   m_SendMessage;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Choose a random light intensity";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Value source",
                                         XUIDropdown.Make()
                                             .SetOptions(ValueSource.S).SetValue(ValueSource.ToStr(Model.ValueSource))
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_ValueSource)
                ),
                Templates.SettingsHGroup("User value",
                                         XUISlider.Make()
                                             .SetMinValue(0.0f).SetMaxValue(20.0f).SetIncrements(0.01f)
                                             .SetFormatter(ValueFormatters.Percentage)
                                             .SetValue(Model.UserValue).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_UserValue)
                ),
                Templates.SettingsHGroup("Random/Event value min/max",
                                         XUISlider.Make()
                                             .SetMinValue(0.0f).SetMaxValue(20.0f).SetIncrements(0.01f)
                                             .SetFormatter(ValueFormatters.Percentage)
                                             .SetValue(Model.Min).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Min),
                                         XUISlider.Make()
                                             .SetMinValue(0.0f).SetMaxValue(20.0f).SetIncrements(0.01f)
                                             .SetFormatter(ValueFormatters.Percentage)
                                             .SetValue(Model.Max).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Max)
                ),
                Templates.SettingsHGroup("Send chat message?",
                                         XUIToggle.Make()
                                             .SetValue(Model.SendChatMessage).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_SendMessage)
                )
            };

            BuildUIAuto(p_Parent);

            OnSettingChanged();

            if (!ModulePresence.GameTweaker)
                Service.Multiplexer?.InternalBroadcastSystemMessage("ChatIntegrations: GameTweaker module is missing!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.ValueSource     = ValueSource.ToEnum(m_ValueSource.Element.GetValue());
            Model.UserValue       = m_UserValue.Element.GetValue();
            Model.Min             = m_Min.Element.GetValue();
            Model.Max             = m_Max.Element.GetValue();
            Model.SendChatMessage = m_SendMessage.Element.GetValue();

            m_UserValue.SetInteractable(Model.ValueSource == ValueSource.E.User);
            m_Min.SetInteractable(Model.ValueSource == ValueSource.E.Random ||
                                  Model.ValueSource == ValueSource.E.Event);
            m_Max.SetInteractable(Model.ValueSource == ValueSource.E.Random ||
                                  Model.ValueSource == ValueSource.E.Event);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (!ModulePresence.GameTweaker)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, GameTweaker module is missing!");
                yield break;
            }

            bool l_Failed = true;
            if (Logic.ActiveScene == Logic.ESceneType.Playing)
            {
                BeatmapDifficulty? l_Level = Logic.LevelData?.Data?.beatmapKey.difficulty;
                EnvironmentEffectsFilterPreset? l_Effects = l_Level == BeatmapDifficulty.ExpertPlus
                    ? Logic.LevelData?.Data?.playerSpecificSettings?.environmentEffectsFilterExpertPlusPreset
                    : Logic.LevelData?.Data?.playerSpecificSettings?.environmentEffectsFilterDefaultPreset;

                if (l_Effects != EnvironmentEffectsFilterPreset.NoEffects)
                {
                    if (Model.ValueSource == ValueSource.E.Config)
                    {
                        PLightsPatches.SetFromConfig();

                        if (Model.SendChatMessage && p_Context.ChatService != null && p_Context.Channel != null &&
                            p_Context.User                                 != null)
                            p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                                  $"! @{p_Context.User.DisplayName} lights was set to default");
                    }
                    else
                    {
                        float l_NewValue = 0f;

                        /// Random
                        if (Model.ValueSource == ValueSource.E.Random)
                            l_NewValue = Random.Range(Model.Min, Model.Max);
                        /// User input
                        else if (Model.ValueSource == ValueSource.E.User)
                            l_NewValue = Model.UserValue;
                        /// Event input
                        else if (Model.ValueSource == ValueSource.E.Event)
                        {
                            (EValueType, string) l_FirstInteger = p_Context.GetFirstValueOfType(EValueType.Integer);
                            float                l_EventInput   = 1f;

                            if (l_FirstInteger != default &&
                                p_Context.GetIntegerValue(l_FirstInteger.Item2, out long? l_ContextVar))
                            {
                                l_EventInput = l_ContextVar.Value / 100.0f;
                                l_EventInput = Mathf.Max(Model.Min, l_EventInput);
                                l_EventInput = Mathf.Min(Model.Max, l_EventInput);
                            }

                            l_NewValue = l_EventInput;
                        }

                        PLightsPatches.SetTempLightIntensity(l_NewValue);

                        if (Model.SendChatMessage && p_Context.ChatService != null && p_Context.Channel != null &&
                            p_Context.User                                 != null)
                            p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                                  $"! @{p_Context.User.DisplayName} lights was set to {Mathf.RoundToInt(l_NewValue * 100f)}%");
                    }

                    l_Failed = false;
                }
            }

            if (l_Failed)
            {
                if (Model.SendChatMessage && p_Context.ChatService != null && p_Context.Channel != null &&
                    p_Context.User                                 != null)
                    p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                          $"! @{p_Context.User.DisplayName} no map is currently played!");

                p_Context.HasActionFailed = true;
            }

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_ChangeMusicVolume
        : IAction<GamePlay_ChangeMusicVolume, Models.Actions.GamePlay_ChangeMusicVolume>
    {
        private XUIDropdown m_ValueSource;
        private XUISlider   m_UserValue;
        private XUISlider   m_Min;
        private XUISlider   m_Max;
        private XUIToggle   m_SendMessage;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Choose a random volume music";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Value source",
                                         XUIDropdown.Make()
                                             .SetOptions(ValueSource.S).SetValue(ValueSource.ToStr(Model.ValueSource))
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_ValueSource)
                ),
                Templates.SettingsHGroup("User value",
                                         XUISlider.Make()
                                             .SetMinValue(0.0f).SetMaxValue(1.0f).SetIncrements(0.01f)
                                             .SetFormatter(ValueFormatters.Percentage)
                                             .SetValue(Model.UserValue).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_UserValue)
                ),
                Templates.SettingsHGroup("Random/Event value min/max",
                                         XUISlider.Make()
                                             .SetMinValue(0.0f).SetMaxValue(1.0f).SetIncrements(0.01f)
                                             .SetFormatter(ValueFormatters.Percentage)
                                             .SetValue(Model.Min).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Min),
                                         XUISlider.Make()
                                             .SetMinValue(0.0f).SetMaxValue(1.0f).SetIncrements(0.01f)
                                             .SetFormatter(ValueFormatters.Percentage)
                                             .SetValue(Model.Max).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Max)
                ),
                Templates.SettingsHGroup("Send chat message?",
                                         XUIToggle.Make()
                                             .SetValue(Model.SendChatMessage).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_SendMessage)
                )
            };

            BuildUIAuto(p_Parent);

            OnSettingChanged();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.ValueSource     = ValueSource.ToEnum(m_ValueSource.Element.GetValue());
            Model.UserValue       = m_UserValue.Element.GetValue();
            Model.Min             = m_Min.Element.GetValue();
            Model.Max             = m_Max.Element.GetValue();
            Model.SendChatMessage = m_SendMessage.Element.GetValue();

            m_UserValue.SetInteractable(Model.ValueSource == ValueSource.E.User);
            m_Min.SetInteractable(Model.ValueSource == ValueSource.E.Random ||
                                  Model.ValueSource == ValueSource.E.Event);
            m_Max.SetInteractable(Model.ValueSource == ValueSource.E.Random ||
                                  Model.ValueSource == ValueSource.E.Event);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (Logic.ActiveScene == Logic.ESceneType.Playing)
            {
                float l_NewValue = 1f;
                AudioTimeSyncController l_AudioTimeSyncController =
                    Resources.FindObjectsOfTypeAll<AudioTimeSyncController>().FirstOrDefault();

                if (l_AudioTimeSyncController != null && l_AudioTimeSyncController)
                {
                    /// Random
                    if (Model.ValueSource == ValueSource.E.Random)
                        l_NewValue = Random.Range(Model.Min, Model.Max);
                    /// User input
                    else if (Model.ValueSource == ValueSource.E.User)
                        l_NewValue = Model.UserValue;
                    /// Event input
                    else if (Model.ValueSource == ValueSource.E.Event)
                    {
                        (EValueType, string) l_FirstInteger = p_Context.GetFirstValueOfType(EValueType.Integer);
                        float                l_EventInput   = 1f;

                        if (l_FirstInteger != default &&
                            p_Context.GetIntegerValue(l_FirstInteger.Item2, out long? l_ContextVar))
                        {
                            l_EventInput = l_ContextVar.Value / 100.0f;
                            l_EventInput = Mathf.Max(Model.Min, l_EventInput);
                            l_EventInput = Mathf.Min(Model.Max, l_EventInput);
                        }

                        l_NewValue = l_EventInput;
                    }

                    l_AudioTimeSyncController._audioSource.volume = l_NewValue;

                    if (Model.SendChatMessage && p_Context.ChatService != null && p_Context.Channel != null &&
                        p_Context.User                                 != null)
                        p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                              $"! @{p_Context.User.DisplayName} music volume was set to {Mathf.RoundToInt(l_NewValue * 100f)}]%");
                }
            }
            else
                p_Context.HasActionFailed = true;

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_ChangeNoteColors
        : IAction<GamePlay_ChangeNoteColors, Models.Actions.GamePlay_ChangeNoteColors>
    {
        private XUIDropdown   m_ValueSource;
        private XUIColorInput m_LeftColor;
        private XUIColorInput m_RightColor;
        private XUIToggle     m_SendMessage;

        private Color? m_LeftColorCache;
        private Color? m_RightColorCache;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Change notes colors";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            var l_Choices = new List<string>(ValueSource.S);
            if (Event.GetType() != typeof(ChatCommand)
             && Event.GetType() != typeof(ChatPointsReward))
                l_Choices.Remove(ValueSource.ToStr(ValueSource.E.Event));

            XUIElements = new[]
            {
                Templates.SettingsHGroup("Value source",
                                         XUIDropdown.Make()
                                             .SetOptions(l_Choices).SetValue(ValueSource.ToStr(Model.ValueSource))
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_ValueSource)
                ),
                Templates.SettingsHGroup("Left/Right user color",
                                         XUIColorInput.Make()
                                             .SetValue(ColorU.ToUnityColor(Model.Left))
                                             .OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_LeftColor),
                                         XUIColorInput.Make()
                                             .SetValue(ColorU.ToUnityColor(Model.Right))
                                             .OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_RightColor)
                ),
                Templates.SettingsHGroup("Send chat message?",
                                         XUIToggle.Make()
                                             .SetValue(Model.SendChatMessage).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_SendMessage)
                )
            };

            BuildUIAuto(p_Parent);

            OnSettingChanged();

            if (!ModulePresence.NoteTweaker)
                Service.Multiplexer?.InternalBroadcastSystemMessage("ChatIntegrations: NoteTweaker module is missing!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.ValueSource     = ValueSource.ToEnum(m_ValueSource.Element.GetValue());
            m_LeftColorCache      = m_LeftColor.Element.GetValue();
            m_RightColorCache     = m_RightColor.Element.GetValue();
            Model.SendChatMessage = m_SendMessage.Element.GetValue();

            Model.Left  = ColorU.ToHexRGB(m_LeftColorCache.Value);
            Model.Right = ColorU.ToHexRGB(m_RightColorCache.Value);

            m_LeftColor.SetInteractable(Model.ValueSource  == ValueSource.E.User);
            m_RightColor.SetInteractable(Model.ValueSource == ValueSource.E.User);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (!ModulePresence.NoteTweaker)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, NoteTweaker module is missing!");
                yield break;
            }

            bool l_Failed = true;
            if (Logic.ActiveScene == Logic.ESceneType.Playing
             || Model.ValueSource == ValueSource.E.Config)
            {
                if (Model.ValueSource == ValueSource.E.Config)
                {
                    PColorNoteVisuals.SetBlockColorOverride(false, Color.black, Color.black);
                    PatchSabers(true);

                    if (Model.SendChatMessage && p_Context.ChatService != null && p_Context.Channel != null &&
                        p_Context.User                                 != null)
                        p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                              $"! @{p_Context.User.DisplayName} colors are back to default!");

                    l_Failed = false;
                }
                else
                {
                    string l_LeftHex  = Model.Left;
                    string l_RightHex = Model.Right;

                    if (Model.ValueSource == ValueSource.E.Random)
                    {
                        m_LeftColorCache  = Random.ColorHSV();
                        m_RightColorCache = Random.ColorHSV();

                        l_LeftHex  = ColorU.ToHexRGB(m_LeftColorCache.Value);
                        l_RightHex = ColorU.ToHexRGB(m_RightColorCache.Value);
                    }
                    else if (Model.ValueSource == ValueSource.E.Event &&
                             (p_Context.Message != null || p_Context.PointsEvent != null)) /// Event user input
                    {
                        string   l_Src   = (p_Context.Message?.Message ?? p_Context.PointsEvent?.UserInput) ?? "";
                        string[] l_Parts = l_Src.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (l_Parts.Length >= 2
                         && ColorU.TryToUnityColor(l_Parts[l_Parts.Length - 2], out Color l_LeftColor)
                         && ColorU.TryToUnityColor(l_Parts[l_Parts.Length - 1], out Color l_RightColor))
                        {
                            m_LeftColorCache  = l_LeftColor;
                            m_RightColorCache = l_RightColor;
                            l_LeftHex         = l_Parts[l_Parts.Length - 2];
                            l_RightHex        = l_Parts[l_Parts.Length - 1];
                            l_Failed          = false;
                        }
                        else if (p_Context.ChatService != null && p_Context.Channel != null && p_Context.User != null)
                            p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                                  $"! @{p_Context.User.DisplayName} the syntax is: #LEFTHEX #RIGHTHEX");
                    }
                    else if (Model.ValueSource == ValueSource.E.User)
                    {
                        l_Failed = false;
                        EnsureColorCache();
                    }

                    if (!l_Failed)
                    {
                        PColorNoteVisuals.SetBlockColorOverride(true, m_LeftColorCache.Value, m_RightColorCache.Value);
                        PatchSabers(false);

                        if (Model.SendChatMessage && p_Context.ChatService != null && p_Context.Channel != null &&
                            p_Context.User                                 != null)
                            p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                                  $"! @{p_Context.User.DisplayName} colors are changed to {l_LeftHex} {l_RightHex}");
                    }
                }
            }

            if (l_Failed)
                p_Context.HasActionFailed = true;

            yield return null;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void EnsureColorCache()
        {
            if (!m_LeftColorCache.HasValue)
            {
                if (ColorU.TryToUnityColor(Model.Left, out Color l_LeftColor))
                    m_LeftColorCache = l_LeftColor;
                else
                    m_LeftColorCache = Logic.LevelData?.Data?.colorScheme?.saberAColor ?? Color.red;
            }

            if (!m_RightColorCache.HasValue)
            {
                if (ColorU.TryToUnityColor(Model.Right, out Color l_RightColor))
                    m_RightColorCache = l_RightColor;
                else
                    m_RightColorCache = Logic.LevelData?.Data?.colorScheme?.saberBColor ?? Color.blue;
            }
        }

        private void PatchSabers(bool p_UseDefault)
        {
            /// todo
            /*
            var l_Sabers            = Resources.FindObjectsOfTypeAll<SaberModelController>();
            var l_ColorManager      = null as ColorManager;
            var l_ColorSchemeBackup = null as ColorScheme;

            for (int l_I = 0; l_I < l_Sabers.Length; ++l_I)
            {
                if (l_I == 0)
                {
                    l_ColorManager = l_Sabers[l_I].GetField<ColorManager, SaberModelController>("_colorManager");

                    if (l_ColorManager != null)
                    {
                        l_ColorSchemeBackup = l_ColorManager.GetProperty<ColorScheme, ColorManager>("_colorScheme");
                        if (l_ColorSchemeBackup != null && !p_UseDefault)
                        {
                            var l_ColorScheme = new ColorScheme("", "", false, "", false,
                                m_LeftColorCache.Value, m_RightColorCache.Value, l_ColorSchemeBackup.environmentColor0,
                                l_ColorSchemeBackup.environmentColor1, l_ColorSchemeBackup.supportsEnvironmentColorBoost,
                                l_ColorSchemeBackup.environmentColor0Boost, l_ColorSchemeBackup.environmentColor1Boost,
                                l_ColorSchemeBackup.obstaclesColor);

                            l_ColorManager.SetProperty<ColorManager, ColorScheme>("_colorScheme", l_ColorScheme);
                        }
                    }
                }

                if (l_ColorSchemeBackup == null)
                    break;

                var l_SaberTrail                = l_Sabers[l_I].GetField<SaberTrail, SaberModelController>("_saberTrail");
                var l_SetSaberGlowColors        = l_Sabers[l_I].GetField<SetSaberGlowColor[], SaberModelController>("_setSaberGlowColors");
                var l_SetSaberFakeGlowColors    = l_Sabers[l_I].GetField<SetSaberFakeGlowColor[], SaberModelController>("_setSaberFakeGlowColors");
                var l_SaberLight                = l_Sabers[l_I].GetField<TubeBloomPrePassLight, SaberModelController>("_saberLight");

                if (l_SaberTrail == null || l_SetSaberGlowColors == null || l_SetSaberFakeGlowColors == null || l_SaberLight == null)
                    continue;

                var l_SaberType = l_SaberLight.color == l_ColorSchemeBackup.saberAColor ? SaberType.SaberA : SaberType.SaberB;
                var l_Color     = l_SaberType == SaberType.SaberA ? m_LeftColorCache.Value : m_RightColorCache.Value;

                //l_SaberTrail.Setup((l_Color * this._initData.trailTintColor).linear, (IBladeMovementData)saber.movementData);

                foreach (var l_SetSaberGlowColor in l_SetSaberGlowColors)
                    l_SetSaberGlowColor.SetColors();
                foreach (var l_SaberFakeGlowColor in l_SetSaberFakeGlowColors)
                    l_SaberFakeGlowColor.SetColors();

                l_SaberLight.color = l_Color;

                if (!p_UseDefault && l_I == (l_Sabers.Length - 1))
                    l_ColorManager.SetProperty<ColorManager, ColorScheme>("_colorScheme", l_ColorSchemeBackup);
            }*/
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_ChangeNoteScale
        : IAction<GamePlay_ChangeNoteScale, Models.Actions.GamePlay_ChangeNoteScale>
    {
        private XUIDropdown m_ValueSource;
        private XUISlider   m_UserValue;
        private XUISlider   m_Min;
        private XUISlider   m_Max;
        private XUIToggle   m_SendMessage;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Choose a random note scale";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Value source",
                                         XUIDropdown.Make()
                                             .SetOptions(ValueSource.S).SetValue(ValueSource.ToStr(Model.ValueSource))
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_ValueSource)
                ),
                Templates.SettingsHGroup("User value",
                                         XUISlider.Make()
                                             .SetMinValue(0.4f).SetMaxValue(1.5f).SetIncrements(0.01f)
                                             .SetFormatter(ValueFormatters.Percentage)
                                             .SetValue(Model.UserValue).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_UserValue)
                ),
                Templates.SettingsHGroup("Random/Event value min/max",
                                         XUISlider.Make()
                                             .SetMinValue(0.4f).SetMaxValue(1.5f).SetIncrements(0.01f)
                                             .SetFormatter(ValueFormatters.Percentage)
                                             .SetValue(Model.Min).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Min),
                                         XUISlider.Make()
                                             .SetMinValue(0.4f).SetMaxValue(1.5f).SetIncrements(0.01f)
                                             .SetFormatter(ValueFormatters.Percentage)
                                             .SetValue(Model.Max).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Max)
                ),
                Templates.SettingsHGroup("Send chat message?",
                                         XUIToggle.Make()
                                             .SetValue(Model.SendChatMessage).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_SendMessage)
                )
            };

            BuildUIAuto(p_Parent);

            OnSettingChanged();

            if (!ModulePresence.GameTweaker)
                Service.Multiplexer?.InternalBroadcastSystemMessage("ChatIntegrations: GameTweaker module is missing!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.ValueSource     = ValueSource.ToEnum(m_ValueSource.Element.GetValue());
            Model.UserValue       = m_UserValue.Element.GetValue();
            Model.Min             = m_Min.Element.GetValue();
            Model.Max             = m_Max.Element.GetValue();
            Model.SendChatMessage = m_SendMessage.Element.GetValue();

            m_UserValue.SetInteractable(Model.ValueSource == ValueSource.E.User);
            m_Min.SetInteractable(Model.ValueSource == ValueSource.E.Random ||
                                  Model.ValueSource == ValueSource.E.Event);
            m_Max.SetInteractable(Model.ValueSource == ValueSource.E.Random ||
                                  Model.ValueSource == ValueSource.E.Event);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (!ModulePresence.NoteTweaker)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "ChatIntegrations: Action failed, NoteTweaker module is missing!");
                yield break;
            }

            bool l_Failed = true;
            if (Logic.ActiveScene == Logic.ESceneType.Playing
             || Model.ValueSource == ValueSource.E.Config)
            {
                if (Model.ValueSource == ValueSource.E.Config)
                {
                    PGameNoteController.SetTemp(false, 0f);
                    PBurstSliderGameNoteController.SetTemp(false, 0f);

                    if (Model.SendChatMessage && p_Context.ChatService != null && p_Context.Channel != null &&
                        p_Context.User                                 != null)
                        p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                              $"! @{p_Context.User.DisplayName} note scale was set to default");
                }
                else
                {
                    float l_NewValue = 0f;

                    /// Random
                    if (Model.ValueSource == ValueSource.E.Random)
                        l_NewValue = Random.Range(Model.Min, Model.Max);
                    /// User input
                    else if (Model.ValueSource == ValueSource.E.User)
                        l_NewValue = Model.UserValue;
                    /// Event input
                    else if (Model.ValueSource == ValueSource.E.Event)
                    {
                        (EValueType, string) l_FirstInteger = p_Context.GetFirstValueOfType(EValueType.Integer);
                        float                l_EventInput   = 1f;

                        if (l_FirstInteger != default &&
                            p_Context.GetIntegerValue(l_FirstInteger.Item2, out long? l_ContextVar))
                        {
                            l_EventInput = l_ContextVar.Value / 100.0f;
                            l_EventInput = Mathf.Max(Model.Min, l_EventInput);
                            l_EventInput = Mathf.Min(Model.Max, l_EventInput);
                        }

                        l_NewValue = l_EventInput;
                    }

                    PGameNoteController.SetTemp(true, l_NewValue);
                    PBurstSliderGameNoteController.SetTemp(true, l_NewValue);

                    if (Model.SendChatMessage && p_Context.ChatService != null && p_Context.Channel != null &&
                        p_Context.User                                 != null)
                        p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                              $"! @{p_Context.User.DisplayName} note scale was set to {Mathf.RoundToInt(l_NewValue * 100f)}%");
                }

                l_Failed = false;
            }

            if (l_Failed)
            {
                if (Model.SendChatMessage && p_Context.ChatService != null && p_Context.Channel != null &&
                    p_Context.User                                 != null)
                    p_Context.ChatService.SendTextMessage(p_Context.Channel,
                                                          $"! @{p_Context.User.DisplayName} no map is currently played!");

                p_Context.HasActionFailed = true;
            }

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_Pause
        : IAction<GamePlay_Pause, Models.Actions.GamePlay_Pause>
    {
        private XUIToggle m_HideUI;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Trigger a pause during a song";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Hide UI",
                                         XUIToggle.Make()
                                             .SetValue(Model.HideUI).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_HideUI)
                )
            };

            BuildUIAuto(p_Parent);

            if (!ModulePresence.GameTweaker)
                View.ShowMessageModal("GameTweaker module is missing!");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
            => Model.HideUI = m_HideUI.Element.GetValue();

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (Logic.ActiveScene == Logic.ESceneType.Playing)
            {
                GameObject l_BSP_MP_BigRank = GameObject.Find("BSP_MP_BigRank");
                if (l_BSP_MP_BigRank && l_BSP_MP_BigRank.activeSelf)
                    p_Context.HasActionFailed = true;
                else
                {
                    PauseController l_PauseController =
                        Resources.FindObjectsOfTypeAll<PauseController>().FirstOrDefault();
                    PauseMenuManager l_PauseMenuManager =
                        Resources.FindObjectsOfTypeAll<PauseMenuManager>().FirstOrDefault();
                    if (l_PauseController && l_PauseMenuManager)
                    {
                        l_PauseController.Pause();
                        if (Model.HideUI)
                        {
                            l_PauseController.didResumeEvent += PauseController_didResumeEvent;
                            l_PauseMenuManager.transform.Find("Wrapper/MenuWrapper/Canvas")?.gameObject
                                ?.SetActive(false);
                        }
                    }
                }
            }
            else
                p_Context.HasActionFailed = true;

            yield return null;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void PauseController_didResumeEvent()
        {
            PauseController l_PauseController = Resources.FindObjectsOfTypeAll<PauseController>().FirstOrDefault();
            if (l_PauseController)
                l_PauseController.didResumeEvent -= PauseController_didResumeEvent;

            PauseMenuManager l_PauseMenuManager = Resources.FindObjectsOfTypeAll<PauseMenuManager>().FirstOrDefault();
            if (l_PauseMenuManager)
                l_PauseMenuManager.transform.Find("Wrapper/MenuWrapper/Canvas")?.gameObject?.SetActive(true);
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_Quit
        : IAction<GamePlay_Quit, Action>
    {
        public override string Description   => "Exit current song";
        public override string UIPlaceHolder => "Will exit the current map";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (Logic.ActiveScene == Logic.ESceneType.Playing)
            {
                GameObject l_BSP_MP_BigRank = GameObject.Find("BSP_MP_BigRank");
                if (l_BSP_MP_BigRank && l_BSP_MP_BigRank.activeSelf)
                    p_Context.HasActionFailed = true;
                else
                {
                    PauseMenuManager l_PauseMenuManager =
                        Resources.FindObjectsOfTypeAll<PauseMenuManager>().FirstOrDefault();
                    if (l_PauseMenuManager != null && l_PauseMenuManager)
                        l_PauseMenuManager.MenuButtonPressed();
                }
            }
            else
                p_Context.HasActionFailed = true;

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_Restart
        : IAction<GamePlay_Restart, Action>
    {
        public override string Description   => "Restart current song";
        public override string UIPlaceHolder => "Will restart the map";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (Logic.ActiveScene == Logic.ESceneType.Playing)
            {
                GameObject l_BSP_MP_BigRank = GameObject.Find("BSP_MP_BigRank");
                if (l_BSP_MP_BigRank && l_BSP_MP_BigRank.activeSelf)
                    p_Context.HasActionFailed = true;
                else
                {
                    PauseMenuManager l_PauseMenuManager =
                        Resources.FindObjectsOfTypeAll<PauseMenuManager>().FirstOrDefault();
                    if (l_PauseMenuManager != null && l_PauseMenuManager)
                        l_PauseMenuManager.RestartButtonPressed();
                }
            }
            else
                p_Context.HasActionFailed = true;

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_Resume
        : IAction<GamePlay_Resume, Action>
    {
        public override string Description   => "Resume current song";
        public override string UIPlaceHolder => "Will resume the map";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (Logic.ActiveScene == Logic.ESceneType.Playing)
            {
                GameObject l_BSP_MP_BigRank = GameObject.Find("BSP_MP_BigRank");
                if (l_BSP_MP_BigRank && l_BSP_MP_BigRank.activeSelf)
                    p_Context.HasActionFailed = true;
                else
                {
                    PauseMenuManager l_PauseMenuManager =
                        Resources.FindObjectsOfTypeAll<PauseMenuManager>().FirstOrDefault();
                    if (l_PauseMenuManager != null && l_PauseMenuManager)
                        l_PauseMenuManager.ContinueButtonPressed();
                }
            }
            else
                p_Context.HasActionFailed = true;

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_SpawnBombPatterns
        : IAction<GamePlay_SpawnBombPatterns, Models.Actions.GamePlay_SpawnBombPatterns>
    {
        private XUISlider m_Interval;
        private XUISlider m_Count;

        protected XUIToggle m_L0R2;
        protected XUIToggle m_L1R2;
        protected XUIToggle m_L2R2;
        protected XUIToggle m_L3R2;

        protected XUIToggle m_L0R1;
        protected XUIToggle m_L1R1;
        protected XUIToggle m_L2R1;
        protected XUIToggle m_L3R1;

        protected XUIToggle m_L0R0;
        protected XUIToggle m_L1R0;
        protected XUIToggle m_L2R0;
        protected XUIToggle m_L3R0;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Spawn bomb patterns in a map";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Interval between bombs in seconds",
                                         XUISlider.Make()
                                             .SetMinValue(1.0f).SetMaxValue(20.0f).SetIncrements(1.0f).SetInteger(true)
                                             .SetFormatter(ValueFormatters.TimeShortBaseSeconds)
                                             .SetValue(Model.Interval).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Interval)
                ),
                Templates.SettingsHGroup("Number of bombs pattern",
                                         XUISlider.Make()
                                             .SetMinValue(1.0f).SetMaxValue(20.0f).SetIncrements(1.0f).SetInteger(true)
                                             .SetValue(Model.Count).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Count)
                ),
                Templates.SettingsHGroup("Top",
                                         XUIToggle.Make().SetValue((Model.L0 & (1 << 2)) != 0)
                                             .OnValueChanged(_ => OnSettingChanged()).Bind(ref m_L0R2),
                                         XUIToggle.Make().SetValue((Model.L1 & (1 << 2)) != 0)
                                             .OnValueChanged(_ => OnSettingChanged()).Bind(ref m_L1R2),
                                         XUIToggle.Make().SetValue((Model.L2 & (1 << 2)) != 0)
                                             .OnValueChanged(_ => OnSettingChanged()).Bind(ref m_L2R2),
                                         XUIToggle.Make().SetValue((Model.L3 & (1 << 2)) != 0)
                                             .OnValueChanged(_ => OnSettingChanged()).Bind(ref m_L3R2)
                ),
                Templates.SettingsHGroup("Middle",
                                         XUIToggle.Make().SetValue((Model.L0 & (1 << 1)) != 0)
                                             .OnValueChanged(_ => OnSettingChanged()).Bind(ref m_L0R1),
                                         XUIToggle.Make().SetValue((Model.L1 & (1 << 1)) != 0)
                                             .OnValueChanged(_ => OnSettingChanged()).Bind(ref m_L1R1),
                                         XUIToggle.Make().SetValue((Model.L2 & (1 << 1)) != 0)
                                             .OnValueChanged(_ => OnSettingChanged()).Bind(ref m_L2R1),
                                         XUIToggle.Make().SetValue((Model.L3 & (1 << 1)) != 0)
                                             .OnValueChanged(_ => OnSettingChanged()).Bind(ref m_L3R1)
                ),
                Templates.SettingsHGroup("Bottom",
                                         XUIToggle.Make().SetValue((Model.L0 & (1 << 0)) != 0)
                                             .OnValueChanged(_ => OnSettingChanged()).Bind(ref m_L0R0),
                                         XUIToggle.Make().SetValue((Model.L1 & (1 << 0)) != 0)
                                             .OnValueChanged(_ => OnSettingChanged()).Bind(ref m_L1R0),
                                         XUIToggle.Make().SetValue((Model.L2 & (1 << 0)) != 0)
                                             .OnValueChanged(_ => OnSettingChanged()).Bind(ref m_L2R0),
                                         XUIToggle.Make().SetValue((Model.L3 & (1 << 0)) != 0)
                                             .OnValueChanged(_ => OnSettingChanged()).Bind(ref m_L3R0)
                )
            };

            BuildUIAuto(p_Parent);

            OnSettingChanged();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.Interval = (int)m_Interval.Element.GetValue();
            Model.Count    = (int)m_Count.Element.GetValue();
            Model.L0 = (byte)((m_L0R0.Element.GetValue() ? 1 << 0 : 0) | (m_L0R1.Element.GetValue() ? 1 << 1 : 0) |
                              (m_L0R2.Element.GetValue() ? 1 << 2 : 0));
            Model.L1 = (byte)((m_L1R0.Element.GetValue() ? 1 << 0 : 0) | (m_L1R1.Element.GetValue() ? 1 << 1 : 0) |
                              (m_L1R2.Element.GetValue() ? 1 << 2 : 0));
            Model.L2 = (byte)((m_L2R0.Element.GetValue() ? 1 << 0 : 0) | (m_L2R1.Element.GetValue() ? 1 << 1 : 0) |
                              (m_L2R2.Element.GetValue() ? 1 << 2 : 0));
            Model.L3 = (byte)((m_L3R0.Element.GetValue() ? 1 << 0 : 0) | (m_L3R1.Element.GetValue() ? 1 << 1 : 0) |
                              (m_L3R2.Element.GetValue() ? 1 << 2 : 0));
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (Logic.ActiveScene == Logic.ESceneType.Playing
             && Logic.LevelData   != null
             && !Logic.LevelData.IsNoodle
             && !Scoring.IsInReplay)
            {
                AudioTimeSyncController l_AudioTimeSyncController =
                    Resources.FindObjectsOfTypeAll<AudioTimeSyncController>().FirstOrDefault();
                BeatmapObjectSpawnController l_BeatmapObjectSpawnController =
                    Resources.FindObjectsOfTypeAll<BeatmapObjectSpawnController>().FirstOrDefault();

                if (l_AudioTimeSyncController != null && l_AudioTimeSyncController
                                                      && l_BeatmapObjectSpawnController != null &&
                                                         l_BeatmapObjectSpawnController)
                {
                    var l_SpawnList = new List<(int, int)>();
                    for (int l_B = 0; l_B < 3; ++l_B)
                    {
                        int l_Mask = 1 << l_B;

                        if ((Model.L0 & l_Mask) != 0)
                            l_SpawnList.Add((0, l_B));
                        if ((Model.L1 & l_Mask) != 0)
                            l_SpawnList.Add((1, l_B));
                        if ((Model.L2 & l_Mask) != 0)
                            l_SpawnList.Add((2, l_B));
                        if ((Model.L3 & l_Mask) != 0)
                            l_SpawnList.Add((3, l_B));
                    }

                    float l_Time = 2f;
                    for (int l_I = 0; l_I < Model.Count; ++l_I)
                    {
                        for (int l_S = 0; l_S < l_SpawnList.Count; ++l_S)
                        {
                            (int, int) l_Current = l_SpawnList[l_S];
                            l_BeatmapObjectSpawnController.HandleNoteDataCallback(NoteData.CreateBombNoteData(
                                    l_AudioTimeSyncController.songTime + l_Time,
                                    0.0f /* TODO */,
                                    0,
                                    l_Current.Item1,
                                    (NoteLineLayer)l_Current.Item2
                                )
                            );
                        }

                        l_Time += Model.Interval;
                    }
                }
            }
            else
                p_Context.HasActionFailed = true;

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_SpawnSquatWalls
        : IAction<GamePlay_SpawnSquatWalls, Models.Actions.GamePlay_SpawnSquatWalls>
    {
        private XUISlider m_Interval;
        private XUISlider m_Count;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Spawn fake squat walls in a map";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Interval between squat walls in seconds",
                                         XUISlider.Make()
                                             .SetMinValue(1.0f).SetMaxValue(20.0f).SetIncrements(1.0f).SetInteger(true)
                                             .SetFormatter(ValueFormatters.TimeShortBaseSeconds)
                                             .SetValue(Model.Interval).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Interval)
                ),
                Templates.SettingsHGroup("Number of squat wall",
                                         XUISlider.Make()
                                             .SetMinValue(1.0f).SetMaxValue(20.0f).SetIncrements(1.0f).SetInteger(true)
                                             .SetValue(Model.Count).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Count)
                )
            };

            BuildUIAuto(p_Parent);

            OnSettingChanged();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.Interval = (int)m_Interval.Element.GetValue();
            Model.Count    = (int)m_Count.Element.GetValue();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (Logic.ActiveScene == Logic.ESceneType.Playing
             && Logic.LevelData   != null
             && !Logic.LevelData.IsNoodle
             && !Scoring.IsInReplay)
            {
                AudioTimeSyncController l_AudioTimeSyncController =
                    Resources.FindObjectsOfTypeAll<AudioTimeSyncController>().FirstOrDefault();
                BeatmapObjectSpawnController l_BeatmapObjectSpawnController =
                    Resources.FindObjectsOfTypeAll<BeatmapObjectSpawnController>().FirstOrDefault();

                if (l_AudioTimeSyncController != null && l_AudioTimeSyncController
                                                      && l_BeatmapObjectSpawnController != null &&
                                                         l_BeatmapObjectSpawnController)
                {
                    float l_Time = 2f;
                    for (int l_I = 0; l_I < Model.Count; ++l_I)
                    {
                        l_BeatmapObjectSpawnController.HandleObstacleDataCallback(new ObstacleData(
                            l_AudioTimeSyncController.songTime + l_Time, 0.0f /* TODO */, 0.0f /* TODO */, 0, 4,
                            NoteLineLayer.Top, 0.3f, -4, 3
                        ));
                        l_Time += Model.Interval;
                    }
                }
            }
            else
                p_Context.HasActionFailed = true;

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_ToggleHUD
        : IAction<GamePlay_ToggleHUD, Models.Actions.GamePlay_ToggleHUD>
    {
        private XUIDropdown m_ChangeType;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Toggle HUD visibility";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Change type",
                                         XUIDropdown.Make()
                                             .SetOptions(Toggle.S).SetValue(Toggle.ToStr(Model.ChangeType))
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_ChangeType)
                )
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
            => Model.ChangeType = Toggle.ToEnum(m_ChangeType.Element.GetValue());

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            if (Logic.ActiveScene == Logic.ESceneType.Playing)
            {
                CoreGameHUDController l_CoreGameHUDController =
                    Resources.FindObjectsOfTypeAll<CoreGameHUDController>().FirstOrDefault();
                if (l_CoreGameHUDController != null && l_CoreGameHUDController)
                {
                    switch (Model.ChangeType)
                    {
                        case Toggle.E.Toggle:
                            l_CoreGameHUDController.gameObject.SetActive(
                                !l_CoreGameHUDController.gameObject.activeSelf);
                            break;
                        case Toggle.E.Enable:
                            l_CoreGameHUDController.gameObject.SetActive(true);
                            break;
                        case Toggle.E.Disable:
                            l_CoreGameHUDController.gameObject.SetActive(false);
                            break;
                    }
                }

                NoteCutScoreSpawner l_NoteCutScoreSpawner =
                    Resources.FindObjectsOfTypeAll<NoteCutScoreSpawner>().FirstOrDefault();
                if (l_NoteCutScoreSpawner != null && l_NoteCutScoreSpawner)
                {
                    switch (Model.ChangeType)
                    {
                        case Toggle.E.Toggle:
                            if (l_NoteCutScoreSpawner.gameObject.activeSelf)
                            {
                                l_NoteCutScoreSpawner.OnDestroy();
                                l_NoteCutScoreSpawner.gameObject.SetActive(false);
                            }
                            else
                            {
                                l_NoteCutScoreSpawner.gameObject.SetActive(true);
                                l_NoteCutScoreSpawner.Start();
                            }

                            break;
                        case Toggle.E.Enable:
                            l_NoteCutScoreSpawner.gameObject.SetActive(true);
                            l_NoteCutScoreSpawner.Start();
                            break;
                        case Toggle.E.Disable:
                            l_NoteCutScoreSpawner.OnDestroy();
                            l_NoteCutScoreSpawner.gameObject.SetActive(false);
                            break;
                    }
                }

                BadNoteCutEffectSpawner l_BadNoteCutEffectSpawner =
                    Resources.FindObjectsOfTypeAll<BadNoteCutEffectSpawner>().FirstOrDefault();
                if (l_BadNoteCutEffectSpawner != null && l_BadNoteCutEffectSpawner)
                {
                    switch (Model.ChangeType)
                    {
                        case Toggle.E.Toggle:
                            if (l_BadNoteCutEffectSpawner.gameObject.activeSelf)
                            {
                                l_BadNoteCutEffectSpawner.OnDestroy();
                                l_BadNoteCutEffectSpawner.gameObject.SetActive(false);
                            }
                            else
                            {
                                l_BadNoteCutEffectSpawner.gameObject.SetActive(true);
                                l_BadNoteCutEffectSpawner.Start();
                            }

                            break;
                        case Toggle.E.Enable:
                            l_BadNoteCutEffectSpawner.gameObject.SetActive(true);
                            l_BadNoteCutEffectSpawner.Start();
                            break;
                        case Toggle.E.Disable:
                            l_BadNoteCutEffectSpawner.OnDestroy();
                            l_BadNoteCutEffectSpawner.gameObject.SetActive(false);
                            break;
                    }
                }

                MissedNoteEffectSpawner l_MissedNoteEffectSpawner =
                    Resources.FindObjectsOfTypeAll<MissedNoteEffectSpawner>().FirstOrDefault();
                if (l_MissedNoteEffectSpawner != null && l_BadNoteCutEffectSpawner)
                {
                    switch (Model.ChangeType)
                    {
                        case Toggle.E.Toggle:
                            if (l_MissedNoteEffectSpawner.gameObject.activeSelf)
                            {
                                l_MissedNoteEffectSpawner.OnDestroy();
                                l_MissedNoteEffectSpawner.gameObject.SetActive(false);
                            }
                            else
                            {
                                l_MissedNoteEffectSpawner.gameObject.SetActive(true);
                                l_MissedNoteEffectSpawner.Start();
                            }

                            break;
                        case Toggle.E.Enable:
                            l_MissedNoteEffectSpawner.gameObject.SetActive(true);
                            l_MissedNoteEffectSpawner.Start();
                            break;
                        case Toggle.E.Disable:
                            l_MissedNoteEffectSpawner.OnDestroy();
                            l_MissedNoteEffectSpawner.gameObject.SetActive(false);
                            break;
                    }
                }
            }
            else
                p_Context.HasActionFailed = true;

            yield return null;
        }
    }
}
