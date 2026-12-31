using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeatSaberPlus_ChatRequest;
using BeatSaberPlus_ChatRequest.Models;
using BeatSaberPlus_MenuMusic;
using CP_SDK_BS.Game;
using CP_SDK.UI;
using CP_SDK.Unity;
using SongCore;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ChatPlexMod_MenuMusic.Data
{
    /// <summary>
    /// Game music provider
    /// </summary>
    public class GameMusicProvider : IMusicProvider
    {
        private readonly List<Music> m_Musics = new List<Music>();
        private          bool        m_IsLoading;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override MusicProviderType.E Type    => MusicProviderType.E.GameMusic;
        public override bool                IsReady => !m_IsLoading;
#if BEATSABER
        public override bool SupportPlayIt     => true;
        public override bool SupportAddToQueue => true;
#else
#error Missing game implementation
#endif
        public override List<Music> Musics => m_Musics;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Constructor
        /// </summary>
        public GameMusicProvider()
        {
            m_IsLoading = true;
            MTCoroutineStarter.Start(Coroutine_LoadGameSongs());
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Per game implementation of the Play It button
        /// </summary>
        /// <param name="music">Target music</param>
        /// <param name="viewController">Source view controller</param>
        public override void StartGameSpecificGamePlay(Music music, IViewController viewController)
        {
#if BEATSABER
            var l_BeatmapLevel = null as BeatmapLevel;
            try
            {
                if (music != null)
                {
                    string l_FullPath = music.GetSongPath();
                    if (l_FullPath.Contains("Beat Saber_Data/CustomLevels/"))
                    {
                        string l_RelativeFolder = l_FullPath.Substring(
                            l_FullPath.IndexOf("Beat Saber_Data/CustomLevels/") +
                            "Beat Saber_Data/CustomLevels/".Length);
                        if (l_RelativeFolder.Contains("/"))
                            l_RelativeFolder = l_RelativeFolder.Substring(0, l_RelativeFolder.LastIndexOf("/"));

                        l_BeatmapLevel = Loader.CustomLevels.Where(x => x.Key.Contains(l_RelativeFolder))
                            .Select(x => x.Value).FirstOrDefault();
                    }
                }
            }
            catch (Exception)
            {
            }

            if (l_BeatmapLevel == null)
            {
                MTMainThreadInvoker.Enqueue(() =>
                {
                    if (viewController)
                        viewController.ShowMessageModal("Song not found!");
                });

                return;
            }

            LevelSelection.FilterToSpecificSong(l_BeatmapLevel);

#else
#error Missing game implementation
#endif
        }

        /// <summary>
        /// Per game implementation of the Add to queue button
        /// </summary>
        /// <param name="music">Target music</param>
        /// <param name="viewController">Source view controller</param>
        public override void AddToQueue(Music music, IViewController viewController)
        {
#if BEATSABER
            if (!ModulePresence.ChatRequest)
            {
                MTMainThreadInvoker.Enqueue(() =>
                {
                    if (viewController)
                        viewController.ShowMessageModal("Chat request is not installed or enabled!");
                });
                return;
            }

            var l_BeatmapLevel = null as BeatmapLevel;
            try
            {
                if (music != null)
                {
                    string l_FullPath = music.GetSongPath();
                    if (l_FullPath.Contains("Beat Saber_Data/CustomLevels/"))
                    {
                        string l_RelativeFolder = l_FullPath.Substring(
                            l_FullPath.IndexOf("Beat Saber_Data/CustomLevels/") +
                            "Beat Saber_Data/CustomLevels/".Length);
                        if (l_RelativeFolder.Contains("/"))
                            l_RelativeFolder = l_RelativeFolder.Substring(0, l_RelativeFolder.LastIndexOf("/"));

                        l_BeatmapLevel = Loader.CustomLevels.Where(x => x.Key.Contains(l_RelativeFolder))
                            .Select(x => x.Value).FirstOrDefault();
                    }
                }
            }
            catch (Exception)
            {
            }

            if (l_BeatmapLevel == null)
            {
                MTMainThreadInvoker.Enqueue(() =>
                {
                    if (viewController)
                        viewController.ShowMessageModal("Song not found!");
                });

                return;
            }

            AddToChatRequestQueue(l_BeatmapLevel, viewController);
#else
#error Missing game implementation
#endif
        }
#if BEATSABER
        private bool AddToChatRequestQueue(BeatmapLevel beatmapLevel, IViewController viewController)
        {
            MTMainThreadInvoker.Enqueue(() =>
            {
                if (viewController)
                    viewController.ShowLoadingModal();
            });

            ChatRequest.Instance.AddToQueueFromBeatmapLevel(
                beatmapLevel,
                null,
                "$MenuMusic",
                "🎵",
                true,
                false,
                p_Result =>
                {
                    MTMainThreadInvoker.Enqueue(() =>
                    {
                        if (!viewController)
                            return;

                        viewController.CloseLoadingModal();

                        switch (p_Result.Result)
                        {
                            case EAddToQueueResult.OK:
                                viewController.ShowMessageModal("Song added to the queue!");
                                break;

                            case EAddToQueueResult.NotFound:
                                viewController.ShowMessageModal("Song not found on BeatSaver!");
                                break;

                            case EAddToQueueResult.AlreadyInQueue:
                                viewController.ShowMessageModal("Song is already in queue!");
                                break;

                            default:
                                viewController.ShowMessageModal($"Error: {p_Result.Result.ToString()}");
                                break;
                        }
                    });
                }
            );

            return true;
        }
#endif
        /// <summary>
        /// Shuffle music collection
        /// </summary>
        public override void Shuffle()
        {
            for (int l_I = 0; l_I < m_Musics.Count; ++l_I)
            {
                Music l_Swapped  = m_Musics[l_I];
                int   l_NewIndex = Random.Range(l_I, m_Musics.Count);

                m_Musics[l_I]        = m_Musics[l_NewIndex];
                m_Musics[l_NewIndex] = l_Swapped;
            }
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Load game songs
        /// </summary>
        /// <returns></returns>
        private IEnumerator Coroutine_LoadGameSongs()
        {
#if BEATSABER
            yield return new WaitUntil(() => !Loader.AreSongsLoading && Loader.CustomLevels.Count > 0);

            foreach (KeyValuePair<string, BeatmapLevel> l_Current in Loader.CustomLevels)
            {
                if (!(l_Current.Value.previewMediaData is FileSystemPreviewMediaData l_FileSystemPreviewMediaData))
                    continue;

                string l_Extension = Path.GetExtension(l_FileSystemPreviewMediaData._previewAudioClipPath)
                    ?.ToLowerInvariant();
                if (l_Extension != ".egg" && l_Extension != ".ogg")
                    continue;

                m_Musics.Add(new Music(
                                 this,
                                 l_FileSystemPreviewMediaData._previewAudioClipPath,
                                 l_FileSystemPreviewMediaData._coverSpritePath,
                                 l_Current.Value.songName,
                                 l_Current.Value.songAuthorName
                             ));
            }

            Shuffle();
#else
#error Missing game implementation
#endif

            m_IsLoading = false;
        }
    }
}
