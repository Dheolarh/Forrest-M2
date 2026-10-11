using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace Forest.UI.Game
{
    public enum OverlayTab
    {
        None,
        TilesSwap,
        TradeChat,
        Pause
    }

    /// <summary>
    /// Coordinates Overlay1 (Swap, Trade Chat, Pause) in Game.unity:
    /// - Always activates Action and Content sections when opened.
    /// - Switches mutually exclusive Content subsections (Tiles Swap, Trade Chat, Pause).
    /// - Contextually activates Tiles Blocks (for Swap/Chat) or Picture Cards Blocks (for Pause).
    /// - Performs snappy bouncy pop-up and pop-down animations with DOTween.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InGameOverlayController : MonoBehaviour
    {
        [Header("Overlay Root & PopUp")]
        [SerializeField] private CanvasGroup overlayCanvasGroup;
        [SerializeField] private RectTransform popupTransform;

        [Header("Core Sections (Always Active On Open)")]
        [Tooltip("Action section inside PopUp header.")]
        [SerializeField] private GameObject actionSection;
        [Tooltip("Content section container holding subsections.")]
        [SerializeField] private GameObject contentSection;

        [Header("Content Subsections (Mutually Exclusive)")]
        [SerializeField] private GameObject tilesSwapContent;
        [SerializeField] private GameObject tradeChatContent;
        [SerializeField] private GameObject pauseContent;

        [Header("Contextual PopUp Blocks")]
        [Tooltip("Active only when Tiles Swap or Trade Chat is open.")]
        [SerializeField] private GameObject tilesBlocksSection;
        [Tooltip("Active only when Pause is open.")]
        [SerializeField] private GameObject pictureCardsBlocksSection;

        [Header("HUD Trigger Buttons (GameCanvas)")]
        [SerializeField] private Button hudSwapButton;
        [SerializeField] private Button hudChatButton;
        [SerializeField] private Button hudPauseButton;

        [Header("Close Button")]
        [Tooltip("Button to close the overlay (e.g. red X in Action header).")]
        [SerializeField] private Button closeButton;

        [Header("Animation Tuning")]
        [SerializeField] private float popDuration = 0.35f;
        [SerializeField] private float bounceOvershoot = 1.15f;

        private OverlayTab currentTab = OverlayTab.None;
        private Tween currentAnimation;

        private void Awake()
        {
            // Initial state: hide overlay on start
            if (overlayCanvasGroup != null)
            {
                overlayCanvasGroup.alpha = 0f;
                overlayCanvasGroup.blocksRaycasts = false;
                overlayCanvasGroup.interactable = false;
                overlayCanvasGroup.gameObject.SetActive(false);
            }

            if (popupTransform != null)
            {
                popupTransform.localScale = Vector3.one * 0.8f;
            }

            // Hook HUD trigger buttons
            if (hudSwapButton != null)
            {
                hudSwapButton.onClick.AddListener(OpenSwapTab);
            }

            if (hudChatButton != null)
            {
                hudChatButton.onClick.AddListener(OpenChatTab);
            }

            if (hudPauseButton != null)
            {
                hudPauseButton.onClick.AddListener(OpenPauseTab);
            }

            // Hook close button
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(CloseOverlay);
            }
        }

        private void OnDestroy()
        {
            if (hudSwapButton != null) hudSwapButton.onClick.RemoveListener(OpenSwapTab);
            if (hudChatButton != null) hudChatButton.onClick.RemoveListener(OpenChatTab);
            if (hudPauseButton != null) hudPauseButton.onClick.RemoveListener(OpenPauseTab);
            if (closeButton != null) closeButton.onClick.RemoveListener(CloseOverlay);

            currentAnimation?.Kill();
            DOTween.Kill(this);
            if (popupTransform != null) DOTween.Kill(popupTransform);
            if (overlayCanvasGroup != null) DOTween.Kill(overlayCanvasGroup);
        }

        #region Public Trigger Methods

        public void OpenSwapTab()
        {
            OpenOverlay(OverlayTab.TilesSwap);
        }

        public void OpenChatTab()
        {
            OpenOverlay(OverlayTab.TradeChat);
        }

        public void OpenPauseTab()
        {
            OpenOverlay(OverlayTab.Pause);
        }

        #endregion

        #region Open & Close Logic

        public void OpenOverlay(OverlayTab tab)
        {
            currentTab = tab;

            if (overlayCanvasGroup == null || popupTransform == null)
            {
                Debug.LogWarning("[InGameOverlayController] Missing overlayCanvasGroup or popupTransform reference.");
                return;
            }

            // 1. Activate Root GameObject
            overlayCanvasGroup.gameObject.SetActive(true);

            // 2. Action and Content sections are ALWAYS active
            if (actionSection != null) actionSection.SetActive(true);
            if (contentSection != null) contentSection.SetActive(true);

            // 3. Set mutually exclusive Content subsections
            if (tilesSwapContent != null)
            {
                tilesSwapContent.SetActive(tab == OverlayTab.TilesSwap);
            }

            if (tradeChatContent != null)
            {
                tradeChatContent.SetActive(tab == OverlayTab.TradeChat);
            }

            if (pauseContent != null)
            {
                pauseContent.SetActive(tab == OverlayTab.Pause);
            }

            // 4. Set contextual blocks
            // Tiles Blocks: active if Swap or Chat
            if (tilesBlocksSection != null)
            {
                tilesBlocksSection.SetActive(tab == OverlayTab.TilesSwap || tab == OverlayTab.TradeChat);
            }

            // Picture Cards Blocks: active if Pause
            if (pictureCardsBlocksSection != null)
            {
                pictureCardsBlocksSection.SetActive(tab == OverlayTab.Pause);
            }

            // 5. Play Bouncy Pop-Up Animation
            currentAnimation?.Kill();
            popupTransform.DOKill();
            overlayCanvasGroup.DOKill();

            overlayCanvasGroup.blocksRaycasts = true;
            overlayCanvasGroup.interactable = true;

            popupTransform.localScale = Vector3.one * 0.8f;
            overlayCanvasGroup.alpha = 0f;

            Sequence seq = DOTween.Sequence().SetTarget(this);
            seq.Join(popupTransform.DOScale(Vector3.one, popDuration).SetEase(Ease.OutBack, bounceOvershoot));
            seq.Join(overlayCanvasGroup.DOFade(1f, popDuration).SetEase(Ease.OutQuad));
            currentAnimation = seq;
        }

        public void CloseOverlay()
        {
            if (overlayCanvasGroup == null || popupTransform == null) return;

            currentTab = OverlayTab.None;
            overlayCanvasGroup.blocksRaycasts = false;
            overlayCanvasGroup.interactable = false;

            // Play Pop-Down Animation
            currentAnimation?.Kill();
            popupTransform.DOKill();
            overlayCanvasGroup.DOKill();

            float downDuration = popDuration * 0.8f;

            Sequence seq = DOTween.Sequence().SetTarget(this);
            seq.Join(popupTransform.DOScale(Vector3.one * 0.8f, downDuration).SetEase(Ease.InBack, 1.1f));
            seq.Join(overlayCanvasGroup.DOFade(0f, downDuration).SetEase(Ease.InQuad));
            seq.OnComplete(() =>
            {
                overlayCanvasGroup.gameObject.SetActive(false);
            });

            currentAnimation = seq;
        }

        #endregion
    }
}
