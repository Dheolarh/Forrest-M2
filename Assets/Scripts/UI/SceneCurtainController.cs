using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Forest.UI
{
    [DisallowMultipleComponent]
    public sealed class SceneCurtainController : MonoBehaviour
    {
        public static SceneCurtainController Instance { get; private set; }

        [Header("Curtain Rects")]
        [SerializeField] private RectTransform leftCurtain;
        [SerializeField] private RectTransform rightCurtain;

        [Header("Closed Anchored X")]
        [SerializeField] private float leftClosedAnchoredX = 150f;
        [SerializeField] private float rightClosedAnchoredX = -150f;
        [SerializeField] private float openSlideDistance = 1200f;

        [Header("Animation")]
        [SerializeField] private float transitionDuration = 0.45f;
        [SerializeField] private Ease closeEase = Ease.InOutCubic;
        [SerializeField] private Ease openEase = Ease.OutCubic;
        [SerializeField] private bool startOpen = true;

        private Sequence _curtainSequence;
        private Coroutine _openDelayCoroutine;
        private bool _isTransitioning;
        private bool _openOnNextSceneLoaded;
        private CanvasGroup _raycastBlocker;

        public bool IsTransitioning => _isTransitioning;
        public event Action OnCurtainOpened;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            EnsurePersistentOverlayCanvas();
            ResolveCurtainRefs();

            if (startOpen)
            {
                SetOpenImmediate();
            }
            else
            {
                SetClosedImmediate();
            }
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            _curtainSequence?.Kill();
            if (Instance == this) Instance = null;
        }

        public void TransitionToScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || _isTransitioning) return;

            _isTransitioning = true;
            _openOnNextSceneLoaded = true;

            CloseCurtains(() =>
            {
                SceneManager.LoadSceneAsync(sceneName);
            });
        }

        public void CloseCurtains(Action onClosed = null)
        {
            ResolveCurtainRefs();
            SetBlocking(true);
            _curtainSequence?.Kill();

            _curtainSequence = DOTween.Sequence().SetUpdate(true);
            if (leftCurtain != null)
            {
                _curtainSequence.Join(leftCurtain.DOAnchorPosX(leftClosedAnchoredX, transitionDuration).SetEase(closeEase));
            }
            if (rightCurtain != null)
            {
                _curtainSequence.Append(rightCurtain.DOAnchorPosX(rightClosedAnchoredX, transitionDuration).SetEase(closeEase));
            }

            if (onClosed != null)
            {
                _curtainSequence.OnComplete(() => onClosed.Invoke());
            }
        }

        public void OpenCurtains(Action onOpened = null)
        {
            ResolveCurtainRefs();
            _curtainSequence?.Kill();

            _curtainSequence = DOTween.Sequence().SetUpdate(true);
            if (leftCurtain != null)
            {
                _curtainSequence.Join(leftCurtain.DOAnchorPosX(leftClosedAnchoredX - openSlideDistance, transitionDuration).SetEase(openEase));
            }
            if (rightCurtain != null)
            {
                _curtainSequence.Join(rightCurtain.DOAnchorPosX(rightClosedAnchoredX + openSlideDistance, transitionDuration).SetEase(openEase));
            }

            _curtainSequence.OnComplete(() =>
            {
                SetBlocking(false);
                _isTransitioning = false;
                OnCurtainOpened?.Invoke();
                onOpened?.Invoke();
            });
        }

        public void SetOpenImmediate()
        {
            ResolveCurtainRefs();
            if (leftCurtain != null)
            {
                Vector2 pos = leftCurtain.anchoredPosition;
                pos.x = leftClosedAnchoredX - openSlideDistance;
                leftCurtain.anchoredPosition = pos;
            }
            if (rightCurtain != null)
            {
                Vector2 pos = rightCurtain.anchoredPosition;
                pos.x = rightClosedAnchoredX + openSlideDistance;
                rightCurtain.anchoredPosition = pos;
            }
            SetBlocking(false);
        }

        public void SetClosedImmediate()
        {
            ResolveCurtainRefs();
            if (leftCurtain != null)
            {
                Vector2 pos = leftCurtain.anchoredPosition;
                pos.x = leftClosedAnchoredX;
                leftCurtain.anchoredPosition = pos;
            }
            if (rightCurtain != null)
            {
                Vector2 pos = rightCurtain.anchoredPosition;
                pos.x = rightClosedAnchoredX;
                rightCurtain.anchoredPosition = pos;
            }
            SetBlocking(true);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!_openOnNextSceneLoaded) return;
            _openOnNextSceneLoaded = false;
            if (_openDelayCoroutine != null) StopCoroutine(_openDelayCoroutine);
            _openDelayCoroutine = StartCoroutine(OpenNextFrameRoutine());
        }

        private IEnumerator OpenNextFrameRoutine()
        {
            // Skip the scene-load frame so unscaledDeltaTime spike doesn't fast-forward the tween.
            yield return null;
            yield return null;
            _openDelayCoroutine = null;
            OpenCurtains();
        }

        private void SetBlocking(bool block)
        {
            if (_raycastBlocker == null && !TryGetComponent(out _raycastBlocker))
            {
                _raycastBlocker = gameObject.AddComponent<CanvasGroup>();
            }
            _raycastBlocker.blocksRaycasts = block;
            _raycastBlocker.interactable = block;
        }

        private void ResolveCurtainRefs()
        {
            if (leftCurtain == null)
            {
                Transform t = transform.Find("left");
                if (t != null) leftCurtain = t as RectTransform;
            }
            if (rightCurtain == null)
            {
                Transform t = transform.Find("right");
                if (t != null) rightCurtain = t as RectTransform;
            }
        }

        private void EnsurePersistentOverlayCanvas()
        {
            if (transform.parent == null)
            {
                if (TryGetComponent<Canvas>(out Canvas existingCanvas))
                {
                    existingCanvas.sortingOrder = 999;
                }
                DontDestroyOnLoad(gameObject);
                return;
            }

            Canvas sourceCanvas = GetComponentInParent<Canvas>();
            CanvasScaler sourceScaler = sourceCanvas != null ? sourceCanvas.GetComponent<CanvasScaler>() : null;

            GameObject rootCanvasGo = new GameObject("PersistentCurtainCanvas");
            Canvas overlayCanvas = rootCanvasGo.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 999;

            CanvasScaler scaler = rootCanvasGo.AddComponent<CanvasScaler>();
            if (sourceScaler != null)
            {
                scaler.uiScaleMode = sourceScaler.uiScaleMode;
                scaler.referenceResolution = sourceScaler.referenceResolution;
                scaler.screenMatchMode = sourceScaler.screenMatchMode;
                scaler.matchWidthOrHeight = sourceScaler.matchWidthOrHeight;
            }
            else
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080f, 1920f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            rootCanvasGo.AddComponent<GraphicRaycaster>();
            transform.SetParent(rootCanvasGo.transform, false);
            DontDestroyOnLoad(rootCanvasGo);
        }
    }
}
