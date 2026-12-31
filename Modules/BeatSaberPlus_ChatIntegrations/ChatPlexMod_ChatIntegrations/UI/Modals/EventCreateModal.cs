using System;
using System.Linq;
using ChatPlexMod_ChatIntegrations.Interfaces;
using CP_SDK;
using CP_SDK.Misc;
using CP_SDK.UI;
using CP_SDK.XUI;

namespace ChatPlexMod_ChatIntegrations.UI.Modals
{
    /// <summary>
    /// Event create modal
    /// </summary>
    internal sealed class EventCreateModal : IModal
    {
        private Action<IEventBase> m_Callback;
        private XUITextInput       m_Name;
        private string             m_Selected;
        private XUIDropdown        m_Type;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On modal show
        /// </summary>
        public override void OnShow()
        {
            if (m_Type != null)
                return;

            Templates.ModalRectLayout(
                    XUIText.Make("What kind of event do you want to create?"),
                    XUIDropdown.Make()
                        .SetOptions(ChatIntegrations.RegisteredEventTypes.ToList())
                        .OnValueChanged((_, p_Selected) => m_Selected = p_Selected)
                        .Bind(ref m_Type),
                    XUITextInput.Make("", "Name...")
                        .Bind(ref m_Name),
                    XUIHLayout.Make(
                            XUISecondaryButton.Make("Cancel", OnCancelButton).SetWidth(30f),
                            XUIPrimaryButton.Make("Create", OnCreateButton).SetWidth(30f)
                        )
                        .SetPadding(0)
                )
                .SetWidth(90.0f)
                .BuildUI(transform);
        }

        /// <summary>
        /// On modal close
        /// </summary>
        public override void OnClose()
        {
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Init
        /// </summary>
        /// <param name="p_Callback">Callback</param>
        public void Init(Action<IEventBase> p_Callback) => m_Callback = p_Callback;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On cancel button
        /// </summary>
        private void OnCancelButton() => VController.CloseModal(this);

        /// <summary>
        /// On create button
        /// </summary>
        private void OnCreateButton()
        {
            try
            {
                IEventBase l_NewEvent = ChatIntegrations.CreateEvent(m_Selected);
                if (l_NewEvent != null)
                {
                    string l_Name = m_Name.Element.GetValue();
                    if (string.IsNullOrEmpty(l_Name))
                        l_Name = "New " + m_Selected + " " + Time.UnixTimeNow();

                    l_NewEvent.GenericModel.Name = l_Name;

                    ChatIntegrations.Instance.AddEvent(l_NewEvent);

                    VController.CloseModal(this);

                    try
                    {
                        m_Callback?.Invoke(l_NewEvent);
                    }
                    catch (Exception l_Exception)
                    {
                        ChatPlexSDK.Logger.Error(
                            "[ChatPlexMod_ChatIntegrations.UI][EventCreateModal.OnCreateButton] Error:");
                        ChatPlexSDK.Logger.Error(l_Exception);
                    }
                }
                else
                {
                    VController.CloseModal(this);
                    VController.ShowMessageModal("No type selected!");
                }
            }
            catch (Exception l_Exception)
            {
                VController.CloseModal(this);
                VController.ShowMessageModal("Unknown error!");

                ChatPlexSDK.Logger.Error("[ChatPlexMod_ChatIntegrations.UI][EventCreateModal.OnCreateButton] Error:");
                ChatPlexSDK.Logger.Error(l_Exception);
            }
        }
    }
}
