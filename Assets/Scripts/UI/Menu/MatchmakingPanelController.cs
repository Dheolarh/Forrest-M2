using DG.Tweening;
using Forest.GameSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Forest.UI.Menu
{
    [DisallowMultipleComponent]
    public sealed class MatchmakingPanelController : MonoBehaviour
    {
        [Header("Player & Opponent UI")]
        [SerializeField] private Image playerAvatarImage;
        [SerializeField] private Image playerBackgroundImage;
        [SerializeField] private Image opponentAvatarImage;
        [SerializeField] private Image opponentBackgroundImage;
        [SerializeField] private Color[] bgColorPalette = new Color[0];
        [SerializeField] private Sprite dummyAvatarSprite;
        [SerializeField] private TMP_Text statusTitleText;
        [SerializeField] private TMP_Text searchingStatusText;

        [Header("Searching Animations")]
        [SerializeField] private RectTransform searchIconRect;
        [SerializeField] private float orbitRadius = 18f;
        [SerializeField] private float orbitSpeed = 4.5f;

        [SerializeField] private Image opponentRingImage;
        [SerializeField] private Color ringWaveColorA = new Color(0.18f, 0.85f, 0.35f, 1f);
        [SerializeField] private Color ringWaveColorB = new Color(0.45f, 0.98f, 0.58f, 0.55f);
        [SerializeField] private float ringWaveDuration = 0.65f;

        [SerializeField] private RectTransform[] searchingDots = new RectTransform[3];
        [SerializeField] private Color dotActiveColor = new Color(0.92f, 0.52f, 0.16f, 1f);
        [SerializeField] private Color dotIdleColor = new Color(0.92f, 0.80f, 0.66f, 1f);

        [Header("Match Found Reveal Sequence")]
        [SerializeField] private GameObject footerObject;
        [SerializeField] private GameObject bigTextObject;
        [SerializeField] private GameObject smallTextObject;
        [SerializeField] private RectTransform playersSectionRect;
        [SerializeField] private float playersSearchY = -200f;
        [SerializeField] private float playersFoundY = 0f;
        [SerializeField] private GameObject informationSection;
        [SerializeField] private RectTransform versusImageRect;

        [Header("Player & Opponent Info Boxes")]
        [SerializeField] private RectTransform playerNameBox;
        [SerializeField] private TMP_Text playerNameText;
        [SerializeField] private RectTransform opponentNameBox;
        [SerializeField] private TMP_Text opponentNameText;

        [SerializeField] private RectTransform playerAgeBox;
        [SerializeField] private TMP_Text playerAgeText;
        [SerializeField] private RectTransform opponentAgeBox;
        [SerializeField] private TMP_Text opponentAgeText;

        [SerializeField] private RectTransform playerLikesBox;
        [SerializeField] private Image playerLikesIcon;
        [SerializeField] private RectTransform opponentLikesBox;
        [SerializeField] private Image opponentLikesIcon;

        [SerializeField] private RectTransform playerDislikesBox;
        [SerializeField] private Image playerDislikesIcon;
        [SerializeField] private RectTransform opponentDislikesBox;
        [SerializeField] private Image opponentDislikesIcon;

        [Header("Likes & Dislikes Sprites")]
        [SerializeField] private Sprite[] likesSprites = new Sprite[0];
        [SerializeField] private Sprite[] dislikesSprites = new Sprite[0];

        private Color _playerBgColor = Color.white;
        private Color _opponentSearchingColor = Color.white;
        private Vector2 _searchIconCenter;
        private bool _hasSearchIconCenter;
        private float _orbitAngle;
        private bool _isSearching;
        private Sequence _ringSequence;
        private Sequence _dotsSequence;
        private Tween _avatarSwapTween;
        private Sequence _foundSequence;

        public float FoundRevealDuration => 6f;

        private void Awake()
        {
            if (searchIconRect != null)
            {
                _searchIconCenter = searchIconRect.anchoredPosition;
                _hasSearchIconCenter = true;
            }

            if (dummyAvatarSprite == null && opponentAvatarImage != null)
            {
                dummyAvatarSprite = opponentAvatarImage.sprite;
            }
        }

        private void OnDisable()
        {
            StopSearchingAnimations();
            _foundSequence?.Kill();
            _foundSequence = null;
        }

        private void OnDestroy()
        {
            StopSearchingAnimations();
            _avatarSwapTween?.Kill();
            _foundSequence?.Kill();
        }

        private void Update()
        {
            if (!_isSearching || searchIconRect == null || !_hasSearchIconCenter)
            {
                return;
            }

            _orbitAngle += Time.unscaledDeltaTime * orbitSpeed;
            float x = Mathf.Cos(_orbitAngle) * orbitRadius;
            float y = Mathf.Sin(_orbitAngle) * orbitRadius;
            searchIconRect.anchoredPosition = _searchIconCenter + new Vector2(x, y);
        }

        public Color PlayerBgColor => _playerBgColor;
        public Sprite PlayerAvatarSprite => playerAvatarImage != null ? playerAvatarImage.sprite : null;

        public void BeginSearching(Sprite localPlayerAvatar = null)
        {
            _foundSequence?.Kill();
            _foundSequence = null;

            if (footerObject != null) footerObject.SetActive(true);
            if (searchIconRect != null) searchIconRect.gameObject.SetActive(true);
            if (bigTextObject != null) bigTextObject.SetActive(true);
            if (smallTextObject != null) smallTextObject.SetActive(true);
            if (informationSection != null) informationSection.SetActive(false);
            if (versusImageRect != null) versusImageRect.gameObject.SetActive(false);

            if (playersSectionRect != null)
            {
                Vector2 pos = playersSectionRect.anchoredPosition;
                pos.y = playersSearchY;
                playersSectionRect.anchoredPosition = pos;
            }

            if (localPlayerAvatar != null && playerAvatarImage != null)
            {
                playerAvatarImage.sprite = localPlayerAvatar;
            }

            _playerBgColor = PickRandomBgColor(exclude: Color.clear);
            if (playerBackgroundImage != null)
            {
                playerBackgroundImage.color = _playerBgColor;
            }

            if (opponentAvatarImage != null && dummyAvatarSprite != null)
            {
                opponentAvatarImage.sprite = dummyAvatarSprite;
                opponentAvatarImage.transform.localScale = Vector3.one;
            }

            _opponentSearchingColor = PickRandomBgColor(exclude: _playerBgColor);
            if (opponentBackgroundImage != null)
            {
                opponentBackgroundImage.color = _opponentSearchingColor;
            }

            if (statusTitleText != null) statusTitleText.text = "Finding a Player...";
            if (searchingStatusText != null) searchingStatusText.text = "Wait here! We are looking for a friend.";

            _isSearching = true;
            _orbitAngle = 0f;
            StartRingWaveAnimation();
            StartDotsAnimation();
        }

        public void ShowOpponentFound(MatchPlayerInfo localPlayer, MatchPlayerInfo aiOpponent)
        {
            StopSearchingAnimations();

            if (footerObject != null) footerObject.SetActive(false);
            if (searchIconRect != null) searchIconRect.gameObject.SetActive(false);

            if (statusTitleText != null) statusTitleText.text = "Player Found!";
            if (searchingStatusText != null && aiOpponent != null)
            {
                searchingStatusText.text = $"You will play with {aiOpponent.playerName}!";
            }

            Color foundColor = PickRandomBgColor(exclude: _opponentSearchingColor);
            if (aiOpponent != null)
            {
                aiOpponent.avatarBgColor = foundColor;
            }

            if (opponentBackgroundImage != null)
            {
                opponentBackgroundImage.DOColor(foundColor, 0.3f).SetEase(Ease.OutCubic).SetUpdate(true);
            }

            if (opponentAvatarImage != null && aiOpponent != null && aiOpponent.avatar != null)
            {
                _avatarSwapTween?.Kill();
                _avatarSwapTween = DOTween.Sequence()
                    .SetUpdate(true)
                    .Append(opponentAvatarImage.transform.DOScale(0f, 0.14f).SetEase(Ease.InBack))
                    .AppendCallback(() =>
                    {
                        if (opponentAvatarImage != null)
                        {
                            opponentAvatarImage.sprite = aiOpponent.avatar;
                        }
                    })
                    .Append(opponentAvatarImage.transform.DOScale(1f, 0.24f).SetEase(Ease.OutBack));
            }

            PopulateInfoBoxes(localPlayer, aiOpponent);
            PlayFoundRevealSequence();
        }

        private void PopulateInfoBoxes(MatchPlayerInfo localPlayer, MatchPlayerInfo aiOpponent)
        {
            if (playerNameText != null && localPlayer != null)
            {
                playerNameText.text = localPlayer.playerName.ToUpperInvariant();
            }
            if (opponentNameText != null && aiOpponent != null)
            {
                opponentNameText.text = aiOpponent.playerName.ToUpperInvariant();
            }

            if (playerAgeText != null && localPlayer != null)
            {
                playerAgeText.text = $"AGE: {localPlayer.age:00}";
            }
            if (opponentAgeText != null && aiOpponent != null)
            {
                opponentAgeText.text = $"AGE: {aiOpponent.age:00}";
            }

            AssignRandomSprite(playerLikesIcon, likesSprites);
            AssignRandomSprite(opponentLikesIcon, likesSprites);
            AssignRandomSprite(playerDislikesIcon, dislikesSprites);
            AssignRandomSprite(opponentDislikesIcon, dislikesSprites);
        }

        private static void AssignRandomSprite(Image target, Sprite[] pool)
        {
            if (target == null || pool == null || pool.Length == 0) return;
            Sprite chosen = pool[Random.Range(0, pool.Length)];
            if (chosen != null) target.sprite = chosen;
        }

        private void PlayFoundRevealSequence()
        {
            _foundSequence?.Kill();

            PreparePopBox(playerNameBox);
            PreparePopBox(opponentNameBox);
            PreparePopBox(playerAgeBox);
            PreparePopBox(opponentAgeBox);
            PreparePopBox(playerLikesBox);
            PreparePopBox(opponentLikesBox);
            PreparePopBox(playerDislikesBox);
            PreparePopBox(opponentDislikesBox);

            if (versusImageRect != null)
            {
                versusImageRect.localScale = Vector3.zero;
                versusImageRect.gameObject.SetActive(false);
            }

            _foundSequence = DOTween.Sequence().SetUpdate(true);

            // After 1.0s: hide Big/Small text and slide Players Y from -200 to 0
            _foundSequence.AppendInterval(1f);
            _foundSequence.AppendCallback(() =>
            {
                if (bigTextObject != null) bigTextObject.SetActive(false);
                if (smallTextObject != null) smallTextObject.SetActive(false);
            });

            if (playersSectionRect != null)
            {
                _foundSequence.Append(playersSectionRect.DOAnchorPosY(playersFoundY, 0.35f).SetEase(Ease.OutCubic));
            }

            _foundSequence.AppendCallback(() =>
            {
                if (informationSection != null) informationSection.SetActive(true);
            });

            // Pop in rows one by one: Names -> Ages -> Likes -> Dislikes -> Versus
            AppendPopPair(_foundSequence, playerNameBox, opponentNameBox, 0.16f);
            AppendPopPair(_foundSequence, playerAgeBox, opponentAgeBox, 0.16f);
            AppendPopPair(_foundSequence, playerLikesBox, opponentLikesBox, 0.16f);
            AppendPopPair(_foundSequence, playerDislikesBox, opponentDislikesBox, 0.16f);

            if (versusImageRect != null)
            {
                _foundSequence.AppendCallback(() => versusImageRect.gameObject.SetActive(true));
                _foundSequence.Append(versusImageRect.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack));
            }
        }

        private static void PreparePopBox(RectTransform box)
        {
            if (box != null) box.localScale = Vector3.zero;
        }

        private static void AppendPopPair(Sequence seq, RectTransform left, RectTransform right, float duration)
        {
            if (left == null && right == null) return;
            if (left != null && right != null)
            {
                seq.Append(left.DOScale(Vector3.one, duration).SetEase(Ease.OutBack));
                seq.Join(right.DOScale(Vector3.one, duration).SetEase(Ease.OutBack));
            }
            else if (left != null)
            {
                seq.Append(left.DOScale(Vector3.one, duration).SetEase(Ease.OutBack));
            }
            else
            {
                seq.Append(right.DOScale(Vector3.one, duration).SetEase(Ease.OutBack));
            }
        }

        public void StopSearchingAnimations()
        {
            _isSearching = false;
            _ringSequence?.Kill();
            _ringSequence = null;
            _dotsSequence?.Kill();
            _dotsSequence = null;

            if (searchIconRect != null && _hasSearchIconCenter)
            {
                searchIconRect.anchoredPosition = _searchIconCenter;
            }

            if (opponentRingImage != null)
            {
                opponentRingImage.transform.localScale = Vector3.one;
                opponentRingImage.color = ringWaveColorA;
            }
        }

        private Color PickRandomBgColor(Color exclude)
        {
            Color[] palette = (bgColorPalette != null && bgColorPalette.Length > 0)
                ? bgColorPalette
                : MatchPlayerInfo.AvatarBgPalette;

            if (palette.Length == 1)
            {
                Color single = palette[0];
                single.a = 1f;
                return single;
            }

            for (int attempt = 0; attempt < 6; attempt++)
            {
                Color picked = palette[Random.Range(0, palette.Length)];
                picked.a = 1f;
                if (picked != exclude) return picked;
            }

            Color fallback = palette[Random.Range(0, palette.Length)];
            fallback.a = 1f;
            return fallback;
        }

        private void StartRingWaveAnimation()
        {
            _ringSequence?.Kill();
            if (opponentRingImage == null) return;

            opponentRingImage.transform.localScale = Vector3.one;
            opponentRingImage.color = ringWaveColorA;

            _ringSequence = DOTween.Sequence()
                .SetUpdate(true)
                .Append(opponentRingImage.transform.DOScale(1.12f, ringWaveDuration).SetEase(Ease.InOutSine))
                .Join(opponentRingImage.DOColor(ringWaveColorB, ringWaveDuration).SetEase(Ease.InOutSine))
                .Append(opponentRingImage.transform.DOScale(1f, ringWaveDuration).SetEase(Ease.InOutSine))
                .Join(opponentRingImage.DOColor(ringWaveColorA, ringWaveDuration).SetEase(Ease.InOutSine))
                .SetLoops(-1);
        }

        private void StartDotsAnimation()
        {
            _dotsSequence?.Kill();
            if (searchingDots == null || searchingDots.Length == 0) return;

            _dotsSequence = DOTween.Sequence().SetUpdate(true);
            for (int i = 0; i < searchingDots.Length; i++)
            {
                RectTransform dot = searchingDots[i];
                if (dot == null) continue;

                dot.localScale = Vector3.one;
                Image dotImg = dot.GetComponent<Image>();
                if (dotImg != null) dotImg.color = dotIdleColor;

                float startTime = i * 0.18f;
                _dotsSequence.Insert(startTime, dot.DOScale(1.35f, 0.2f).SetEase(Ease.OutQuad));
                _dotsSequence.Insert(startTime + 0.2f, dot.DOScale(1f, 0.2f).SetEase(Ease.InQuad));
                if (dotImg != null)
                {
                    _dotsSequence.Insert(startTime, dotImg.DOColor(dotActiveColor, 0.2f));
                    _dotsSequence.Insert(startTime + 0.2f, dotImg.DOColor(dotIdleColor, 0.2f));
                }
            }

            _dotsSequence.SetLoops(-1);
        }
    }
}
