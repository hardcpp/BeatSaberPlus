using System;
using System.Collections.Generic;
using ChatPlexMod_Chat.Extensions;
using CP_SDK.Animation;
using CP_SDK.Chat.Interfaces;
using CP_SDK.Pool;
using CP_SDK.UI;
using CP_SDK.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChatPlexMod_Chat.Components
{
    /// <summary>
    /// Enhanced TextMeshProUGUI
    /// </summary>
    internal class ChatMessageText : TextMeshProUGUI
    {
        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Current images
        /// </summary>
        private List<ChatImage> m_CurrentImages;

        /// <summary>
        /// Image pool
        /// </summary>
        private ObjectPool<ChatImage> m_ImagePool;

        /// <summary>
        /// Images to add
        /// </summary>
        private List<(Vector3, EnhancedImage, float)> m_ImagesToAdd;

        /// <summary>
        /// Chat message data
        /// </summary>
        internal IChatMessage ChatMessage { get; set; } = null;

        /// <summary>
        /// Font reference
        /// </summary>
        internal EnhancedFontInfo FontInfo { get; set; } = null;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Component first frame
        /// </summary>
        private new void Awake()
        {
            base.Awake();

            m_CurrentImages = new List<ChatImage>(20);

            m_ImagePool = new ObjectPool<ChatImage>(
                () =>
                {
                    var l_Image = new GameObject().AddComponent<ChatImage>();
                    l_Image.rectTransform.SetParent(rectTransform, false);
                    l_Image.rectTransform.anchorMin      = new Vector2(0.5f, 0.5f);
                    l_Image.rectTransform.anchorMax      = new Vector2(0.5f, 0.5f);
                    l_Image.rectTransform.pivot          = new Vector2(0,    0);
                    l_Image.rectTransform.localRotation  = Quaternion.identity;
                    l_Image.material                     = UISystem.Override_GetUIMaterial();
                    l_Image.color                        = Color.white;
                    l_Image.raycastTarget                = false;
                    l_Image.AnimStateUpdater             = l_Image.gameObject.AddComponent<AnimationStateUpdater>();
                    l_Image.AnimStateUpdater.TargetImage = l_Image;

                    l_Image.gameObject.layer = UISystem.UILayer;
                    l_Image.gameObject.SetActive(false);

                    return l_Image;
                },
                p_Image => { p_Image.gameObject.SetActive(true); },
                p_Image =>
                {
                    try
                    {
                        p_Image.AnimStateUpdater.ControllerDataInstance = null;

                        p_Image.gameObject.SetActive(false);
                    }
                    catch (Exception p_Exception)
                    {
                        Logger.Instance.Error("Exception while freeing EnhancedImage in EnhancedTextMeshProUGUI.");
                        Logger.Instance.Error(p_Exception);
                    }
                },
                p_Image => { Destroy(p_Image.gameObject); },
                false,
                10
            );

            m_ImagesToAdd = new List<(Vector3, EnhancedImage, float)>(20);
        }

        /// <summary>
        /// When the rebuild is complete
        /// </summary>
        internal event Action OnLatePreRenderRebuildComplete;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Set text
        /// </summary>
        /// <param name="p_Text">New text value</param>
        internal void ReplaceContent(string p_Text)
        {
            if (text != p_Text)
                text = p_Text;
            else /// Only rebuild emotes
            {
                for (int l_I = 0; l_I < m_CurrentImages.Count; ++l_I)
                    m_ImagePool.Release(m_CurrentImages[l_I]);

                RebuildImagesInternal();

                /// Delay to next frame
                MTMainThreadInvoker.Enqueue(OnLatePreRenderRebuildComplete);
            }
        }

        /// <summary>
        /// Clear image
        /// </summary>
        internal void ClearImages()
        {
            int l_CountToClear = m_CurrentImages.Count;
            while (l_CountToClear-- > 0)
                m_ImagePool.Release(m_CurrentImages[l_CountToClear]);

            m_CurrentImages.Clear();
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Rebuild the text
        /// </summary>
        /// <param name="p_UpdateType">Update type</param>
        public override void Rebuild(CanvasUpdate p_UpdateType)
        {
            if (p_UpdateType == CanvasUpdate.LatePreRender)
            {
                if (textInfo != null)
                {
                    m_ImagesToAdd.Clear();
                    for (int l_I = 0; l_I < textInfo.characterCount; l_I++)
                    {
                        /// Skip invisible/empty/out of range chars
                        TMP_CharacterInfo l_CharacterInfo = textInfo.characterInfo[l_I];
                        if (!l_CharacterInfo.isVisible || l_CharacterInfo.index >= text.Length)
                            continue;

                        /// If it's a surrogate pair, convert the character
                        uint l_Character = text[l_CharacterInfo.index];
                        if (l_CharacterInfo.index + 1 < text.Length &&
                            char.IsSurrogatePair(text[l_CharacterInfo.index], text[l_CharacterInfo.index + 1]))
                            l_Character =
                                (uint)char.ConvertToUtf32(text[l_CharacterInfo.index], text[l_CharacterInfo.index + 1]);

                        /// Skip characters that have no imageInfo registered
                        if (FontInfo == null || !FontInfo.TryGetImageInfo(l_Character, out EnhancedImage l_ImageInfo))
                            continue;

                        m_ImagesToAdd.Add((l_CharacterInfo.topLeft, l_ImageInfo, l_CharacterInfo.scale));
                    }

                    MTMainThreadInvoker.Enqueue(() => RebuildImagesInternal());
                }
            }

            base.Rebuild(p_UpdateType);

            if (p_UpdateType == CanvasUpdate.LatePreRender)
            {
                MTMainThreadInvoker.Enqueue(() =>
                {
                    if (this)
                        OnLatePreRenderRebuildComplete?.Invoke();
                });
            }
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Rebuild images
        /// </summary>
        private void RebuildImagesInternal()
        {
            if (!this)
                return;

            int l_ImagesToAddCount = m_ImagesToAdd.Count;
            int l_AlreadyAllocated = m_CurrentImages.Count;
            int l_Iterator         = 0;

            /// Clear
            if (l_ImagesToAddCount < l_AlreadyAllocated)
            {
                for (int l_I = l_ImagesToAddCount; l_I < l_AlreadyAllocated; ++l_I)
                    m_ImagePool.Release(m_CurrentImages[l_I]);

                m_CurrentImages.RemoveRange(l_ImagesToAddCount, l_AlreadyAllocated - l_ImagesToAddCount);
            }

            /// Reuse
            for (; l_Iterator < l_AlreadyAllocated && l_Iterator < l_ImagesToAddCount; ++l_Iterator)
            {
                (Vector3, EnhancedImage, float) l_Infos = m_ImagesToAdd[l_Iterator];
                ChatImage                       l_Image = m_CurrentImages[l_Iterator];

                if (l_Infos.Item2.AnimControllerData != null)
                {
                    l_Image.AnimStateUpdater.ControllerDataInstance = l_Infos.Item2.AnimControllerData;
                    l_Image.sprite =
                        l_Infos.Item2.AnimControllerData.Frames[l_Infos.Item2.AnimControllerData.CurrentFrameIndex];
                }
                else
                {
                    l_Image.AnimStateUpdater.ControllerDataInstance = null;
                    l_Image.sprite                                  = l_Infos.Item2.Sprite;
                }

                RectTransform l_RectTransform = l_Image.rectTransform;
                l_RectTransform.localScale = Vector3.one * l_Infos.Item3;
                l_RectTransform.sizeDelta  = new Vector2(l_Infos.Item2.Width, l_Infos.Item2.Height);
                l_RectTransform.localPosition =
                    l_Infos.Item1 - new Vector3(0, l_Infos.Item2.Height * l_Infos.Item3 * 0.558f / 2);
            }

            /// Allocate
            for (; l_Iterator < l_ImagesToAddCount; ++l_Iterator)
            {
                (Vector3, EnhancedImage, float) l_Infos = m_ImagesToAdd[l_Iterator];
                ChatImage                       l_Image = m_ImagePool.Get();

                if (l_Infos.Item2.AnimControllerData != null)
                {
                    l_Image.AnimStateUpdater.ControllerDataInstance = l_Infos.Item2.AnimControllerData;
                    l_Image.sprite =
                        l_Infos.Item2.AnimControllerData.Frames[l_Infos.Item2.AnimControllerData.CurrentFrameIndex];
                }
                else
                {
                    l_Image.AnimStateUpdater.ControllerDataInstance = null;
                    l_Image.sprite                                  = l_Infos.Item2.Sprite;
                }

                RectTransform l_RectTransform = l_Image.rectTransform;
                l_RectTransform.localScale = Vector3.one * l_Infos.Item3;
                l_RectTransform.sizeDelta  = new Vector2(l_Infos.Item2.Width, l_Infos.Item2.Height);
                l_RectTransform.localPosition =
                    l_Infos.Item1 - new Vector3(0, l_Infos.Item2.Height * l_Infos.Item3 * 0.558f / 2);

                m_CurrentImages.Add(l_Image);
            }
        }
    }
}
