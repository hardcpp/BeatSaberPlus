using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ChatPlexMod_ChatIntegrations.Interfaces;
using CP_SDK;
using CP_SDK.UI;
using CP_SDK.XUI;
using Newtonsoft.Json.Linq;

namespace ChatPlexMod_ChatIntegrations.UI.Modals
{
    /// <summary>
    /// Event import modal
    /// </summary>
    internal sealed class EventImportModal : IModal
    {
        private Action<IEventBase> m_Callback;
        private XUIDropdown        m_File;
        private string             m_Selected;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On modal show
        /// </summary>
        public override void OnShow()
        {
            if (m_File != null)
                return;

            Templates.ModalRectLayout(
                    XUIText.Make("Which event do you want to import?"),
                    XUIDropdown.Make()
                        .OnValueChanged((_, p_Selected) => m_Selected = p_Selected)
                        .Bind(ref m_File),
                    XUIHLayout.Make(
                            XUISecondaryButton.Make("Cancel", OnCancelButton).SetWidth(30f),
                            XUIPrimaryButton.Make("Import", OnImportButton).SetWidth(30f)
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
        public void Init(Action<IEventBase> p_Callback)
        {
            m_Selected = string.Empty;

            var l_Files = new List<string>();
            foreach (string l_File in Directory.GetFiles(ChatIntegrations.s_IMPORT_PATH, "*.bspci"))
                l_Files.Add(Path.GetFileNameWithoutExtension(l_File));

            m_File.SetOptions(l_Files);

            m_Callback = p_Callback;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On cancel button
        /// </summary>
        private void OnCancelButton() => VController.CloseModal(this);

        /// <summary>
        /// On import button
        /// </summary>
        private void OnImportButton()
        {
            string l_FileName = ChatIntegrations.s_IMPORT_PATH + m_Selected + ".bspci";

            if (File.Exists(l_FileName))
            {
                string l_Raw = File.ReadAllText(l_FileName, Encoding.Unicode);

                try
                {
                    JObject l_JObject = JObject.Parse(l_Raw);
                    IEventBase l_NewEvent =
                        ChatIntegrations.Instance.AddEventFromSerialized(l_JObject, true, false, out string l_Error);

                    if (l_NewEvent != null)
                    {
                        VController.CloseModal(this);

                        try
                        {
                            m_Callback?.Invoke(l_NewEvent);
                        }
                        catch (Exception l_Exception)
                        {
                            ChatPlexSDK.Logger.Error(
                                "[ChatPlexMod_ChatIntegrations.UI][ProfileImportModal.EventImportModal] Error:");
                            ChatPlexSDK.Logger.Error(l_Exception);
                        }
                    }
                    else
                    {
                        VController.CloseModal(this);
                        VController.ShowMessageModal("Error importing profile!");
                    }
                }
                catch (Exception l_Exception)
                {
                    VController.CloseModal(this);
                    VController.ShowMessageModal("Unknown error!");

                    ChatPlexSDK.Logger.Error(
                        "[ChatPlexMod_ChatIntegrations.UI][EventCreateModal.OnCreateButton] Error:");
                    ChatPlexSDK.Logger.Error(l_Exception);
                }
            }
            else
            {
                VController.CloseModal(this);
                VController.ShowMessageModal("File not found!");
            }
        }
    }
}
