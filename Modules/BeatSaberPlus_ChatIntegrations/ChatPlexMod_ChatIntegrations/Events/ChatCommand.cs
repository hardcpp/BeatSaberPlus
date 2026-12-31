using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ChatPlexMod_ChatIntegrations.Conditions;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using ChatPlexMod_ChatIntegrations.UI;
using CP_SDK.Chat.Interfaces;
using CP_SDK.XUI;
using TMPro;
using UnityEngine;

namespace ChatPlexMod_ChatIntegrations.Events
{
    /// <summary>
    /// Chat command event
    /// </summary>
    public class ChatCommand : IEvent<ChatCommand, Models.Events.ChatCommand>
    {
        public override IReadOnlyList<(EValueType, string)> ProvidedValues      { get; protected set; }
        public override IReadOnlyList<string>               AvailableConditions { get; protected set; }
        public override IReadOnlyList<string>               AvailableActions    { get; protected set; }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Constructor
        /// </summary>
        public ChatCommand()
        {
            /// Build provided values list
            ProvidedValues = new List<(EValueType, string)>
            {
                (EValueType.Emotes, "MessageEmotes"),
                (EValueType.Integer, "MessageNumber"),
                (EValueType.String, "MessageContent"),
                (EValueType.String, "UserName")
            }.AsReadOnly();

            RegisterCustomCondition("User_Permissions", () => new User_Permissions(), true);

            /// Build possible list
            AvailableConditions = new List<string>()
                .Union(ChatIntegrations.RegisteredGlobalConditionsTypes)
                .Union(GetCustomConditionTypes())
                .Distinct().ToList().AsReadOnly();

            /// Build possible list
            AvailableActions = new List<string>()
                .Union(ChatIntegrations.RegisteredGlobalActionsTypes)
                .Union(GetCustomActionTypes())
                .Distinct().ToList().AsReadOnly();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private XUIText m_CurrentCommandText;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Build editing UI
        /// </summary>
        /// <param name="p_Parent">Parent transform</param>
        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new IXUIElement[]
            {
                XUIVLayout.Make(
                        XUIText.Make(
                                "This event will be triggered when someone uses the command which you've configured\n" +
                                "You can change the command by clicking the rebind button bellow")
                            .SetAlign(TextAlignmentOptions.Midline)
                    )
                    .SetBackground(true),
                XUIText.Make("Current command : ")
                    .SetAlign(TextAlignmentOptions.Midline)
                    .Bind(ref m_CurrentCommandText),
                XUIPrimaryButton.Make("Rebind", OnRebindButton)
            };

            BuildUIAuto(p_Parent);

            UpdateUI();
        }

        /// <summary>
        /// Update UI component values
        /// </summary>
        private void UpdateUI() => m_CurrentCommandText.Element.SetText("Current command: " + Model.Command);

        /// <summary>
        /// Rebind button pressed
        /// </summary>
        private void OnRebindButton()
        {
            SettingsMainView.Instance.ShowKeyboardModal(Model.Command, p_Result =>
            {
                if (p_Result.Length > 0 && p_Result[0] != '!')
                    p_Result = "!" + p_Result;

                int l_FirstSpaceIndex = p_Result.IndexOf(' ');

                Model.Command =
                    (l_FirstSpaceIndex != -1 ? p_Result.Substring(0, l_FirstSpaceIndex) : p_Result).ToLower();

                /// Update UI
                UpdateUI();
            });
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Handle
        /// </summary>
        /// <param name="p_Context">Event context</param>
        protected sealed override bool CanBeExecuted(EventContext p_Context)
        {
            /// Ensure that we have all data
            if (p_Context.Type    != ETriggerType.ChatMessage || p_Context.ChatService == null ||
                p_Context.Channel == null                     || p_Context.User == null || p_Context.Message == null)
                return false;

            /// Look for command sign
            if (p_Context.Message.Message.Length < 2 || p_Context.Message.Message[0] != '!')
                return false;

            int l_FirstSpaceIndex = p_Context.Message.Message.IndexOf(' ');
            string l_Command = (l_FirstSpaceIndex != -1
                ? p_Context.Message.Message.Substring(0, l_FirstSpaceIndex)
                : p_Context.Message.Message).ToLower();

            return l_Command == Model.Command;
        }

        /// <summary>
        /// Build provided value dictionary
        /// </summary>
        /// <param name="p_Context">Event context</param>
        protected sealed override void BuildProvidedValues(EventContext p_Context)
        {
            int l_FirstSpaceIndex = p_Context.Message.Message.IndexOf(' ');

            IChatEmote[] l_Emotes  = p_Context.Message.Emotes;
            long?        l_Number  = null;
            string       l_Content = null;

            if (l_FirstSpaceIndex != -1)
            {
                string l_Remaining = p_Context.Message.Message.Substring(l_FirstSpaceIndex + 1);

                if (long.TryParse(Regex.Match(l_Remaining, @"-?\d+").Value, out long l_NumberVal))
                    l_Number = l_NumberVal;

                l_Content = l_Remaining;
            }

            p_Context.AddValue(EValueType.String,  "UserName",       p_Context.User.DisplayName);
            p_Context.AddValue(EValueType.Emotes,  "MessageEmotes",  l_Emotes);
            p_Context.AddValue(EValueType.Integer, "MessageNumber",  l_Number);
            p_Context.AddValue(EValueType.String,  "MessageContent", l_Content);
        }
    }
}
