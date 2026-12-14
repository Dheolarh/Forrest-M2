using System.Collections.Generic;
using DG.Tweening;
using Forest.GameSystem;
using Forest.GameSystem.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Forest.UI.Game
{
    [DisallowMultipleComponent]
    public sealed class CardMarketController : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject cardMarketRoot;
        [SerializeField] private Transform marketContent;
        [SerializeField] private GameObject cardItemTemplate;
        [SerializeField] private Button buyCardButton;
        [SerializeField] private TMP_Text buyCardText;
        [SerializeField] private Button closeButton;
        [SerializeField] private BoardNotifier boardNotifier;
        [SerializeField] private float animDuration = 0.2f;

        private readonly List<PictureCardDefinition> _availableCards = new List<PictureCardDefinition>(60);
        private readonly List<GameObject> _spawnedItems = new List<GameObject>(60);
        private readonly List<Button> _spawnedButtons = new List<Button>(60);

        private CanvasGroup _canvasGroup;
        private Sequence _popSequence;
        private PictureCardDefinition _selectedCard;
        private int _selectedIndex = -1;
        private bool _templatesHidden;

        private void Awake()
        {
            ResolveReferences();
            HideInitialSampleItems();
            BindListeners();

            if (cardMarketRoot != null)
            {
                cardMarketRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            _popSequence?.Kill();
            if (buyCardButton != null) buyCardButton.onClick.RemoveListener(HandleBuyClicked);
            if (closeButton != null) closeButton.onClick.RemoveListener(CloseMarket);
        }

        public void OpenMarket()
        {
            ResolveReferences();
            HideInitialSampleItems();

            if (cardMarketRoot == null) return;

            _selectedCard = null;
            _selectedIndex = -1;
            PopulateMarket();
            UpdateBuyButtonLabel();

            cardMarketRoot.SetActive(true);
            if (_canvasGroup == null && !cardMarketRoot.TryGetComponent(out _canvasGroup))
            {
                _canvasGroup = cardMarketRoot.AddComponent<CanvasGroup>();
            }

            _popSequence?.Kill();
            _canvasGroup.alpha = 0f;
            cardMarketRoot.transform.localScale = Vector3.one * 0.9f;

            _popSequence = DOTween.Sequence().SetUpdate(true);
            _popSequence.Join(_canvasGroup.DOFade(1f, animDuration).SetEase(Ease.OutCubic));
            _popSequence.Join(cardMarketRoot.transform.DOScale(Vector3.one, animDuration).SetEase(Ease.OutBack));
        }

        public void CloseMarket()
        {
            if (cardMarketRoot == null || !cardMarketRoot.activeSelf) return;

            _popSequence?.Kill();
            if (_canvasGroup == null) cardMarketRoot.TryGetComponent(out _canvasGroup);

            _popSequence = DOTween.Sequence().SetUpdate(true);
            if (_canvasGroup != null)
            {
                _popSequence.Join(_canvasGroup.DOFade(0f, animDuration * 0.75f).SetEase(Ease.InQuad));
            }
            _popSequence.Join(cardMarketRoot.transform.DOScale(Vector3.one * 0.9f, animDuration * 0.75f).SetEase(Ease.InBack));
            _popSequence.OnComplete(() =>
            {
                if (cardMarketRoot != null) cardMarketRoot.SetActive(false);
                cardMarketRoot.transform.localScale = Vector3.one;
                if (_canvasGroup != null) _canvasGroup.alpha = 1f;
            });
        }

        private void PopulateMarket()
        {
            if (marketContent == null || GameManager.Instance == null || GameManager.Instance.CardDeck == null)
            {
                return;
            }

            GameManager.Instance.CardDeck.GetAvailableCards(_availableCards, includeJoker: false);

            while (_spawnedItems.Count < _availableCards.Count)
            {
                GameObject item = CreateCardItem();
                _spawnedItems.Add(item);
                Button btn = item.GetComponentInChildren<Button>(true);
                if (btn == null) btn = item.AddComponent<Button>();
                int capturedIdx = _spawnedButtons.Count;
                btn.onClick.AddListener(() => SelectMarketCard(capturedIdx));
                _spawnedButtons.Add(btn);
            }

            for (int i = 0; i < _spawnedItems.Count; i++)
            {
                bool active = i < _availableCards.Count;
                _spawnedItems[i].SetActive(active);
                if (!active) continue;

                PictureCardDefinition card = _availableCards[i];
                Image img = FindCardImage(_spawnedItems[i]);
                if (img != null && card.sprite != null)
                {
                    img.sprite = card.sprite;
                }
                _spawnedItems[i].transform.localScale = Vector3.one;
            }

            if (_availableCards.Count > 0)
            {
                SelectMarketCard(0);
            }
        }

        private void SelectMarketCard(int index)
        {
            if (index < 0 || index >= _availableCards.Count) return;

            _selectedIndex = index;
            _selectedCard = _availableCards[index];

            for (int i = 0; i < _spawnedItems.Count; i++)
            {
                if (!_spawnedItems[i].activeSelf) continue;
                float targetScale = (i == _selectedIndex) ? 1.08f : 1f;
                _spawnedItems[i].transform.DOScale(targetScale, 0.14f).SetUpdate(true);
            }

            if (buyCardButton != null)
            {
                bool canBuy = GameManager.Instance != null && GameManager.Instance.CanBuyCard(_selectedCard, out _);
                buyCardButton.interactable = canBuy;
            }
        }

        private void UpdateBuyButtonLabel()
        {
            if (buyCardButton != null)
            {
                bool canBuy = GameManager.Instance != null && GameManager.Instance.CanBuyCard(_selectedCard, out _);
                buyCardButton.interactable = canBuy;
            }
        }

        private void HandleBuyClicked()
        {
            if (GameManager.Instance == null) return;

            if (GameManager.Instance.TryBuyCard(_selectedCard, out string error))
            {
                CloseMarket();
            }
            else
            {
                if (buyCardButton != null)
                {
                    buyCardButton.transform.DOComplete();
                    buyCardButton.transform.DOShakePosition(0.3f, new Vector3(10f, 0f, 0f), 10, 90f, false, true).SetUpdate(true);
                }
                if (boardNotifier != null && !string.IsNullOrEmpty(error))
                {
                    boardNotifier.Show(error);
                }
            }
        }

        private GameObject CreateCardItem()
        {
            if (cardItemTemplate != null)
            {
                return Instantiate(cardItemTemplate, marketContent, false);
            }

            var go = new GameObject("MarketCardItem", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(marketContent, false);
            return go;
        }

        private static Image FindCardImage(GameObject item)
        {
            if (item.TryGetComponent<Image>(out Image rootImg) && rootImg.sprite != null)
            {
                return rootImg;
            }

            Image[] images = item.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i].gameObject != item) return images[i];
            }
            return rootImg;
        }

        private void HideInitialSampleItems()
        {
            if (_templatesHidden || marketContent == null) return;
            _templatesHidden = true;

            for (int i = 0; i < marketContent.childCount; i++)
            {
                Transform child = marketContent.GetChild(i);
                if (cardItemTemplate == null)
                {
                    cardItemTemplate = child.gameObject;
                }
                child.gameObject.SetActive(false);
            }
        }

        private void BindListeners()
        {
            if (buyCardButton != null)
            {
                buyCardButton.onClick.RemoveListener(HandleBuyClicked);
                buyCardButton.onClick.AddListener(HandleBuyClicked);
            }
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(CloseMarket);
                closeButton.onClick.AddListener(CloseMarket);
            }
        }

        private void ResolveReferences()
        {
            if (cardMarketRoot == null)
            {
                Transform t = FindSceneObjectByName("Card Market");
                if (t != null) cardMarketRoot = t.gameObject;
            }

            if (cardMarketRoot != null)
            {
                if (marketContent == null)
                {
                    marketContent = FindDescendant(cardMarketRoot.transform, "Content");
                }

                if (buyCardButton == null)
                {
                    Button[] buttons = cardMarketRoot.GetComponentsInChildren<Button>(true);
                    for (int i = 0; i < buttons.Length; i++)
                    {
                        TMP_Text txt = buttons[i].GetComponentInChildren<TMP_Text>(true);
                        if (txt != null && txt.text.Contains("BUY"))
                        {
                            buyCardButton = buttons[i];
                            buyCardText = txt;
                        }
                        else if (closeButton == null && buttons[i] != buyCardButton)
                        {
                            closeButton = buttons[i];
                        }
                    }
                }
            }

            if (boardNotifier == null)
            {
                boardNotifier = FindFirstObjectByType<BoardNotifier>(FindObjectsInactive.Include);
            }
        }

        private static Transform FindSceneObjectByName(string objectName)
        {
            Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == objectName) return all[i];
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
