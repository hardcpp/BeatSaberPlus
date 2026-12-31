using CP_SDK.UI;
using CP_SDK.XUI;
using TMPro;
using UnityEngine;

namespace BeatSaberPlus_SongOverlay.UI
{
    /// <summary>
    /// Settings left view
    /// </summary>
    internal sealed class SettingsLeftView : ViewController<SettingsLeftView>
    {
        /// <summary>
        /// On view creation
        /// </summary>
        protected override void OnViewCreation()
        {
            Templates.FullRectLayout(
                    Templates.TitleBar("Information"),
                    Templates.ScrollableInfos(55,
                                              XUIText.Make("This module provide a server for Web based song overlays!")
                                                  .SetAlign(TextAlignmentOptions.Left)
                    ),
                    Templates.ExpandedButtonsLine(
                        XUIPrimaryButton.Make("Documentation", OnDocumentationButton)
                    )
                )
                .SetBackground(true, null, true)
                .BuildUI(transform);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Documentation button
        /// </summary>
        private void OnDocumentationButton()
        {
            ShowMessageModal("URL opened in your web browser.");
            Application.OpenURL(SongOverlay.Instance.DocumentationURL);
        }
    }
}
