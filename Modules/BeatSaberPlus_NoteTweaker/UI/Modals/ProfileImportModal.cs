using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CP_SDK.Config.JsonConverters;
using CP_SDK.UI;
using CP_SDK.XUI;
using Newtonsoft.Json;

namespace BeatSaberPlus_NoteTweaker.UI.Modals
{
    /// <summary>
    /// Profile import modal
    /// </summary>
    internal sealed class ProfileImportModal : IModal
    {
        private Action      m_Callback;
        private XUIDropdown m_Dropdown;
        private string      m_Selected;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On modal show
        /// </summary>
        public override void OnShow()
        {
            if (m_Dropdown != null)
                return;

            Templates.ModalRectLayout(
                    XUIText.Make("What profile do you want to import?"),
                    XUIDropdown.Make()
                        .OnValueChanged((_, p_Selected) => m_Selected = p_Selected)
                        .Bind(ref m_Dropdown),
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
        public void Init(Action p_Callback)
        {
            m_Callback = null;
            m_Selected = string.Empty;

            var l_Files = new List<string>();
            foreach (string l_File in Directory.GetFiles(NoteTweaker.IMPORT_FOLDER, "*.bspnt"))
                l_Files.Add(Path.GetFileNameWithoutExtension(l_File));

            m_Dropdown.SetOptions(l_Files);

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
            string l_FileName = NoteTweaker.IMPORT_FOLDER + m_Selected + ".bspnt";

            if (File.Exists(l_FileName))
            {
                string l_Raw = File.ReadAllText(l_FileName, Encoding.Unicode);

                try
                {
                    var l_NewProfile = JsonConvert.DeserializeObject<NTConfig._Profile>(l_Raw, new ColorConverter());

                    l_NewProfile.Name += " (Imported)";

                    if (l_NewProfile != null)
                    {
                        NTConfig.Instance.Profiles.Add(l_NewProfile);

                        VController.CloseModal(this);

                        try
                        {
                            m_Callback?.Invoke();
                        }
                        catch (Exception l_Exception)
                        {
                            Logger.Instance.Error(
                                "[BeatSaberPlus_NoteTweaker.UI][ProfileImportModal.OnImportButton] Error:");
                            Logger.Instance.Error(l_Exception);
                        }
                    }
                    else
                    {
                        VController.CloseModal(this);
                        VController.ShowMessageModal("Error importing profile!");
                    }
                }
                catch
                {
                    VController.CloseModal(this);
                    VController.ShowMessageModal("Invalid file!");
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
