using System.Collections;
using ChatPlexMod_ChatIntegrations.Enums;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using ChatPlexMod_SongChartVisualizer;
using CP_SDK.Chat;
using CP_SDK.XUI;
using UnityEngine;

namespace BeatSaberPlus_ChatIntegrations.BeatSaber.Actions
{
    public class SongChartVisualizer_ToggleVisibility
        : IAction<SongChartVisualizer_ToggleVisibility, Models.Actions.SongChartVisualizer_ToggleVisibility>
    {
        private XUIDropdown m_ChangeType;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Show or hide the SongChartVisualizer ingame";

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
            if (!ModulePresence.SongChartVisualizer)
            {
                p_Context.HasActionFailed = true;
                Service.Multiplexer?.InternalBroadcastSystemMessage(
                    "SongChartVisualizer: Action failed, SongChartVisualizer module is missing!");
                yield break;
            }

            SongChartVisualizer l_Instance = SongChartVisualizer.Instance;
            switch (Model.ChangeType)
            {
                case Toggle.E.Toggle:
                    l_Instance?.ToggleVisibility();
                    break;
                case Toggle.E.Enable:
                    l_Instance?.SetVisible(true);
                    break;
                case Toggle.E.Disable:
                    l_Instance?.SetVisible(false);
                    break;
            }

            yield return null;
        }
    }
}
