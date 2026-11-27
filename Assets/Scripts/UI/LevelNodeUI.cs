using System;
using TMPro;
using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Robbery Bob-style level pin node on the Level Select map.
    /// Shows unlocked/locked state (with padlock icon) and 0-3 earned stars below the node.
    /// </summary>
    public class LevelNodeUI : MonoBehaviour
    {
        [Header("Level Identity")]
        [Tooltip("1-based progression order: 1 = Tutorial, 2 = Level 1 (Paul's House), 3 = Level 2 (MJ's House), etc.")]
        [SerializeField] private int levelIndex = 1;
        [Tooltip("Short text shown inside the map pin (e.g. 'T' for Tutorial, '1', '2', '3', '4').")]
        [SerializeField] private string pinShortLabel = "T";
        [SerializeField] private string levelDisplayName = "Tutorial";
        [SerializeField] private string gameplaySceneName = "Tutorial";

        [Header("UI References")]
        [SerializeField] private UnityEngine.UI.Button nodeButton;
        [SerializeField] private UnityEngine.UI.Image pinImage;
        [SerializeField] private TextMeshProUGUI levelNumberText;
        [SerializeField] private TextMeshProUGUI levelNameText;
        [SerializeField] private GameObject lockIconObject;
        [SerializeField] private UnityEngine.UI.Image[] starImages = new UnityEngine.UI.Image[3];
        [SerializeField] private Sprite starFilledSprite;
        [SerializeField] private Sprite starEmptySprite;

        public int LevelIndex => levelIndex;
        public string LevelDisplayName => levelDisplayName;
        public string GameplaySceneName => gameplaySceneName;
        public bool IsUnlocked { get; private set; }
        public int EarnedStars { get; private set; }

        private Action<LevelNodeUI> onSelected;

        private static readonly Color UnlockedPinColor = new Color(0.20f, 0.72f, 0.38f, 1f);
        private static readonly Color CompletedPinColor = new Color(0.95f, 0.72f, 0.16f, 1f);
        private static readonly Color LockedPinColor = new Color(0.32f, 0.35f, 0.40f, 0.94f);

        private void Awake()
        {
            if (nodeButton != null)
            {
                nodeButton.onClick.AddListener(HandleClicked);
            }
        }

        private void OnDestroy()
        {
            if (nodeButton != null)
            {
                nodeButton.onClick.RemoveListener(HandleClicked);
            }
        }

        public void Initialize(Action<LevelNodeUI> selectCallback)
        {
            onSelected = selectCallback;
            RefreshVisuals();
        }

        public void RefreshVisuals()
        {
            IsUnlocked = LevelProgressionManager.IsLevelUnlocked(levelIndex);
            EarnedStars = LevelProgressionManager.GetBestStars(levelIndex);

            if (nodeButton != null)
            {
                nodeButton.interactable = IsUnlocked;
            }

            if (pinImage != null)
            {
                if (!IsUnlocked) pinImage.color = LockedPinColor;
                else pinImage.color = EarnedStars >= 1 ? CompletedPinColor : UnlockedPinColor;
            }

            if (levelNumberText != null)
            {
                levelNumberText.gameObject.SetActive(IsUnlocked);
                levelNumberText.text = string.IsNullOrWhiteSpace(pinShortLabel)
                    ? levelIndex.ToString()
                    : pinShortLabel;
            }

            if (lockIconObject != null)
            {
                lockIconObject.SetActive(!IsUnlocked);
            }

            if (levelNameText != null)
            {
                levelNameText.text = IsUnlocked
                    ? levelDisplayName
                    : $"{levelDisplayName}\n(Locked)";
                levelNameText.color = IsUnlocked
                    ? Color.white
                    : new Color(0.74f, 0.77f, 0.82f, 0.85f);
            }

            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] == null) continue;
                bool lit = IsUnlocked && i < EarnedStars;
                starImages[i].sprite = lit ? starFilledSprite : starEmptySprite;
                starImages[i].color = lit
                    ? Color.white
                    : (IsUnlocked ? new Color(0.55f, 0.58f, 0.64f, 0.85f) : new Color(0.35f, 0.38f, 0.42f, 0.55f));
            }
        }

        private void HandleClicked()
        {
            if (!IsUnlocked) return;
            onSelected?.Invoke(this);
        }
    }
}
