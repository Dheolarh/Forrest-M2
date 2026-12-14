using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Reusable animation component for Unity UI objects. Add it to a UI GameObject
/// with a RectTransform, choose an animation preset in the Inspector, then tune
/// its delay, duration, curve, and effect values.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public sealed class UIElementAnimator : MonoBehaviour
{
    public enum AnimationPreset
    {
        FadeIn,
        FadeOut,
        PopIn,
        PopOut,
        PopInAndOut,
        ZoomIn,
        ZoomOut,
        SlideIn,
        SlideOut,
        RotateIn,
        RotateOut,
        BounceIn,
        Shake,
        Pulse,
        Custom
    }

    public enum PlayTrigger
    {
        WhenSceneStarts,
        WhenEnabled,
        Manual
    }

    public enum RepeatMode
    {
        Once,
        Loop,
        PingPong
    }

    [Header("Animation")]
    [SerializeField] private AnimationPreset animationType = AnimationPreset.FadeIn;
    [Tooltip("WhenEnabled: Plays when this element, panel, or Canvas is activated (SetActive(true) or Canvas enabled).\nWhenSceneStarts: Plays once when the scene loads.\nManual: Plays only via script or UIAnimationActivator.")]
    [SerializeField] private PlayTrigger playTrigger = PlayTrigger.WhenEnabled;
    [Min(0f)] [SerializeField] private float startDelay;
    [Min(0.01f)] [SerializeField] private float duration = 0.4f;
    [SerializeField] private AnimationCurve speedCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private bool useUnscaledTime = true;

    [Header("Repeat")]
    [SerializeField] private RepeatMode repeatMode = RepeatMode.Once;
    [Min(0f)] [SerializeField] private float repeatDelay;
    [Min(1)] [SerializeField] private int loopCount = 2;

    [Header("Fade")]
    [Range(0f, 1f)] [SerializeField] private float fadeFrom = 0f;
    [Range(0f, 1f)] [SerializeField] private float fadeTo = 1f;
    [SerializeField] private bool addCanvasGroupIfMissing = true;

    [Header("Scale")]
    [SerializeField] private Vector3 scaleFrom = new Vector3(0.7f, 0.7f, 1f);
    [SerializeField] private Vector3 scaleTo = Vector3.one;
    [Tooltip("Multiplier relative to the scale when Play() starts. For example, 1.2 grows that axis to 120% of its starting scale.")]
    [SerializeField] private Vector3 popPeakScaleMultiplier = new Vector3(1.2f, 1.2f, 1f);
    [Tooltip("Starting scale multiplier for Zoom In. The animation ends at the scale captured when Play() starts.")]
    [SerializeField] private Vector3 zoomInStartScaleMultiplier = new Vector3(0.2f, 0.2f, 1f);
    [Tooltip("Ending scale multiplier for Zoom Out. The animation starts at the scale captured when Play() starts.")]
    [SerializeField] private Vector3 zoomOutEndScaleMultiplier = new Vector3(0.2f, 0.2f, 1f);
    [Range(0f, 1f)] [SerializeField] private float pulseAmount = 0.08f;

    [Header("Movement")]
    [SerializeField] private Vector2 slideOffset = new Vector2(0f, -100f);
    [Min(0f)] [SerializeField] private float shakeDistance = 18f;
    [Min(1)] [SerializeField] private int shakeVibrato = 12;

    [Header("Rotation")]
    [SerializeField] private float rotationFrom = -15f;
    [SerializeField] private float rotationTo;

    [Header("Custom preset")]
    [SerializeField] private bool animateAlpha = true;
    [SerializeField] private bool animateScale = true;
    [SerializeField] private bool animatePosition;
    [SerializeField] private bool animateRotation;

    [Header("Events")]
    [SerializeField] private UnityEvent onAnimationComplete;

    [SerializeField, HideInInspector] private Vector2 restingPosition;
    [SerializeField, HideInInspector] private Vector3 restingScale = Vector3.one;
    [SerializeField, HideInInspector] private Quaternion restingRotation = Quaternion.identity;
    [SerializeField, HideInInspector] private float restingAlpha = 1f;
    [SerializeField, HideInInspector] private bool restingStateCaptured;

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Coroutine animationCoroutine;
    private bool wasCanvasActive;

    public AnimationPreset CurrentAnimation => animationType;
    public PlayTrigger Trigger => playTrigger;
    public bool IsPlaying => animationCoroutine != null;
    public Vector2 RestingPosition => restingPosition;
    public Vector3 RestingScale => restingScale;
    public float RestingAlpha => restingAlpha;
    public bool HasCapturedRestingState => restingStateCaptured;

    private void Awake()
    {
        CacheComponents();
        if (!restingStateCaptured || restingScale == Vector3.zero)
            CaptureRestingState();
    }

#if UNITY_EDITOR
    private void Reset()
    {
        CacheComponents();
        CaptureRestingState();
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
            return;

        CacheComponents();
        if (!restingStateCaptured || restingScale == Vector3.zero)
            CaptureRestingState();
    }
#endif

    private void Start()
    {
        if (playTrigger == PlayTrigger.WhenSceneStarts)
            Play();
    }

    private void OnEnable()
    {
        wasCanvasActive = IsParentCanvasActiveAndEnabled();
        if (playTrigger == PlayTrigger.WhenEnabled)
            Play();
    }

    private void OnDisable()
    {
        wasCanvasActive = false;
        StopAnimation(true);
    }

    private void OnCanvasHierarchyChanged()
    {
        if (playTrigger != PlayTrigger.WhenEnabled || !isActiveAndEnabled)
            return;

        bool isCanvasActive = IsParentCanvasActiveAndEnabled();
        if (isCanvasActive && !wasCanvasActive)
        {
            wasCanvasActive = true;
            if (!IsPlaying)
                Play();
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

    private void CacheComponents()
    {
        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null && addCanvasGroupIfMissing)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    private void CaptureRestingState()
    {
        CacheComponents();
        if (rectTransform == null)
            return;

        restingPosition = rectTransform.anchoredPosition;
        Vector3 currentScale = rectTransform.localScale;
        restingScale = currentScale == Vector3.zero ? Vector3.one : currentScale;
        restingRotation = rectTransform.localRotation;
        restingAlpha = canvasGroup != null ? canvasGroup.alpha : 1f;
        restingStateCaptured = true;
    }

    /// <summary>Play the selected animation. Can be called by a Button or another script.</summary>
    public void Play()
    {
        if (!isActiveAndEnabled)
            return;

        CacheComponents();
        if (!restingStateCaptured || restingScale == Vector3.zero)
            CaptureRestingState();

        if (animationCoroutine != null)
            StopCoroutine(animationCoroutine);

        animationCoroutine = StartCoroutine(PlayRoutine());
    }

    /// <summary>Stop the animation and optionally restore the object's resting transform/alpha.</summary>
    public void StopAnimation(bool restoreRestingState = true)
    {
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
            animationCoroutine = null;
        }

        if (restoreRestingState && restingStateCaptured)
            ApplyRestingState();
    }

    /// <summary>Recapture the current transform as the animation's resting state.</summary>
    [ContextMenu("Capture Current State as Resting State")]
    public void CaptureCurrentState()
    {
        CaptureRestingState();
#if UNITY_EDITOR
        if (!Application.isPlaying)
            UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    /// <summary>Restore the RectTransform and CanvasGroup to their recorded resting state.</summary>
    [ContextMenu("Restore Resting State")]
    public void RestoreRestingState()
    {
        CacheComponents();
        if (restingStateCaptured)
            ApplyRestingState();
    }

    private bool ShouldApplyStartPoseDuringDelay
    {
        get
        {
            switch (animationType)
            {
                case AnimationPreset.FadeIn:
                case AnimationPreset.PopIn:
                case AnimationPreset.BounceIn:
                case AnimationPreset.ZoomIn:
                case AnimationPreset.SlideIn:
                case AnimationPreset.RotateIn:
                    return true;
                default:
                    return false;
            }
        }
    }

    private IEnumerator PlayRoutine()
    {
        if (startDelay > 0f)
        {
            if (ShouldApplyStartPoseDuringDelay)
                ApplyPreset(0f, 0f);

            yield return Wait(startDelay);
        }
        else
        {
            ApplyPreset(0f, 0f);
        }

        int passes = repeatMode == RepeatMode.Once ? 1 : Mathf.Max(1, loopCount);
        for (int pass = 0; pass < passes; pass++)
        {
            bool reverse = repeatMode == RepeatMode.PingPong && pass % 2 == 1;
            yield return AnimatePass(reverse);

            if (pass < passes - 1 && repeatDelay > 0f)
                yield return Wait(repeatDelay);
        }

        animationCoroutine = null;
        onAnimationComplete?.Invoke();
    }

    private IEnumerator AnimatePass(bool reverse)
    {
        float elapsed = 0f;
        float safeDuration = Mathf.Max(0.01f, duration);

        while (elapsed < safeDuration)
        {
            elapsed += DeltaTime;
            float progress = Mathf.Clamp01(elapsed / safeDuration);
            if (reverse)
                progress = 1f - progress;

            float curvedProgress = EvaluateSpeedCurve(progress);

            ApplyPreset(curvedProgress, progress);
            yield return null;
        }

        ApplyPreset(reverse ? 0f : 1f, reverse ? 0f : 1f);
    }

    private float DeltaTime => useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

    private float EvaluateSpeedCurve(float progress)
    {
        return speedCurve != null ? speedCurve.Evaluate(progress) : progress;
    }

    private object Wait(float seconds)
    {
        return useUnscaledTime
            ? (object)new WaitForSecondsRealtime(seconds)
            : new WaitForSeconds(seconds);
    }

    private void ApplyPreset(float t, float linearT)
    {
        switch (animationType)
        {
            case AnimationPreset.FadeIn:
                SetAlpha(Mathf.Lerp(fadeFrom, fadeTo, t));
                break;

            case AnimationPreset.FadeOut:
                SetAlpha(Mathf.Lerp(fadeTo, fadeFrom, t));
                break;

            case AnimationPreset.PopIn:
                SetAlpha(Mathf.Lerp(fadeFrom, fadeTo, t));
                rectTransform.localScale = Vector3.Lerp(Vector3.Scale(restingScale, scaleFrom), restingScale, t);
                break;

            case AnimationPreset.PopOut:
                SetAlpha(Mathf.Lerp(fadeTo, fadeFrom, t));
                rectTransform.localScale = Vector3.Lerp(restingScale, Vector3.Scale(restingScale, scaleFrom), t);
                break;

            case AnimationPreset.PopInAndOut:
                float popProgress = linearT <= 0.5f
                    ? EvaluateSpeedCurve(linearT * 2f)
                    : 1f - EvaluateSpeedCurve((linearT - 0.5f) * 2f);
                rectTransform.localScale = Vector3.Lerp(
                    restingScale,
                    Vector3.Scale(restingScale, popPeakScaleMultiplier),
                    Mathf.Clamp01(popProgress));
                break;

            case AnimationPreset.ZoomIn:
                rectTransform.localScale = Vector3.Lerp(
                    Vector3.Scale(restingScale, zoomInStartScaleMultiplier),
                    restingScale,
                    t);
                break;

            case AnimationPreset.ZoomOut:
                rectTransform.localScale = Vector3.Lerp(
                    restingScale,
                    Vector3.Scale(restingScale, zoomOutEndScaleMultiplier),
                    t);
                break;

            case AnimationPreset.SlideIn:
                rectTransform.anchoredPosition = Vector2.Lerp(restingPosition + slideOffset, restingPosition, t);
                break;

            case AnimationPreset.SlideOut:
                rectTransform.anchoredPosition = Vector2.Lerp(restingPosition, restingPosition + slideOffset, t);
                break;

            case AnimationPreset.RotateIn:
                SetRotation(Mathf.LerpAngle(rotationFrom, rotationTo, t));
                break;

            case AnimationPreset.RotateOut:
                SetRotation(Mathf.LerpAngle(rotationTo, rotationFrom, t));
                break;

            case AnimationPreset.BounceIn:
                SetAlpha(Mathf.Lerp(fadeFrom, fadeTo, t));
                float bounce = Mathf.Sin(linearT * Mathf.PI) * (1f - linearT) * 0.35f;
                rectTransform.localScale = restingScale * (Mathf.Lerp(0.65f, 1f, t) + bounce);
                break;

            case AnimationPreset.Shake:
                float decay = 1f - linearT;
                float shake = Mathf.Sin(linearT * shakeVibrato * Mathf.PI * 2f) * shakeDistance * decay;
                rectTransform.anchoredPosition = restingPosition + new Vector2(shake, 0f);
                break;

            case AnimationPreset.Pulse:
                float pulse = Mathf.Sin(linearT * Mathf.PI);
                rectTransform.localScale = restingScale * (1f + pulseAmount * pulse);
                break;

            case AnimationPreset.Custom:
                ApplyCustom(t);
                break;
        }
    }

    private void ApplyCustom(float t)
    {
        if (animateAlpha)
            SetAlpha(Mathf.Lerp(fadeFrom, fadeTo, t));

        if (animateScale)
            rectTransform.localScale = Vector3.Lerp(Vector3.Scale(restingScale, scaleFrom), Vector3.Scale(restingScale, scaleTo), t);

        if (animatePosition)
            rectTransform.anchoredPosition = Vector2.Lerp(restingPosition, restingPosition + slideOffset, t);

        if (animateRotation)
            SetRotation(Mathf.LerpAngle(rotationFrom, rotationTo, t));
    }

    private void SetAlpha(float alpha)
    {
        if (canvasGroup != null)
            canvasGroup.alpha = alpha;
    }

    private void SetRotation(float zDegrees)
    {
        rectTransform.localRotation = restingRotation * Quaternion.Euler(0f, 0f, zDegrees);
    }

    private void ApplyRestingState()
    {
        CacheComponents();
        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = restingPosition;
            rectTransform.localScale = restingScale == Vector3.zero ? Vector3.one : restingScale;
            rectTransform.localRotation = restingRotation;
        }
        SetAlpha(restingAlpha);
    }
}
