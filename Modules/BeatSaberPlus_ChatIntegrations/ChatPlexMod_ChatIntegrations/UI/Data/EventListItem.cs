using ChatPlexMod_ChatIntegrations.Interfaces;
using CP_SDK.UI.Data;

namespace ChatPlexMod_ChatIntegrations.UI.Data
{
    /// <summary>
    /// Event list item
    /// </summary>
    internal class EventListItem : IListItem
    {
        public IEventBase Event;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="p_Event">Event</param>
        public EventListItem(IEventBase p_Event)
        {
            Event = p_Event;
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

            string l_Text = "<line-height=1%><align=\"left\">";

            if (!Event.IsEnabled)
                l_Text += "<alpha=#70>";
            else
                l_Text += "<b>";

            l_Text += (Event.IsEnabled ? "<color=yellow>" : "") + "[" + Event.GetTypeName() + "] " +
                      (Event.IsEnabled ? "</color>" : "");
            l_Text += " ";
            l_Text += Event.GenericModel.Name.Length > 40
                ? Event.GenericModel.Name.Substring(0, 37) + "..."
                : Event.GenericModel.Name;

            if (!Event.IsEnabled)
                l_Text += " (Disabled)";
            else
                l_Text += "</b>";

            l_Text += "\n<line-height=100%><align=\"right\">" + Event.GenericModel.UsageCount + " use(s)";

            l_TextListCell.Text.SetText(l_Text);
        }
    }
}
