using ChatPlexMod_ChatIntegrations.Enums;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using CP_SDK.XUI;
using UnityEngine;

namespace ChatPlexMod_ChatIntegrations.Conditions
{
    public class Bits_Amount
        : ICondition<Bits_Amount, Models.Conditions.Bits_Amount>
    {
        private XUIDropdown m_Comparison;
        private XUISlider   m_Count;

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
                                             .SetMinValue(1.0f).SetMaxValue(10000.0f).SetIncrements(1.0f)
                                             .SetInteger(true)
                                             .SetValue(Model.Count).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Count)
                )
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.Comparison = Comparison.ToEnum(m_Comparison.Element.GetValue());
            Model.Count      = (uint)m_Count.Element.GetValue();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override bool Eval(EventContext p_Context)
        {
            if (!p_Context.BitsEvent.HasValue)
                return false;

            return Comparison.Evaluate(Model.Comparison, (uint)p_Context.BitsEvent.Value, Model.Count);
        }
    }
}
