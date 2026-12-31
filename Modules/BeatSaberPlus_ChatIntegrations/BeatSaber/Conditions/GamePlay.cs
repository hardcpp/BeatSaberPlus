using BeatSaberPlus_ChatIntegrations.BeatSaber.Enums;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using CP_SDK_BS.Game;
using CP_SDK;
using CP_SDK.XUI;
using UnityEngine;
using LevelType = BeatSaberPlus_ChatIntegrations.BeatSaber.Enums.LevelType;

namespace BeatSaberPlus_ChatIntegrations.BeatSaber.Conditions
{
    public class GamePlay_InMenu
        : ICondition<GamePlay_InMenu, Condition>
    {
        public override string Description   => "Are we currently in the menu?";
        public override string UIPlaceHolder => "<b><i>Ensure that you are currently in the menu</i></b>";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override bool Eval(EventContext p_Context) => Logic.ActiveScene == Logic.ESceneType.Menu;
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_LevelEndType
        : ICondition<GamePlay_LevelEndType, Models.Conditions.GamePlay_LevelEndType>
    {
        private XUIToggle m_Quit;
        private XUIToggle m_Restart;
        private XUIToggle m_Pass;
        private XUIToggle m_Fail;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Kind of level end!";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new[]
            {
                XUIText.Make("Valid types:"), Templates.SettingsHGroup("On quit",
                                                                       XUIToggle.Make()
                                                                           .SetValue(Model.Quit)
                                                                           .OnValueChanged(_ => OnSettingChanged())
                                                                           .Bind(ref m_Quit)
                ),
                Templates.SettingsHGroup("On restart",
                                         XUIToggle.Make()
                                             .SetValue(Model.Restart).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Restart)
                ),
                Templates.SettingsHGroup("On pass",
                                         XUIToggle.Make()
                                             .SetValue(Model.Pass).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Pass)
                ),
                Templates.SettingsHGroup("On fail",
                                         XUIToggle.Make()
                                             .SetValue(Model.Fail).OnValueChanged(_ => OnSettingChanged())
                                             .Bind(ref m_Fail)
                )
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.Quit    = m_Quit.Element.GetValue();
            Model.Restart = m_Restart.Element.GetValue();
            Model.Pass    = m_Pass.Element.GetValue();
            Model.Fail    = m_Fail.Element.GetValue();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override bool Eval(EventContext p_Context)
        {
            LevelCompletionResults                    l_LevelCompletionDataResults = Logic.LevelCompletionData.Results;
            LevelCompletionResultsBase.LevelEndAction l_LevelEndAction = l_LevelCompletionDataResults.levelEndAction;
            LevelCompletionResultsBase.LevelEndStateType l_LevelEndStateType =
                l_LevelCompletionDataResults.levelEndStateType;

            bool l_IsQuit    = l_LevelEndAction    == LevelCompletionResultsBase.LevelEndAction.Quit;
            bool l_IsRestart = l_LevelEndAction    == LevelCompletionResultsBase.LevelEndAction.Restart;
            bool l_IsPass    = l_LevelEndStateType == LevelCompletionResultsBase.LevelEndStateType.Cleared;
            bool l_IsFail    = l_LevelEndStateType == LevelCompletionResultsBase.LevelEndStateType.Failed;

            return (Model.Quit && l_IsQuit) || (Model.Restart && l_IsRestart) || (Model.Pass && l_IsPass) ||
                   (Model.Fail && l_IsFail);
        }
    }

    ////////////////////////////////////////////////////////////////////////////
    ////////////////////////////////////////////////////////////////////////////

    public class GamePlay_PlayingMap
        : ICondition<GamePlay_PlayingMap, Models.Conditions.GamePlay_PlayingMap>
    {
        private XUIDropdown m_LevelType;
        private XUIDropdown m_BeatmapType;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override string Description => "Are we currently playing a map?";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public sealed override void BuildUI(Transform p_Parent)
        {
            XUIElements = new IXUIElement[]
            {
                XUIText.Make("Level type"), XUIDropdown.Make()
                    .SetOptions(LevelType.S).SetValue(LevelType.ToStr(Model.LevelType))
                    .OnValueChanged((_, __) => OnSettingChanged())
                    .Bind(ref m_LevelType),
                XUIText.Make("Beatmap Mod type"), XUIDropdown.Make()
                    .SetOptions(BeatmapModType.S).SetValue(BeatmapModType.ToStr(Model.BeatmapModType))
                    .OnValueChanged((_, __) => OnSettingChanged())
                    .Bind(ref m_BeatmapType)
            };

            BuildUIAuto(p_Parent);
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private void OnSettingChanged()
        {
            Model.LevelType      = LevelType.ToEnum(m_LevelType.Element.GetValue());
            Model.BeatmapModType = BeatmapModType.ToEnum(m_BeatmapType.Element.GetValue());
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override bool Eval(EventContext p_Context)
        {
            if (ChatPlexSDK.ActiveGenericScene != EGenericScene.Playing)
                return false;

            LevelData l_LevelData = Logic.LevelData;

            if (l_LevelData == null)
                return false;

            bool l_IsInReplay      = Scoring.IsInReplay;
            bool l_LevelTypeCond   = false;
            bool l_BeatMapTypeCond = false;

            switch (Model.LevelType)
            {
                case LevelType.E.Solo:
                    l_LevelTypeCond = !l_IsInReplay && l_LevelData.Type == CP_SDK_BS.Game.LevelType.Solo;
                    break;
                case LevelType.E.Multiplayer:
                    l_LevelTypeCond = !l_IsInReplay && l_LevelData.Type == CP_SDK_BS.Game.LevelType.Multiplayer;
                    break;
                case LevelType.E.Replay:
                    l_LevelTypeCond = l_IsInReplay && l_LevelData.Type == CP_SDK_BS.Game.LevelType.Solo;
                    break;
                case LevelType.E.SoloAndMultiplayer:
                    l_LevelTypeCond = !l_IsInReplay && (l_LevelData.Type == CP_SDK_BS.Game.LevelType.Solo ||
                                                        l_LevelData.Type == CP_SDK_BS.Game.LevelType.Multiplayer);
                    break;
                case LevelType.E.Any:
                default:
                    l_LevelTypeCond = true;
                    break;
            }

            switch (Model.BeatmapModType)
            {
                case BeatmapModType.E.NonNoodle:
                    l_BeatMapTypeCond = !l_LevelData.IsNoodle;
                    break;
                case BeatmapModType.E.Noodle:
                    l_BeatMapTypeCond = l_LevelData.IsNoodle;
                    break;
                case BeatmapModType.E.Chroma:
                    l_BeatMapTypeCond = l_LevelData.IsChroma;
                    break;
                case BeatmapModType.E.NoodleOrChroma:
                    l_BeatMapTypeCond = l_LevelData.IsNoodle || l_LevelData.IsChroma;
                    break;
                case BeatmapModType.E.All:
                default:
                    l_BeatMapTypeCond = true;
                    break;
            }

            return l_LevelTypeCond && l_BeatMapTypeCond;
        }
    }
}
