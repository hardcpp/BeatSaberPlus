using System.Collections;
using BeatSaberPlus_ChatIntegrations.BeatSaber.Actions;
using BeatSaberPlus_ChatIntegrations.BeatSaber.Conditions;
using BeatSaberPlus_ChatIntegrations.BeatSaber.Enums;
using BeatSaberPlus_ChatIntegrations.BeatSaber.Events;
using ChatPlexMod_ChatIntegrations.Actions;
using ChatPlexMod_ChatIntegrations.Conditions;
using ChatPlexMod_ChatIntegrations.Events;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using CP_SDK_BS.Game;
using CP_SDK.Unity;
using UnityEngine;
using CI = ChatPlexMod_ChatIntegrations.ChatIntegrations;
using LevelType = CP_SDK_BS.Game.LevelType;

namespace BeatSaberPlus_ChatIntegrations.BeatSaber
{
    /// <summary>
    /// BeatSaber chat integration manager
    /// </summary>
    internal static class Manager
    {
        /// <summary>
        /// Init
        /// </summary>
        internal static void Init()
        {
            CI.OnModuleEnable -= Register;
            CI.OnModuleEnable += Register;

            CI.OnModuleDisable -= UnRegister;
            CI.OnModuleDisable += UnRegister;

            CI.RegisterEventType("LevelEnded",   () => new LevelEnded());
            CI.RegisterEventType("LevelPaused",  () => new LevelPaused());
            CI.RegisterEventType("LevelResumed", () => new LevelResumed());
            CI.RegisterEventType("LevelStarted", () => new LevelStarted());

            ////////////////////////////////////////////////////////////////////////////

            CI.RegisterConditionType("ChatRequest_QueueDuration", () => new ChatRequest_QueueDuration());
            CI.RegisterConditionType("ChatRequest_QueueSize",     () => new ChatRequest_QueueSize());
            CI.RegisterConditionType("ChatRequest_QueueStatus",   () => new ChatRequest_QueueStatus());

            CI.RegisterConditionType("GamePlay_InMenu",     () => new GamePlay_InMenu());
            CI.RegisterConditionType("GamePlay_PlayingMap", () => new GamePlay_PlayingMap());

            ////////////////////////////////////////////////////////////////////////////

            CI.RegisterActionType("Camera2_SwitchToDefaultScene", () => new Camera2_SwitchToDefaultScene());
            CI.RegisterActionType("Camera2_SwitchToScene",        () => new Camera2_SwitchToScene());
            CI.RegisterActionType("Camera2_ToggleCamera",         () => new Camera2_ToggleCamera());

            CI.RegisterActionType("ChatRequest_AddToQueue",  () => new ChatRequest_AddToQueue());
            CI.RegisterActionType("ChatRequest_ToggleQueue", () => new ChatRequest_ToggleQueue());

            CI.RegisterActionType("GamePlay_ChangeBombColor",      () => new GamePlay_ChangeBombColor());
            CI.RegisterActionType("GamePlay_ChangeBombScale",      () => new GamePlay_ChangeBombScale());
            CI.RegisterActionType("GamePlay_ChangeDebris",         () => new GamePlay_ChangeDebris());
            CI.RegisterActionType("GamePlay_ChangeLightIntensity", () => new GamePlay_ChangeLightIntensity());
            CI.RegisterActionType("GamePlay_ChangeMusicVolume",    () => new GamePlay_ChangeMusicVolume());
            CI.RegisterActionType("GamePlay_ChangeNoteColors",     () => new GamePlay_ChangeNoteColors());
            CI.RegisterActionType("GamePlay_ChangeNoteScale",      () => new GamePlay_ChangeNoteScale());
            CI.RegisterActionType("GamePlay_Pause",                () => new GamePlay_Pause());
            CI.RegisterActionType("GamePlay_Quit",                 () => new GamePlay_Quit());
            CI.RegisterActionType("GamePlay_Restart",              () => new GamePlay_Restart());
            CI.RegisterActionType("GamePlay_Resume",               () => new GamePlay_Resume());
            CI.RegisterActionType("GamePlay_SpawnBombPatterns",    () => new GamePlay_SpawnBombPatterns());
            CI.RegisterActionType("GamePlay_SpawnSquatWalls",      () => new GamePlay_SpawnSquatWalls());
            CI.RegisterActionType("GamePlay_ToggleHUD",            () => new GamePlay_ToggleHUD());

            CI.RegisterActionType("NoteTweaker_SwitchProfile", () => new NoteTweaker_SwitchProfile());

            CI.RegisterActionType("SongChartVisualizer_ToggleVisibility",
                                  () => new SongChartVisualizer_ToggleVisibility());

            ////////////////////////////////////////////////////////////////////////////

            CI.RegisterTemplate("ChatPointReward : 5 Squats", () =>
            {
                var l_Event = new ChatPointsReward();
                l_Event.Model.Cooldown = 60;
                l_Event.Model.Cost     = 100;
                l_Event.Model.Name     = "5 Squats (Template)";
                l_Event.Model.Title    = "5 Squats (Template)";

                l_Event.AddCondition(new GamePlay_PlayingMap
                {
                    Event     = l_Event,
                    IsEnabled = true
                });

                var l_SquatAction = new GamePlay_SpawnSquatWalls
                {
                    Event     = l_Event,
                    IsEnabled = true
                };
                l_SquatAction.Model.Count    = 5;
                l_SquatAction.Model.Interval = 5;
                l_Event.AddOnSuccessAction(l_SquatAction);

                var l_MessageAction = new Chat_SendMessage
                {
                    Event     = l_Event,
                    IsEnabled = true
                };
                l_MessageAction.Model.BaseValue = "5 squats from $SenderName, let's gooo!";
                l_Event.AddOnSuccessAction(l_MessageAction);

                return l_Event;
            });
            CI.RegisterTemplate("ChatCommand : 250% lights for 10 seconds with cooldown", () =>
            {
                var l_Event = new ChatCommand();
                l_Event.Model.Name    = "10 seconds of 250% lights with cooldown (Template)";
                l_Event.Model.Command = "!lights";

                l_Event.AddCondition(new GamePlay_PlayingMap
                {
                    Event     = l_Event,
                    IsEnabled = true
                });

                var l_CooldownCondition = new Misc_Cooldown
                {
                    Event     = l_Event,
                    IsEnabled = true
                };
                l_CooldownCondition.Model.PerUser      = true;
                l_CooldownCondition.Model.NotifyUser   = true;
                l_CooldownCondition.Model.CooldownTime = 60;
                l_Event.Conditions.Add(l_CooldownCondition);

                l_CooldownCondition = new Misc_Cooldown
                {
                    Event     = l_Event,
                    IsEnabled = true
                };
                l_CooldownCondition.Model.PerUser      = false;
                l_CooldownCondition.Model.NotifyUser   = true;
                l_CooldownCondition.Model.CooldownTime = 20;
                l_Event.Conditions.Add(l_CooldownCondition);

                var l_MessageAction = new Chat_SendMessage
                {
                    Event     = l_Event,
                    IsEnabled = true
                };
                l_MessageAction.Model.BaseValue = "Lights go brrrrr";
                l_Event.AddOnSuccessAction(l_MessageAction);

                var l_LightAction = new GamePlay_ChangeLightIntensity
                {
                    Event     = l_Event,
                    IsEnabled = true
                };
                l_LightAction.Model.UserValue       = 2.5f;
                l_LightAction.Model.SendChatMessage = false;
                l_LightAction.Model.ValueSource     = ValueSource.E.User;
                l_Event.AddOnSuccessAction(l_LightAction);

                var l_DelayAction = new Misc_Delay
                {
                    Event     = l_Event,
                    IsEnabled = true
                };
                l_DelayAction.Model.Delay                    = 10;
                l_DelayAction.Model.PreventNextActionFailure = true;
                l_Event.AddOnSuccessAction(l_DelayAction);

                l_LightAction = new GamePlay_ChangeLightIntensity
                {
                    Event     = l_Event,
                    IsEnabled = true
                };
                l_LightAction.Model.ValueSource     = ValueSource.E.Config;
                l_LightAction.Model.SendChatMessage = false;
                l_Event.AddOnSuccessAction(l_LightAction);

                return l_Event;
            });
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On enable
        /// </summary>
        private static void Register()
        {
            Logic.OnLevelStarted -= Game_OnLevelStarted;
            Logic.OnLevelStarted += Game_OnLevelStarted;

            Logic.OnLevelEnded -= Game_OnLevelEnded;
            Logic.OnLevelEnded += Game_OnLevelEnded;
        }

        /// <summary>
        /// On disable
        /// </summary>
        private static void UnRegister()
        {
            Logic.OnLevelEnded   -= Game_OnLevelEnded;
            Logic.OnLevelStarted -= Game_OnLevelStarted;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On level started
        /// </summary>
        /// <param name="p_Data">Level data</param>
        private static void Game_OnLevelStarted(LevelData p_Data)
        {
            CI l_Instance = CI.Instance;
            if (l_Instance == null || !l_Instance.IsEnabled)
                return;

            MTThreadInvoker.EnqueueOnThread(() =>
            {
                l_Instance.HandleEvents(new EventContext
                {
                    Type       = ETriggerType.LevelStarted,
                    CustomData = p_Data
                });
            });
            MTCoroutineStarter.Start(Game_FindPauseManager(p_Data));
        }

        private static IEnumerator Game_FindPauseManager(LevelData p_Data)
        {
            if (p_Data.Type == LevelType.Multiplayer)
                yield break;

            var l_PauseController = null as PauseController;
            yield return new WaitUntil(() => l_PauseController = GameObject.FindObjectOfType<PauseController>());

            CI l_Instance = CI.Instance;
            if (l_Instance == null || !l_Instance.IsEnabled)
                yield break;

            if (l_PauseController)
            {
                l_PauseController.didPauseEvent += () =>
                {
                    MTThreadInvoker.EnqueueOnThread(() =>
                    {
                        l_Instance?.HandleEvents(new EventContext
                        {
                            Type       = ETriggerType.LevelPaused,
                            CustomData = p_Data
                        });
                    });
                };
                l_PauseController.didResumeEvent += () =>
                {
                    MTThreadInvoker.EnqueueOnThread(() =>
                    {
                        l_Instance?.HandleEvents(new EventContext
                        {
                            Type       = ETriggerType.LevelResumed,
                            CustomData = p_Data
                        });
                    });
                };
            }
        }

        /// <summary>
        /// On level ended
        /// </summary>
        /// <param name="p_Data">Completion data</param>
        private static void Game_OnLevelEnded(LevelCompletionData p_Data)
        {
            CI l_Instance = CI.Instance;
            if (l_Instance == null || !l_Instance.IsEnabled)
                return;

            MTThreadInvoker.EnqueueOnThread(() =>
            {
                l_Instance.HandleEvents(new EventContext
                {
                    Type       = ETriggerType.LevelEnded,
                    CustomData = p_Data
                });
            });
        }
    }
}
