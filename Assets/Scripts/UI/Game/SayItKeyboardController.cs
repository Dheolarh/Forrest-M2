using System;
using System.Text;
using DG.Tweening;
using Forest.Board;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Forest.UI.Game
{
    public sealed class SayItKeyboardController : MonoBehaviour
    {
        private const string WrongSentenceMessage = "That was wrong, try again";

        [Header("Frame & Display")]
        [SerializeField] private GameObject frameRoot;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private TMP_Text scrambledSentenceText;
        [SerializeField] private TMP_Text inputSentenceText;

        [Header("Buttons")]
        [SerializeField] private Button cancelButton;
        [SerializeField] private Button sendButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button backspaceButton;
        [SerializeField] private Transform keyboardContainer;

        [Header("Animation")]
        [SerializeField] private float popDuration = 0.22f;
        [SerializeField] private float startScale = 0.85f;

        private readonly StringBuilder _inputBuffer = new StringBuilder(128);
        private string _targetSentence = string.Empty;
        private Action<bool> _onCompleted;
        private bool _isInitialized;
        private bool _isClosing;
        private CanvasGroup _canvasGroup;
        private Vector3 _restingScale = Vector3.one;
        private Sequence _popSequence;

        private void Awake()
        {
            InitializeIfNeeded();
            GameObject root = GetRoot();
            if (root != null && root.activeSelf && _onCompleted == null)
            {
                root.SetActive(false);
            }
        }

        public void OpenChallenge(string word, string targetSentence, string scrambledSentence, Action<bool> onCompleted)
        {
            InitializeIfNeeded();

            _isClosing = false;
            _targetSentence = targetSentence ?? string.Empty;
            _onCompleted = onCompleted;
            _inputBuffer.Clear();

            if (promptText != null)
            {
                promptText.text = $"SAY A SENTENCE WITH {word.ToUpperInvariant()}";
            }

            if (scrambledSentenceText != null)
            {
                scrambledSentenceText.text = scrambledSentence ?? string.Empty;
            }

            RefreshInputDisplay();

            GameObject root = GetRoot();
            if (root != null)
            {
                PlayOpenAnimation(root);
            }
        }

        public void AppendCharacter(string label)
        {
            if (string.IsNullOrEmpty(label))
            {
                return;
            }

            string trimmed = label.Trim();
            if (string.Equals(trimmed, "SPACE", StringComparison.OrdinalIgnoreCase))
            {
                if (_inputBuffer.Length > 0 && _inputBuffer[_inputBuffer.Length - 1] != ' ')
                {
                    _inputBuffer.Append(' ');
                }
            }
            else if (IsBackspaceLabel(trimmed))
            {
                Backspace();
                return;
            }
            else if (trimmed.Length == 1)
            {
                char ch = trimmed[0];
                if (char.IsLetter(ch))
                {
                    ch = _inputBuffer.Length == 0
                        ? char.ToUpperInvariant(ch)
                        : char.ToLowerInvariant(ch);
                }

                _inputBuffer.Append(ch);
            }
            else
            {
                _inputBuffer.Append(trimmed.ToLowerInvariant());
            }

            RefreshInputDisplay();
        }

        public void Backspace()
        {
            if (_inputBuffer.Length == 0)
            {
                return;
            }

            _inputBuffer.Length--;
            RefreshInputDisplay();
        }

        private void HandleSendClicked()
        {
            string typed = _inputBuffer.ToString();
            if (SayItSentenceBank.IsCorrectSentence(typed, _targetSentence))
            {
                CompleteChallenge(true);
            }
            else if (promptText != null)
            {
                promptText.text = WrongSentenceMessage;
            }
        }

        private void HandleCancelOrCloseClicked()
        {
            CompleteChallenge(false);
        }

        private void CompleteChallenge(bool saidSentence)
        {
            if (_isClosing)
            {
                return;
            }

            _isClosing = true;
            Action<bool> callback = _onCompleted;
            _onCompleted = null;
            _targetSentence = string.Empty;
            _inputBuffer.Clear();

            GameObject root = GetRoot();
            if (root == null)
            {
                _isClosing = false;
                callback?.Invoke(saidSentence);
                return;
            }

            PlayCloseAnimation(root, () =>
            {
                _isClosing = false;
                callback?.Invoke(saidSentence);
            });
        }

        private void PlayOpenAnimation(GameObject root)
        {
            _popSequence?.Kill();

            Transform rootTransform = root.transform;
            if (_canvasGroup == null && !root.TryGetComponent(out _canvasGroup))
            {
                _canvasGroup = root.AddComponent<CanvasGroup>();
            }

            root.SetActive(true);
            rootTransform.localScale = _restingScale * startScale;
            _canvasGroup.alpha = 0f;
            _canvasGroup.interactable = true;
            _canvasGroup.blocksRaycasts = true;

            _popSequence = DOTween.Sequence()
                .SetUpdate(true)
                .Join(rootTransform.DOScale(_restingScale, popDuration).SetEase(Ease.OutBack))
                .Join(_canvasGroup.DOFade(1f, popDuration * 0.7f));
        }

        private void PlayCloseAnimation(GameObject root, Action onClosed)
        {
            _popSequence?.Kill();

            Transform rootTransform = root.transform;
            if (_canvasGroup == null && !root.TryGetComponent(out _canvasGroup))
            {
                _canvasGroup = root.AddComponent<CanvasGroup>();
            }

            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;

            float closeDuration = popDuration * 0.75f;
            _popSequence = DOTween.Sequence()
                .SetUpdate(true)
                .Join(rootTransform.DOScale(_restingScale * startScale, closeDuration).SetEase(Ease.InBack))
                .Join(_canvasGroup.DOFade(0f, closeDuration))
                .OnComplete(() =>
                {
                    rootTransform.localScale = _restingScale;
                    _canvasGroup.alpha = 1f;
                    _canvasGroup.interactable = true;
                    _canvasGroup.blocksRaycasts = true;
                    root.SetActive(false);
                    onClosed?.Invoke();
                });
        }

        private void OnDestroy()
        {
            _popSequence?.Kill();
        }

        private void RefreshInputDisplay()
        {
            if (inputSentenceText != null)
            {
                inputSentenceText.text = _inputBuffer.ToString();
            }
        }

        private GameObject GetRoot()
        {
            return frameRoot != null ? frameRoot : gameObject;
        }

        private void InitializeIfNeeded()
        {
            if (_isInitialized)
            {
                return;
            }

            _isInitialized = true;
            GameObject root = GetRoot();
            if (root != null)
            {
                _restingScale = root.transform.localScale;
                if (_restingScale == Vector3.zero)
                {
                    _restingScale = Vector3.one;
                }
            }

            AutoWireMissingReferences();

            if (cancelButton != null)
            {
                cancelButton.onClick.AddListener(HandleCancelOrCloseClicked);
            }

            if (closeButton != null && closeButton != cancelButton)
            {
                closeButton.onClick.AddListener(HandleCancelOrCloseClicked);
            }

            if (sendButton != null)
            {
                sendButton.onClick.AddListener(HandleSendClicked);
            }

            if (backspaceButton != null)
            {
                backspaceButton.onClick.AddListener(Backspace);
            }

            WireKeyboardButtons();
        }

        private void WireKeyboardButtons()
        {
            if (keyboardContainer == null)
            {
                return;
            }

            Button[] keys = keyboardContainer.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < keys.Length; i++)
            {
                Button keyButton = keys[i];
                if (keyButton == null ||
                    keyButton == cancelButton ||
                    keyButton == sendButton ||
                    keyButton == closeButton ||
                    keyButton == backspaceButton)
                {
                    continue;
                }

                TMP_Text keyLabel = keyButton.GetComponentInChildren<TMP_Text>(true);
                string label = keyLabel != null && !string.IsNullOrWhiteSpace(keyLabel.text)
                    ? keyLabel.text
                    : keyButton.name;

                if (IsBackspaceLabel(keyButton.name) || IsBackspaceLabel(label))
                {
                    keyButton.onClick.AddListener(Backspace);
                }
                else
                {
                    keyButton.onClick.AddListener(() => AppendCharacter(label));
                }
            }
        }

        private void AutoWireMissingReferences()
        {
            Transform rootTransform = GetRoot().transform;

            if (promptText == null)
            {
                Transform wordNode = rootTransform.Find("Word/Text (TMP)") ?? rootTransform.Find("Word");
                if (wordNode != null)
                {
                    promptText = wordNode.GetComponentInChildren<TMP_Text>(true);
                }
            }

            if (scrambledSentenceText == null)
            {
                Transform scrambledNode = rootTransform.Find("Scrambled Sentence");
                if (scrambledNode != null)
                {
                    scrambledSentenceText = scrambledNode.GetComponentInChildren<TMP_Text>(true);
                }
            }

            if (inputSentenceText == null)
            {
                Transform inputNode = rootTransform.Find("InputBox/Unscrambled Sentence");
                if (inputNode != null)
                {
                    inputSentenceText = inputNode.GetComponentInChildren<TMP_Text>(true);
                }
            }

            if (cancelButton == null)
            {
                Transform cancelNode = rootTransform.Find("InputBox/Cancel");
                if (cancelNode != null)
                {
                    cancelButton = cancelNode.GetComponent<Button>();
                }
            }

            if (sendButton == null)
            {
                Transform sendNode = rootTransform.Find("InputBox/Send");
                if (sendNode != null)
                {
                    sendButton = sendNode.GetComponent<Button>();
                }
            }

            if (keyboardContainer == null)
            {
                keyboardContainer = rootTransform.Find("Keyboard");
            }
        }

        private static bool IsBackspaceLabel(string label)
        {
            return string.Equals(label, "DEL", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(label, "BACK", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(label, "BACKSPACE", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(label, "<-", StringComparison.Ordinal) ||
                   string.Equals(label, "⌫", StringComparison.Ordinal);
        }
    }
}
