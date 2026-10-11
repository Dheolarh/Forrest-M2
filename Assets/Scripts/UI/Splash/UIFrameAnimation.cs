using System;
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
        [Header("Target & Frames")]
        [Tooltip("Target UI Image to update. If null, automatically uses Image on this GameObject.")]
        [SerializeField] private Image targetImage;

        [Tooltip("Ordered sequence of sprites to play.")]
        [SerializeField] private Sprite[] frames;

        [Header("Playback Settings")]
        [Tooltip("Playback speed in frames per second.")]
        [SerializeField] private float frameRate = 30f;

        [Tooltip("Whether the animation repeats indefinitely.")]
        [SerializeField] private bool loop = false;

        [Tooltip("Whether the animation begins automatically on Awake.")]
        [SerializeField] private bool playOnAwake = false;

        [Tooltip("If true, the target Image is hidden (enabled = false) until Play() is called.")]
        [SerializeField] private bool hideBeforePlay = true;

        [Tooltip("If true, the target Image is hidden (enabled = false) when playback finishes.")]
        [SerializeField] private bool hideOnComplete = false;

        public event Action OnAnimationComplete;

        private int currentFrameIndex = 0;
        private float frameDuration;
        private float frameTimer;
        private bool isPlaying;

        public bool IsPlaying => isPlaying;
        public int TotalFrames => frames != null ? frames.Length : 0;
        public int CurrentFrame => currentFrameIndex;

        private void Awake()
        {
            if (targetImage == null)
            {
                targetImage = GetComponent<Image>();
            }

            RecalculateFrameDuration();

            if (hideBeforePlay && !playOnAwake && targetImage != null)
            {
                targetImage.enabled = false;
            }

            if (playOnAwake)
            {
                Play();
            }
        }

        private void Update()
        {
            if (!isPlaying || frames == null || frames.Length == 0 || targetImage == null)
            {
                return;
            }

            frameTimer += Time.deltaTime;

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
        /// Starts playing the frame animation from the beginning or current frame.
        /// </summary>
        public void Play()
        {
            if (frames == null || frames.Length == 0)
            {
                return;
            }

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
            currentFrameIndex = 0;
            frameTimer = 0f;
            Play();
        }

        /// <summary>
        /// Pauses playback at the current frame.
        /// </summary>
        public void Pause()
        {
            isPlaying = false;
        }

        /// <summary>
        /// Stops playback and resets to frame 0.
        /// </summary>
        public void Stop()
        {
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
