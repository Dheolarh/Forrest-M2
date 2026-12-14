using System;
using System.Collections.Generic;
using DG.Tweening;
using MPUIKIT;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Forest.Board
{
    [DisallowMultipleComponent]
    public sealed class BoardCellView : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Header("Cell Coordinates")]
        [SerializeField] private int col;
        [SerializeField] private int row;
        [SerializeField] private CellType cellType = CellType.Plain;

        [Header("UI References")]
        [SerializeField] private Graphic backgroundGraphic;
        [SerializeField] private TMP_Text letterText;
        [SerializeField] private TMP_Text pointsText;
        [SerializeField] private TMP_Text badgeText;
        [SerializeField] private bool preserveAuthoredVisuals = true;

        [Header("Placed Tile Styling")]
        [SerializeField] private Color placedSlotColor = new Color32(0x62, 0x36, 0x19, 0xFF);
        [SerializeField] private Color placedLetterColor = new Color32(0xFF, 0xFF, 0xDF, 0xFF);
        [SerializeField] private TMP_FontAsset placedLetterFont;

        [Header("Staged Connection Outline")]
        [SerializeField] private Color connectedOutlineColor = new Color32(0x2E, 0xCC, 0x71, 0xFF);
        [SerializeField] private Color disconnectedOutlineColor = new Color32(0xE7, 0x4C, 0x3C, 0xFF);
        [SerializeField] private float outlineMinWidth = 3f;
        [SerializeField] private float outlineMaxWidth = 6f;
        [SerializeField] private float outlineFlowDuration = 0.65f;

        private static TMP_FontAsset _cachedRobotoFont;

        public int Col => col;
        public int Row => row;
        public CellType Type => cellType;
        public char CurrentLetter { get; private set; } = ' ';
        public bool IsOccupied => CurrentLetter != ' ';

        public event Action<BoardCellView> Clicked;

        private Color _defaultBgColor = new Color(0.92f, 0.92f, 0.92f, 1f);
        private MPImage _mpImage;
        private Outline _fallbackOutline;
        private Tween _outlineTween;
        private Tween _helperBlinkTween;
        private float _defaultOutlineWidth;
        private Color _defaultOutlineColor;
        private Canvas _rootCanvas;
        private Camera _uiCamera;
        private RectTransform _dragLayer;
        private RectTransform _dragGhostRect;
        private bool _isDraggingStagedTile;
        private char _draggedLetter = ' ';
        private Color _savedBgColor;
        private bool _savedConnectedState;
        private bool _hasSavedOutline;
        private static readonly List<RaycastResult> _raycastResults = new(16);

        private void Awake()
        {
            if (backgroundGraphic == null)
            {
                backgroundGraphic = GetComponent<Graphic>();
            }

            if (backgroundGraphic != null)
            {
                _defaultBgColor = backgroundGraphic.color;
                _mpImage = backgroundGraphic as MPImage;
                if (_mpImage != null)
                {
                    _defaultOutlineWidth = _mpImage.OutlineWidth;
                    _defaultOutlineColor = _mpImage.OutlineColor;
                }
                else
                {
                    _fallbackOutline = backgroundGraphic.GetComponent<Outline>();
                }
            }

            EnsureTextComponents();
        }

        public void Initialize(int c, int r, CellType type, int starterBonus = 0)
        {
            col = c;
            row = r;
            cellType = type;

            EnsureTextComponents();
            if (!preserveAuthoredVisuals)
            {
                ApplySpecialSquareStyling(starterBonus);
            }
            ClearTile();
        }

        public void SetTile(char letter, int points)
        {
            CurrentLetter = char.ToUpperInvariant(letter);
            EnsureTextComponents();

            SetAuthoredChildrenVisible(false);

            if (backgroundGraphic != null)
            {
                backgroundGraphic.color = placedSlotColor;
            }

            if (letterText != null)
            {
                letterText.text = CurrentLetter.ToString();
                letterText.color = placedLetterColor;
                letterText.alignment = TextAlignmentOptions.Center;
                TMP_FontAsset font = placedLetterFont != null ? placedLetterFont : GetRobotoFont();
                if (font != null) letterText.font = font;
                letterText.gameObject.SetActive(true);
            }

            if (pointsText != null)
            {
                pointsText.text = string.Empty;
                pointsText.gameObject.SetActive(false);
            }

            if (badgeText != null)
            {
                badgeText.gameObject.SetActive(false);
            }
        }

        public void ClearTile()
        {
            CurrentLetter = ' ';
            ClearConnectionOutline();
            StopHelperBlink();

            if (backgroundGraphic != null && preserveAuthoredVisuals)
            {
                backgroundGraphic.color = _defaultBgColor;
            }

            SetAuthoredChildrenVisible(true);

            if (letterText != null)
            {
                letterText.text = string.Empty;
                letterText.gameObject.SetActive(false);
            }

            if (pointsText != null)
            {
                pointsText.text = string.Empty;
                pointsText.gameObject.SetActive(false);
            }

            if (badgeText != null)
            {
                badgeText.gameObject.SetActive(!preserveAuthoredVisuals && cellType != CellType.Plain);
            }
        }

        public void SetConnectionOutline(bool isConnected)
        {
            _savedConnectedState = isConnected;
            _hasSavedOutline = true;
            KillOutlineTween();
            Color targetColor = isConnected ? connectedOutlineColor : disconnectedOutlineColor;

            if (_mpImage != null)
            {
                _mpImage.OutlineColor = targetColor;
                _mpImage.OutlineWidth = outlineMinWidth;

                if (isConnected)
                {
                    _outlineTween = DOTween.To(
                            () => _mpImage.OutlineWidth,
                            w => _mpImage.OutlineWidth = w,
                            outlineMaxWidth,
                            outlineFlowDuration)
                        .SetEase(Ease.InOutSine)
                        .SetLoops(-1, LoopType.Yoyo)
                        .SetUpdate(true);
                }
                return;
            }

            if (_fallbackOutline == null && backgroundGraphic != null)
            {
                _fallbackOutline = backgroundGraphic.gameObject.GetComponent<Outline>();
                if (_fallbackOutline == null)
                {
                    _fallbackOutline = backgroundGraphic.gameObject.AddComponent<Outline>();
                }
            }

            if (_fallbackOutline != null)
            {
                _fallbackOutline.enabled = true;
                _fallbackOutline.effectColor = targetColor;
                _fallbackOutline.effectDistance = new Vector2(outlineMinWidth, -outlineMinWidth);
            }
        }

        public void ClearConnectionOutline()
        {
            _hasSavedOutline = false;
            KillOutlineTween();

            if (_mpImage != null)
            {
                _mpImage.OutlineWidth = _defaultOutlineWidth;
                _mpImage.OutlineColor = _defaultOutlineColor;
            }

            if (_fallbackOutline != null)
            {
                _fallbackOutline.enabled = false;
            }
        }

        public void StartHelperBlink()
        {
            StopHelperBlink();
            SetConnectionOutline(true);
            if (letterText == null) return;

            Color c = letterText.color;
            c.a = 1f;
            letterText.color = c;

            _helperBlinkTween = letterText.DOFade(0.25f, 0.45f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }

        public void StopHelperBlink()
        {
            if (_helperBlinkTween != null && _helperBlinkTween.IsActive())
            {
                _helperBlinkTween.Kill();
            }
            _helperBlinkTween = null;

            ClearConnectionOutline();

            if (letterText != null)
            {
                Color c = letterText.color;
                c.a = 1f;
                letterText.color = c;
            }
        }

        private void KillOutlineTween()
        {
            if (_outlineTween != null && _outlineTween.IsActive())
            {
                _outlineTween.Kill();
            }
            _outlineTween = null;
        }

        private void OnDisable()
        {
            DestroyDragGhost();
            KillOutlineTween();
            StopHelperBlink();
        }

        private void OnDestroy()
        {
            DestroyDragGhost();
            KillOutlineTween();
            StopHelperBlink();
        }

        public void Highlight(Color highlightColor)
        {
            if (backgroundGraphic != null)
            {
                backgroundGraphic.color = highlightColor;
            }
        }

        public void ResetColor()
        {
            if (preserveAuthoredVisuals)
            {
                if (backgroundGraphic != null)
                {
                    backgroundGraphic.color = _defaultBgColor;
                }
                return;
            }
            ApplySpecialSquareStyling(0);
        }

        public void SetCustomImage(Image customImage)
        {
            if (customImage != null)
            {
                backgroundGraphic = customImage;
                _defaultBgColor = customImage.color;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null && eventData.dragging) return;
            Clicked?.Invoke(this);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (BoardManager.Instance == null || !BoardManager.Instance.IsStagedCell(col, row))
            {
                return;
            }

            EnsureCanvasReferences();
            if (_dragLayer == null) return;

            _isDraggingStagedTile = true;
            _draggedLetter = CurrentLetter;
            _savedBgColor = backgroundGraphic != null ? backgroundGraphic.color : placedSlotColor;

            CreateDragGhost();
            UpdateDragGhostPosition(eventData.position);

            if (letterText != null) letterText.gameObject.SetActive(false);
            if (backgroundGraphic != null) backgroundGraphic.color = _defaultBgColor;
            KillOutlineTween();
            if (_mpImage != null) _mpImage.OutlineWidth = _defaultOutlineWidth;
            if (_fallbackOutline != null) _fallbackOutline.enabled = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDraggingStagedTile || _dragGhostRect == null) return;
            UpdateDragGhostPosition(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_isDraggingStagedTile) return;
            _isDraggingStagedTile = false;

            Vector3 releaseWorldPos = _dragGhostRect != null ? _dragGhostRect.position : transform.position;
            DestroyDragGhost();

            TileRackController rack = TileRackController.Instance;
            bool overRack = rack != null && rack.IsScreenPointOverRack(eventData.position, _uiCamera);

            if (overRack && BoardManager.Instance != null)
            {
                BoardManager.Instance.UnstageTileAt(col, row, animate: true, startWorldPos: releaseWorldPos);
            }
            else if (BoardManager.Instance != null && TryFindDropCell(eventData, out BoardCellView targetCell)
                && BoardManager.Instance.TryMoveStagedTile(col, row, targetCell.Col, targetCell.Row))
            {
                // Moved cleanly to targetCell
            }
            else
            {
                SetTile(_draggedLetter, TileValues.GetLetterScore(_draggedLetter));
                if (_hasSavedOutline)
                {
                    SetConnectionOutline(_savedConnectedState);
                }
            }

            _draggedLetter = ' ';
        }

        private bool TryFindDropCell(PointerEventData eventData, out BoardCellView targetCell)
        {
            targetCell = null;
            if (EventSystem.current == null) return false;

            _raycastResults.Clear();
            EventSystem.current.RaycastAll(eventData, _raycastResults);
            for (int i = 0; i < _raycastResults.Count; i++)
            {
                GameObject go = _raycastResults[i].gameObject;
                if (go == null) continue;
                BoardCellView cell = go.GetComponentInParent<BoardCellView>();
                if (cell != null && cell != this)
                {
                    targetCell = cell;
                    return true;
                }
            }
            return false;
        }

        private void EnsureCanvasReferences()
        {
            if (_rootCanvas != null) return;
            _rootCanvas = GetComponentInParent<Canvas>();
            if (_rootCanvas != null)
            {
                _rootCanvas = _rootCanvas.rootCanvas;
                _dragLayer = _rootCanvas.transform as RectTransform;
                _uiCamera = _rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _rootCanvas.worldCamera;
            }
        }

        private void CreateDragGhost()
        {
            DestroyDragGhost();

            RectTransform sourceRect = transform as RectTransform;
            Vector2 size = sourceRect != null && sourceRect.rect.size.sqrMagnitude > 0f
                ? sourceRect.rect.size
                : new Vector2(80f, 80f);

            var ghostGo = new GameObject("DraggedBoardTileGhost", typeof(RectTransform), typeof(Image));
            ghostGo.transform.SetParent(_dragLayer, false);

            var img = ghostGo.GetComponent<Image>();
            img.color = placedSlotColor;
            img.raycastTarget = false;
            if (backgroundGraphic is Image srcImg && srcImg.sprite != null)
            {
                img.sprite = srcImg.sprite;
                img.type = srcImg.type;
            }

            var textGo = new GameObject("Letter", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(ghostGo.transform, false);
            var tmp = textGo.GetComponent<TextMeshProUGUI>();
            tmp.text = _draggedLetter.ToString();
            tmp.color = placedLetterColor;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = letterText != null ? letterText.fontSize : 42f;
            tmp.font = letterText != null ? letterText.font : GetRobotoFont();
            tmp.raycastTarget = false;
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            _dragGhostRect = ghostGo.GetComponent<RectTransform>();
            _dragGhostRect.anchorMin = new Vector2(0.5f, 0.5f);
            _dragGhostRect.anchorMax = new Vector2(0.5f, 0.5f);
            _dragGhostRect.pivot = new Vector2(0.5f, 0.5f);
            _dragGhostRect.sizeDelta = size;
            _dragGhostRect.localScale = Vector3.one * 1.15f;
        }

        private void UpdateDragGhostPosition(Vector2 screenPos)
        {
            if (_dragGhostRect == null || _dragLayer == null) return;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(_dragLayer, screenPos, _uiCamera, out Vector3 worldPos))
            {
                _dragGhostRect.position = worldPos;
            }
        }

        private void DestroyDragGhost()
        {
            if (_dragGhostRect != null)
            {
                Destroy(_dragGhostRect.gameObject);
                _dragGhostRect = null;
            }
        }

        private void ApplySpecialSquareStyling(int starterBonus)
        {
            if (badgeText == null) return;

            switch (cellType)
            {
                case CellType.Starter:
                    badgeText.text = starterBonus > 0 ? $"START\n+{starterBonus}" : "START";
                    badgeText.color = new Color(0.95f, 0.75f, 0.1f, 1f); // Gold
                    badgeText.gameObject.SetActive(true);
                    if (backgroundGraphic != null) backgroundGraphic.color = new Color(1f, 0.95f, 0.75f, 1f);
                    break;

                case CellType.Fox:
                    badgeText.text = "FOX";
                    badgeText.color = new Color(0.95f, 0.45f, 0.1f, 1f);
                    badgeText.gameObject.SetActive(true);
                    if (backgroundGraphic != null) backgroundGraphic.color = new Color(1f, 0.85f, 0.7f, 1f);
                    break;

                case CellType.Tree:
                    badgeText.text = "TREE";
                    badgeText.color = new Color(0.15f, 0.7f, 0.25f, 1f);
                    badgeText.gameObject.SetActive(true);
                    if (backgroundGraphic != null) backgroundGraphic.color = new Color(0.75f, 0.95f, 0.8f, 1f);
                    break;

                case CellType.Vine:
                    badgeText.text = "VINE";
                    badgeText.color = new Color(0.45f, 0.75f, 0.15f, 1f);
                    badgeText.gameObject.SetActive(true);
                    if (backgroundGraphic != null) backgroundGraphic.color = new Color(0.85f, 0.95f, 0.75f, 1f);
                    break;

                default:
                    badgeText.gameObject.SetActive(false);
                    if (backgroundGraphic != null) backgroundGraphic.color = _defaultBgColor;
                    break;
            }
        }

        private void EnsureTextComponents()
        {
            if (letterText == null)
            {
                var texts = GetComponentsInChildren<TMP_Text>(true);
                if (texts.Length > 0 && !preserveAuthoredVisuals)
                {
                    letterText = texts[0];
                    if (texts.Length > 1) pointsText = texts[1];
                    if (texts.Length > 2) badgeText = texts[2];
                }
            }

            if (letterText == null)
            {
                var letterObj = new GameObject("TileLetter");
                letterObj.transform.SetParent(transform, false);
                var rt = letterObj.AddComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                letterText = letterObj.AddComponent<TextMeshProUGUI>();
                letterText.alignment = TextAlignmentOptions.Center;
                letterText.enableAutoSizing = true;
                letterText.fontSizeMin = 12f;
                letterText.fontSizeMax = 32f;
                letterText.fontStyle = FontStyles.Bold;
                letterText.color = placedLetterColor;
                TMP_FontAsset font = placedLetterFont != null ? placedLetterFont : GetRobotoFont();
                if (font != null) letterText.font = font;
                letterText.raycastTarget = false;
                letterObj.SetActive(false);
            }
        }

        private void SetAuthoredChildrenVisible(bool visible)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                if (letterText != null && child == letterText.transform) continue;
                if (pointsText != null && child == pointsText.transform) continue;
                if (badgeText != null && child == badgeText.transform) continue;
                child.gameObject.SetActive(visible);
            }
        }

        private static TMP_FontAsset GetRobotoFont()
        {
            if (_cachedRobotoFont == null)
            {
                _cachedRobotoFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Roboto-Bold SDF");
            }
            return _cachedRobotoFont;
        }
    }
}
