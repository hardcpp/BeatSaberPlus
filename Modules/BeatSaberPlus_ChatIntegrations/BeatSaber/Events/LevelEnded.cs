using System;
using System.Collections.Generic;
using System.Linq;
using BeatSaberPlus_ChatIntegrations.BeatSaber.Conditions;
using ChatPlexMod_ChatIntegrations;
using ChatPlexMod_ChatIntegrations.Interfaces;
using ChatPlexMod_ChatIntegrations.Models;
using CP_SDK_BS.Game;
using CP_SDK.XUI;
using TMPro;
using UnityEngine;

namespace BeatSaberPlus_ChatIntegrations.BeatSaber.Events
{
    /// <summary>
    /// Level ended event
    /// </summary>
    public class LevelEnded : IEvent<LevelEnded, Event>
    {
        public override IReadOnlyList<(EValueType, string)> ProvidedValues      { get; protected set; }
        public override IReadOnlyList<string>               AvailableConditions { get; protected set; }
        public override IReadOnlyList<string>               AvailableActions    { get; protected set; }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Constructor
        /// </summary>
        public LevelEnded()
        {
            /// Build provided values list
            ProvidedValues = new List<(EValueType, string)>
            {
                (EValueType.Integer, "NoteCount"),
                (EValueType.Integer, "HitCount"),
                (EValueType.Integer, "MissCount"),
                (EValueType.Floating, "Accuracy"),
                (EValueType.String, "SongName"),
                (EValueType.String, "Difficulty")
            }.AsReadOnly();

            RegisterCustomCondition("GamePlay_LevelEndType", () => new GamePlay_LevelEndType(), true);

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
                            "This event will be triggered whenever you finish/fail/restart/quit a map (Include replays)")
                        .SetAlign(TextAlignmentOptions.Midline)
                ).SetBackground(true)
            };

            BuildUIAuto(p_Parent);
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
            if (p_Context.Type != ETriggerType.LevelEnded || p_Context.CustomData == null)
                return false;

            return true;
        }

        /// <summary>
        /// Build provided value dictionary
        /// </summary>
        /// <param name="p_Context">Event context</param>
        protected sealed override void BuildProvidedValues(EventContext p_Context)
        {
            var  l_LevelCompletionData = p_Context.CustomData as LevelCompletionData;
            long l_NoteCount           = l_LevelCompletionData.Data.transformedBeatmapData.cuttableNotesCount;
            long l_HitCount            = l_LevelCompletionData.Results.goodCutsCount;
            long l_MissCount           = l_NoteCount - l_HitCount;
            float l_Accuracy =
                (float)Math.Round(
                    100.0f * Levels.GetAccuracy(l_LevelCompletionData.MaxMultipliedScore,
                                                l_LevelCompletionData.Results.score.multiplied), 2);
            string l_GameMode   = l_LevelCompletionData.Data.beatmapKey.characteristic.SerializedName();
            string l_Difficulty = l_LevelCompletionData.Data.beatmapKey.difficulty.Name();
            string l_SongName = l_LevelCompletionData.Data.beatmapLevel.allMappers.FirstOrDefault() + " - " +
                                l_LevelCompletionData.Data.beatmapLevel.songName;

            p_Context.AddValue(EValueType.Integer,  "NoteCount",  (long?)l_NoteCount);
            p_Context.AddValue(EValueType.Integer,  "HitCount",   (long?)l_HitCount);
            p_Context.AddValue(EValueType.Integer,  "MissCount",  (long?)l_MissCount);
            p_Context.AddValue(EValueType.Floating, "Accuracy",   (float?)l_Accuracy);
            p_Context.AddValue(EValueType.String,   "SongName",   l_SongName);
            p_Context.AddValue(EValueType.String,   "Difficulty", l_GameMode + " - " + l_Difficulty);
        }
    }
}
