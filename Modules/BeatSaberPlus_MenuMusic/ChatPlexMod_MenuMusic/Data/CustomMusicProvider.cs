using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CP_SDK;
using CP_SDK.UI;
using CP_SDK.Unity;
using Random = UnityEngine.Random;

namespace ChatPlexMod_MenuMusic.Data
{
    /// <summary>
    /// Custom music provider
    /// </summary>
    public class CustomMusicProvider : IMusicProvider
    {
        private readonly List<Music> m_Musics = new List<Music>();
        private          bool        m_IsLoading;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        public override MusicProviderType.E Type              => MusicProviderType.E.CustomMusic;
        public override bool                IsReady           => !m_IsLoading;
        public override bool                SupportPlayIt     => false;
        public override bool                SupportAddToQueue => false;
        public override List<Music>         Musics            => m_Musics;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Constructor
        /// </summary>
        public CustomMusicProvider()
        {
            m_IsLoading = true;
            MTCoroutineStarter.Start(Coroutine_Load());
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
        }

        /// <summary>
        /// Per game implementation of the Add to queue button
        /// </summary>
        /// <param name="music">Target music</param>
        /// <param name="viewController">Source view controller</param>
        public override void AddToQueue(Music music, IViewController viewController)
        {
        }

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
        private IEnumerator Coroutine_Load()
        {
            yield return null;

            try
            {
                string l_BaseDirectory = $"UserData/{ChatPlexSDK.ProductName}Plus/MenuMusic/CustomMusic";
                var    l_Files         = new List<string>();

                if (!Directory.Exists(l_BaseDirectory))
                    Directory.CreateDirectory(l_BaseDirectory);

                l_Files.AddRange(Directory.GetFiles(l_BaseDirectory, "*.ogg")
                                     .Union(Directory.GetFiles(l_BaseDirectory, "*.egg")));

                foreach (string l_File in l_Files)
                {
                    string l_FixedFile = Path.GetFullPath(l_File);
                    string l_PathWithoutExtension =
                        Path.Combine(Path.GetDirectoryName(l_FixedFile), Path.GetFileNameWithoutExtension(l_FixedFile));
                    string l_CoverPath = null;

                    if (File.Exists(l_PathWithoutExtension + ".jpg"))
                        l_CoverPath = l_PathWithoutExtension + ".jpg";
                    else if (File.Exists(l_PathWithoutExtension + ".png"))
                        l_CoverPath = l_PathWithoutExtension + ".png";

                    m_Musics.Add(new Music(
                                     this,
                                     l_FixedFile,
                                     l_CoverPath,
                                     Path.GetFileNameWithoutExtension(l_FixedFile),
                                     " "
                                 ));
                }

                Shuffle();
            }
            catch (Exception p_Exception)
            {
                Logger.Instance.Error(
                    "[ChatPlexMod_MenuMusic.Data][CustomMusicProvider.Coroutine_Load] GetSongsInDirectory");
                Logger.Instance.Error(p_Exception);
            }

            m_IsLoading = false;
        }
    }
}
