using ChatPlexMod_ChatIntegrations.Enums;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using CP_SDK.XUI;
using UnityEngine;

namespace ChatPlexMod_ChatIntegrations.Conditions
{
    public class Subscription_IsGift
        : ICondition<Subscription_IsGift, Condition>
    {
        public override string Description   => "Is a gift subscription event?";
        public override string UIPlaceHolder => "<b><i>Ensure that this is a subscription gift</i></b>";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override bool Eval(EventContext p_Context) => p_Context.SubscriptionEvent.IsGift;
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Subscription_PlanType
        : ICondition<Subscription_PlanType, Models.Conditions.Subscription_PlanType>
    {
        private XUIDropdown m_Dropdown;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Put condition on the kind of subscription";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                Templates.SettingsHGroup("Dummy event to execute",
                                         XUIDropdown.Make()
                                             .SetOptions(TwitchSubscribtionPlanType.S)
                                             .SetValue(TwitchSubscribtionPlanType.ToStr(Model.SubscribtionPlanType))
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_Dropdown)
                )
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged() => Model.SubscribtionPlanType =
            TwitchSubscribtionPlanType.ToEnum(m_Dropdown.Element.GetValue());

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override bool Eval(EventContext p_Context)
        {
            if (p_Context.SubscriptionEvent != null
             && p_Context.SubscriptionEvent.SubPlan.ToLower() ==
                TwitchSubscribtionPlanType.ToStr(Model.SubscribtionPlanType).ToLower())
                return true;

            return false;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Subscription_PurchasedMonthCount
        : ICondition<Subscription_PurchasedMonthCount, Models.Conditions.Subscription_PurchasedMonthCount>
    {
        private XUIDropdown m_Comparison;
        private XUISlider   m_Count;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Check for purchased month count";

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
                                             .SetMinValue(1.0f).SetMaxValue(100.0f).SetIncrements(1.0f).SetInteger(true)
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
            => true; // p_Context.SubscriptionEvent != null && Enums.Comparison.Evaluate(Model.Comparison,
        // (uint)p_Context.SubscriptionEvent.PurchasedMonthCount, Model.Count);
    }
}
