using System;
using TMPro;
using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Displays one permanent upgrade card inside the Powerups Shop scene.
    /// </summary>
    public class PowerupItemCardUI : MonoBehaviour
    {
        [SerializeField] private PowerupType powerupType;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private TextMeshProUGUI currentStatText;
        [SerializeField] private TextMeshProUGUI levelBadgeText;
        [SerializeField] private UnityEngine.UI.Button buyButton;
        [SerializeField] private UnityEngine.UI.Image buyButtonImage;
        [SerializeField] private TextMeshProUGUI buyButtonText;

        public PowerupType PowerupType => powerupType;

        private Action<PowerupType> onBuyClicked;

        private static readonly Color AffordableColor = new Color(0.18f, 0.64f, 0.34f, 1f);
        private static readonly Color UnaffordableColor = new Color(0.46f, 0.24f, 0.24f, 0.90f);
        private static readonly Color MaxedColor = new Color(0.32f, 0.36f, 0.42f, 0.90f);

        private void Awake()
        {
            if (buyButton != null)
            {
                buyButton.onClick.AddListener(HandleBuyClick);
            }
        }

        private void OnDestroy()
        {
            if (buyButton != null)
            {
                buyButton.onClick.RemoveListener(HandleBuyClick);
            }
        }

        public void Initialize(Action<PowerupType> buyCallback)
        {
            onBuyClicked = buyCallback;
            Refresh();
        }

        public void Refresh()
        {
            int level = ShopUpgradesManager.GetLevel(powerupType);
            int maxLevel = ShopUpgradesManager.GetMaxLevel(powerupType);
            bool maxed = level >= maxLevel;
            int cost = ShopUpgradesManager.GetUpgradeCost(powerupType);
            bool canAfford = !maxed && ShopUpgradesManager.EcoCoins >= cost;

            if (levelBadgeText != null)
            {
                levelBadgeText.text = $"PERMANENT  •  LV. {level} / {maxLevel}";
            }

            if (currentStatText != null)
            {
                switch (powerupType)
                {
                    case PowerupType.InventorySpace:
                        int curCap = ShopUpgradesManager.MaxCarryCapacity;
                        currentStatText.text = maxed
                            ? $"Carry Space: {curCap} (MAX)"
                            : $"Carry Space: {curCap}  ->  {curCap + 1}";
                        break;

                    case PowerupType.MovementSpeed:
                        int curPct = Mathf.RoundToInt(ShopUpgradesManager.MovementSpeedMultiplier * 100f);
                        currentStatText.text = maxed
                            ? $"Move Speed: {curPct}% (MAX)"
                            : $"Move Speed: {curPct}%  ->  {curPct + 10}%";
                        break;

                    case PowerupType.BonusStarTime:
                        float curSec = ShopUpgradesManager.StarTimeLimitSeconds;
                        currentStatText.text = maxed
                            ? $"Star Time: {LevelCollectionTimer.FormatTime(curSec)} (MAX)"
                            : $"Star Time: {LevelCollectionTimer.FormatTime(curSec)}  ->  {LevelCollectionTimer.FormatTime(curSec + ShopUpgradesManager.StarTimeBonusPerLevel)}";
                        break;
                }
            }

            if (buyButton != null)
            {
                buyButton.interactable = canAfford;
            }

            if (buyButtonImage != null)
            {
                buyButtonImage.color = maxed ? MaxedColor : (canAfford ? AffordableColor : UnaffordableColor);
            }

            if (buyButtonText != null)
            {
                buyButtonText.text = maxed ? "MAXED OUT" : $"BUY  ({cost} COINS)";
            }
        }

        private void HandleBuyClick()
        {
            onBuyClicked?.Invoke(powerupType);
        }
    }
}
