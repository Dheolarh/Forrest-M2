using System.Collections.Generic;
using DG.Tweening;
using Forest.AISystem;
using Forest.Board;
using Forest.GameSystem;
using Forest.GameSystem.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Forest.UI.Game
{
    [DisallowMultipleComponent]
    public sealed class StuckHelpController : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button stuckButton;
        [SerializeField] private Button helpButton;

        [Header("Help Notifications Frame")]
        [SerializeField] private GameObject helpNotificationsFrame;
        [SerializeField] private RectTransform helpNotificationsContent;
        [SerializeField] private GameObject requestPrefab;
        [SerializeField] private GameObject responsePrefab;
        [SerializeField] private float popDuration = 0.2f;
        [SerializeField] private float autoDismissSeconds = 10f;

        [Header("Level 2+ Seed Visit Offer")]
        [SerializeField] private float inactivityOfferSeconds = 60f;
        [SerializeField] private int maxSeedVisits = 3;
        [SerializeField] private int visitRewardPoints = 4;
        [SerializeField] private bool testTriggerSeedVisit;

        private readonly List<char> _playerTilesBuffer = new List<char>(TileRackController.MaxRackTiles);
        private readonly List<char> _aiTilesBuffer = new List<char>(TileRackController.MaxRackTiles);
        private readonly List<GameObject> _spawnedResponses = new List<GameObject>(8);

        private readonly List<Button> _boundStuckButtons = new List<Button>(3);
        private CanvasGroup _frameCanvasGroup;
        private Sequence _popSequence;
        private bool _templatesHidden;
        private bool _isClosing;
        private bool _isRequestPending;
        private int _seedVisitsUsed;
        private static int _lastStuckHandledFrame = -1;
        private float _lastPlayerPlayTime;

        private void Awake()
        {
            ResolveReferences();
            BindListeners();
            HideSceneTemplates();
        }

        private void OnEnable()
        {
            MatchSession.OnLevelChanged += HandleLevelChanged;
            RefreshButtonVisibility();
        }

        private void Start()
        {
            _lastPlayerPlayTime = Time.unscaledTime;
            if (BoardManager.Instance != null)
            {
                BoardManager.Instance.WordScored -= HandlePlayerWordScored;
                BoardManager.Instance.WordScored += HandlePlayerWordScored;
            }
            RefreshButtonVisibility();
        }

        private void Update()
        {
            if (testTriggerSeedVisit)
            {
                testTriggerSeedVisit = false;
                TriggerAISeedVisitOffer(bypassConditions: true);
                return;
            }

            if (MatchSession.CurrentLevel == GameLevel.Level1 || _isRequestPending || _seedVisitsUsed >= maxSeedVisits)
            {
                return;
            }

            if (GameManager.Instance == null || GameManager.Instance.IsMatchEnded)
            {
                return;
            }

            MatchPlayerInfo local = MatchSession.GetLocalPlayer();
            int localBoardIndex = local != null ? local.boardIndex : 0;
            if (GameManager.Instance.IsPlayerInShelter(localBoardIndex))
            {
                return;
            }

            if (Time.unscaledTime - _lastPlayerPlayTime >= inactivityOfferSeconds)
            {
                TriggerAISeedVisitOffer(bypassConditions: false);
            }
        }

        private void OnDisable()
        {
            MatchSession.OnLevelChanged -= HandleLevelChanged;
            if (BoardManager.Instance != null)
            {
                BoardManager.Instance.WordScored -= HandlePlayerWordScored;
            }
        }

        private void HandlePlayerWordScored(ScoreBreakdown _)
        {
            _lastPlayerPlayTime = Time.unscaledTime;
        }

        private void OnDestroy()
        {
            _popSequence?.Kill();
            for (int i = 0; i < _boundStuckButtons.Count; i++)
            {
                if (_boundStuckButtons[i] != null) _boundStuckButtons[i].onClick.RemoveListener(HandleStuckClicked);
            }
        }

        private void HandleLevelChanged(GameLevel level)
        {
            RefreshButtonVisibility();
        }

        private void RefreshButtonVisibility()
        {
            if (FindFirstObjectByType<LevelButtonSectionSwitcher>(FindObjectsInactive.Include) != null)
            {
                return;
            }

            bool isLevel1 = MatchSession.CurrentLevel == GameLevel.Level1;
            if (stuckButton != null && stuckButton.gameObject != gameObject)
            {
                stuckButton.gameObject.SetActive(true);
            }
            if (helpButton != null && helpButton.gameObject != gameObject)
            {
                helpButton.gameObject.SetActive(!isLevel1);
            }
        }

        [ContextMenu("Test AI Seed Visit Offer")]
        public void TestSeedVisitOffer()
        {
            TriggerAISeedVisitOffer(bypassConditions: true);
        }

        private void TriggerAISeedVisitOffer(bool bypassConditions)
        {
            if (_isRequestPending) return;
            if (!bypassConditions && _seedVisitsUsed >= maxSeedVisits) return;

            if (bypassConditions && GameManager.Instance != null)
            {
                MatchPlayerInfo local = MatchSession.GetLocalPlayer();
                int localBoardIndex = local != null ? local.boardIndex : 0;
                if (GameManager.Instance.IsPlayerInShelter(localBoardIndex))
                {
                    GameManager.Instance.ForceExitShelterForTest(localBoardIndex);
                }
            }

            MatchPlayerInfo aiOpponent = FindFirstAIOpponent();
            if (aiOpponent == null) return;

            _isRequestPending = true;
            _lastPlayerPlayTime = Time.unscaledTime;
            OpenNotificationsFrame();
            SpawnRequestItem(aiOpponent);
        }

        private void SpawnRequestItem(MatchPlayerInfo aiOpponent)
        {
            if (helpNotificationsContent == null || requestPrefab == null)
            {
                _isRequestPending = false;
                return;
            }

            GameObject instance = Instantiate(requestPrefab, helpNotificationsContent, false);
            instance.SetActive(true);
            _spawnedResponses.Add(instance);

            Button acceptBtn;
            Button rejectBtn;

            if (instance.TryGetComponent<HelpNotificationItemView>(out var itemView))
            {
                itemView.Bind(aiOpponent.avatar, aiOpponent.avatarBgColor, "Can I help you?");
                acceptBtn = itemView.AcceptButton ?? ResolveChildButton(instance.transform, "Accept");
                rejectBtn = itemView.RejectButton ?? ResolveChildButton(instance.transform, "Reject");
            }
            else
            {
                ApplyAvatarVisuals(instance.transform, aiOpponent.avatar, aiOpponent.avatarBgColor);
                TMP_Text messageText = instance.GetComponentInChildren<TMP_Text>(true);
                if (messageText != null)
                {
                    messageText.text = "Can I help you?";
                }
                acceptBtn = ResolveChildButton(instance.transform, "Accept");
                rejectBtn = ResolveChildButton(instance.transform, "Reject");
            }

            instance.TryGetComponent(out CanvasGroup itemGroup);
            if (itemGroup == null) itemGroup = instance.AddComponent<CanvasGroup>();

            bool handled = false;

            void FinishRequest(bool accepted)
            {
                if (handled) return;
                handled = true;
                _isRequestPending = false;
                _lastPlayerPlayTime = Time.unscaledTime;

                if (acceptBtn != null) acceptBtn.interactable = false;
                if (rejectBtn != null) rejectBtn.interactable = false;

                if (accepted)
                {
                    _seedVisitsUsed++;
                    if (GameManager.Instance != null && visitRewardPoints > 0)
                    {
                        GameManager.Instance.AddPlayerPoints(aiOpponent.boardIndex, visitRewardPoints);
                    }
                    DismissResponseItem(instance, acceptBtn, itemGroup, hideFrameIfEmpty: false);
                    RunAIStuckHelp();
                }
                else
                {
                    DismissResponseItem(instance, rejectBtn, itemGroup, hideFrameIfEmpty: true);
                }
            }

            if (acceptBtn != null)
            {
                acceptBtn.onClick.RemoveAllListeners();
                acceptBtn.onClick.AddListener(() => FinishRequest(true));
            }

            if (rejectBtn != null)
            {
                rejectBtn.onClick.RemoveAllListeners();
                rejectBtn.onClick.AddListener(() => FinishRequest(false));
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(helpNotificationsContent);
        }

        private static Button ResolveChildButton(Transform root, string childName)
        {
            Transform child = FindDescendant(root, childName);
            if (child == null) return null;

            if (!child.TryGetComponent(out Button btn))
            {
                btn = child.gameObject.AddComponent<Button>();
            }
            return btn;
        }

        public void ShowNotificationResponse(Sprite avatarSprite, string message, Color? avatarBgColor = null)
        {
            OpenNotificationsFrame();
            SpawnResponseItem(avatarSprite, message, avatarBgColor ?? Color.white);
        }

        private void HandleStuckClicked()
        {
            if (_lastStuckHandledFrame == Time.frameCount) return;
            _lastStuckHandledFrame = Time.frameCount;

            OpenNotificationsFrame();
            RunAIStuckHelp();
        }

        private void RunAIStuckHelp()
        {
            BoardManager boardManager = BoardManager.Instance;
            TileRackController rack = TileRackController.Instance;
            if (boardManager == null || rack == null)
            {
                SpawnResponseItem(null, "Sorry, I have no hint right now.", Color.white);
                return;
            }

            MatchPlayerInfo aiOpponent = FindFirstAIOpponent();
            if (aiOpponent == null)
            {
                SpawnResponseItem(null, "Sorry, I have no hint right now.", Color.white);
                return;
            }

            BoardGrid playerGrid = boardManager.GetPlayerGrid();
            rack.GetLocalRackLetters(_playerTilesBuffer);
            rack.GetOpponentRackLetters(aiOpponent.boardIndex, _aiTilesBuffer);

            string cardName = boardManager.CurrentCardName;
            if (GameManager.Instance != null)
            {
                PlayerCardHand hand = GameManager.Instance.GetLocalPlayerHand();
                PictureCardDefinition activeCard = hand != null ? hand.ActiveCard : null;
                if (activeCard != null && !string.IsNullOrEmpty(activeCard.cardName))
                {
                    cardName = activeCard.cardName;
                }
            }

            AIStuckHelpResult result = AIStuckHelper.TryFindHelp(
                playerGrid,
                boardManager.Dictionary,
                cardName,
                _playerTilesBuffer,
                _aiTilesBuffer);

            if (result.Found)
            {
                if (boardManager.TryPlaceAIHelperTile(result.Col, result.Row, result.StarterLetter))
                {
                    rack.TryConsumeOpponentTile(aiOpponent.boardIndex, result.StarterLetter);
                    rack.RefillOpponentRack(aiOpponent.boardIndex);
                }
            }

            SpawnResponseItem(aiOpponent.avatar, result.Message, aiOpponent.avatarBgColor);
        }

        private MatchPlayerInfo FindFirstAIOpponent()
        {
            var players = MatchSession.Players;
            if (players == null) return null;

            for (int i = 0; i < players.Count; i++)
            {
                if (players[i] != null && players[i].isAI)
                {
                    return players[i];
                }
            }
            return null;
        }

        private void SpawnResponseItem(Sprite avatarSprite, string message, Color avatarBgColor)
        {
            if (helpNotificationsContent == null || responsePrefab == null)
            {
                return;
            }

            GameObject instance = Instantiate(responsePrefab, helpNotificationsContent, false);
            instance.SetActive(true);
            _spawnedResponses.Add(instance);

            Button customDismissBtn = null;
            if (instance.TryGetComponent<HelpNotificationItemView>(out var itemView))
            {
                itemView.Bind(avatarSprite, avatarBgColor, message);
                customDismissBtn = itemView.DismissButton;
            }
            else
            {
                ApplyAvatarVisuals(instance.transform, avatarSprite, avatarBgColor);
                TMP_Text messageText = instance.GetComponentInChildren<TMP_Text>(true);
                if (messageText != null)
                {
                    messageText.text = message;
                }
            }

            BindItemDismissButton(instance, customDismissBtn);
            LayoutRebuilder.ForceRebuildLayoutImmediate(helpNotificationsContent);
        }

        private static void ApplyAvatarVisuals(Transform root, Sprite avatarSprite, Color bgColor)
        {
            Image avatarImg = FindAvatarImage(root);
            if (avatarImg != null && avatarSprite != null)
            {
                avatarImg.sprite = avatarSprite;
            }

            Transform bgTarget = FindDescendant(root, "Avatar Container") ?? FindDescendant(root, "Avatar Frame");
            if (bgTarget != null && bgTarget.TryGetComponent<Image>(out Image bgImg))
            {
                bgImg.color = bgColor;
            }
            else if (avatarImg != null && avatarImg.transform.parent != null
                && avatarImg.transform.parent.TryGetComponent<Image>(out Image parentImg))
            {
                parentImg.color = bgColor;
            }
        }

        private static Image FindAvatarImage(Transform root)
        {
            if (root == null) return null;
            Image[] images = root.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i].name == "Avatar")
                {
                    return images[i];
                }
            }
            return null;
        }

        private void BindItemDismissButton(GameObject item, Button preferredButton = null)
        {
            Button itemButton = preferredButton != null ? preferredButton : item.GetComponentInChildren<Button>(true);
            if (itemButton == null)
            {
                itemButton = item.AddComponent<Button>();
            }

            if (!item.TryGetComponent(out CanvasGroup itemGroup))
            {
                itemGroup = item.AddComponent<CanvasGroup>();
            }

            Tween autoDismissTween = null;
            bool isDismissed = false;

            void Dismiss()
            {
                if (isDismissed || item == null) return;
                isDismissed = true;
                autoDismissTween?.Kill();
                DismissResponseItem(item, itemButton, itemGroup);
            }

            itemButton.onClick.RemoveAllListeners();
            itemButton.onClick.AddListener(Dismiss);

            if (autoDismissSeconds > 0f)
            {
                autoDismissTween = DOVirtual.DelayedCall(autoDismissSeconds, Dismiss)
                    .SetUpdate(true)
                    .SetTarget(item);
            }
        }

        private void DismissResponseItem(GameObject item, Button itemButton, CanvasGroup itemGroup, bool hideFrameIfEmpty = true)
        {
            if (itemButton != null) itemButton.interactable = false;
            if (itemGroup != null) itemGroup.blocksRaycasts = false;

            if (itemGroup == null)
            {
                _spawnedResponses.Remove(item);
                if (item != null) Destroy(item);
                if (hideFrameIfEmpty && _spawnedResponses.Count == 0 && helpNotificationsFrame != null) helpNotificationsFrame.SetActive(false);
                return;
            }

            itemGroup.DOFade(0f, popDuration * 0.75f)
                .SetEase(Ease.InQuad)
                .SetUpdate(true)
                .SetTarget(item)
                .OnComplete(() =>
                {
                    _spawnedResponses.Remove(item);
                    if (item != null)
                    {
                        Destroy(item);
                    }
                    if (hideFrameIfEmpty && _spawnedResponses.Count == 0 && helpNotificationsFrame != null)
                    {
                        helpNotificationsFrame.SetActive(false);
                    }
                });
        }

        private void OpenNotificationsFrame()
        {
            if (helpNotificationsFrame == null) return;

            _isClosing = false;
            helpNotificationsFrame.SetActive(true);

            if (_frameCanvasGroup == null)
            {
                if (!helpNotificationsFrame.TryGetComponent(out _frameCanvasGroup))
                {
                    _frameCanvasGroup = helpNotificationsFrame.AddComponent<CanvasGroup>();
                }
            }

            Transform animTarget = helpNotificationsFrame.transform;
            _popSequence?.Kill();
            _frameCanvasGroup.alpha = 0f;
            animTarget.localScale = Vector3.one * 0.85f;

            _popSequence = DOTween.Sequence().SetUpdate(true);
            _popSequence.Join(_frameCanvasGroup.DOFade(1f, popDuration).SetEase(Ease.OutCubic));
            _popSequence.Join(animTarget.DOScale(Vector3.one, popDuration).SetEase(Ease.OutBack));
        }

        public void CloseNotificationsFrame()
        {
            if (helpNotificationsFrame == null || !helpNotificationsFrame.activeSelf || _isClosing) return;

            _isClosing = true;
            _popSequence?.Kill();

            if (_frameCanvasGroup == null)
            {
                helpNotificationsFrame.TryGetComponent(out _frameCanvasGroup);
            }

            Transform animTarget = helpNotificationsFrame.transform;
            _popSequence = DOTween.Sequence().SetUpdate(true);
            if (_frameCanvasGroup != null)
            {
                _popSequence.Join(_frameCanvasGroup.DOFade(0f, popDuration * 0.75f).SetEase(Ease.InQuad));
            }
            _popSequence.Join(animTarget.DOScale(Vector3.one * 0.85f, popDuration * 0.75f).SetEase(Ease.InBack));
            _popSequence.OnComplete(() =>
            {
                _isClosing = false;
                if (helpNotificationsFrame != null)
                {
                    helpNotificationsFrame.SetActive(false);
                }
                animTarget.localScale = Vector3.one;
                if (_frameCanvasGroup != null)
                {
                    _frameCanvasGroup.alpha = 1f;
                }
            });
        }

        private void HideSceneTemplates()
        {
            if (_templatesHidden || helpNotificationsContent == null) return;
            _templatesHidden = true;

            for (int i = 0; i < helpNotificationsContent.childCount; i++)
            {
                Transform child = helpNotificationsContent.GetChild(i);
                if (child.name == "Request Prefab" || child.name == "Response Prefab")
                {
                    if (requestPrefab == null && child.name == "Request Prefab")
                    {
                        requestPrefab = child.gameObject;
                    }
                    if (responsePrefab == null && child.name == "Response Prefab")
                    {
                        responsePrefab = child.gameObject;
                    }
                    child.gameObject.SetActive(false);
                }
            }
        }

        private void BindListeners()
        {
            _boundStuckButtons.Clear();
            if (stuckButton != null)
            {
                stuckButton.onClick.RemoveListener(HandleStuckClicked);
                stuckButton.onClick.AddListener(HandleStuckClicked);
                _boundStuckButtons.Add(stuckButton);
            }
        }

        private void ResolveReferences()
        {
            if (stuckButton == null && !TryGetComponent(out stuckButton))
            {
                Transform t = FindSceneObjectByName("Stuck");
                if (t != null) t.TryGetComponent(out stuckButton);
            }

            if (helpButton == null)
            {
                Transform t = FindSceneObjectByName("Help");
                if (t != null) t.TryGetComponent(out helpButton);
            }

            if (helpNotificationsFrame == null)
            {
                Transform t = FindSceneObjectByName("Help Notifications Frame");
                if (t != null) helpNotificationsFrame = t.gameObject;
            }

            if (helpNotificationsFrame != null && helpNotificationsContent == null)
            {
                Transform t = FindDescendant(helpNotificationsFrame.transform, "Content");
                if (t != null) t.TryGetComponent(out helpNotificationsContent);
            }

            EnsureViewportMaskAlpha();
        }

        private void EnsureViewportMaskAlpha()
        {
            if (helpNotificationsContent == null || helpNotificationsContent.parent == null) return;

            Transform viewport = helpNotificationsContent.parent;
            if (viewport.TryGetComponent<Mask>(out Mask mask) && viewport.TryGetComponent<Image>(out Image maskImg))
            {
                if (maskImg.color.a <= 0.01f)
                {
                    Color c = maskImg.color;
                    maskImg.color = new Color(c.r, c.g, c.b, 1f);
                    mask.showMaskGraphic = false;
                }
            }
        }

        private static Transform FindSceneObjectByName(string objectName)
        {
            Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == objectName)
                {
                    return all[i];
                }
            }
            return null;
        }

        private static Transform FindDescendant(Transform root, string targetName)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == targetName) return child;
                Transform nested = FindDescendant(child, targetName);
                if (nested != null) return nested;
            }
            return null;
        }
    }
}
