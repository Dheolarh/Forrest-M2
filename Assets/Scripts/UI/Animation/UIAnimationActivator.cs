using System.Collections;
using UnityEngine;

/// <summary>
/// Place this component on an always-active object (such as a Canvas or UI
/// manager) to show an inactive UI object and start its manually triggered
/// UIElementAnimator components.
/// </summary>
[DisallowMultipleComponent]
public sealed class UIAnimationActivator : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private GameObject target;

    [Tooltip("Turn the target on before trying to play its animations.")]
    [SerializeField] private bool activateTargetBeforePlaying = true;

    [Tooltip("After activation, play every UIElementAnimator on the target (and its children) whose trigger is Manual.")]
    [SerializeField] private bool playManualAnimations = true;

    private Coroutine playRoutine;

    /// <summary>Activate the target if configured, then play its manual animations.</summary>
    public void Show()
    {
        if (target == null)
        {
            Debug.LogWarning($"{nameof(UIAnimationActivator)} on '{name}' has no target assigned.", this);
            return;
        }

        if (!target.activeInHierarchy && activateTargetBeforePlaying)
            target.SetActive(true);

        if (!target.activeInHierarchy)
        {
            Debug.LogWarning(
                $"Cannot animate '{target.name}' because it is inactive. Enable '{nameof(activateTargetBeforePlaying)}' or activate it from another active object.",
                this);
            return;
        }

        if (!playManualAnimations)
            return;

        if (playRoutine != null)
            StopCoroutine(playRoutine);

        playRoutine = StartCoroutine(PlayAfterActivation());
    }

    /// <summary>Deactivate the assigned UI object. Can be connected to a close button.</summary>
    public void Hide()
    {
        if (target == null)
            return;

        if (playRoutine != null)
        {
            StopCoroutine(playRoutine);
            playRoutine = null;
        }

        target.SetActive(false);
    }

    private IEnumerator PlayAfterActivation()
    {
        // Let Awake/OnEnable and one UI layout pass complete before capturing
        // the target's resting positions and starting manual animations.
        yield return null;
        Canvas.ForceUpdateCanvases();

        UIElementAnimator[] animators = target.GetComponentsInChildren<UIElementAnimator>(true);
        foreach (UIElementAnimator animator in animators)
        {
            if (animator != null && animator.isActiveAndEnabled && animator.Trigger == UIElementAnimator.PlayTrigger.Manual)
                animator.Play();
        }

        playRoutine = null;
    }
}
