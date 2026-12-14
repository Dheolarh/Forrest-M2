using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Forest.UI.Game
{
    [DisallowMultipleComponent]
    public sealed class BoardNotifier : MonoBehaviour
    {
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private float showDuration = 0.2f;
        [SerializeField] private float holdDuration = 1.6f;
        [SerializeField] private float hideDuration = 0.25f;

        private Sequence _sequence;
        private Vector3 _restingScale = Vector3.one;

        private void Awake()
        {
            if (messageText == null)
            {
                messageText = GetComponentInChildren<TMP_Text>(true);
            }

            if (canvasGroup == null && !TryGetComponent(out canvasGroup))
            {
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            _restingScale = transform.localScale == Vector3.zero ? Vector3.one : transform.localScale;
            HideImmediate();
        }

        private void OnDestroy()
        {
            _sequence?.Kill();
            _sequence = null;
        }

        public void Show(string message)
        {
            if (string.IsNullOrEmpty(message)) return;

            if (messageText != null)
            {
                messageText.text = message;
            }

            _sequence?.Kill();
            gameObject.SetActive(true);
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            transform.localScale = _restingScale * 0.85f;

            _sequence = DOTween.Sequence()
                .SetUpdate(true)
                .Append(canvasGroup.DOFade(1f, showDuration).SetEase(Ease.OutCubic))
                .Join(transform.DOScale(_restingScale, showDuration).SetEase(Ease.OutBack))
                .AppendInterval(holdDuration)
                .Append(canvasGroup.DOFade(0f, hideDuration).SetEase(Ease.InCubic))
                .OnComplete(() => gameObject.SetActive(false));
        }

        public void HideImmediate()
        {
            _sequence?.Kill();
            _sequence = null;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
            }
            gameObject.SetActive(false);
        }
    }
}
