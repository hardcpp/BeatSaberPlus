using System.Linq;
using CP_SDK;

namespace BeatSaberPlus_MenuMusic
{
    internal class ModulePresence
    {
        private static IModuleBase m_ChatRequest;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        internal static bool ChatRequest
        {
            get
            {
                if (m_ChatRequest == null)
                    m_ChatRequest = ChatPlexSDK.GetModules().FirstOrDefault(x => x.Name == "Chat Request");

                return m_ChatRequest?.IsEnabled ?? false;
            }
        }
    }
}
