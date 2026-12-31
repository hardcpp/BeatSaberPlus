using System.Collections;
using System.Collections.Generic;
using ChatPlexMod_ChatIntegrations.Enums;
using ChatPlexMod_ChatIntegrations.Events;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using CP_SDK.XUI;
using UnityEngine;

namespace ChatPlexMod_ChatIntegrations.Actions
{
    internal class EventRegistration
    {
        internal static void Register()
        {
            ChatIntegrations.RegisterActionType("Event_ExecuteDummy", () => new Event_ExecuteDummy());
            ChatIntegrations.RegisterActionType("Event_Toggle",       () => new Event_Toggle());
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Event_ExecuteDummy
        : IAction<Event_ExecuteDummy, Models.Actions.Event_ExecuteDummy>
    {
        private XUIDropdown m_Dropdown;
        private XUIToggle   m_Continue;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Execute a dummy event";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            List<IEventBase> l_Events   = ChatIntegrations.Instance.GetEventsByType(typeof(Dummy));
            var              l_Choices  = new List<string> { "<i>None</i>" };
            string           l_Selected = "<i>None</i>";
            l_Events.Sort((x, y) => (x.GetTypeName() + x.GenericModel.Name).CompareTo(
                              y.GetTypeName() + y.GenericModel.Name));

            foreach (IEventBase l_EventBase in l_Events)
            {
                if (l_EventBase == Event)
                    continue;

                l_Choices.Add(l_EventBase.GenericModel.Name);

                if (Model.BaseValue != "" && l_EventBase.GenericModel.GUID == Model.BaseValue)
                    l_Selected = l_EventBase.GenericModel.Name;
            }

            XUIElements = new[]
            {
                Templates.SettingsHGroup("Dummy event to execute",
                                         XUIDropdown.Make()
                                             .SetOptions(l_Choices).SetValue(l_Selected)
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_Dropdown)
                ),
                Templates.SettingsHGroup("Continue execution if failed",
                                         XUIToggle.Make()
                                             .SetValue(Model.Continue).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Continue)
                )
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            if (m_Dropdown.Element.GetValue() == "<i>None</i>")
                Model.BaseValue = "";

            IEventBase l_SelectedEvent = ChatIntegrations.Instance.GetEventByName(m_Dropdown.Element.GetValue());
            if (l_SelectedEvent != null && l_SelectedEvent is Dummy)
                Model.BaseValue = l_SelectedEvent.GenericModel.GUID;
            else
            {
                Model.BaseValue = "";
                m_Dropdown.SetValue("<i>None</i>", false);
            }

            Model.Continue = m_Continue.Element.GetValue();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            IEventBase l_SelectedEvent = ChatIntegrations.Instance.GetEventByGUID(Model.BaseValue);
            if (l_SelectedEvent != null && l_SelectedEvent is Dummy)
            {
                if (Model.Continue)
                    ChatIntegrations.Instance.ExecuteEvent(l_SelectedEvent,
                                                           new EventContext { Type = ETriggerType.Dummy });
                else
                    p_Context.HasActionFailed =
                        !ChatIntegrations.Instance.ExecuteEvent(l_SelectedEvent,
                                                                new EventContext { Type = ETriggerType.Dummy });
            }
            else
                p_Context.HasActionFailed = true;

            yield return null;
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class Event_Toggle
        : IAction<Event_Toggle, Models.Actions.Event_Toggle>
    {
        private XUIDropdown m_Event;
        private XUIDropdown m_ChangeType;

        private readonly Dictionary<string, string> m_NameToGUID = new Dictionary<string, string>();

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Toggle an event";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            m_NameToGUID.Clear();

            List<IEventBase> l_Events   = ChatIntegrations.Instance.GetEventsByType(null);
            var              l_Choices  = new List<string> { "<i>None</i>" };
            string           l_Selected = "<i>None</i>";
            l_Events.Sort((x, y) => (x.GetTypeName() + x.GenericModel.Name).CompareTo(
                              y.GetTypeName() + y.GenericModel.Name));

            foreach (IEventBase l_EventBase in l_Events)
            {
                string l_Line = BuildLineString(l_EventBase);
                l_Choices.Add(l_Line);
                m_NameToGUID.Add(l_Line, l_EventBase.GenericModel.GUID);

                if (Model.BaseValue != "" && l_EventBase.GenericModel.GUID == Model.BaseValue)
                    l_Selected = l_Line;
            }

            XUIElements = new[]
            {
                Templates.SettingsHGroup("Dummy event to execute",
                                         XUIDropdown.Make()
                                             .SetOptions(l_Choices).SetValue(l_Selected)
                                             .OnValueChanged((_, __) => OnSettingChanged())
                                             .Bind(ref m_Event)
                ),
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
        {
            if (m_Event.Element.GetValue() == "<i>None</i>")
                Model.BaseValue = "";

            if (m_NameToGUID.TryGetValue(m_Event.Element.GetValue(), out string l_SelectedGUID))
                Model.BaseValue = l_SelectedGUID;
            else
            {
                Model.BaseValue = "";
                m_Event.SetValue("<i>None</i>", false);
            }

            Model.ChangeType = Toggle.ToInt(m_ChangeType.Element.GetValue());
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override IEnumerator Eval(EventContext p_Context)
        {
            IEventBase l_SelectedEvent = string.IsNullOrEmpty(Model.BaseValue)
                ? null
                : ChatIntegrations.Instance.GetEventByGUID(Model.BaseValue);
            if (l_SelectedEvent != null)
            {
                if (Model.ChangeType == (int)Toggle.E.Toggle
                 || (Model.ChangeType == (int)Toggle.E.Enable  && !l_SelectedEvent.IsEnabled)
                 || (Model.ChangeType == (int)Toggle.E.Disable && l_SelectedEvent.IsEnabled))
                    ChatIntegrations.Instance.ToggleEvent(l_SelectedEvent);
            }

            yield return null;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private string BuildLineString(IEventBase p_Event)
            => $"<b><color=yellow>[{p_Event.GetTypeName()}]</color> {p_Event.GenericModel.Name}</b>";
    }
}
