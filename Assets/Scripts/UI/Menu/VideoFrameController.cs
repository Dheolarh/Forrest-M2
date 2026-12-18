using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Forest.UI.Menu
{
    [DisallowMultipleComponent]
    public sealed class VideoFrameController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject videoFrameRoot;
        [SerializeField] private Button openVideoButton;
        [SerializeField] private Button closeVideoButton;
        [SerializeField] private VideoPlayer videoPlayer;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private float animDuration = 0.2f;

        [Header("Attention Pulse")]
        [SerializeField] private float pulseScale = 1.12f;
        [SerializeField] private float pulseDuration = 0.55f;

        private Sequence _animSequence;
        private Tween _attentionTween;
        private Vector3 _buttonRestScale = Vector3.one;
        private bool _hasBeenClicked;
        private bool _isOpen;

        private void Awake()
        {
            if (videoPlayer != null)
            {
                videoPlayer.playOnAwake = false;
                videoPlayer.waitForFirstFrame = true;
                videoPlayer.skipOnDrop = false;
                videoPlayer.timeUpdateMode = VideoTimeUpdateMode.DSPTime;
                videoPlayer.Stop();
            }

            if (openVideoButton != null)
            {
                openVideoButton.onClick.AddListener(ToggleVideoFrame);
            }

            if (closeVideoButton != null)
            {
                closeVideoButton.onClick.AddListener(CloseVideoFrame);
            }

            if (videoFrameRoot != null)
            {
                videoFrameRoot.SetActive(false);
            }
        }

        private void Start()
        {
            if (videoPlayer != null && !videoPlayer.isPrepared)
            {
                videoPlayer.Prepare();
            }

            StartAttentionPulse();
        }

        private void OnDestroy()
        {
            _animSequence?.Kill();
            _attentionTween?.Kill();
            if (videoPlayer != null)
            {
                videoPlayer.prepareCompleted -= HandleVideoPrepared;
                videoPlayer.Stop();
            }
            if (openVideoButton != null) openVideoButton.onClick.RemoveListener(ToggleVideoFrame);
            if (closeVideoButton != null) closeVideoButton.onClick.RemoveListener(CloseVideoFrame);
        }

        public void ToggleVideoFrame()
        {
            StopAttentionPulse();
            if (_isOpen) CloseVideoFrame();
            else OpenVideoFrame();
        }

        public void OpenVideoFrame()
        {
            StopAttentionPulse();
            if (videoFrameRoot == null) return;

            _isOpen = true;
            videoFrameRoot.SetActive(true);

            if (canvasGroup == null && !videoFrameRoot.TryGetComponent(out canvasGroup))
            {
                canvasGroup = videoFrameRoot.AddComponent<CanvasGroup>();
            }

            _animSequence?.Kill();
            canvasGroup.alpha = 0f;
            videoFrameRoot.transform.localScale = Vector3.one * 0.92f;

            _animSequence = DOTween.Sequence().SetUpdate(true);
            _animSequence.Join(canvasGroup.DOFade(1f, animDuration).SetEase(Ease.OutCubic));
            _animSequence.Join(videoFrameRoot.transform.DOScale(Vector3.one, animDuration).SetEase(Ease.OutBack));

            StartVideoFromBeginning();
        }

        public void CloseVideoFrame()
        {
            if (videoFrameRoot == null || !_isOpen) return;

            _isOpen = false;
            StopVideo();

            _animSequence?.Kill();
            if (canvasGroup == null) videoFrameRoot.TryGetComponent(out canvasGroup);

            _animSequence = DOTween.Sequence().SetUpdate(true);
            if (canvasGroup != null)
            {
                _animSequence.Join(canvasGroup.DOFade(0f, animDuration * 0.75f).SetEase(Ease.InQuad));
            }
            _animSequence.Join(videoFrameRoot.transform.DOScale(Vector3.one * 0.92f, animDuration * 0.75f).SetEase(Ease.InBack));
            _animSequence.OnComplete(() =>
            {
                if (videoFrameRoot != null) videoFrameRoot.SetActive(false);
                videoFrameRoot.transform.localScale = Vector3.one;
                if (canvasGroup != null) canvasGroup.alpha = 1f;
            });
        }

        private void StartVideoFromBeginning()
        {
            if (videoPlayer == null) return;

            videoPlayer.prepareCompleted -= HandleVideoPrepared;
            if (videoPlayer.isPrepared)
            {
                videoPlayer.time = 0d;
                videoPlayer.frame = 0;
                videoPlayer.Play();
                return;
            }

            videoPlayer.Stop();
            videoPlayer.time = 0d;
            videoPlayer.frame = 0;
            videoPlayer.prepareCompleted += HandleVideoPrepared;
            videoPlayer.Prepare();
        }

        private void HandleVideoPrepared(VideoPlayer source)
        {
            source.prepareCompleted -= HandleVideoPrepared;
            if (_isOpen)
            {
                source.Play();
            }
        }

        private void StartAttentionPulse()
        {
            if (_hasBeenClicked || openVideoButton == null) return;

            _buttonRestScale = openVideoButton.transform.localScale;
            _attentionTween?.Kill();
            _attentionTween = openVideoButton.transform
                .DOScale(_buttonRestScale * pulseScale, pulseDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }

        private void StopAttentionPulse()
        {
            if (_hasBeenClicked) return;
            _hasBeenClicked = true;

            _attentionTween?.Kill();
            _attentionTween = null;

            if (openVideoButton != null)
            {
                openVideoButton.transform.localScale = _buttonRestScale;
            }
        }

        private void StopVideo()
        {
            if (videoPlayer == null) return;
            videoPlayer.prepareCompleted -= HandleVideoPrepared;
            videoPlayer.Stop();
            videoPlayer.time = 0d;
        }
    }
}
