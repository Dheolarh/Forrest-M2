using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Forest.UI.Splash
{
    /// <summary>
    /// Lightweight, zero-allocation frame-by-frame sprite animator for uGUI Images.
    /// Replaces heavyweight Animator components for sequential sprite animations.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class UIFrameAnimation : MonoBehaviour
    {
        public enum PlayTrigger
        {
            WhenEnabled,
            WhenSceneStarts,
            Manual
        }

        [Header("Target & Frames")]
        [Tooltip("Target UI Image to update. If null, automatically uses Image on this GameObject.")]
        [SerializeField] private Image targetImage;

        [Tooltip("Ordered sequence of sprites to play.")]
        [SerializeField] private Sprite[] frames;

        [Header("Playback Settings")]
        [Tooltip("Playback speed in frames per second.")]
        [SerializeField] private float frameRate = 30f;

        [Tooltip("Delay in seconds before playback begins after activation or Play() call.")]
        [Min(0f)] [SerializeField] private float startDelay = 0f;

        [Tooltip("WhenEnabled: Plays when this element, panel, or Canvas is activated.\nWhenSceneStarts: Plays once when the scene loads.\nManual: Plays only when Play() is called.")]
        [SerializeField] private PlayTrigger playTrigger = PlayTrigger.WhenEnabled;

        [Tooltip("Whether the animation repeats indefinitely.")]
        [SerializeField] private bool loop = false;

        [Tooltip("Use unscaled time so animation still plays if Time.timeScale is 0.")]
        [SerializeField] private bool useUnscaledTime = true;

        [Tooltip("If true, the target Image is hidden (enabled = false) until playback starts (including during start delay).")]
        [SerializeField] private bool hideBeforePlay = true;

        [Tooltip("If true, the target Image is hidden (enabled = false) when playback finishes.")]
        [SerializeField] private bool hideOnComplete = false;

        [SerializeField, HideInInspector] private bool playOnAwake;

        public event Action OnAnimationComplete;

        private int currentFrameIndex = 0;
        private float frameDuration;
        private float frameTimer;
        private bool isPlaying;
        private Coroutine delayCoroutine;
        private bool wasCanvasActive;

        public bool IsPlaying => isPlaying;
        public bool IsWaitingDelay => delayCoroutine != null;
        public int TotalFrames => frames != null ? frames.Length : 0;
        public int CurrentFrame => currentFrameIndex;
        public float StartDelay => startDelay;

        private void Awake()
        {
            if (targetImage == null)
            {
                targetImage = GetComponent<Image>();
            }

            RecalculateFrameDuration();

            if (playOnAwake)
            {
                playTrigger = PlayTrigger.WhenSceneStarts;
                playOnAwake = false;
            }

            if (hideBeforePlay && targetImage != null)
            {
                targetImage.enabled = false;
            }
        }

        private void Start()
        {
            if (playTrigger == PlayTrigger.WhenSceneStarts)
            {
                Play();
            }
        }

        private void OnEnable()
        {
            wasCanvasActive = IsParentCanvasActiveAndEnabled();
            if (playTrigger == PlayTrigger.WhenEnabled)
            {
                Play();
            }
        }

        private void OnDisable()
        {
            wasCanvasActive = false;
            Stop();
        }

        private void OnCanvasHierarchyChanged()
        {
            if (playTrigger != PlayTrigger.WhenEnabled || !isActiveAndEnabled)
            {
                return;
            }

            bool isCanvasActive = IsParentCanvasActiveAndEnabled();
            if (isCanvasActive && !wasCanvasActive)
            {
                wasCanvasActive = true;
                if (!isPlaying && delayCoroutine == null)
                {
                    Play();
                }
            }
            else if (!isCanvasActive)
            {
                wasCanvasActive = false;
            }
        }

        private bool IsParentCanvasActiveAndEnabled()
        {
            Canvas c = GetComponentInParent<Canvas>(true);
            return c != null && c.isActiveAndEnabled;
        }

        private void Update()
        {
            if (!isPlaying || frames == null || frames.Length == 0 || targetImage == null)
            {
                return;
            }

            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            frameTimer += dt;

            if (frameTimer >= frameDuration)
            {
                // Advance frames (handling hitch compensation)
                int framesToAdvance = Mathf.FloorToInt(frameTimer / frameDuration);
                frameTimer %= frameDuration;

                currentFrameIndex += framesToAdvance;

                if (currentFrameIndex >= frames.Length)
                {
                    if (loop)
                    {
                        currentFrameIndex %= frames.Length;
                        targetImage.sprite = frames[currentFrameIndex];
                    }
                    else
                    {
                        currentFrameIndex = frames.Length - 1;
                        targetImage.sprite = frames[currentFrameIndex];
                        isPlaying = false;

                        if (hideOnComplete)
                        {
                            targetImage.enabled = false;
                        }

                        OnAnimationComplete?.Invoke();
                        return;
                    }
                }
                else
                {
                    targetImage.sprite = frames[currentFrameIndex];
                }
            }
        }

        /// <summary>
        /// Starts playback, waiting for startDelay if configured.
        /// </summary>
        public void Play()
        {
            if (frames == null || frames.Length == 0)
            {
                return;
            }

            if (delayCoroutine != null)
            {
                StopCoroutine(delayCoroutine);
                delayCoroutine = null;
            }

            if (startDelay > 0f && isActiveAndEnabled)
            {
                delayCoroutine = StartCoroutine(PlayRoutineWithDelay(startDelay));
            }
            else
            {
                StartPlayback();
            }
        }

        /// <summary>
        /// Starts playback immediately, bypassing any startDelay.
        /// </summary>
        public void PlayImmediately()
        {
            if (delayCoroutine != null)
            {
                StopCoroutine(delayCoroutine);
                delayCoroutine = null;
            }

            StartPlayback();
        }

        private IEnumerator PlayRoutineWithDelay(float delay)
        {
            if (hideBeforePlay && targetImage != null)
            {
                targetImage.enabled = false;
            }

            if (useUnscaledTime)
            {
                yield return new WaitForSecondsRealtime(delay);
            }
            else
            {
                yield return new WaitForSeconds(delay);
            }

            delayCoroutine = null;
            StartPlayback();
        }

        private void StartPlayback()
        {
            RecalculateFrameDuration();

            if (targetImage != null)
            {
                targetImage.enabled = true;
                targetImage.sprite = frames[currentFrameIndex];
            }

            isPlaying = true;
        }

        /// <summary>
        /// Resets to the first frame and begins playback.
        /// </summary>
        public void Restart()
        {
            if (delayCoroutine != null)
            {
                StopCoroutine(delayCoroutine);
                delayCoroutine = null;
            }

            currentFrameIndex = 0;
            frameTimer = 0f;
            Play();
        }

        /// <summary>
        /// Pauses playback at the current frame.
        /// </summary>
        public void Pause()
        {
            if (delayCoroutine != null)
            {
                StopCoroutine(delayCoroutine);
                delayCoroutine = null;
            }

            isPlaying = false;
        }

        /// <summary>
        /// Stops playback and resets to frame 0.
        /// </summary>
        public void Stop()
        {
            if (delayCoroutine != null)
            {
                StopCoroutine(delayCoroutine);
                delayCoroutine = null;
            }

            isPlaying = false;
            currentFrameIndex = 0;
            frameTimer = 0f;

            if (hideBeforePlay && targetImage != null)
            {
                targetImage.enabled = false;
            }
        }

        /// <summary>
        /// Allows updating playback frame rate dynamically.
        /// </summary>
        public void SetFrameRate(float newFrameRate)
        {
            frameRate = Mathf.Max(1f, newFrameRate);
            RecalculateFrameDuration();
        }

        private void RecalculateFrameDuration()
        {
            frameDuration = 1f / Mathf.Max(1f, frameRate);
        }

        private void OnValidate()
        {
            RecalculateFrameDuration();
        }
    }
}
