using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Forest.Board
{
    [DisallowMultipleComponent]
    public sealed class RackTileDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private int _slotIndex;
        private float _dragYOffset = 90f;
        private Canvas _rootCanvas;
        private Camera _uiCamera;
        private RectTransform _dragLayer;
        private RectTransform _ghostRect;
        private CanvasGroup _slotCanvasGroup;
        private bool _isDragging;
        private char _draggedLetter = ' ';

        private static readonly List<RaycastResult> RaycastResults = new(16);

        public void Configure(int slotIndex, float dragYOffset)
        {
            _slotIndex = slotIndex;
            _dragYOffset = dragYOffset;
        }

        private void Awake()
        {
            if (!TryGetComponent(out _slotCanvasGroup))
            {
                _slotCanvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
        }

        private void EnsureCanvasReferences()
        {
            if (_rootCanvas == null)
            {
                _rootCanvas = GetComponentInParent<Canvas>();
                if (_rootCanvas != null)
                {
                    _rootCanvas = _rootCanvas.rootCanvas;
                    _dragLayer = _rootCanvas.transform as RectTransform;
                    _uiCamera = _rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                        ? null
                        : _rootCanvas.worldCamera;
                }
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            TileRackController rack = TileRackController.Instance;
            if (rack == null || rack.ActiveRackPlayerIndex != rack.LocalPlayerIndex)
            {
                return;
            }

            _draggedLetter = rack.GetLetterAt(_slotIndex);
            if (_draggedLetter == ' ')
            {
                return;
            }

            EnsureCanvasReferences();
            if (_dragLayer == null) return;

            _isDragging = true;
            CreateGhost();
            UpdateGhostPosition(eventData.position);

            if (_slotCanvasGroup != null)
            {
                _slotCanvasGroup.alpha = 0.25f;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging || _ghostRect == null) return;
            UpdateGhostPosition(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_isDragging) return;
            _isDragging = false;

            if (_slotCanvasGroup != null)
            {
                _slotCanvasGroup.alpha = 1f;
            }

            DestroyGhost();

            Vector2 dropScreenPos = eventData.position + new Vector2(0f, _dragYOffset);
            BoardCellView targetCell = RaycastCellAt(dropScreenPos) ?? RaycastCellAt(eventData.position);

            if (targetCell != null && BoardManager.Instance != null)
            {
                BoardManager.Instance.TryStageTileFromRack(targetCell.Col, targetCell.Row, _draggedLetter, _slotIndex);
            }

            _draggedLetter = ' ';
        }

        private void CreateGhost()
        {
            DestroyGhost();

            RectTransform sourceRect = transform as RectTransform;
            Vector2 sourceSize = sourceRect != null && sourceRect.rect.size.sqrMagnitude > 0f
                ? sourceRect.rect.size
                : new Vector2(90f, 90f);

            GameObject ghost = Instantiate(gameObject, _dragLayer, false);
            ghost.name = "DraggedTileGhost";

            if (ghost.TryGetComponent<RackTileDragHandler>(out var drag)) Destroy(drag);
            if (ghost.TryGetComponent<Button>(out var btn)) Destroy(btn);
            if (ghost.TryGetComponent<RackSlotView>(out var slotView)) Destroy(slotView);

            if (!ghost.TryGetComponent<CanvasGroup>(out var cg))
            {
                cg = ghost.AddComponent<CanvasGroup>();
            }
            cg.alpha = 0.95f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            Graphic[] graphics = ghost.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                graphics[i].raycastTarget = false;
            }

            _ghostRect = ghost.transform as RectTransform;
            if (_ghostRect != null)
            {
                _ghostRect.anchorMin = new Vector2(0.5f, 0.5f);
                _ghostRect.anchorMax = new Vector2(0.5f, 0.5f);
                _ghostRect.pivot = new Vector2(0.5f, 0.5f);
                _ghostRect.sizeDelta = sourceSize;
                _ghostRect.localScale = Vector3.one * 1.08f;
            }
        }

        private void UpdateGhostPosition(Vector2 screenPos)
        {
            if (_ghostRect == null || _dragLayer == null) return;

            Vector2 offsetScreenPos = screenPos + new Vector2(0f, _dragYOffset);
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(_dragLayer, offsetScreenPos, _uiCamera, out Vector3 worldPos))
            {
                _ghostRect.position = worldPos;
            }
        }

        private void DestroyGhost()
        {
            if (_ghostRect != null)
            {
                Destroy(_ghostRect.gameObject);
                _ghostRect = null;
            }
        }

        private static BoardCellView RaycastCellAt(Vector2 screenPos)
        {
            if (EventSystem.current == null) return null;

            RaycastResults.Clear();
            var pointerData = new PointerEventData(EventSystem.current) { position = screenPos };
            EventSystem.current.RaycastAll(pointerData, RaycastResults);

            for (int i = 0; i < RaycastResults.Count; i++)
            {
                GameObject hit = RaycastResults[i].gameObject;
                if (hit == null) continue;
                BoardCellView cell = hit.GetComponentInParent<BoardCellView>();
                if (cell != null) return cell;
            }

            return null;
        }
    }
}
