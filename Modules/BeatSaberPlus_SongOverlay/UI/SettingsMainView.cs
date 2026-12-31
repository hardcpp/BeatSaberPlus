using CP_SDK.UI;
using CP_SDK.XUI;
using TMPro;

namespace BeatSaberPlus_SongOverlay.UI
{
    /// <summary>
    /// Settings main view
    /// </summary>
    internal sealed class SettingsMainView : ViewController<SettingsMainView>
    {
        /// <summary>
        /// On view creation
        /// </summary>
        protected override void OnViewCreation()
        {
            Templates.FullRectLayoutMainView(
                    Templates.TitleBar("Song Overlay - Settings"),
                    XUIText.Make("No settings available yet...")
                        .SetStyle(FontStyles.Italic)
                        .SetAlign(TextAlignmentOptions.Midline),
                    XUIVSpacer.Make(60f)
                )
                .SetBackground(true, null, true)
                .BuildUI(transform);
        }

        /// <summary>
        /// On view deactivation
        /// </summary>
        protected override void OnViewDeactivation() => SOConfig.Instance.Save();
    }
}
