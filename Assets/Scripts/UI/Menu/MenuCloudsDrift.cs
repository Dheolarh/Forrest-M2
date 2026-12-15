using System;
using UnityEngine;

namespace Forest.UI.Menu
{
    [DisallowMultipleComponent]
    public sealed class MenuCloudsDrift : MonoBehaviour
    {
        [Serializable]
        public struct CloudItem
        {
            public RectTransform rect;
            public float speed;
        }

        [Header("Clouds")]
        [SerializeField] private CloudItem[] clouds;
        [SerializeField] private float defaultMinSpeed = 14f;
        [SerializeField] private float defaultMaxSpeed = 28f;

        [Header("Bounds (Anchored X)")]
        [SerializeField] private float startX = -900f;
        [SerializeField] private float endX = 900f;
        [SerializeField] private bool moveRight = true;

        private float[] _resolvedSpeeds;

        private void Awake()
        {
            if (clouds == null) return;

            _resolvedSpeeds = new float[clouds.Length];
            for (int i = 0; i < clouds.Length; i++)
            {
                float s = clouds[i].speed > 0f
                    ? clouds[i].speed
                    : UnityEngine.Random.Range(defaultMinSpeed, Mathf.Max(defaultMinSpeed, defaultMaxSpeed));
                _resolvedSpeeds[i] = s;
            }
        }

        private void Update()
        {
            if (clouds == null || _resolvedSpeeds == null) return;

            float dt = Time.deltaTime;
            float dir = moveRight ? 1f : -1f;

            for (int i = 0; i < clouds.Length; i++)
            {
                RectTransform rect = clouds[i].rect;
                if (rect == null) continue;

                Vector2 pos = rect.anchoredPosition;
                pos.x += _resolvedSpeeds[i] * dir * dt;

                if (moveRight && pos.x >= endX)
                {
                    pos.x = startX;
                }
                else if (!moveRight && pos.x <= startX)
                {
                    pos.x = endX;
                }

                rect.anchoredPosition = pos;
            }
        }
    }
}
