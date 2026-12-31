using System.Collections.Generic;
using System.Linq;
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
    /// Level started event
    /// </summary>
    public class LevelStarted : IEvent<LevelStarted, Event>
    {
        public override IReadOnlyList<(EValueType, string)> ProvidedValues      { get; protected set; }
        public override IReadOnlyList<string>               AvailableConditions { get; protected set; }
        public override IReadOnlyList<string>               AvailableActions    { get; protected set; }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Constructor
        /// </summary>
        public LevelStarted()
        {
            /// Build provided values list
            ProvidedValues = new List<(EValueType, string)>
            {
                (EValueType.String, "SongName"),
                (EValueType.String, "Difficulty")
            }.AsReadOnly();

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
                    XUIText.Make("This event will be triggered whenever you start a map (Include replays)")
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
            if (p_Context.Type != ETriggerType.LevelStarted || p_Context.CustomData == null)
                return false;

            return true;
        }

        /// <summary>
        /// Build provided value dictionary
        /// </summary>
        /// <param name="p_Context">Event context</param>
        protected sealed override void BuildProvidedValues(EventContext p_Context)
        {
            var    l_LevelData  = p_Context.CustomData as LevelData;
            string l_GameMode   = l_LevelData.Data.beatmapKey.characteristic.SerializedName();
            string l_Difficulty = l_LevelData.Data.beatmapKey.difficulty.Name();
            string l_SongName = l_LevelData.Data.beatmapLevel.allMappers.FirstOrDefault() + " - " +
                                l_LevelData.Data.beatmapLevel.songName;

            p_Context.AddValue(EValueType.String, "SongName",   l_SongName);
            p_Context.AddValue(EValueType.String, "Difficulty", l_GameMode + " - " + l_Difficulty);
        }
    }
}
