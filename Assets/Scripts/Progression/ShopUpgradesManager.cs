using System;
using UnityEngine;

namespace SortItOut.Interaction
{
    public enum PowerupType
    {
        InventorySpace,     // +1 carry capacity per level (starts at 3)
        MovementSpeed,      // +10% movement speed per level
        BonusStarTime       // +15 seconds allowed to earn Star 2 per level (starts at 60s)
    }

    /// <summary>
    /// Permanent PlayerPrefs-backed Powerups Shop progression manager.
    /// Stores Eco Coins and permanent upgrades:
    /// - +1 Inventory Space (base carry capacity = 3)
    /// - +10% Movement Speed per purchase
    /// - +15 Seconds added to the 1-minute Star 2 threshold per purchase
    /// </summary>
    public static class ShopUpgradesManager
    {
        private const string PrefCoins = "SortItOut_Shop_EcoCoins";
        private const string PrefCoinsInit = "SortItOut_Shop_CoinsInitialized";
        private const string PrefInvLevel = "SortItOut_Upgrade_InventorySpace";
        private const string PrefSpeedLevel = "SortItOut_Upgrade_MoveSpeed";
        private const string PrefTimeLevel = "SortItOut_Upgrade_StarTime";

        public const int BaseCarryCapacity = 3;
        public const float BaseStarTimeSeconds = 60f;
        public const float SpeedBonusPerLevel = 0.10f;
        public const float StarTimeBonusPerLevel = 15f;

        public const int MaxInventoryUpgrades = 5;  // up to 8 carried at once
        public const int MaxSpeedUpgrades = 5;      // up to +50% movement speed
        public const int MaxTimeUpgrades = 4;       // up to 02:00 star time limit

        public const int StarterEcoCoins = 150;

        public static event Action OnUpgradesChanged;

        private static void EnsureInitialized()
        {
            if (PlayerPrefs.GetInt(PrefCoinsInit, 0) == 0)
            {
                PlayerPrefs.SetInt(PrefCoinsInit, 1);
                PlayerPrefs.SetInt(PrefCoins, StarterEcoCoins);
                PlayerPrefs.Save();
            }
        }

        public static int EcoCoins
        {
            get
            {
                EnsureInitialized();
                return Mathf.Max(0, PlayerPrefs.GetInt(PrefCoins, StarterEcoCoins));
            }
        }

        public static int InventorySpaceLevel => Mathf.Clamp(PlayerPrefs.GetInt(PrefInvLevel, 0), 0, MaxInventoryUpgrades);
        public static int MovementSpeedLevel => Mathf.Clamp(PlayerPrefs.GetInt(PrefSpeedLevel, 0), 0, MaxSpeedUpgrades);
        public static int BonusStarTimeLevel => Mathf.Clamp(PlayerPrefs.GetInt(PrefTimeLevel, 0), 0, MaxTimeUpgrades);

        public static int MaxCarryCapacity => BaseCarryCapacity + InventorySpaceLevel;
        public static float MovementSpeedMultiplier => 1f + (MovementSpeedLevel * SpeedBonusPerLevel);
        public static float BonusStarTimeSeconds => BonusStarTimeLevel * StarTimeBonusPerLevel;
        public static float StarTimeLimitSeconds => BaseStarTimeSeconds + BonusStarTimeSeconds;

        public static int GetLevel(PowerupType type)
        {
            switch (type)
            {
                case PowerupType.InventorySpace: return InventorySpaceLevel;
                case PowerupType.MovementSpeed: return MovementSpeedLevel;
                case PowerupType.BonusStarTime: return BonusStarTimeLevel;
                default: return 0;
            }
        }

        public static int GetMaxLevel(PowerupType type)
        {
            switch (type)
            {
                case PowerupType.InventorySpace: return MaxInventoryUpgrades;
                case PowerupType.MovementSpeed: return MaxSpeedUpgrades;
                case PowerupType.BonusStarTime: return MaxTimeUpgrades;
                default: return 1;
            }
        }

        public static bool IsMaxed(PowerupType type)
        {
            return GetLevel(type) >= GetMaxLevel(type);
        }

        public static int GetUpgradeCost(PowerupType type)
        {
            int level = GetLevel(type);
            return 100 + level * 50; // 100, 150, 200, 250, 300
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            EnsureInitialized();
            int next = EcoCoins + amount;
            PlayerPrefs.SetInt(PrefCoins, next);
            PlayerPrefs.Save();
            OnUpgradesChanged?.Invoke();
        }

        public static bool TryPurchase(PowerupType type)
        {
            EnsureInitialized();
            if (IsMaxed(type)) return false;

            int cost = GetUpgradeCost(type);
            int currentCoins = EcoCoins;
            if (currentCoins < cost) return false;

            PlayerPrefs.SetInt(PrefCoins, currentCoins - cost);

            switch (type)
            {
                case PowerupType.InventorySpace:
                    PlayerPrefs.SetInt(PrefInvLevel, InventorySpaceLevel + 1);
                    break;
                case PowerupType.MovementSpeed:
                    PlayerPrefs.SetInt(PrefSpeedLevel, MovementSpeedLevel + 1);
                    break;
                case PowerupType.BonusStarTime:
                    PlayerPrefs.SetInt(PrefTimeLevel, BonusStarTimeLevel + 1);
                    break;
            }

            PlayerPrefs.Save();
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public static void ResetAllUpgrades()
        {
            PlayerPrefs.DeleteKey(PrefInvLevel);
            PlayerPrefs.DeleteKey(PrefSpeedLevel);
            PlayerPrefs.DeleteKey(PrefTimeLevel);
            PlayerPrefs.SetInt(PrefCoinsInit, 1);
            PlayerPrefs.SetInt(PrefCoins, StarterEcoCoins);
            PlayerPrefs.Save();
            OnUpgradesChanged?.Invoke();
        }
    }
}
