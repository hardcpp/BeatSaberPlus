using System;
using System.Linq;
using CP_SDK.Chat;
using CP_SDK.Chat.Interfaces;
using CP_SDK.Chat.Models.Twitch;
using CP_SDK.Chat.Services.Twitch;
using CP_SDK.UI;
using CP_SDK.Unity;
using CP_SDK.Unity.Extensions;
using CP_SDK.XUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChatPlexMod_Chat.UI
{
    /// <summary>
    /// Prediction floating panel view
    /// </summary>
    internal sealed class PredictionFloatingPanelView : ViewController<PredictionFloatingPanelView>
    {
        public static Vector2 SIZE = new Vector2(80, 75);

        private static readonly Color TIME_PROGRESSBAR_BACKGROUND = new Color32(70,  70,  73,  255);
        private static readonly Color TIME_PROGRESSBAR_FILLER     = new Color32(164, 115, 251, 255);

        private static readonly string TAG_BLUE = "<" + ColorU.ToHexRGB(new Color32(56, 122, 255, 255)) + ">";
        private static readonly string TAG_PINK = "<" + ColorU.ToHexRGB(new Color32(245, 0, 155, 255)) + ">";
        private                 float m_BluePctDisplayed;
        private                 float m_BluePctTarget;
        private                 XUISecondaryButton m_CancelButton;

        private XUIHLayout m_CancelButtonFrame;

        private XUIText          m_Labels;
        private Helix_Prediction m_LastPrediction;
        private XUIPrimaryButton m_LockButton;

        private XUIHLayout       m_LockButtonFrame;
        private XUIText          m_Percentages;
        private XUIPrimaryButton m_PickButtonBlue;

        private XUIHLayout       m_PickButtonFrame;
        private XUIPrimaryButton m_PickButtonPink;
        private float            m_PinkPctDisplayed;
        private float            m_PinkPctTarget;
        private XUIText          m_Points;
        private XUIText          m_Ratios;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private XUIText m_Subject;

        private XUIHLayout m_TimeProgressBar;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        private TwitchService m_TwitchService;
        private XUIText       m_Votees;
        private float         m_WindowEnd = 1f;
        private float         m_WindowStart;

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On frame
        /// </summary>
        private void Update()
        {
            if (m_LastPrediction != null)
            {
                bool l_HasExpired = (m_LastPrediction.status == EHelix_PredictionStatus.RESOLVED
                                  && m_WindowEnd             < Time.realtimeSinceStartup)
                                 || m_LastPrediction.status == EHelix_PredictionStatus.CANCELED;

                if (l_HasExpired)
                    CurrentScreen?.gameObject?.SetActive(false);
                else
                {
                    if (m_LastPrediction.status == EHelix_PredictionStatus.ACTIVE
                     || m_LastPrediction.status == EHelix_PredictionStatus.RESOLVED)
                    {
                        if (m_WindowStart < 0)
                        {
                            float l_Offset   = -m_WindowStart;
                            float l_NewStart = m_WindowStart + l_Offset;
                            float l_NewEnd   = m_WindowEnd   + l_Offset;

                            m_TimeProgressBar.SetBackgroundFillAmount(
                                Mathf.Max(0, 1f - ((Time.realtimeSinceStartup + l_Offset - l_NewStart) /
                                                   (l_NewEnd                             - l_NewStart))));
                        }
                        else
                            m_TimeProgressBar.SetBackgroundFillAmount(
                                Mathf.Max(0, 1f - ((Time.realtimeSinceStartup - m_WindowStart) /
                                                   (m_WindowEnd               - m_WindowStart))));
                    }

                    float l_NewBluePct = Mathf.Lerp(m_BluePctDisplayed, m_BluePctTarget, Time.smoothDeltaTime * 2.5f);
                    float l_NewPinkPct = Mathf.Lerp(m_PinkPctDisplayed, m_PinkPctTarget, Time.smoothDeltaTime * 2.5f);

                    if (Mathf.Abs(l_NewBluePct - m_BluePctDisplayed) >= 0.0001 ||
                        Mathf.Abs(l_NewPinkPct - m_PinkPctDisplayed) >= 0.0001)
                    {
                        m_BluePctDisplayed = l_NewBluePct;
                        m_PinkPctDisplayed = l_NewPinkPct;

                        m_Percentages.SetText(
                            $"<line-height=1%><align=\"left\">{TAG_BLUE}{Mathf.RoundToInt(l_NewBluePct * 100f)}%\n <line-height=100%><align=\"right\">{TAG_PINK}{Mathf.RoundToInt(m_PinkPctDisplayed * 100f)}%");
                    }
                }
            }
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On view creation
        /// </summary>
        protected override void OnViewCreation()
        {
            Sprite l_WhiteSprite = SpriteU.CreateFromTexture(Texture2D.whiteTexture);

            Templates.FullRectLayout(
                    Templates.TitleBar("Prediction"),
                    XUIHLayout.Make(
                            XUIText.Make("Subject")
                                .SetAlign(TextAlignmentOptions.Midline)
                                .SetColor(Color.yellow)
                                .SetFontSize(4.5f)
                                .SetOverflowMode(TextOverflowModes.Ellipsis)
                                .OnReady(x => x.TMProUGUI.lineSpacing = -50.0f)
                                .Bind(ref m_Subject)
                        )
                        .SetPadding(0)
                        .SetHeight(15f)
                        .OnReady(x => x.HOrVLayoutGroup.childForceExpandWidth = true)
                        .OnReady(x => x.HOrVLayoutGroup.childForceExpandHeight = true)
                        .OnReady(x => x.CSizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained),
                    XUIText.Make("Option 1").SetFontSize(5.5f).Bind(ref m_Labels),
                    XUIText.Make("Option 1").SetFontSize(6.0f).SetStyle(FontStyles.Bold).Bind(ref m_Percentages),
                    XUIText.Make("Option 1").SetFontSize(4.0f).Bind(ref m_Points),
                    XUIText.Make("Option 1").SetFontSize(4.0f).Bind(ref m_Ratios),
                    XUIText.Make("Option 1").SetFontSize(4.0f).Bind(ref m_Votees),
                    XUIHLayout.Make(
                            XUIPrimaryButton.Make("Lock votes", OnLockButton).Bind(ref m_LockButton)
                        )
                        .SetPadding(0)
                        .OnReady(x => x.CSizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained)
                        .ForEachDirect<XUIPrimaryButton>(y => y.OnReady(x => x.CSizeFitter.horizontalFit =
                                                                            ContentSizeFitter.FitMode.Unconstrained))
                        .Bind(ref m_LockButtonFrame),
                    XUIHLayout.Make(
                            XUIPrimaryButton.Make("Pick as winner", OnPickBlueButton).Bind(ref m_PickButtonBlue),
                            XUIPrimaryButton.Make("Pick as winner", OnPickPinkButton).Bind(ref m_PickButtonPink)
                        )
                        .SetPadding(0)
                        .OnReady(x => x.CSizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained)
                        .ForEachDirect<XUIPrimaryButton>(y => y.OnReady(x => x.CSizeFitter.horizontalFit =
                                                                            ContentSizeFitter.FitMode.Unconstrained))
                        .Bind(ref m_PickButtonFrame),
                    XUIHLayout.Make(
                            XUISecondaryButton.Make("Cancel", OnCancelButton).Bind(ref m_CancelButton)
                        )
                        .SetPadding(0)
                        .OnReady(x => x.CSizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained)
                        .ForEachDirect<XUISecondaryButton>(y => y.OnReady(x => x.CSizeFitter.horizontalFit =
                                                                              ContentSizeFitter.FitMode.Unconstrained))
                        .Bind(ref m_CancelButtonFrame),
                    XUIHLayout.Make(
                            XUIHLayout.Make()
                                .SetSpacing(0).SetPadding(0, 2, 0, 2)
                                .SetHeight(1)
                                .SetBackground(true, TIME_PROGRESSBAR_FILLER)
                                .SetBackgroundSprite(l_WhiteSprite, Image.Type.Filled)
                                .SetBackgroundFillMethod(Image.FillMethod.Horizontal)
                                .SetBackgroundFillAmount(1.0f)
                                .OnReady(x => x.CSizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained)
                                .Bind(ref m_TimeProgressBar)
                        )
                        .SetSpacing(0).SetPadding(0)
                        .SetBackground(true, TIME_PROGRESSBAR_BACKGROUND)
                        .SetBackgroundSprite(l_WhiteSprite, Image.Type.Filled)
                        .SetBackgroundFillMethod(Image.FillMethod.Horizontal)
                        .SetBackgroundFillAmount(1.0f)
                        .OnReady(x => x.CSizeFitter.horizontalFit             = ContentSizeFitter.FitMode.Unconstrained)
                        .OnReady(x => x.HOrVLayoutGroup.childAlignment        = TextAnchor.MiddleLeft)
                        .OnReady(x => x.HOrVLayoutGroup.childForceExpandWidth = true)
                )
                .SetSpacing(0)
                .OnReady(x => x.HOrVLayoutGroup.childForceExpandWidth = true)
                .BuildUI(transform);

            Service.Acquire();
            IChatService l_TwitchService = Service.Multiplexer.Services.FirstOrDefault(x => x is TwitchService);
            if (l_TwitchService != null)
            {
                m_TwitchService                                    =  l_TwitchService as TwitchService;
                m_TwitchService.HelixAPI.OnActivePredictionChanged += HelixAPI_OnActivePredictionChanged;
            }
        }

        /// <summary>
        /// On view activation
        /// </summary>
        protected override void OnViewActivation()
        {
            /// Hide by default
            CurrentScreen?.gameObject?.SetActive(false);
        }

        /// <summary>
        /// On view destruction
        /// </summary>
        protected override void OnViewDestruction()
        {
            if (m_TwitchService != null)
                m_TwitchService.HelixAPI.OnActivePredictionChanged -= HelixAPI_OnActivePredictionChanged;

            Service.Release();
        }
        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Lock votes
        /// </summary>
        private void OnLockButton()
        {
            ShowConfirmationModal("Lock the votes?", p_Confirm =>
            {
                if (!p_Confirm)
                    return;

                m_LockButton.SetInteractable(false);

                m_TwitchService.HelixAPI.EndPrediction(
                    new Helix_EndPrediction_Query(m_LastPrediction.id, EHelix_PredictionStatus.LOCKED),
                    (p_Status, x, p_Error) =>
                    {
                        Logger.Instance.Error(p_Status.ToString());
                        Logger.Instance.Error(p_Error);
                        HelixAPI_OnActivePredictionChanged(x);
                    }
                );
            });
        }

        /// <summary>
        /// Pick blue
        /// </summary>
        private void OnPickBlueButton()
        {
            ShowConfirmationModal("Make blue win?", p_Confirm =>
            {
                if (!p_Confirm)
                    return;

                m_PickButtonBlue.SetInteractable(false);
                m_PickButtonPink.SetInteractable(false);

                string l_Winner = m_LastPrediction.outcomes.FirstOrDefault(x => x.color == EHelix_PredictionColor.BLUE)
                    ?.id ?? null;
                m_TwitchService.HelixAPI.EndPrediction(
                    new Helix_EndPrediction_Query(m_LastPrediction.id, EHelix_PredictionStatus.RESOLVED, l_Winner),
                    (_, x, __) => { HelixAPI_OnActivePredictionChanged(x); }
                );
            });
        }

        /// <summary>
        /// Pick pink
        /// </summary>
        private void OnPickPinkButton()
        {
            ShowConfirmationModal("Make pink win?", p_Confirm =>
            {
                if (!p_Confirm)
                    return;

                m_PickButtonBlue.SetInteractable(false);
                m_PickButtonPink.SetInteractable(false);

                string l_Winner = m_LastPrediction.outcomes.FirstOrDefault(x => x.color == EHelix_PredictionColor.PINK)
                    ?.id ?? null;
                m_TwitchService.HelixAPI.EndPrediction(
                    new Helix_EndPrediction_Query(m_LastPrediction.id, EHelix_PredictionStatus.RESOLVED, l_Winner),
                    (_, x, __) => { HelixAPI_OnActivePredictionChanged(x); }
                );
            });
        }

        /// <summary>
        /// Cancel prediction
        /// </summary>
        private void OnCancelButton()
        {
            ShowConfirmationModal("Cancel prediction?", p_Confirm =>
            {
                if (!p_Confirm)
                    return;

                m_CancelButton.SetInteractable(false);

                m_TwitchService.HelixAPI.EndPrediction(
                    new Helix_EndPrediction_Query(m_LastPrediction.id, EHelix_PredictionStatus.CANCELED),
                    (_, x, __) => { HelixAPI_OnActivePredictionChanged(x); }
                );
            });
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On active prediction changed
        /// </summary>
        /// <param name="p_Prediction">Active prediction</param>
        private void HelixAPI_OnActivePredictionChanged(Helix_Prediction p_Prediction)
        {
            if (p_Prediction != null)
            {
                bool l_HasExpired = (p_Prediction.status                   == EHelix_PredictionStatus.RESOLVED
                                  && p_Prediction.ended_at?.AddSeconds(60) < DateTime.UtcNow)
                                 || p_Prediction.status == EHelix_PredictionStatus.CANCELED;

                if (l_HasExpired)
                {
                    MTMainThreadInvoker.Enqueue(() =>
                    {
                        if (CurrentScreen?.gameObject?.activeSelf ?? false)
                            CurrentScreen?.gameObject?.SetActive(false);

                        m_WindowEnd      = Time.realtimeSinceStartup;
                        m_LastPrediction = p_Prediction;
                    });
                }
                else
                {
                    int l_TotalPoints = p_Prediction.outcomes[0].channel_points +
                                        p_Prediction.outcomes[1].channel_points;

                    m_BluePctTarget = l_TotalPoints == 0
                        ? 0
                        : p_Prediction.outcomes[0].channel_points / (float)l_TotalPoints;
                    m_PinkPctTarget = l_TotalPoints == 0
                        ? 0
                        : p_Prediction.outcomes[1].channel_points / (float)l_TotalPoints;

                    string l_BlueRatio = p_Prediction.outcomes[0].channel_points == 0
                        ? "-:-"
                        : "1:" + (1 + (p_Prediction.outcomes[1].channel_points /
                                       (float)p_Prediction.outcomes[0].channel_points)).ToString("0.00");
                    string l_PinkRatio = p_Prediction.outcomes[1].channel_points == 0
                        ? "-:-"
                        : "1:" + (1 + (p_Prediction.outcomes[0].channel_points /
                                       (float)p_Prediction.outcomes[1].channel_points)).ToString("0.00");

                    string l_Points =
                        $"<line-height=1%><align=\"left\">{TAG_BLUE}⭕ {p_Prediction.outcomes[0].channel_points}\n<line-height=100%><align=\"right\">{TAG_PINK}{p_Prediction.outcomes[1].channel_points} ⭕";
                    string l_Ratios =
                        $"<line-height=1%><align=\"left\">{TAG_BLUE}🏆 {l_BlueRatio}\n<line-height=100%><align=\"right\">{TAG_PINK}{l_PinkRatio} 🏆";
                    string l_Votees =
                        $"<line-height=1%><align=\"left\">{TAG_BLUE}👥 {p_Prediction.outcomes[0].users}\n<line-height=100%><align=\"right\">{TAG_PINK}{p_Prediction.outcomes[1].users} 👥";

                    MTMainThreadInvoker.Enqueue(() =>
                    {
                        if (!CurrentScreen?.gameObject?.activeSelf ?? false)
                        {
                            CurrentScreen?.gameObject?.SetActive(true);

                            m_LockButton.SetInteractable(true);
                            m_PickButtonBlue.SetInteractable(true);
                            m_PickButtonPink.SetInteractable(true);
                        }

                        if (m_LastPrediction == null || m_LastPrediction.id != p_Prediction.id)
                        {
                            string l_LeftTitle  = p_Prediction.outcomes[0].title;
                            string l_RightTitle = p_Prediction.outcomes[1].title;
                            int    l_MaxTitle   = 20;

                            if (l_LeftTitle.Length > l_MaxTitle)
                                l_LeftTitle = l_LeftTitle.Substring(0, l_MaxTitle - 3) + "...";
                            if (l_RightTitle.Length > l_MaxTitle)
                                l_RightTitle = l_RightTitle.Substring(0, l_MaxTitle - 3) + "...";

                            m_Subject.SetText(p_Prediction.title);
                            m_Labels.SetText(
                                $"<line-height=1%><align=\"left\">{TAG_BLUE}{l_LeftTitle}\n<line-height=100%><align=\"right\">{TAG_PINK}{l_RightTitle}");
                            m_Percentages.SetText(
                                $"<line-height=1%><align=\"left\">{TAG_BLUE}0%\n <line-height=100%><align=\"right\">{TAG_PINK}0%");

                            m_BluePctDisplayed = 0f;
                            m_PinkPctDisplayed = 0f;
                        }

                        if (p_Prediction.winning_outcome_id != null)
                        {
                            int    l_Winner = p_Prediction.outcomes[0].id == p_Prediction.winning_outcome_id ? 0 : 1;
                            string l_LeftPrefix = l_Winner == 0 ? TAG_BLUE + "<alpha=#FF>" : TAG_BLUE + "<alpha=#AF>";
                            string l_RightPrefix = l_Winner == 0 ? TAG_PINK + "<alpha=#AF>" : TAG_PINK + "<alpha=#FF>";

                            string l_LeftTitle  = p_Prediction.outcomes[0].title;
                            string l_RightTitle = p_Prediction.outcomes[1].title;
                            int    l_MaxTitle   = 20 - 1;

                            if (l_LeftTitle.Length > l_MaxTitle)
                                l_LeftTitle = l_LeftTitle.Substring(0, l_MaxTitle - 3) + "...";
                            if (l_RightTitle.Length > l_MaxTitle)
                                l_RightTitle = l_RightTitle.Substring(0, l_MaxTitle - 3) + "...";

                            l_LeftTitle = (l_Winner == 0 ? "<color=green>✔</color>" : "<color=red>❌</color>") +
                                          l_LeftTitle;
                            l_RightTitle = l_RightTitle +
                                           (l_Winner == 1 ? "<color=green>✔</color>" : "<color=red>❌</color>");

                            m_BluePctDisplayed = m_BluePctTarget;
                            m_PinkPctDisplayed = m_PinkPctTarget;
                            m_Labels.SetText(
                                $"<line-height=1%><align=\"left\">{l_LeftPrefix}{l_LeftTitle}\n<line-height=100%><align=\"right\">{l_RightPrefix}{l_RightTitle}");
                            m_Percentages.SetText(
                                $"<line-height=1%><align=\"left\">{l_LeftPrefix}{Mathf.RoundToInt(m_BluePctTarget * 100f)}%\n <line-height=100%><align=\"right\">{l_RightPrefix}{Mathf.RoundToInt(m_PinkPctTarget * 100f)}%");
                            l_Points =
                                $"<line-height=1%><align=\"left\">{l_LeftPrefix}⭕ {p_Prediction.outcomes[0].channel_points}\n<line-height=100%><align=\"right\">{l_RightPrefix}{p_Prediction.outcomes[1].channel_points} ⭕";
                            l_Ratios =
                                $"<line-height=1%><align=\"left\">{l_LeftPrefix}🏆 {l_BlueRatio}\n<line-height=100%><align=\"right\">{l_RightPrefix}{l_PinkRatio} 🏆";
                            l_Votees =
                                $"<line-height=1%><align=\"left\">{l_LeftPrefix}👥 {p_Prediction.outcomes[0].users}\n<line-height=100%><align=\"right\">{l_RightPrefix}{p_Prediction.outcomes[1].users} 👥";
                        }

                        m_Points.SetText(l_Points);
                        m_Ratios.SetText(l_Ratios);
                        m_Votees.SetText(l_Votees);

                        m_LockButtonFrame.SetActive(p_Prediction.status == EHelix_PredictionStatus.ACTIVE);

                        m_PickButtonFrame.SetActive(p_Prediction.status == EHelix_PredictionStatus.LOCKED
                                                 || p_Prediction.status == EHelix_PredictionStatus.RESOLVED);

                        m_CancelButton.SetInteractable(p_Prediction.status != EHelix_PredictionStatus.RESOLVED);

                        m_WindowStart = Time.realtimeSinceStartup -
                                        Mathf.Abs((float)(DateTime.UtcNow - p_Prediction.created_at).TotalSeconds);
                        m_WindowEnd = m_WindowStart + p_Prediction.prediction_window;

                        if (p_Prediction.status == EHelix_PredictionStatus.ACTIVE)
                        {
                            m_PickButtonBlue.SetInteractable(false);
                            m_PickButtonPink.SetInteractable(false);

                            m_LockButton.SetInteractable(true);
                        }
                        else if (p_Prediction.status == EHelix_PredictionStatus.LOCKED)
                        {
                            m_PickButtonBlue.SetInteractable(true);
                            m_PickButtonPink.SetInteractable(true);

                            m_LockButton.SetInteractable(false);

                            m_TimeProgressBar.SetBackgroundFillAmount(0.0f);
                        }
                        else if (p_Prediction.status == EHelix_PredictionStatus.RESOLVED)
                        {
                            m_PickButtonBlue.SetInteractable(false);
                            m_PickButtonPink.SetInteractable(false);

                            m_LockButton.SetInteractable(false);

                            m_WindowStart = Time.realtimeSinceStartup;
                            m_WindowEnd   = Time.realtimeSinceStartup + 60f;
                        }
                        else
                        {
                            m_PickButtonBlue.SetInteractable(false);
                            m_PickButtonPink.SetInteractable(false);

                            m_LockButton.SetInteractable(false);
                        }

                        m_LastPrediction = p_Prediction;
                    });
                }
            }
            else
            {
                MTMainThreadInvoker.Enqueue(() =>
                {
                    if (CurrentScreen?.gameObject?.activeSelf ?? false)
                        CurrentScreen?.gameObject?.SetActive(false);

                    m_LastPrediction = p_Prediction;
                    m_WindowEnd      = Time.realtimeSinceStartup;
                });
            }
        }
    }
}
