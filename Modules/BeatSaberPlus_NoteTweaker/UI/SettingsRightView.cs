using System.Linq;
using CP_SDK.UI;
using CP_SDK.Unity.Extensions;
using CP_SDK.XUI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BeatSaberPlus_NoteTweaker.UI
{
    /// <summary>
    /// Settings right view
    /// </summary>
    internal sealed class SettingsRightView : ViewController<SettingsRightView>
    {
        private GameObject m_BombTemplate;
        private GameObject m_BurstSliderTemplate;
        private GameObject m_CustomPreviewBomb;
        private GameObject m_CustomPreviewDL;
        private GameObject m_CustomPreviewDR;
        private GameObject m_CustomPreviewSliderFill;

        private GameObject m_CustomPreviewTL;
        private GameObject m_CustomPreviewTR;
        private GameObject m_DefaultPreviewBomb;
        private GameObject m_DefaultPreviewDL;
        private GameObject m_DefaultPreviewDR;
        private GameObject m_DefaultPreviewSliderFill;

        private GameObject m_DefaultPreviewTL;
        private GameObject m_DefaultPreviewTR;
        private GameObject m_NoteTemplate;
        private GameObject m_Parent;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On view creation
        /// </summary>
        protected override void OnViewCreation()
        {
            Templates.FullRectLayout(
                    Templates.TitleBar("Custom / Default"),
                    XUIVSpacer.Make(65f)
                )
                .SetBackground(true, null, true)
                .BuildUI(transform);

            m_CustomPreviewTL         = null;
            m_CustomPreviewTR         = null;
            m_CustomPreviewDL         = null;
            m_CustomPreviewDR         = null;
            m_CustomPreviewBomb       = null;
            m_CustomPreviewSliderFill = null;

            m_DefaultPreviewTL         = null;
            m_DefaultPreviewTR         = null;
            m_DefaultPreviewDL         = null;
            m_DefaultPreviewDR         = null;
            m_DefaultPreviewBomb       = null;
            m_DefaultPreviewSliderFill = null;

            m_Parent                    = new GameObject();
            m_Parent.transform.position = new Vector3(3.25f, 1.15f, 2.28f);
            m_Parent.transform.rotation = Quaternion.Euler(0.0f, 145.30f, 0.0f);

            DontDestroyOnLoad(m_Parent);

            string l_StandardGameplaySceneInfo = "StandardGameplay";
            string l_GameCoreSceneInfo         = "GameCore";

            SceneManager.LoadSceneAsync(l_GameCoreSceneInfo, LoadSceneMode.Additive).completed += _ =>
            {
                SceneManager.LoadSceneAsync(l_StandardGameplaySceneInfo, LoadSceneMode.Additive).completed += __ =>
                {
                    BeatmapObjectsInstaller l_BeatmapObjectsInstaller =
                        Resources.FindObjectsOfTypeAll<BeatmapObjectsInstaller>().FirstOrDefault();
                    GameNoteController l_OriginalNotePrefab = l_BeatmapObjectsInstaller._normalBasicNotePrefab;

                    m_NoteTemplate = Instantiate(l_OriginalNotePrefab.transform.GetChild(0).gameObject);
                    m_NoteTemplate.gameObject.SetActive(false);

                    DontDestroyOnLoad(m_NoteTemplate);

                    BombNoteController l_OriginalBombPrefab = l_BeatmapObjectsInstaller._bombNotePrefab;
                    m_BombTemplate = Instantiate(l_OriginalBombPrefab.transform.GetChild(0).gameObject);
                    m_BombTemplate.gameObject.SetActive(false);

                    DontDestroyOnLoad(m_BombTemplate);

                    BurstSliderGameNoteController l_OriginalBurstSliderPrefab =
                        l_BeatmapObjectsInstaller._burstSliderNotePrefab;
                    m_BurstSliderTemplate = Instantiate(l_OriginalBurstSliderPrefab.transform.GetChild(0).gameObject);
                    m_BurstSliderTemplate.gameObject.SetActive(false);

                    DontDestroyOnLoad(m_BurstSliderTemplate);

                    CreatePreview(m_NoteTemplate, m_BombTemplate, m_BurstSliderTemplate);

                    SceneManager.UnloadSceneAsync(l_StandardGameplaySceneInfo);
                    SceneManager.UnloadSceneAsync(l_GameCoreSceneInfo);
                };
            };
        }

        /// <summary>
        /// On view activation
        /// </summary>
        protected override void OnViewActivation()
        {
            if (m_CustomPreviewTL == null || !m_CustomPreviewTL
                                          || m_CustomPreviewTR == null ||
                                             !m_CustomPreviewTR)
            {
                if (m_NoteTemplate != null)
                    CreatePreview(m_NoteTemplate, m_BombTemplate, m_BurstSliderTemplate);
            }
        }

        /// <summary>
        /// On view deactivation
        /// </summary>
        protected override void OnViewDeactivation()
        {
            if (m_CustomPreviewTL != null && m_CustomPreviewTL) Destroy(m_CustomPreviewTL);
            if (m_CustomPreviewTR != null && m_CustomPreviewTR) Destroy(m_CustomPreviewTR);
            if (m_CustomPreviewDL != null && m_CustomPreviewDL) Destroy(m_CustomPreviewDL);
            if (m_CustomPreviewDR != null && m_CustomPreviewDR) Destroy(m_CustomPreviewDR);

            m_CustomPreviewTL = null;
            m_CustomPreviewTR = null;
            m_CustomPreviewDL = null;
            m_CustomPreviewDR = null;

            if (m_CustomPreviewBomb       != null && m_CustomPreviewBomb) Destroy(m_CustomPreviewBomb);
            if (m_CustomPreviewSliderFill != null && m_CustomPreviewSliderFill) Destroy(m_CustomPreviewSliderFill);

            m_CustomPreviewBomb = null;

            if (m_DefaultPreviewTL != null && m_DefaultPreviewTL) Destroy(m_DefaultPreviewTL);
            if (m_DefaultPreviewTR != null && m_DefaultPreviewTR) Destroy(m_DefaultPreviewTR);
            if (m_DefaultPreviewDL != null && m_DefaultPreviewDL) Destroy(m_DefaultPreviewDL);
            if (m_DefaultPreviewDR != null && m_DefaultPreviewDR) Destroy(m_DefaultPreviewDR);

            m_DefaultPreviewTL = null;
            m_DefaultPreviewTR = null;
            m_DefaultPreviewDL = null;
            m_DefaultPreviewDR = null;

            if (m_DefaultPreviewBomb       != null && m_DefaultPreviewBomb) Destroy(m_DefaultPreviewBomb);
            if (m_DefaultPreviewSliderFill != null && m_DefaultPreviewSliderFill) Destroy(m_DefaultPreviewSliderFill);

            m_DefaultPreviewBomb = null;
        }

        /// <summary>
        /// On view destruction
        /// </summary>
        protected override void OnViewDestruction()
        {
            if (m_Parent != null && m_Parent)
                Destroy(m_Parent);
            if (m_NoteTemplate != null && m_NoteTemplate)
                Destroy(m_NoteTemplate);

            m_Parent       = null;
            m_NoteTemplate = null;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Refresh settings
        /// </summary>
        internal void RefreshSettings()
        {
            if (m_CustomPreviewTL == null || !m_CustomPreviewTL
                                          || m_CustomPreviewTR == null ||
                                             !m_CustomPreviewTR
                                          || m_CustomPreviewDR == null ||
                                             !m_CustomPreviewDR
                                          || m_CustomPreviewDR == null ||
                                             !m_CustomPreviewDR)
                return;

            NTConfig._Profile l_Profile = NTConfig.Instance.GetActiveProfile();

            m_CustomPreviewTL.transform.localScale = Vector3.one * l_Profile.NotesScale;
            m_CustomPreviewTR.transform.localScale = Vector3.one * l_Profile.NotesScale;
            m_CustomPreviewDL.transform.localScale = Vector3.one * l_Profile.NotesScale;
            m_CustomPreviewDR.transform.localScale = Vector3.one * l_Profile.NotesScale;

            PlayerData l_PlayerData = Resources.FindObjectsOfTypeAll<PlayerDataModel>().First().playerData;
            ColorScheme l_ColorScheme = l_PlayerData.colorSchemesSettings.overrideDefaultColors
                ? l_PlayerData.colorSchemesSettings.GetSelectedColorScheme()
                : null;
            Color l_LeftColor = l_ColorScheme != null
                ? l_ColorScheme.saberAColor
                : new Color(0.658823549747467f, 0.125490203499794f, 0.125490203499794f);
            Color l_RightColor = l_ColorScheme != null
                ? l_ColorScheme.saberBColor
                : new Color(0.125490203499794f, 0.3921568691730499f, 0.658823549747467f);

            Color l_ArrowLColor = l_Profile.ArrowsOverrideColors
                ? l_Profile.ArrowsLColor
                : ColorU.WithAlpha(l_LeftColor, l_Profile.ArrowsLColor.a);
            Color l_ArrowRColor = l_Profile.ArrowsOverrideColors
                ? l_Profile.ArrowsRColor
                : ColorU.WithAlpha(l_RightColor, l_Profile.ArrowsRColor.a);

            PatchArrow(m_CustomPreviewTL,                                          l_Profile.ArrowsScale,
                       ColorU.WithAlpha(l_ArrowLColor, l_Profile.ArrowsIntensity), true);
            PatchArrow(m_CustomPreviewTR,                                          l_Profile.ArrowsScale,
                       ColorU.WithAlpha(l_ArrowRColor, l_Profile.ArrowsIntensity), true);
            PatchArrow(m_CustomPreviewDL,                                          l_Profile.ArrowsScale,
                       ColorU.WithAlpha(l_ArrowLColor, l_Profile.ArrowsIntensity), false);
            PatchArrow(m_CustomPreviewDR,                                          l_Profile.ArrowsScale,
                       ColorU.WithAlpha(l_ArrowRColor, l_Profile.ArrowsIntensity), false);

            Color l_DotLColor = l_Profile.DotsOverrideColors
                ? l_Profile.DotsLColor
                : ColorU.WithAlpha(l_LeftColor, l_Profile.DotsLColor.a);
            Color l_DotRColor = l_Profile.DotsOverrideColors
                ? l_Profile.DotsRColor
                : ColorU.WithAlpha(l_RightColor, l_Profile.DotsRColor.a);

            PatchCircle(m_CustomPreviewTL, l_Profile.NotesPrecisonDotsScale, l_DotLColor,
                        l_Profile.NotesShowPrecisonDots);
            PatchCircle(m_CustomPreviewTR, l_Profile.NotesPrecisonDotsScale, l_DotRColor,
                        l_Profile.NotesShowPrecisonDots);
            PatchCircle(m_CustomPreviewDL, l_Profile.DotsScale, l_DotLColor, true);
            PatchCircle(m_CustomPreviewDR, l_Profile.DotsScale, l_DotRColor, true);

            PatchBomb(m_CustomPreviewBomb,
                      l_Profile.BombsOverrideColor ? l_Profile.BombsColor : new Color(0.251f, 0.251f, 0.251f, 1f));

            m_CustomPreviewBomb.transform.localScale = Vector3.one * l_Profile.BombsScale;

            PatchCircle(m_CustomPreviewSliderFill, l_Profile.BurstNotesDotsScale, l_DotLColor, true);

            m_CustomPreviewSliderFill.transform.localScale = Vector3.one * l_Profile.NotesScale;
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Create note preview
        /// </summary>
        /// <param name="p_NoteTemplate">Note template</param>
        private void CreatePreview(GameObject p_NoteTemplate, GameObject p_BombTemplate, GameObject m_BurstFillTemplate)
        {
            NTConfig._Profile l_Profile    = NTConfig.Instance.GetActiveProfile();
            PlayerData        l_PlayerData = Resources.FindObjectsOfTypeAll<PlayerDataModel>().First().playerData;
            ColorScheme l_ColorScheme = l_PlayerData.colorSchemesSettings.overrideDefaultColors
                ? l_PlayerData.colorSchemesSettings.GetSelectedColorScheme()
                : null;
            Color l_LeftColor = l_ColorScheme != null
                ? l_ColorScheme.saberAColor
                : new Color(0.658823549747467f, 0.125490203499794f, 0.125490203499794f);
            Color l_RightColor = l_ColorScheme != null
                ? l_ColorScheme.saberBColor
                : new Color(0.125490203499794f, 0.3921568691730499f, 0.658823549747467f);

            /// ==============

            m_CustomPreviewTL = Instantiate(p_NoteTemplate);
            m_CustomPreviewTR = Instantiate(p_NoteTemplate);
            m_CustomPreviewDL = Instantiate(p_NoteTemplate);
            m_CustomPreviewDR = Instantiate(p_NoteTemplate);

            m_CustomPreviewTL.transform.SetParent(m_Parent.transform, false);
            m_CustomPreviewTR.transform.SetParent(m_Parent.transform, false);
            m_CustomPreviewDL.transform.SetParent(m_Parent.transform, false);
            m_CustomPreviewDR.transform.SetParent(m_Parent.transform, false);

            m_CustomPreviewTL.name = "BSP_NOTE_TWEAKER_CUSTOM";
            m_CustomPreviewTR.name = "BSP_NOTE_TWEAKER_CUSTOM";
            m_CustomPreviewDL.name = "BSP_NOTE_TWEAKER_CUSTOM";
            m_CustomPreviewDR.name = "BSP_NOTE_TWEAKER_CUSTOM";

            m_CustomPreviewTL.transform.localPosition = Vector3.zero - new Vector3(0, -0.25f, 1.0f);
            m_CustomPreviewTR.transform.localPosition = Vector3.zero - new Vector3(0, -0.25f, 0.5f);
            m_CustomPreviewDL.transform.localPosition = Vector3.zero - new Vector3(0, 0.25f,  1.0f);
            m_CustomPreviewDR.transform.localPosition = Vector3.zero - new Vector3(0, 0.25f,  0.5f);

            m_CustomPreviewTL.transform.localRotation = Quaternion.Euler(0, 272, 0);
            m_CustomPreviewTR.transform.localRotation = Quaternion.Euler(0, 272, 0);
            m_CustomPreviewDL.transform.localRotation = Quaternion.Euler(0, 272, 0);
            m_CustomPreviewDR.transform.localRotation = Quaternion.Euler(0, 272, 0);

            PatchNote(m_CustomPreviewTL, l_LeftColor);
            PatchNote(m_CustomPreviewTR, l_RightColor);
            PatchNote(m_CustomPreviewDL, l_LeftColor);
            PatchNote(m_CustomPreviewDR, l_RightColor);

            /// ==============

            m_CustomPreviewBomb = Instantiate(p_BombTemplate);
            m_CustomPreviewBomb.transform.SetParent(m_Parent.transform, false);
            m_CustomPreviewBomb.name                    = "BSP_NOTE_TWEAKER_CUSTOM";
            m_CustomPreviewBomb.transform.localPosition = Vector3.zero - new Vector3(0, 0.75f, 0.75f);
            m_CustomPreviewBomb.SetActive(true);

            PatchBomb(m_CustomPreviewBomb,
                      l_Profile.BombsOverrideColor ? l_Profile.BombsColor : new Color(0.251f, 0.251f, 0.251f, 1f));

            /// ==============

            m_CustomPreviewSliderFill = Instantiate(m_BurstFillTemplate);
            m_CustomPreviewSliderFill.transform.SetParent(m_Parent.transform, false);
            m_CustomPreviewSliderFill.name                    = "BSP_NOTE_TWEAKER_CUSTOM";
            m_CustomPreviewSliderFill.transform.localPosition = Vector3.zero - new Vector3(0, -0.75f, 0.75f);
            m_CustomPreviewSliderFill.transform.localRotation = Quaternion.Euler(0, 272, 0);
            m_CustomPreviewSliderFill.SetActive(true);

            PatchNote(m_CustomPreviewSliderFill, l_LeftColor);
            PatchCircle(m_CustomPreviewSliderFill, l_Profile.BurstNotesDotsScale, l_LeftColor, true);

            /// ========================================================

            m_DefaultPreviewTL = Instantiate(p_NoteTemplate);
            m_DefaultPreviewTR = Instantiate(p_NoteTemplate);
            m_DefaultPreviewDL = Instantiate(p_NoteTemplate);
            m_DefaultPreviewDR = Instantiate(p_NoteTemplate);
            m_DefaultPreviewTL.transform.SetParent(m_Parent.transform, false);
            m_DefaultPreviewTR.transform.SetParent(m_Parent.transform, false);
            m_DefaultPreviewDL.transform.SetParent(m_Parent.transform, false);
            m_DefaultPreviewDR.transform.SetParent(m_Parent.transform, false);
            m_DefaultPreviewTL.name                    = "BSP_NOTE_TWEAKER_DEFAULT";
            m_DefaultPreviewTR.name                    = "BSP_NOTE_TWEAKER_DEFAULT";
            m_DefaultPreviewDL.name                    = "BSP_NOTE_TWEAKER_DEFAULT";
            m_DefaultPreviewDR.name                    = "BSP_NOTE_TWEAKER_DEFAULT";
            m_DefaultPreviewTL.transform.localPosition = Vector3.zero + new Vector3(0, 0.25f,  0.5f);
            m_DefaultPreviewTR.transform.localPosition = Vector3.zero + new Vector3(0, 0.25f,  1.0f);
            m_DefaultPreviewDL.transform.localPosition = Vector3.zero + new Vector3(0, -0.25f, 0.5f);
            m_DefaultPreviewDR.transform.localPosition = Vector3.zero + new Vector3(0, -0.25f, 1.0f);
            m_DefaultPreviewTL.transform.localRotation = Quaternion.Euler(0, 272, 0);
            m_DefaultPreviewTR.transform.localRotation = Quaternion.Euler(0, 272, 0);
            m_DefaultPreviewDL.transform.localRotation = Quaternion.Euler(0, 272, 0);
            m_DefaultPreviewDR.transform.localRotation = Quaternion.Euler(0, 272, 0);

            PatchNote(m_DefaultPreviewTL, l_LeftColor);
            PatchNote(m_DefaultPreviewTR, l_RightColor);
            PatchNote(m_DefaultPreviewDL, l_LeftColor);
            PatchNote(m_DefaultPreviewDR, l_RightColor);

            PatchArrow(m_DefaultPreviewTL, 1f, ColorU.WithAlpha(l_LeftColor,  0.6f), true);
            PatchArrow(m_DefaultPreviewTR, 1f, ColorU.WithAlpha(l_RightColor, 0.6f), true);
            PatchArrow(m_DefaultPreviewDL, 0f, Color.white,                          false);
            PatchArrow(m_DefaultPreviewDR, 0f, Color.white,                          false);

            PatchCircle(m_DefaultPreviewDL, 1f, l_LeftColor,  true);
            PatchCircle(m_DefaultPreviewDR, 1f, l_RightColor, true);

            /// ==============

            m_DefaultPreviewBomb = Instantiate(p_BombTemplate);
            m_DefaultPreviewBomb.transform.SetParent(m_Parent.transform, false);
            m_DefaultPreviewBomb.name                    = "BSP_NOTE_TWEAKER_DEFAULT";
            m_DefaultPreviewBomb.transform.localPosition = Vector3.zero + new Vector3(0, -0.75f, 0.75f);
            m_DefaultPreviewBomb.SetActive(true);

            /// ==============

            m_DefaultPreviewSliderFill = Instantiate(m_BurstFillTemplate);
            m_DefaultPreviewSliderFill.transform.SetParent(m_Parent.transform, false);
            m_DefaultPreviewSliderFill.name                    = "BSP_NOTE_TWEAKER_DEFAULT";
            m_DefaultPreviewSliderFill.transform.localPosition = Vector3.zero + new Vector3(0, 0.75f, 0.75f);
            m_DefaultPreviewSliderFill.transform.localRotation = Quaternion.Euler(0, 272, 0);
            m_DefaultPreviewSliderFill.SetActive(true);

            PatchNote(m_DefaultPreviewSliderFill, l_LeftColor);
            PatchCircle(m_DefaultPreviewSliderFill, 1f, l_LeftColor, true);

            RefreshSettings();
        }

        /// <summary>
        /// Patch note
        /// </summary>
        /// <param name="p_Object">Object</param>
        /// <param name="p_Color">Color</param>
        private void PatchNote(GameObject p_Object, Color p_Color)
        {
            p_Object.SetActive(true);

            foreach (Transform l_Child in p_Object.transform)
                l_Child.gameObject.SetActive(true);

            var l_Renderer = p_Object.GetComponent<MeshRenderer>();
            if (l_Renderer != null && l_Renderer)
            {
                /// _Smoothness                 Float                       0,95
                /// _NoteSize                   Float                       0,25
                /// _EnableColorInstancing      Float                       1
                /// _SimpleColor                Color                       RGBA(0.000, 0.000, 0.000, 0.000)
                /// _FinalColorMul              Float                       1
                /// _EnvironmentReflectionCube  Texture
                /// _EnableFog                  Float                       1
                /// _FogStartOffset             Float                       100
                /// _FogScale                   Float                       0,5
                /// _EnableCutout               Float                       1
                /// _CutoutTexScale             Float                       0,5
                /// _EnableCloseToCameraCutout  Float                       0
                /// _CloseToCameraCutoutOffset  Float                       0,5
                /// _CloseToCameraCutoutScale   Float                       0,5
                /// _EnablePlaneCut             Float                       0
                /// _CutPlaneEdgeGlowWidth      Float                       0,01
                /// _CutPlane                   Vector                      (1.0, 0.0, 0.0, 0.0)
                /// _CullMode                   Float                       2
                /// _EnableRimDim               Float                       1
                /// _RimScale                   Float                       2
                /// _RimOffset                  Float                       -0,1
                /// _RimCameraDistanceOffset    Float                       5
                /// _RimCameraDistanceScale     Float                       0,03
                /// _RimDarkenning              Float                       0,5

                ///for (var l_PropertyIndex = 0; l_PropertyIndex < l_Renderer.material.shader.GetPropertyCount(); ++l_PropertyIndex)
                ///{
                ///    var l_SpaceBuffer = "                            ";
                ///    var l_Name = l_Renderer.material.shader.GetPropertyName(l_PropertyIndex);
                ///    var l_Type = l_Renderer.material.shader.GetPropertyType(l_PropertyIndex);
                ///    var l_Line = "";
                ///
                ///    l_Line += l_Name + l_SpaceBuffer.Substring(l_Name.Length);
                ///    l_Line += l_Type + l_SpaceBuffer.Substring(l_Type.ToString().Length);
                ///
                ///    switch (l_Type)
                ///    {
                ///        case UnityEngine.Rendering.ShaderPropertyType.Color:
                ///            l_Line += l_Renderer.material.GetColor(l_Name);
                ///            break;
                ///
                ///        case UnityEngine.Rendering.ShaderPropertyType.Float:
                ///            l_Line += l_Renderer.material.GetFloat(l_Name);
                ///            break;
                ///
                ///        case UnityEngine.Rendering.ShaderPropertyType.Range:
                ///            l_Line += l_Renderer.material.GetFloatArray(l_Name);
                ///            break;
                ///
                ///        case UnityEngine.Rendering.ShaderPropertyType.Vector:
                ///            l_Line += l_Renderer.material.GetVector(l_Name);
                ///            break;
                ///    }
                ///    Logger.Instance.Error(l_Line);
                ///}

                foreach (MaterialPropertyBlockController l_PropertyBlockController in p_Object
                             .GetComponents<MaterialPropertyBlockController>())
                {
                    l_PropertyBlockController.materialPropertyBlock.SetColor(
                        Shader.PropertyToID("_Color"), ColorU.WithAlpha(p_Color, 1f));
                    l_PropertyBlockController.materialPropertyBlock.SetFloat(Shader.PropertyToID("_EnableRimDim"),  0f);
                    l_PropertyBlockController.materialPropertyBlock.SetFloat(Shader.PropertyToID("_EnableFog"),     0f);
                    l_PropertyBlockController.materialPropertyBlock.SetFloat(Shader.PropertyToID("_RimDarkenning"), 0f);

                    l_PropertyBlockController.ApplyChanges();
                }

                l_Renderer.receiveShadows    = false;
                l_Renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        /// <summary>
        /// Patch arrow
        /// </summary>
        /// <param name="p_Note">Instance</param>
        /// <param name="p_Scale">Scale</param>
        /// <param name="p_Color">Color</param>
        /// <param name="p_Show">Show</param>
        private void PatchArrow(GameObject p_Note, float p_Scale, Color p_Color, bool p_Show)
        {
            p_Note.transform.Find("NoteArrow").transform.localScale = Vector3.one * p_Scale;
            p_Note.transform.Find("NoteArrow").gameObject.SetActive(p_Show);

            Transform l_Glow = p_Note.transform.Find("NoteArrowGlow");
            if (l_Glow)
            {
                l_Glow.transform.localScale = new Vector3(0.6f, 0.3f, 0.6f) * p_Scale;

                foreach (MaterialPropertyBlockController l_PropertyBlockController in l_Glow
                             .GetComponents<MaterialPropertyBlockController>())
                {
                    l_PropertyBlockController.materialPropertyBlock.SetColor(Shader.PropertyToID("_Color"), p_Color);
                    l_PropertyBlockController.ApplyChanges();
                }

                l_Glow.GetComponent<Renderer>().enabled = p_Show;
            }
        }

        /// <summary>
        /// Patch circle
        /// </summary>
        /// <param name="p_Note">Instance</param>
        /// <param name="p_Scale">Scale</param>
        /// <param name="p_Color">Color</param>
        /// <param name="p_Show">Show</param>
        private void PatchCircle(GameObject p_Note, float p_Scale, Color p_Color, bool p_Show)
        {
            Transform l_CircleGlow = p_Note.transform.Find("NoteCircleGlow");
            Transform l_Circle     = p_Note.transform.Find("Circle");
            if (l_CircleGlow)
            {
                l_CircleGlow.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f) * p_Scale;

                foreach (MaterialPropertyBlockController l_PropertyBlockController in l_CircleGlow
                             .GetComponents<MaterialPropertyBlockController>())
                {
                    l_PropertyBlockController.materialPropertyBlock.SetColor(Shader.PropertyToID("_Color"), p_Color);
                    l_PropertyBlockController.ApplyChanges();
                }

                l_CircleGlow.GetComponent<Renderer>().enabled = p_Show;
            }
            else if (l_Circle)
            {
                l_Circle.transform.localScale = new Vector3(0.1f, 0.1f, 0.1f) * p_Scale;

                foreach (MaterialPropertyBlockController l_PropertyBlockController in l_Circle
                             .GetComponents<MaterialPropertyBlockController>())
                {
                    l_PropertyBlockController.materialPropertyBlock.SetColor(Shader.PropertyToID("_Color"), p_Color);
                    l_PropertyBlockController.ApplyChanges();
                }

                l_Circle.GetComponent<Renderer>().enabled = p_Show;
            }
        }

        /// <summary>
        /// Patch bomb
        /// </summary>
        /// <param name="p_Object">Object</param>
        /// <param name="p_Color">Color</param>
        private void PatchBomb(GameObject p_Object, Color p_Color)
            => p_Object.GetComponent<Renderer>().material.SetColor("_SimpleColor", p_Color);
    }
}
