using CP_SDK.UI;

namespace ChatPlexMod_Chat.UI
{
    /// <summary>
    /// Moderation UI flow coordinator
    /// </summary>
    internal sealed class ModerationViewFlowCoordinator : FlowCoordinator<ModerationViewFlowCoordinator>
    {
        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private         ModerationLeftView          m_LeftView;
        private         ModerationMainView          m_MainView;
        private         ModerationRightView         m_RightView;
        private         ModerationShortcutsMainView m_ShortcutsMainView;
        public override string                      Title => "Chat Moderation";

        /// <summary>
        /// On destroy
        /// </summary>
        private void OnDestroy()
        {
            UISystem.DestroyUI(ref m_ShortcutsMainView);
            UISystem.DestroyUI(ref m_RightView);
            UISystem.DestroyUI(ref m_LeftView);
            UISystem.DestroyUI(ref m_MainView);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Constructor
        /// </summary>
        public override void Init()
        {
            m_LeftView          = UISystem.CreateViewController<ModerationLeftView>();
            m_MainView          = UISystem.CreateViewController<ModerationMainView>();
            m_RightView         = UISystem.CreateViewController<ModerationRightView>();
            m_ShortcutsMainView = UISystem.CreateViewController<ModerationShortcutsMainView>();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Get initial views controller
        /// </summary>
        /// <returns>(Middle, Left, Right)</returns>
        protected override (IViewController, IViewController, IViewController) GetInitialViewsController()
            => (m_MainView, m_LeftView, m_RightView);

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Switch to shortcut view
        /// </summary>
        internal void SwitchToShortcuts()
            => ChangeViewControllers(m_ShortcutsMainView);

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On back button pressed
        /// </summary>
        /// <param name="p_MainViewController">Current main view controller</param>
        /// <returns>True if the event is catched, false if we should dismiss the flow coordinator</returns>
        public override bool OnBackButtonPressed(IViewController p_MainViewController)
        {
            if (p_MainViewController == m_ShortcutsMainView)
            {
                ChangeViewControllers(m_MainView, m_LeftView, m_RightView);
                return true;
            }

            return false;
        }
    }
}
