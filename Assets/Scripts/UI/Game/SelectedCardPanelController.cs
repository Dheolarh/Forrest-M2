using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using Forest.GameSystem.Cards;

namespace Forest.UI.Game
{
    [DisallowMultipleComponent]
    public sealed class SelectedCardPanelController : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform cardTransform;
        [SerializeField] private Image cardImage;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button backdropButton;
        [SerializeField] private float animDuration = 0.2f;

        private bool listenersBound;
        private Tween fadeTween;
        private Tween scaleTween;

        private void Awake()
        {
            EnsureListeners();
        }

        private void OnDestroy()
        {
            KillTweens();
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Hide);
            }

            if (backdropButton != null)
            {
                backdropButton.onClick.RemoveListener(Hide);
            }
        }

        public void Show(PictureCardDefinition card)
        {
            if (card == null)
            {
                return;
            }

            GameObject root = panelRoot != null ? panelRoot : gameObject;
            root.SetActive(true);
            EnsureListeners();

            if (cardImage != null)
            {
                cardImage.sprite = card.sprite;
            }

            KillTweens();

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
                fadeTween = canvasGroup.DOFade(1f, animDuration).SetEase(Ease.OutCubic).SetUpdate(true);
            }

            if (cardTransform != null)
            {
                cardTransform.localScale = Vector3.one * 0.85f;
                scaleTween = cardTransform.DOScale(Vector3.one, animDuration).SetEase(Ease.OutBack).SetUpdate(true);
            }
        }

        public void Hide()
        {
            KillTweens();
            GameObject root = panelRoot != null ? panelRoot : gameObject;

            if (canvasGroup != null)
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
                fadeTween = canvasGroup.DOFade(0f, animDuration * 0.75f)
                    .SetEase(Ease.InCubic)
                    .SetUpdate(true)
                    .OnComplete(() => root.SetActive(false));
            }
            else
            {
                root.SetActive(false);
            }

            if (cardTransform != null)
            {
                scaleTween = cardTransform.DOScale(Vector3.one * 0.85f, animDuration * 0.75f)
                    .SetEase(Ease.InCubic)
                    .SetUpdate(true);
            }
        }

        private void EnsureListeners()
        {
            if (listenersBound)
            {
                return;
            }

            listenersBound = true;
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Hide);
            }

            if (backdropButton != null)
            {
                backdropButton.onClick.AddListener(Hide);
            }
        }

        private void KillTweens()
        {
            fadeTween?.Kill();
            fadeTween = null;
            scaleTween?.Kill();
            scaleTween = null;
        }
    }
}
