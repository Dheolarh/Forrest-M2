using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DG.Tweening;
using MPUIKIT;
using Forest.GameSystem.Cards;

namespace Forest.UI.Game
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PictureCardSlotView : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        [SerializeField] private MPImage cardImage;
        [SerializeField] private Button button;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private float selectionAnimDuration = 0.2f;
        [SerializeField] private float switchAnimDuration = 0.25f;

        private int slotIndex;
        private PictureCardDefinition boundCard;
        private bool isFaceDown;
        private bool isUsedCard;
        private Vector3 restingScale = Vector3.one;
        private Transform originalParent;
        private int originalSiblingIndex;
        private RectTransform rectTransform;
        private Canvas rootCanvas;
        private Action<int> clickCallback;
        private Action<int, int> dropCallback;
        private Tween scaleTween;
        private Tween outlineTween;
        private Tween moveTween;

        public int SlotIndex => slotIndex;
        public PictureCardDefinition BoundCard => boundCard;

        private void Awake()
        {
            TryGetComponent(out rectTransform);
            if (cardImage == null) TryGetComponent(out cardImage);
            if (button == null) TryGetComponent(out button);
            if (canvasGroup == null) TryGetComponent(out canvasGroup);

            if (button != null)
            {
                button.onClick.AddListener(HandleClicked);
            }
        }

        private void OnDestroy()
        {
            KillTweens();
            if (button != null)
            {
                button.onClick.RemoveListener(HandleClicked);
            }
        }

        private void OnDisable()
        {
            KillTweens();
        }

        public void Bind(
            int index,
            PictureCardDefinition card,
            bool isSelected,
            float selectedScale,
            float outlineWidth,
            Color outlineColor,
            Action<int> onClicked,
            Action<int, int> onDroppedOnSlot = null,
            bool animate = false,
            Sprite cardBackSprite = null,
            bool isUsed = false)
        {
            bool wasFaceDown = isFaceDown;
            slotIndex = index;
            boundCard = card;
            isUsedCard = isUsed;
            isFaceDown = !isUsed && !isSelected;
            clickCallback = onClicked;
            dropCallback = onDroppedOnSlot;
            restingScale = (!isUsed && isSelected) ? Vector3.one * selectedScale : Vector3.one;
            float targetOutline = (!isUsed && isSelected) ? outlineWidth : 0f;

            if (button != null)
            {
                button.interactable = !isUsed;
            }

            Sprite targetSprite = isFaceDown && cardBackSprite != null
                ? cardBackSprite
                : (card != null ? card.sprite : null);

            if (cardImage != null)
            {
                cardImage.OutlineColor = outlineColor;
                cardImage.color = isUsed ? new Color(0.55f, 0.55f, 0.55f, 0.75f) : Color.white;
            }

            if (!animate)
            {
                KillTweens();
                if (cardImage != null)
                {
                    cardImage.sprite = targetSprite;
                    cardImage.OutlineWidth = targetOutline;
                }
                transform.localScale = restingScale;
                return;
            }

            scaleTween?.Kill();
            if (wasFaceDown && !isFaceDown && cardImage != null)
            {
                scaleTween = DOTween.Sequence()
                    .SetUpdate(true)
                    .Append(transform.DOScaleX(0f, selectionAnimDuration * 0.5f).SetEase(Ease.InQuad))
                    .AppendCallback(() =>
                    {
                        if (cardImage != null) cardImage.sprite = targetSprite;
                    })
                    .Append(transform.DOScale(restingScale, selectionAnimDuration * 0.6f).SetEase(Ease.OutBack));
            }
            else
            {
                if (cardImage != null)
                {
                    cardImage.sprite = targetSprite;
                }
                scaleTween = transform.DOScale(restingScale, selectionAnimDuration)
                    .SetEase(isSelected ? Ease.OutBack : Ease.OutCubic)
                    .SetUpdate(true);
            }

            if (cardImage != null)
            {
                outlineTween?.Kill();
                outlineTween = DOTween.To(
                    () => cardImage.OutlineWidth,
                    value => cardImage.OutlineWidth = value,
                    targetOutline,
                    selectionAnimDuration)
                    .SetEase(Ease.OutCubic)
                    .SetUpdate(true);
            }
        }

        public void AnimateMoveFrom(Vector3 fromWorldPosition)
        {
            Vector3 targetPosition = transform.position;
            if ((targetPosition - fromWorldPosition).sqrMagnitude < 1f)
            {
                return;
            }

            moveTween?.Kill();
            transform.position = fromWorldPosition;
            moveTween = transform.DOMove(targetPosition, switchAnimDuration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true);
        }

        private void KillTweens()
        {
            scaleTween?.Kill();
            scaleTween = null;
            outlineTween?.Kill();
            outlineTween = null;
            moveTween?.Kill();
            moveTween = null;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (isUsedCard || isFaceDown || rectTransform == null)
            {
                return;
            }

            if (rootCanvas == null)
            {
                rootCanvas = GetComponentInParent<Canvas>();
            }

            originalParent = transform.parent;
            originalSiblingIndex = transform.GetSiblingIndex();

            if (rootCanvas != null)
            {
                transform.SetParent(rootCanvas.transform, worldPositionStays: true);
            }

            transform.SetAsLastSibling();

            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = false;
                canvasGroup.alpha = 0.85f;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (isFaceDown || rectTransform == null || rootCanvas == null)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                rootCanvas.transform as RectTransform,
                eventData.position,
                eventData.pressEventCamera,
                out Vector3 worldPoint))
            {
                rectTransform.position = worldPoint;
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (isFaceDown)
            {
                return;
            }

            if (originalParent != null && transform.parent != originalParent)
            {
                transform.SetParent(originalParent, worldPositionStays: false);
                transform.SetSiblingIndex(originalSiblingIndex);
            }

            scaleTween?.Kill();
            scaleTween = transform.DOScale(restingScale, selectionAnimDuration)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true);

            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = true;
                canvasGroup.alpha = 1f;
            }
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (isUsedCard || eventData.pointerDrag == null)
            {
                return;
            }

            if (eventData.pointerDrag.TryGetComponent(out PictureCardSlotView draggedSlot)
                && draggedSlot.SlotIndex != slotIndex)
            {
                dropCallback?.Invoke(draggedSlot.SlotIndex, slotIndex);
            }
        }

        private void HandleClicked()
        {
            if (isUsedCard || isFaceDown)
            {
                return;
            }

            clickCallback?.Invoke(slotIndex);
        }
    }
}
