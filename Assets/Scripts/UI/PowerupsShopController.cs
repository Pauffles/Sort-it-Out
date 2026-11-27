using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Controls the Powerups Shop scene (Assets/Scenes/PowerupsShop.unity).
    /// Lets players buy permanent upgrades saved to PlayerPrefs:
    /// - +1 Inventory Space
    /// - +10% Movement Speed
    /// - +15s Star Time Limit
    /// </summary>
    public class PowerupsShopController : MonoBehaviour
    {
        /// <summary>
        /// Optional one-shot return scene override (e.g., returning to Neighborhood Map when entered from Level Complete).
        /// Cleared automatically when clicking Back.
        /// </summary>
        public static string ReturnSceneNameOverride { get; set; }

        [Header("Scene Navigation")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI coinsBalanceText;
        [SerializeField] private TextMeshProUGUI statusMessageText;
        [SerializeField] private List<PowerupItemCardUI> upgradeCards = new List<PowerupItemCardUI>();
        [SerializeField] private UnityEngine.UI.Button backToMenuButton;

        [Header("Optional Audio")]
        [SerializeField] private AudioClip purchaseSfx;

        private void Awake()
        {
            GameSettingsManager.EnsureLoaded();
            GameSettingsManager.ApplyAudioAndDisplay();

            if (backToMenuButton != null)
            {
                backToMenuButton.onClick.AddListener(HandleBackToMenu);
            }
        }

        private void OnDestroy()
        {
            if (backToMenuButton != null)
            {
                backToMenuButton.onClick.RemoveListener(HandleBackToMenu);
            }
        }

        private void Start()
        {
            Time.timeScale = 1f;
            foreach (PowerupItemCardUI card in upgradeCards)
            {
                if (card != null) card.Initialize(HandlePurchaseRequest);
            }

            if (backToMenuButton != null && !string.IsNullOrWhiteSpace(ReturnSceneNameOverride))
            {
                TextMeshProUGUI backLbl = backToMenuButton.GetComponentInChildren<TextMeshProUGUI>();
                if (backLbl != null && ReturnSceneNameOverride == "LevelSelect")
                {
                    backLbl.text = "< BACK TO MAP";
                }
            }

            RefreshAll();
            SetStatus("All shop upgrades are permanent throughout the game and save automatically!");
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HandleBackToMenu();
            }
        }

        public void RefreshAll()
        {
            if (coinsBalanceText != null)
            {
                coinsBalanceText.text = $"{ShopUpgradesManager.EcoCoins} ECO COINS";
            }

            foreach (PowerupItemCardUI card in upgradeCards)
            {
                if (card != null) card.Refresh();
            }
        }

        private void HandlePurchaseRequest(PowerupType type)
        {
            if (ShopUpgradesManager.TryPurchase(type))
            {
                GameAudioManager.PlaySfx(purchaseSfx, GameAudioManager.SoundId.ShopBuy, 0.92f);

                switch (type)
                {
                    case PowerupType.InventorySpace:
                        SetStatus($"Purchased +1 Inventory Space! You can now carry {ShopUpgradesManager.MaxCarryCapacity} trash at once.");
                        break;
                    case PowerupType.MovementSpeed:
                        int pct = Mathf.RoundToInt(ShopUpgradesManager.MovementSpeedMultiplier * 100f);
                        SetStatus($"Purchased +10% Movement Speed! Speed is now {pct}%.");
                        break;
                    case PowerupType.BonusStarTime:
                        string t = LevelCollectionTimer.FormatTime(ShopUpgradesManager.StarTimeLimitSeconds);
                        SetStatus($"Purchased +15s Star Time! Finish under {t} to earn the Time Star.");
                        break;
                }

                RefreshAll();
            }
            else
            {
                GameAudioManager.PlaySfx(GameAudioManager.SoundId.CarryFull, 0.72f);
                SetStatus("Not enough Eco Coins! Complete levels and sort trash to earn more.");
            }
        }

        private void SetStatus(string msg)
        {
            if (statusMessageText != null)
            {
                statusMessageText.text = msg;
            }
        }

        private void HandleBackToMenu()
        {
            GameAudioManager.PlaySfx(GameAudioManager.SoundId.UiClick, 0.82f);
            string targetScene = !string.IsNullOrWhiteSpace(ReturnSceneNameOverride)
                ? ReturnSceneNameOverride
                : mainMenuSceneName;
            ReturnSceneNameOverride = null;

            if (Application.CanStreamedLevelBeLoaded(targetScene))
            {
                SceneManager.LoadScene(targetScene);
            }
            else if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
        }
    }
}
