using System.Collections.Generic;
using ChatPlexMod_Chat.UI.Data;
using CP_SDK.Chat;
using CP_SDK.Chat.Interfaces;
using CP_SDK.Chat.Services.Twitch;
using CP_SDK.UI;
using CP_SDK.UI.Data;
using CP_SDK.XUI;
using UnityEngine.UI;

namespace ChatPlexMod_Chat.UI
{
    /// <summary>
    /// Moderation right view
    /// </summary>
    internal sealed class ModerationRightView : ViewController<ModerationRightView>
    {
        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private readonly List<ChatUserListItem> m_Items = new List<ChatUserListItem>();
        private          XUIVVList              m_List;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public ChatUserListItem SelectedItem { get; private set; }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On view creation
        /// </summary>
        protected override void OnViewCreation()
        {
            Templates.FullRectLayout(
                    Templates.TitleBar("Channel Active Users (Last 40 ones)"),
                    XUIHLayout.Make(
                            XUIVVList.Make()
                                .SetListCellPrefab(ListCellPrefabs<TextListCell>.Get())
                                .OnListItemSelected(OnListItemSelect)
                                .Bind(ref m_List)
                        )
                        .SetHeight(55)
                        .SetSpacing(0)
                        .SetPadding(0)
                        .SetBackground(true)
                        .OnReady(x => x.CSizeFitter.horizontalFit =
                                     x.CSizeFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained)
                        .OnReady(x => x.HOrVLayoutGroup.childForceExpandWidth  = true)
                        .OnReady(x => x.HOrVLayoutGroup.childForceExpandHeight = true),
                    Templates.ExpandedButtonsLine(
                        XUIPrimaryButton.Make("TimeOut(10 min)").OnClick(OnTimeOutButton),
                        XUIPrimaryButton.Make("Ban").OnClick(OnBanButton),
                        XUIPrimaryButton.Make("Mod").OnClick(OnModButton),
                        XUIPrimaryButton.Make("UnMod").OnClick(OnUnModButton)
                    )
                )
                .SetBackground(true, null, true)
                .BuildUI(transform);
        }

        /// <summary>
        /// On view activation
        /// </summary>
        protected override void OnViewActivation()
            => Refresh();

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Refresh event list
        /// </summary>
        internal void Refresh()
        {
            m_Items.Clear();
            for (int l_I = 0; l_I < Chat.Instance.LastChatUsers.Count; ++l_I)
                m_Items.Add(new ChatUserListItem(Chat.Instance.LastChatUsers[l_I].Item1,
                                                 Chat.Instance.LastChatUsers[l_I].Item2));
            m_Items.Sort((x, y) => x.User.DisplayName.CompareTo(y.User.DisplayName));

            m_List.SetListItems(m_Items);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On user selected
        /// </summary>
        /// <param name="p_SelectedItem">Selected item</param>
        private void OnListItemSelect(IListItem p_SelectedItem)
            => SelectedItem = (ChatUserListItem)p_SelectedItem;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// TimeOut an user
        /// </summary>
        private void OnTimeOutButton()
        {
            if (!EnsureItemSelected() || !EnsurePermissions())
                return;

            ShowConfirmationModal($"Do you really want to <b>TimeOut</b> user\n{SelectedItem.User.DisplayName}?", x =>
            {
                if (!x)
                    return;

                foreach ((IChatService, IChatChannel) l_Current in Service.Multiplexer.Channels)
                {
                    if (l_Current.Item1 is TwitchService)
                        l_Current.Item1.SendTextMessage(l_Current.Item2, $"/timeout {SelectedItem.User.UserName}");
                }
            });
        }

        /// <summary>
        /// Ban an user
        /// </summary>
        private void OnBanButton()
        {
            if (!EnsureItemSelected() || !EnsurePermissions())
                return;

            ShowConfirmationModal($"Do you really want to <b>Ban</b> user\n{SelectedItem.User.DisplayName}?", x =>
            {
                if (!x)
                    return;

                foreach ((IChatService, IChatChannel) l_Current in Service.Multiplexer.Channels)
                {
                    if (l_Current.Item1 is TwitchService)
                        l_Current.Item1.SendTextMessage(l_Current.Item2, $"/ban {SelectedItem.User.UserName}");
                }
            });
        }

        /// <summary>
        /// Mod an user
        /// </summary>
        private void OnModButton()
        {
            if (!EnsureItemSelected() || !EnsurePermissions())
                return;

            ShowConfirmationModal($"Do you really want to <b>Mod</b> user\n{SelectedItem.User.DisplayName}?", x =>
            {
                if (!x)
                    return;

                foreach ((IChatService, IChatChannel) l_Current in Service.Multiplexer.Channels)
                {
                    if (l_Current.Item1 is TwitchService)
                        SelectedItem.Service.SendTextMessage(l_Current.Item2, $"/mod {SelectedItem.User.UserName}");
                }
            });
        }

        /// <summary>
        /// UnMod an user
        /// </summary>
        private void OnUnModButton()
        {
            if (!EnsureItemSelected() || !EnsurePermissions())
                return;

            ShowConfirmationModal($"Do you really want to <b>UnMod</b> user\n{SelectedItem.User.DisplayName}?", x =>
            {
                if (!x)
                    return;

                foreach ((IChatService, IChatChannel) l_Current in Service.Multiplexer.Channels)
                {
                    if (l_Current.Item1 is TwitchService)
                        l_Current.Item1.SendTextMessage(l_Current.Item2, $"/unmod {SelectedItem.User.UserName}");
                }
            });
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Ensure that an shortcut is selected
        /// </summary>
        /// <returns></returns>
        private bool EnsureItemSelected()
        {
            if (SelectedItem == null)
            {
                ShowMessageModal("Please select an user first!");
                return false;
            }

            return true;
        }

        /// <summary>
        /// Ensure permissions
        /// </summary>
        /// <returns></returns>
        private bool EnsurePermissions()
        {
            if (!(SelectedItem.Service is TwitchService))
            {
                ShowMessageModal("Only twitch is supported at the moment!");
                return false;
            }

            return true;
        }
    }
}
