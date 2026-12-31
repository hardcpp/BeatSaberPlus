using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ChatPlexMod_ChatIntegrations.Events;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.UI.Data;
using ChatPlexMod_ChatIntegrations.UI.Modals;
using CP_SDK.Misc;
using CP_SDK.UI;
using CP_SDK.UI.Data;
using CP_SDK.XUI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine.UI;

namespace ChatPlexMod_ChatIntegrations.UI
{
    /// <summary>
    /// Settings right view controller
    /// </summary>
    internal sealed class SettingsRightView : ViewController<SettingsRightView>
    {
        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private readonly List<EventListItem> m_FilteredList = new List<EventListItem>();

        private EventCreateModal   m_EventCreateModal;
        private EventImportModal   m_EventImportModal;
        private XUIVVList          m_Events;
        private EventTemplateModal m_EventTemplateModal;
        private XUIDropdown        m_Filter;
        private EventListItem      m_SelectedListItem;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On view creation
        /// </summary>
        protected override void OnViewCreation()
        {
            Templates.FullRectLayout(
                    XUIHLayout.Make(
                            XUIText.Make("Filter"),
                            XUIDropdown.Make()
                                .SetOptions(new List<string> { "All" }.Union(ChatIntegrations.RegisteredEventTypes)
                                                .ToList())
                                .OnValueChanged((_, x) => OnFilterChanged(x))
                                .Bind(ref m_Filter)
                        )
                        .OnReady(x => x.CSizeFitter.enabled                   = false)
                        .OnReady(x => x.HOrVLayoutGroup.childForceExpandWidth = true),
                    XUIHLayout.Make(
                            XUIVVList.Make()
                                .SetListCellPrefab(ListCellPrefabs<TextListCell>.Get())
                                .OnListItemSelected(OnEventSelected)
                                .Bind(ref m_Events)
                        )
                        .SetHeight(50)
                        .SetSpacing(0)
                        .SetPadding(0)
                        .SetBackground(true)
                        .OnReady(x => x.CSizeFitter.horizontalFit =
                                     x.CSizeFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained)
                        .OnReady(x => x.HOrVLayoutGroup.childForceExpandWidth  = true)
                        .OnReady(x => x.HOrVLayoutGroup.childForceExpandHeight = true),
                    XUIHLayout.Make("ExpandedButtonsLine",
                                    XUIPrimaryButton.Make("New").OnClick(OnNewButton),
                                    XUIPrimaryButton.Make("Rename").OnClick(OnRenameButton),
                                    XUIPrimaryButton.Make("Toggle").OnClick(OnToggleButton),
                                    XUIPrimaryButton.Make("Delete").OnClick(OnDeleteButton)
                        )
                        .SetPadding(0)
                        .OnReady(x => x.CSizeFitter.enabled = false)
                        .ForEachDirect<XUIPrimaryButton>(y => y.OnReady(x => x.CSizeFitter.horizontalFit =
                                                                            ContentSizeFitter.FitMode.Unconstrained)),
                    XUIHLayout.Make("ExpandedButtonsLine",
                                    XUISecondaryButton.Make("Export").OnClick(OnExportButton),
                                    XUISecondaryButton.Make("Import").OnClick(OnImportButton),
                                    XUISecondaryButton.Make("Clone").OnClick(OnCloneButton),
                                    XUISecondaryButton.Make("Templates").OnClick(OnTemplatesButton),
                                    XUISecondaryButton.Make("Convert").OnClick(OnConvertButton)
                        )
                        .SetPadding(0)
                        .OnReady(x => x.CSizeFitter.enabled = false)
                        .ForEachDirect<XUISecondaryButton>(y => y.OnReady(x => x.CSizeFitter.horizontalFit =
                                                                              ContentSizeFitter.FitMode.Unconstrained))
                )
                .SetBackground(true, null, true)
                .BuildUI(transform);

            m_EventCreateModal   = CreateModal<EventCreateModal>();
            m_EventImportModal   = CreateModal<EventImportModal>();
            m_EventTemplateModal = CreateModal<EventTemplateModal>();

            m_Filter.SetValue("All");
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On filter changed
        /// </summary>
        /// <param name="p_Value">New value</param>
        private void OnFilterChanged(string p_Value)
        {
            m_FilteredList.Clear();
            IReadOnlyList<IEventBase> l_Events     = ChatIntegrations.Instance.Events;
            int                       l_EventCount = l_Events.Count;
            for (int l_I = 0; l_I < l_EventCount; ++l_I)
            {
                IEventBase l_Event = l_Events[l_I];
                if (p_Value == null || p_Value == "All" || l_Event.GetTypeName() == p_Value)
                    m_FilteredList.Add(new EventListItem(l_Event));
            }

            m_FilteredList.Sort((x, y) => (x.Event.GetTypeName() + x.Event.GenericModel.Name).CompareTo(
                                    y.Event.GetTypeName() + y.Event.GenericModel.Name));

            m_Events.SetListItems(m_FilteredList);
        }

        /// <summary>
        /// On event selected
        /// </summary>
        /// <param name="p_SelectedItem">Selected item</param>
        private void OnEventSelected(IListItem p_SelectedItem)
        {
            m_SelectedListItem = p_SelectedItem as EventListItem;
            if (m_SelectedListItem == null)
            {
                SettingsMainView.Instance?.SelectEvent(null);
                return;
            }

            SettingsMainView.Instance?.SelectEvent(m_SelectedListItem.Event);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// New event button
        /// </summary>
        private void OnNewButton()
        {
            ShowModal(m_EventCreateModal);
            m_EventCreateModal.Init(p_CreatedEvent =>
            {
                if (p_CreatedEvent == null)
                    return;

                if (m_Filter.Element.GetValue() == "All" || m_Filter.Element.GetValue() == p_CreatedEvent.GetTypeName())
                {
                    var l_NewItem = new EventListItem(p_CreatedEvent);
                    m_FilteredList.Add(l_NewItem);
                    m_Events.AddListItem(l_NewItem);
                    m_Events.SetSelectedListItem(l_NewItem);
                }
                else
                    m_Filter.SetValue(p_CreatedEvent.GetTypeName());
            });
        }

        /// <summary>
        /// Rename event button
        /// </summary>
        private void OnRenameButton()
        {
            if (!EnsureEventSelected())
                return;

            ShowKeyboardModal(m_SelectedListItem.Event.GenericModel.Name, x =>
            {
                m_SelectedListItem.Event.GenericModel.Name = x;
                m_SelectedListItem.Refresh();
            });
        }

        /// <summary>
        /// Toggle enable/disable on a event
        /// </summary>
        private void OnToggleButton()
        {
            if (!EnsureEventSelected())
                return;

            if (m_SelectedListItem.Event.IsEnabled)
            {
                ShowConfirmationModal(
                    $"Do you want to disable event\n\"{m_SelectedListItem.Event.GenericModel.Name}\"?", p_Confirm =>
                    {
                        if (!p_Confirm)
                            return;

                        ChatIntegrations.Instance.ToggleEvent(m_SelectedListItem.Event);
                        m_SelectedListItem.Refresh();
                    });
            }
            else
            {
                ShowConfirmationModal($"Do you want to enable event\n\"{m_SelectedListItem.Event.GenericModel.Name}\"?",
                                      p_Confirm =>
                                      {
                                          if (!p_Confirm)
                                              return;

                                          ChatIntegrations.Instance.ToggleEvent(m_SelectedListItem.Event);
                                          m_SelectedListItem.Refresh();
                                      });
            }
        }

        /// <summary>
        /// Delete event button
        /// </summary>
        private void OnDeleteButton()
        {
            if (!EnsureEventSelected())
                return;

            ShowConfirmationModal(
                $"<color=red>Do you want to delete event</color>\n\"{m_SelectedListItem.Event.GenericModel.Name}\"?",
                p_Confirm =>
                {
                    if (!p_Confirm)
                        return;

                    ChatIntegrations.Instance.DeleteEvent(m_SelectedListItem.Event);

                    m_FilteredList.Remove(m_SelectedListItem);
                    m_Events.RemoveListItem(m_SelectedListItem);
                });
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Export an event
        /// </summary>
        private void OnExportButton()
        {
            if (!EnsureEventSelected())
                return;

            IEventBase l_Event      = m_SelectedListItem.Event;
            JObject    l_Serialized = l_Event.Serialize();

            string l_EventName = l_Event.GenericModel.Name;
            if (l_EventName.Length > 20)
                l_EventName = l_EventName.Substring(0, 20);

            string l_FileName = Time.UnixTimeNow() + "_" + l_Event.GetTypeName() + "_" + l_EventName + ".bspci";
            l_FileName = string.Concat(l_FileName.Split(Path.GetInvalidFileNameChars()));

            File.WriteAllText(ChatIntegrations.s_EXPORT_PATH + l_FileName, l_Serialized.ToString(Formatting.Indented),
                              Encoding.Unicode);

            ShowMessageModal("Event exported in\n" + ChatIntegrations.s_EXPORT_PATH);
        }

        /// <summary>
        /// Import an event
        /// </summary>
        private void OnImportButton()
        {
            ShowModal(m_EventImportModal);
            m_EventImportModal.Init(p_ImportedEvent =>
            {
                if (p_ImportedEvent == null)
                    return;

                if (m_Filter.Element.GetValue() == "All" ||
                    m_Filter.Element.GetValue() == p_ImportedEvent.GetTypeName())
                {
                    var l_NewItem = new EventListItem(p_ImportedEvent);
                    m_FilteredList.Add(l_NewItem);
                    m_Events.AddListItem(l_NewItem);
                    m_Events.SetSelectedListItem(l_NewItem);
                }
                else
                    m_Filter.SetValue(p_ImportedEvent.GetTypeName());
            });
        }

        /// <summary>
        /// Clone an event
        /// </summary>
        private void OnCloneButton()
        {
            if (!EnsureEventSelected())
                return;

            IEventBase l_Event = m_SelectedListItem.Event;
            JObject    l_Serialized = l_Event.Serialize();
            IEventBase l_NewEvent = ChatIntegrations.Instance.AddEventFromSerialized(l_Serialized, false, true, out _);

            if (l_NewEvent == null)
                ShowMessageModal("Clone failed, check logs!");
            else
            {
                var l_NewItem = new EventListItem(l_NewEvent);
                m_FilteredList.Add(l_NewItem);
                m_Events.AddListItem(l_NewItem);
                m_Events.SetSelectedListItem(l_NewItem);
            }
        }

        /// <summary>
        /// Template event
        /// </summary>
        private void OnTemplatesButton()
        {
            ShowModal(m_EventTemplateModal);
            m_EventTemplateModal.Init(p_CreatedEvent =>
            {
                if (p_CreatedEvent == null)
                    return;

                if (m_Filter.Element.GetValue() == "All" || m_Filter.Element.GetValue() == p_CreatedEvent.GetTypeName())
                {
                    var l_NewItem = new EventListItem(p_CreatedEvent);
                    m_FilteredList.Add(l_NewItem);
                    m_Events.AddListItem(l_NewItem);
                    m_Events.SetSelectedListItem(l_NewItem);
                }
                else
                    m_Filter.SetValue(p_CreatedEvent.GetTypeName());
            });
        }

        /// <summary>
        /// Convert an event
        /// </summary>
        private void OnConvertButton()
        {
            if (!EnsureEventSelected())
                return;

            IEventBase l_Event = m_SelectedListItem.Event;
            if (l_Event is Dummy)
            {
                ShowMessageModal("This event is already a dummy event!");
                return;
            }

            ShowConfirmationModal(
                $"<color=yellow>Do you want to convert event</color>\n\"{l_Event.GenericModel.Name}\" <color=yellow>to Dummy?",
                p_Confirm =>
                {
                    if (!p_Confirm)
                        return;

                    JObject l_Serialized = l_Event.Serialize();
                    l_Serialized["Type"]          =  string.Join(".", typeof(Dummy).Namespace, typeof(Dummy).Name);
                    l_Serialized["Event"]["Type"] =  string.Join(".", typeof(Dummy).Namespace, typeof(Dummy).Name);
                    l_Serialized["Event"]["Name"] += " (Converted)";

                    IEventBase l_NewEvent =
                        ChatIntegrations.Instance.AddEventFromSerialized(l_Serialized, false, true, out _);
                    if (l_NewEvent == null)
                        ShowMessageModal("Clone failed, check logs!");
                    else
                    {
                        if (m_Filter.Element.GetValue() == "All" ||
                            m_Filter.Element.GetValue() == l_NewEvent.GetTypeName())
                        {
                            var l_NewItem = new EventListItem(l_NewEvent);
                            m_FilteredList.Add(l_NewItem);
                            m_Events.AddListItem(l_NewItem);
                            m_Events.SetSelectedListItem(l_NewItem);
                        }
                        else
                            m_Filter.SetValue(l_NewEvent.GetTypeName());
                    }
                });
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Ensure that an event is selected
        /// </summary>
        /// <returns></returns>
        private bool EnsureEventSelected()
        {
            if (m_SelectedListItem == null)
            {
                ShowMessageModal("Please select an event first!");
                return false;
            }

            return true;
        }
    }
}
