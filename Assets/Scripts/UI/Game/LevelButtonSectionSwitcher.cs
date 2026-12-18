using Forest.GameSystem;
using UnityEngine;

namespace Forest.UI.Game
{
    [DisallowMultipleComponent]
    public sealed class LevelButtonSectionSwitcher : MonoBehaviour
    {
        [SerializeField] private GameObject level1Buttons;
        [SerializeField] private GameObject level2Buttons;
        [SerializeField] private GameObject level3Buttons;

        private void Awake()
        {
            ResolveContainers();
            RefreshForLevel(MatchSession.CurrentLevel);
        }

        private void OnEnable()
        {
            MatchSession.OnLevelChanged += RefreshForLevel;
            RefreshForLevel(MatchSession.CurrentLevel);
        }

        private void Start()
        {
            RefreshForLevel(MatchSession.CurrentLevel);
        }

        private void OnDisable()
        {
            MatchSession.OnLevelChanged -= RefreshForLevel;
        }

        public void RefreshForLevel(GameLevel level)
        {
            if (level1Buttons != null) level1Buttons.SetActive(level == GameLevel.Level1);
            if (level2Buttons != null) level2Buttons.SetActive(level == GameLevel.Level2);
            if (level3Buttons != null) level3Buttons.SetActive(level == GameLevel.Level3);
        }

        private void ResolveContainers()
        {
            if (level1Buttons == null)
            {
                Transform t = transform.Find("Level 1 Buttons");
                if (t != null) level1Buttons = t.gameObject;
            }
            if (level2Buttons == null)
            {
                Transform t = transform.Find("Level 2 Buttons");
                if (t != null) level2Buttons = t.gameObject;
            }
            if (level3Buttons == null)
            {
                Transform t = transform.Find("Level 3 Buttons");
                if (t != null) level3Buttons = t.gameObject;
            }
        }
    }
}
