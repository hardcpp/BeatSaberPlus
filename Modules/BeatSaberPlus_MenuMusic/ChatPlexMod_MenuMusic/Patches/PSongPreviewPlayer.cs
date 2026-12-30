using HarmonyLib;
using System;
using UnityEngine;

namespace ChatPlexMod_MenuMusic.Patches
{
    [HarmonyPatch(typeof(SongPreviewPlayer))]
    internal static class PSongPreviewPlayer
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(SongPreviewPlayer.CrossfadeToNewDefault))]
        internal static bool Prefix()
            => !MMConfig.Instance.Enabled;

        // Both song-list previews and the automatic return to menu music use this overload.
        [HarmonyPostfix]
        [HarmonyPatch(nameof(SongPreviewPlayer.CrossfadeTo), new Type[] {
            typeof(AudioClip), typeof(float), typeof(float), typeof(float), typeof(bool), typeof(Action)
        })]
        internal static void Postfix(SongPreviewPlayer __instance)
            => MenuMusic.Instance?.ApplyPlaybackVolume(__instance);
    }
}
