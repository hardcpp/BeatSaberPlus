using ChatPlexMod_ChatIntegrations.Interfaces;
using CP_SDK.UI.Data;

namespace ChatPlexMod_ChatIntegrations.UI.Data
{
    /// <summary>
    /// Action list item
    /// </summary>
    internal class ActionListItem : IListItem
    {
        public IActionBase Action;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="p_Action">Action</param>
        public ActionListItem(IActionBase p_Action)
        {
            Action = p_Action;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On show
        /// </summary>
        public override void OnShow() => Refresh();

        /// <summary>
        /// On hide
        /// </summary>
        public override void OnHide()
        {
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Refresh
        /// </summary>
        public void Refresh()
        {
            if (Cell == null || !(Cell is TextListCell l_TextListCell))
                return;

            string l_Text = "<align=\"left\">" + (Action.IsEnabled
                ? "<color=yellow>" + Action.GetTypeName().Replace("_", "::</color><b>")
                : "<alpha=#70>"    + Action.GetTypeName().Replace("_", "::"));
            l_TextListCell.Text.SetText(l_Text);
        }
    }
}
