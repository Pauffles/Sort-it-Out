using System;
using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Single source of truth for canonical Sort It Out! scene names, stage progression (1..5),
    /// and persistent PlayerPrefs star & unlock ratings.
    /// Flow:
    ///   Stage 1: Tutorial                  ("Tutorial")
    ///   Stage 2: Level 1: Paul's House     ("Level 1 - Paul's House")
    ///   Stage 3: Level 2: MJ's House       ("Level 2 - MJ's House")
    ///   Stage 4: Level 3: Benggg's House   ("Level 3 - Benggg's House")
    ///   Stage 5: Level 4: Adrianne's House ("Level 4 - Adrianne's House")
    /// Rules:
    /// - 0 stars = LOSE (next level remains locked, player must replay)
    /// - 1+ stars = WIN (unlocks next level up to TotalStages and saves highest star count)
    /// </summary>
    public static class LevelProgressionManager
    {
        public const string MainMenuScene = "MainMenu";
        public const string ShopScene = "PowerupsShop";
        public const string LevelSelectScene = "LevelSelect";
        public const string SortingMinigameScene = "SortingMinigame";

        public const string TutorialScene = "Tutorial";
        public const string Level1Scene = "Level 1 - Paul's House";
        public const string Level2Scene = "Level 2 - MJ's House";
        public const string Level3Scene = "Level 3 - Benggg's House";
        public const string Level4Scene = "Level 4 - Adrianne's House";
        public const string TestAreaScene = "TEST AREA";

        private const string HighestUnlockedKey = "SortItOut_HighestUnlockedLevel";
        private const string BestStarsKeyPrefix = "SortItOut_Level_";
        private const string BestStarsKeySuffix = "_BestStars";

        /// <summary>
        /// Optional level index passed when entering a gameplay scene from LevelSelect or Next Level.
        /// 0 means launched directly (LevelCollectionTimer resolves canonical index from active scene name).
        /// </summary>
        public static int PendingSelectedLevelIndex { get; set; } = 0;

        /// <summary>
        /// Total progression stages (1 = Tutorial, 2..5 = Level 1..4 Houses).
        /// </summary>
        public const int TotalStages = 5;

        public static string GetStageDisplayName(int stageIndex)
        {
            switch (stageIndex)
            {
                case 1: return "Tutorial";
                case 2: return "Level 1: Paul's House";
                case 3: return "Level 2: MJ's House";
                case 4: return "Level 3: Benggg's House";
                case 5: return "Level 4: Adrianne's House";
                default: return stageIndex > TotalStages ? "All Houses Cleared" : "Tutorial";
            }
        }

        public static string GetStageSceneName(int stageIndex)
        {
            switch (stageIndex)
            {
                case 1: return TutorialScene;
                case 2: return Level1Scene;
                case 3: return Level2Scene;
                case 4: return Level3Scene;
                case 5: return Level4Scene;
                default: return LevelSelectScene;
            }
        }

        /// <summary>
        /// Returns canonical stage index (1..5) for a scene name, or 0 for sandbox scenes (TEST AREA / Interaction).
        /// </summary>
        public static int GetStageIndexForScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) return 0;
            string s = sceneName.Trim();

            if (string.Equals(s, TutorialScene, StringComparison.OrdinalIgnoreCase)) return 1;
            if (string.Equals(s, Level1Scene, StringComparison.OrdinalIgnoreCase)) return 2;
            if (string.Equals(s, Level2Scene, StringComparison.OrdinalIgnoreCase)) return 3;
            if (string.Equals(s, Level3Scene, StringComparison.OrdinalIgnoreCase)) return 4;
            if (string.Equals(s, Level4Scene, StringComparison.OrdinalIgnoreCase)) return 5;
            return 0;
        }

        public static bool IsSandboxScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) return false;
            string s = sceneName.Trim();
            return string.Equals(s, TestAreaScene, StringComparison.OrdinalIgnoreCase)
                || string.Equals(s, "Interaction", StringComparison.OrdinalIgnoreCase);
        }

        public static bool HasNextStage(int stageIndex)
        {
            return stageIndex >= 1 && stageIndex < TotalStages;
        }

        public static string GetNextStageSceneName(int stageIndex)
        {
            return HasNextStage(stageIndex)
                ? GetStageSceneName(stageIndex + 1)
                : LevelSelectScene;
        }

        /// <summary>
        /// Returns the highest unlocked stage index (clamped to 1..TotalStages; 1 = Tutorial is always unlocked).
        /// </summary>
        public static int GetHighestUnlockedLevel()
        {
            return Mathf.Clamp(PlayerPrefs.GetInt(HighestUnlockedKey, 1), 1, TotalStages);
        }

        public static bool IsLevelUnlocked(int levelIndex)
        {
            return levelIndex >= 1 && levelIndex <= GetHighestUnlockedLevel();
        }

        public static int GetBestStars(int levelIndex)
        {
            if (levelIndex < 1 || levelIndex > TotalStages) return 0;
            return Mathf.Clamp(PlayerPrefs.GetInt(GetBestStarsKey(levelIndex), 0), 0, 3);
        }

        public static int GetTotalStarsEarned(int maxLevelIndex)
        {
            int limit = Mathf.Clamp(maxLevelIndex, 0, TotalStages);
            int total = 0;
            for (int i = 1; i <= limit; i++)
            {
                total += GetBestStars(i);
            }
            return total;
        }

        /// <summary>
        /// Records a level's 3-star result into PlayerPrefs.
        /// Returns true if the player won (starsEarned >= 1), or false if the player lost (0 stars).
        /// Never unlocks beyond TotalStages (Stage 5 = Level 4: Adrianne's House).
        /// </summary>
        public static bool RecordLevelResult(int levelIndex, int starsEarned, out bool unlockedNextLevel, out bool isNewBest)
        {
            levelIndex = Mathf.Clamp(levelIndex, 1, TotalStages);
            starsEarned = Mathf.Clamp(starsEarned, 0, 3);

            int previousBest = GetBestStars(levelIndex);
            isNewBest = starsEarned > previousBest;
            if (isNewBest)
            {
                PlayerPrefs.SetInt(GetBestStarsKey(levelIndex), starsEarned);
            }

            bool isWin = starsEarned >= 1;
            unlockedNextLevel = false;

            if (isWin && levelIndex < TotalStages)
            {
                int currentHighest = GetHighestUnlockedLevel();
                int nextLevel = Mathf.Min(levelIndex + 1, TotalStages);
                if (nextLevel > currentHighest)
                {
                    PlayerPrefs.SetInt(HighestUnlockedKey, nextLevel);
                    unlockedNextLevel = true;
                }
            }

            PlayerPrefs.Save();
            return isWin;
        }

        public static void ResetAllProgress()
        {
            for (int i = 1; i <= 20; i++)
            {
                PlayerPrefs.DeleteKey(GetBestStarsKey(i));
            }
            PlayerPrefs.DeleteKey(HighestUnlockedKey);
            PlayerPrefs.Save();
        }

        private static string GetBestStarsKey(int levelIndex)
        {
            return $"{BestStarsKeyPrefix}{levelIndex}{BestStarsKeySuffix}";
        }
    }
}
