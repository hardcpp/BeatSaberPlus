using System;
using System.Collections.Generic;
using System.Linq;
using CP_SDK.Chat;
using CP_SDK.Chat.Interfaces;
using CP_SDK.UI;
using CP_SDK.XUI;

namespace ChatPlexMod_Chat.UI
{
    /// <summary>
    /// Moderation main screen
    /// </summary>
    internal sealed class ModerationMainView : ViewController<ModerationMainView>
    {
        /// <summary>
        /// On view creation
        /// </summary>
        protected override void OnViewCreation()
        {
            Templates.FullRectLayoutMainView(
                    Templates.TitleBar("Send message")
                )
                .SetBackground(true, null, true)
                .BuildUI(transform);
        }

        /// <summary>
        /// On view activation
        /// </summary>
        protected override void OnViewActivation() => ShowKeyboard();

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Show keyboard
        /// </summary>
        private void ShowKeyboard()
        {
            var l_CustomKeys = new List<(string, Action, string)>
            {
                (" USERNAME ", () =>
                {
                    if (ModerationRightView.Instance?.SelectedItem == null)
                        ShowMessageModal("Please select an user on the right panel!");
                    else
                        InsertTextWithSpace(ModerationRightView.Instance.SelectedItem.User.DisplayName);
                }, "#7eaffc")
            };

            /// Add custom keys
            List<string> l_ConfigCustomKeys = CConfig.Instance.ModerationKeys;
            if (l_ConfigCustomKeys != null && l_ConfigCustomKeys.Count != 0)
            {
                foreach (string l_Var in l_ConfigCustomKeys)
                    l_CustomKeys.Add((" " + l_Var + " ", () => ChangePrefix(l_Var), null));
            }

            ShowKeyboardModal("", SendPressed, ShowKeyboard, l_CustomKeys);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Change message prefix
        /// </summary>
        /// <param name="p_Prefix">New prefix</param>
        private void ChangePrefix(string p_Prefix)
        {
            string l_KeyboardValue = KeyboardModal_GetValue();
            if (p_Prefix.StartsWith("!") || p_Prefix.StartsWith("/"))
            {
                if (!l_KeyboardValue.StartsWith("/") && !l_KeyboardValue.StartsWith("!"))
                    KeyboardModal_SetValue(p_Prefix + " " + l_KeyboardValue);
                else
                {
                    if (l_KeyboardValue.Contains(' '))
                    {
                        string[] l_Parts = l_KeyboardValue.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        KeyboardModal_SetValue(p_Prefix + " " + string.Join(" ", l_Parts.Skip(1).ToArray()));
                    }
                    else
                        KeyboardModal_Append(p_Prefix + " ");
                }
            }
            else
                InsertTextWithSpace(p_Prefix);
        }

        /// <summary>
        /// Insert text with space
        /// </summary>
        /// <param name="p_Text">Text to insert</param>
        private void InsertTextWithSpace(string p_Text)
        {
            string l_KeyboardValue = KeyboardModal_GetValue();

            if (l_KeyboardValue.Length                           == 0) KeyboardModal_Append(p_Text);
            else if (l_KeyboardValue[l_KeyboardValue.Length - 1] != ' ') KeyboardModal_Append(" " + p_Text);
            else KeyboardModal_Append(p_Text);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On enter pressed
        /// </summary>
        /// <param name="p_Text"></param>
        internal void SendPressed(string p_Text)
        {
            ShowKeyboard();

            if (Service.Multiplexer.Channels.Count == 0)
                return;

            foreach ((IChatService, IChatChannel) l_Channel in Service.Multiplexer.Channels)
                l_Channel.Item1.SendTextMessage(l_Channel.Item2, p_Text);
        }
    }
}
