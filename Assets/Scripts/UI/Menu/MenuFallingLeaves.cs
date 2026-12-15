using UnityEngine;
using UnityEngine.UI;

namespace Forest.UI.Menu
{
    [DisallowMultipleComponent]
    public sealed class MenuFallingLeaves : MonoBehaviour
    {
        private struct LeafState
        {
            public RectTransform rect;
            public CanvasGroup group;
            public bool active;
            public float baseX;
            public float y;
            public float fallSpeed;
            public float swayAmp;
            public float swayFreq;
            public float swayPhase;
            public float spinSpeed;
            public float angle;
        }

        [Header("Leaf Visuals")]
        [SerializeField] private Sprite[] leafSprites = new Sprite[0];
        [SerializeField] private Transform leavesParent;
        [SerializeField] private Vector2 leafSize = new Vector2(48f, 48f);
        [SerializeField] private int poolSize = 12;

        [Header("Spawn Timing")]
        [SerializeField] private float minInterval = 3f;
        [SerializeField] private float maxInterval = 4f;
        [SerializeField] private int minBurstCount = 1;
        [SerializeField] private int maxBurstCount = 3;

        [Header("Bounds & Motion (Anchored)")]
        [SerializeField] private float spawnY = 1050f;
        [SerializeField] private float endY = -1050f;
        [SerializeField] private float fadeDistance = 160f;
        [SerializeField] private float minX = -420f;
        [SerializeField] private float maxX = 420f;
        [SerializeField] private float minFallSpeed = 75f;
        [SerializeField] private float maxFallSpeed = 135f;
        [SerializeField] private float minSwayAmp = 28f;
        [SerializeField] private float maxSwayAmp = 65f;
        [SerializeField] private float minSwayFreq = 1.2f;
        [SerializeField] private float maxSwayFreq = 2.4f;
        [SerializeField] private float maxSpinSpeed = 95f;

        private LeafState[] _pool;
        private float _spawnTimer;

        private void Awake()
        {
            Transform parent = leavesParent != null ? leavesParent : transform;
            int count = Mathf.Max(3, poolSize);
            _pool = new LeafState[count];

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject($"FallingLeaf_{i}", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                go.transform.SetParent(parent, false);

                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;

                var rect = go.GetComponent<RectTransform>();
                rect.sizeDelta = leafSize;

                var cg = go.GetComponent<CanvasGroup>();
                cg.blocksRaycasts = false;
                cg.interactable = false;

                go.SetActive(false);
                _pool[i] = new LeafState { rect = rect, group = cg, active = false };
            }

            _spawnTimer = 0.6f;
        }

        private void Update()
        {
            if (_pool == null) return;

            float dt = Time.deltaTime;
            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = Random.Range(minInterval, Mathf.Max(minInterval, maxInterval));
                int burst = Random.Range(minBurstCount, Mathf.Max(minBurstCount, maxBurstCount) + 1);
                for (int b = 0; b < burst; b++)
                {
                    SpawnOneLeaf();
                }
            }

            for (int i = 0; i < _pool.Length; i++)
            {
                if (!_pool[i].active) continue;

                ref LeafState leaf = ref _pool[i];
                leaf.y -= leaf.fallSpeed * dt;
                leaf.swayPhase += leaf.swayFreq * dt;
                leaf.angle += leaf.spinSpeed * dt;

                float x = leaf.baseX + Mathf.Sin(leaf.swayPhase) * leaf.swayAmp;
                leaf.rect.anchoredPosition = new Vector2(x, leaf.y);
                leaf.rect.localRotation = Quaternion.Euler(0f, 0f, leaf.angle);

                float distToEnd = leaf.y - endY;
                if (fadeDistance > 0f && distToEnd < fadeDistance)
                {
                    leaf.group.alpha = Mathf.Clamp01(distToEnd / fadeDistance);
                }

                if (leaf.y <= endY)
                {
                    leaf.active = false;
                    leaf.rect.gameObject.SetActive(false);
                }
            }
        }

        private void SpawnOneLeaf()
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                if (_pool[i].active) continue;

                ref LeafState leaf = ref _pool[i];
                leaf.active = true;
                leaf.baseX = Random.Range(minX, maxX);
                leaf.y = spawnY + Random.Range(0f, 90f);
                leaf.fallSpeed = Random.Range(minFallSpeed, Mathf.Max(minFallSpeed, maxFallSpeed));
                leaf.swayAmp = Random.Range(minSwayAmp, Mathf.Max(minSwayAmp, maxSwayAmp));
                leaf.swayFreq = Random.Range(minSwayFreq, Mathf.Max(minSwayFreq, maxSwayFreq));
                leaf.swayPhase = Random.Range(0f, Mathf.PI * 2f);
                leaf.spinSpeed = Random.value < 0.65f ? Random.Range(-maxSpinSpeed, maxSpinSpeed) : 0f;
                leaf.angle = Random.Range(0f, 360f);

                if (leafSprites != null && leafSprites.Length > 0)
                {
                    Image img = leaf.rect.GetComponent<Image>();
                    Sprite sprite = leafSprites[Random.Range(0, leafSprites.Length)];
                    if (img != null && sprite != null) img.sprite = sprite;
                }

                float scale = Random.Range(0.75f, 1.15f);
                leaf.rect.localScale = new Vector3(scale, scale, 1f);
                leaf.rect.anchoredPosition = new Vector2(leaf.baseX, leaf.y);
                leaf.group.alpha = 1f;
                leaf.rect.gameObject.SetActive(true);
                return;
            }
        }
    }
}
