using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Unified Gameplay HUD displaying:
    /// 1. Top-Left: Settings Gear Icon button (clickable or ESC keybind via PauseMenuController)
    /// 2. Top-Center: Real-time elapsed stopwatch (counts UP from 00:00)
    /// 3. Top-Right: "Trash Collected : X" (total level goal and trash types hidden)
    /// 4. Right Side (below Top-Right): Carry capacity indicator ("0 / 3" up to "3/3 FULL")
    /// 5. Toast feedback for pickups, full hands, drop-offs, and dog bites
    /// </summary>
    public class TrashHUDController : MonoBehaviour
    {
        public static TrashHUDController Instance { get; private set; }

        [Header("Top-Right: Trash Collected (Goal Hidden)")]
        [SerializeField] private TextMeshProUGUI trashCountText;

        [Header("Top-Center: Real-Time Stopwatch")]
        [SerializeField] private GameObject timerPanel;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI starTimeGoalText;

        [Header("Right Side: Carry Capacity (3/3 FULL)")]
        [SerializeField] private GameObject carryPanel;
        [SerializeField] private TextMeshProUGUI carryCountText;
        [SerializeField] private TextMeshProUGUI carryStatusText;
        [SerializeField] private UnityEngine.UI.Image carryFillImage;
        [SerializeField] private UnityEngine.UI.Image carryPanelBorder;

        [Header("Toast Feedback")]
        [SerializeField] private GameObject toastContainer;
        [SerializeField] private UnityEngine.UI.Image toastBackground;
        [SerializeField] private TextMeshProUGUI toastText;
        [SerializeField] private float toastDuration = 2.2f;

        private TrashInventoryManager inventory;
        private LevelCollectionTimer levelTimer;
        private float toastHideTime;

        private static readonly Color ToastInfoColor = new Color(0.14f, 0.44f, 0.24f, 0.94f);
        private static readonly Color ToastWarnColor = new Color(0.72f, 0.18f, 0.18f, 0.96f);
        private static readonly Color TimerOkColor = Color.white;
        private static readonly Color TimerCloseColor = new Color(0.96f, 0.74f, 0.22f, 1f);
        private static readonly Color TimerOverColor = new Color(0.94f, 0.34f, 0.34f, 1f);
        private static readonly Color CarryNormalColor = new Color(0.24f, 0.72f, 0.88f, 1f);
        private static readonly Color CarryFullColor = new Color(0.92f, 0.32f, 0.24f, 1f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (toastContainer != null) toastContainer.SetActive(false);
        }

        private void Start()
        {
            SubscribeToInventory();
            SubscribeToTimer();
            RefreshHUD();
        }

        private void OnEnable()
        {
            SubscribeToInventory();
            SubscribeToTimer();
            RefreshHUD();
        }

        private void OnDisable()
        {
            UnsubscribeFromInventory();
            UnsubscribeFromTimer();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            UnsubscribeFromInventory();
            UnsubscribeFromTimer();
        }

        private void Update()
        {
            // Stay continuously synced even if TrashInventoryManager is created after HUD Start
            if (TrashInventoryManager.Instance != null && inventory != TrashInventoryManager.Instance)
            {
                UnsubscribeFromInventory();
                SubscribeToInventory();
                RefreshHUD();
            }

            if (levelTimer == null && LevelCollectionTimer.Instance != null)
            {
                SubscribeToTimer();
            }

            if (toastContainer != null && toastContainer.activeSelf && Time.time >= toastHideTime)
            {
                toastContainer.SetActive(false);
            }
        }

        private void SubscribeToInventory()
        {
            if (inventory != null) return;

            inventory = TrashInventoryManager.EnsureInstance();
            if (inventory == null) return;

            inventory.OnInventoryChanged += RefreshHUD;
            inventory.OnTrashCollected += HandleTrashCollected;
            inventory.OnTrashDeposited += HandleTrashDeposited;
            inventory.OnTrashLost += HandleTrashLost;
            inventory.OnCarryFull += HandleCarryFull;
            RefreshHUD();
        }

        private void UnsubscribeFromInventory()
        {
            if (inventory == null) return;

            inventory.OnInventoryChanged -= RefreshHUD;
            inventory.OnTrashCollected -= HandleTrashCollected;
            inventory.OnTrashDeposited -= HandleTrashDeposited;
            inventory.OnTrashLost -= HandleTrashLost;
            inventory.OnCarryFull -= HandleCarryFull;
            inventory = null;
        }

        private void SubscribeToTimer()
        {
            if (levelTimer != null) return;
            levelTimer = LevelCollectionTimer.Instance != null
                ? LevelCollectionTimer.Instance
                : FindFirstObjectByType<LevelCollectionTimer>();

            if (timerPanel != null)
            {
                timerPanel.SetActive(true);
            }

            if (levelTimer != null)
            {
                levelTimer.OnTimerUpdated += HandleTimerUpdated;
                HandleTimerUpdated(levelTimer.ElapsedTime, levelTimer.StarTimeLimitSeconds);
            }
            else
            {
                HandleTimerUpdated(0f, ShopUpgradesManager.StarTimeLimitSeconds);
            }
        }

        private void UnsubscribeFromTimer()
        {
            if (levelTimer == null) return;
            levelTimer.OnTimerUpdated -= HandleTimerUpdated;
            levelTimer = null;
        }

        private void HandleTimerUpdated(float elapsedSeconds, float starLimitSeconds)
        {
            if (timerPanel != null && !timerPanel.activeSelf)
            {
                timerPanel.SetActive(true);
            }

            if (timerText != null)
            {
                timerText.text = LevelCollectionTimer.FormatTime(elapsedSeconds);
                if (elapsedSeconds > starLimitSeconds)
                {
                    timerText.color = TimerOverColor;
                }
                else if (starLimitSeconds - elapsedSeconds <= 10f)
                {
                    timerText.color = TimerCloseColor;
                }
                else
                {
                    timerText.color = TimerOkColor;
                }
            }

            if (starTimeGoalText != null)
            {
                bool over = elapsedSeconds > starLimitSeconds;
                starTimeGoalText.text = over
                    ? $"STAR TIME PASSED ({LevelCollectionTimer.FormatTime(starLimitSeconds)})"
                    : $"STAR GOAL: UNDER {LevelCollectionTimer.FormatTime(starLimitSeconds)}";
                starTimeGoalText.color = over ? TimerOverColor : new Color(0.70f, 0.86f, 0.96f, 1f);
            }
        }

        public void RefreshHUD()
        {
            if (inventory == null) inventory = TrashInventoryManager.Instance;
            if (inventory == null) return;

            // Top-Left: Trash Collected ONLY (total goal hidden, trash types hidden)
            if (trashCountText != null)
            {
                trashCountText.text = $"Trash Collected : {inventory.CollectedCount}";
            }

            // Right Side: Carried capacity (e.g., "0 / 3", "3 / 3 FULL")
            int carried = inventory.CarriedCount;
            int maxCarry = inventory.MaxCarryCapacity;
            bool isFull = carried >= maxCarry;

            if (carryCountText != null)
            {
                carryCountText.text = isFull
                    ? $"{carried}/{maxCarry} FULL"
                    : $"{carried} / {maxCarry}";
                carryCountText.color = isFull ? CarryFullColor : Color.white;
            }

            if (carryStatusText != null)
            {
                carryStatusText.text = isFull
                    ? $"CARRIED FULL! Drop off [{GameSettingsManager.InteractKey}]"
                    : "CARRIED TRASH";
                carryStatusText.color = isFull ? new Color(1f, 0.80f, 0.36f, 1f) : new Color(0.74f, 0.84f, 0.94f, 1f);
            }

            if (carryFillImage != null)
            {
                carryFillImage.fillAmount = maxCarry > 0 ? Mathf.Clamp01((float)carried / maxCarry) : 0f;
                carryFillImage.color = isFull ? CarryFullColor : CarryNormalColor;
            }

            if (carryPanelBorder != null)
            {
                carryPanelBorder.color = isFull ? CarryFullColor : new Color(0.32f, 0.36f, 0.44f, 0.9f);
            }
        }

        private void HandleTrashCollected(TrashItemData item)
        {
            if (item == null) return;
            ShowInfoToast($"+ {item.itemName}");
        }

        private void HandleTrashDeposited(int amount)
        {
            ShowInfoToast($"Threw {amount} trash into the Bin! Carried: 0/{ShopUpgradesManager.MaxCarryCapacity}");
        }

        private void HandleCarryFull()
        {
            GameAudioManager.PlaySfx(GameAudioManager.SoundId.CarryFull, 0.85f);
            ShowWarningToast($"Carried Full ({ShopUpgradesManager.MaxCarryCapacity}/{ShopUpgradesManager.MaxCarryCapacity})! Throw trash into the Trash Bin!");
        }

        private void HandleTrashLost(List<TrashItemData> lostItems)
        {
            if (lostItems == null || lostItems.Count == 0) return;
            ShowWarningToast($"Guard Dog took {lostItems.Count} Carried Trash Item{(lostItems.Count > 1 ? "s" : "")}!");
        }

        public void ShowInfoToast(string message)
        {
            ShowToast(message, ToastInfoColor);
        }

        public void ShowWarningToast(string message)
        {
            ShowToast(message, ToastWarnColor);
        }

        private void ShowToast(string message, Color backgroundColor)
        {
            if (toastContainer == null || toastText == null) return;

            toastText.text = message;
            if (toastBackground != null) toastBackground.color = backgroundColor;
            toastContainer.SetActive(true);
            toastHideTime = Time.time + toastDuration;
        }
    }
}
