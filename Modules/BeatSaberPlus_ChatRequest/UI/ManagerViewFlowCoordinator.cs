using CP_SDK.UI;

namespace BeatSaberPlus_ChatRequest.UI
{
    /// <summary>
    /// Manager UI flow coordinator
    /// </summary>
    internal sealed class ManagerViewFlowCoordinator : FlowCoordinator<ManagerViewFlowCoordinator>
    {
        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private         ManagerLeftView  m_ManagerLeftView;
        private         ManagerMainView  m_ManagerMainView;
        private         ManagerRightView m_ManagerRightView;
        public override string           Title => "Chat Request";

        /// <summary>
        /// On destroy
        /// </summary>
        internal void OnDestroy()
        {
            UISystem.DestroyUI(ref m_ManagerLeftView);
            UISystem.DestroyUI(ref m_ManagerMainView);
            UISystem.DestroyUI(ref m_ManagerRightView);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Constructor
        /// </summary>
        public override void Init()
        {
            m_ManagerLeftView  = UISystem.CreateViewController<ManagerLeftView>();
            m_ManagerMainView  = UISystem.CreateViewController<ManagerMainView>();
            m_ManagerRightView = UISystem.CreateViewController<ManagerRightView>();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Get initial views controller
        /// </summary>
        /// <returns>(Middle, Left, Right)</returns>
        protected override (IViewController, IViewController, IViewController) GetInitialViewsController()
            => (m_ManagerMainView, m_ManagerLeftView, m_ManagerRightView);
    }
}
