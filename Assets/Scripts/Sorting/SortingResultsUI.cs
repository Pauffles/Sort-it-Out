using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SortItOut.Interaction
{
    /// <summary>
    /// 3-Star Win/Lose Results screen displayed after all collected trash items are sorted.
    /// Rules:
    /// - Star 1: All trash in the level was collected.
    /// - Star 2: Collection was completed within the time limit.
    /// - Star 3: 100% accurate waste segregation ("SORTED OUT!").
    ///   - < 50% sorted (e.g. 25%): "maybe you should learn Segregate trash!"
    ///   - >= 50% and < 100% sorted: "You're Half way there, keep learning."
    ///   - 100% sorted (0 mistakes): "SORTED OUT!"
    /// - 0 Stars = LOSE -> Shows ONLY "Replay Level" and "Back to Main Menu" (hides Shop, Map, Next Level).
    /// - 1 to 3 Stars = WIN -> Shows ONLY "Upgradables Shop", "Map", and "Next Level" (hides Replay & Main Menu).
    /// </summary>
    public class SortingResultsUI : MonoBehaviour
    {
        [Header("Modal Root & Header")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private TextMeshProUGUI outcomeTitleText;
        [SerializeField] private TextMeshProUGUI outcomeSubtitleText;

        [Header("3 Stars Visuals")]
        [SerializeField] private UnityEngine.UI.Image[] starImages = new UnityEngine.UI.Image[3];
        [SerializeField] private Sprite starFilledSprite;
        [SerializeField] private Sprite starEmptySprite;

        [Header("Star Condition Breakdown")]
        [SerializeField] private TextMeshProUGUI star1StatusText;
        [SerializeField] private TextMeshProUGUI star2StatusText;
        [SerializeField] private TextMeshProUGUI star3StatusText;

        [Header("Progression Summary")]
        [SerializeField] private TextMeshProUGUI progressionStatusText;

        [Header("Win Action Buttons (1 to 3 Stars: Upgradables Shop | Map | Next Level)")]
        [SerializeField] private GameObject winButtonsRow;
        [SerializeField] private UnityEngine.UI.Button shopButton;
        [SerializeField] private UnityEngine.UI.Button mapButton;
        [SerializeField] private UnityEngine.UI.Button nextLevelButton;
        [SerializeField] private TextMeshProUGUI nextLevelButtonText;

        [Header("Lose Action Buttons (0 Stars: Replay Level | Back to Main Menu)")]
        [SerializeField] private GameObject loseButtonsRow;
        [SerializeField] private UnityEngine.UI.Button replayButton;
        [SerializeField] private UnityEngine.UI.Button mainMenuButton;

        [Header("Legacy / Optional")]
        [SerializeField] private GameObject lockedBadgeObject;

        [Header("Optional Audio")]
        [SerializeField] private AudioClip winSfx;
        [SerializeField] private AudioClip loseSfx;

        private int currentLevelIndex = 1;
        private int nextLevelStageIndex = 0;
        private string replaySceneName = LevelProgressionManager.TutorialScene;
        private string nextSceneName = LevelProgressionManager.LevelSelectScene;

        private static readonly Color WinColor = new Color(0.28f, 0.84f, 0.42f, 1f);
        private static readonly Color LoseColor = new Color(0.92f, 0.28f, 0.28f, 1f);
        private static readonly Color PassConditionColor = new Color(0.45f, 0.92f, 0.54f, 1f);
        private static readonly Color FailConditionColor = new Color(0.95f, 0.48f, 0.48f, 1f);

        private void Awake()
        {
            if (shopButton != null) shopButton.onClick.AddListener(HandleShopClicked);
            if (mapButton != null) mapButton.onClick.AddListener(HandleMapClicked);
            if (nextLevelButton != null) nextLevelButton.onClick.AddListener(HandleNextLevelClicked);
            if (replayButton != null) replayButton.onClick.AddListener(HandleReplayClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(HandleMainMenuClicked);
            if (modalRoot != null) modalRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (shopButton != null) shopButton.onClick.RemoveListener(HandleShopClicked);
            if (mapButton != null) mapButton.onClick.RemoveListener(HandleMapClicked);
            if (nextLevelButton != null) nextLevelButton.onClick.RemoveListener(HandleNextLevelClicked);
            if (replayButton != null) replayButton.onClick.RemoveListener(HandleReplayClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(HandleMainMenuClicked);
        }

        public static string GetSortingAccuracyMessage(int itemsSortedCount, int sortingMistakes, out int accuracyPercent)
        {
            int correctSorts = Mathf.Max(0, itemsSortedCount - sortingMistakes);
            if (itemsSortedCount <= 0)
            {
                accuracyPercent = 0;
                return "maybe you should learn Segregate trash!";
            }

            float pct = (correctSorts * 100f) / itemsSortedCount;
            accuracyPercent = Mathf.RoundToInt(pct);

            if (sortingMistakes == 0)
            {
                accuracyPercent = 100;
                return "SORTED OUT!";
            }

            if (pct >= 50f)
            {
                return "You're Half way there, keep learning.";
            }

            return "maybe you should learn Segregate trash!";
        }

        public void ShowResults(
            int levelIndex,
            string sourceLevelScene,
            string nextLevelScene,
            int collectedCount,
            int totalLevelTrash,
            bool allTrashCollected,
            bool finishedWithinTimeLimit,
            float elapsedTime,
            float starTimeLimit,
            int itemsSortedCount,
            int sortingMistakes)
        {
            replaySceneName = string.IsNullOrWhiteSpace(sourceLevelScene)
                ? LevelProgressionManager.TutorialScene
                : sourceLevelScene;

            bool isSandbox = levelIndex <= 0 || LevelProgressionManager.IsSandboxScene(replaySceneName);
            int canonicalStage = LevelProgressionManager.GetStageIndexForScene(replaySceneName);
            currentLevelIndex = isSandbox
                ? 0
                : (canonicalStage > 0 ? canonicalStage : Mathf.Clamp(levelIndex, 1, LevelProgressionManager.TotalStages));

            bool hasNextStage = !isSandbox && LevelProgressionManager.HasNextStage(currentLevelIndex);
            nextLevelStageIndex = hasNextStage ? currentLevelIndex + 1 : 0;
            nextSceneName = isSandbox
                ? LevelProgressionManager.LevelSelectScene
                : LevelProgressionManager.GetNextStageSceneName(currentLevelIndex);

            // Calculate the 3 Star criteria (real-time check: elapsedTime <= starTimeLimit)
            bool star1 = allTrashCollected;
            bool star2 = finishedWithinTimeLimit && (elapsedTime <= starTimeLimit);
            bool star3 = (sortingMistakes == 0) && (itemsSortedCount >= 1);

            int starsEarned = (star1 ? 1 : 0) + (star2 ? 1 : 0) + (star3 ? 1 : 0);

            // Award Eco Coins for the Upgradables Shop
            int correctSorts = Mathf.Max(0, itemsSortedCount - sortingMistakes);
            int coinsEarned = (starsEarned * 35) + (correctSorts * 10);
            if (coinsEarned > 0)
            {
                ShopUpgradesManager.AddCoins(coinsEarned);
            }

            // Persist unlocked level and best stars ONLY for canonical progression stages (never overwrite Tutorial from TEST AREA!)
            bool isWin = starsEarned >= 1;
            bool unlockedNextNow = false;
            bool isNewBest = false;
            int bestStars = starsEarned;
            int highestUnlocked = LevelProgressionManager.GetHighestUnlockedLevel();

            if (!isSandbox)
            {
                isWin = LevelProgressionManager.RecordLevelResult(
                    currentLevelIndex,
                    starsEarned,
                    out unlockedNextNow,
                    out isNewBest);
                bestStars = LevelProgressionManager.GetBestStars(currentLevelIndex);
                highestUnlocked = LevelProgressionManager.GetHighestUnlockedLevel();
            }

            if (modalRoot != null) modalRoot.SetActive(true);

            // Header
            if (outcomeTitleText != null)
            {
                outcomeTitleText.text = isWin ? "LEVEL COMPLETE!" : "LEVEL FAILED";
                outcomeTitleText.color = isWin ? WinColor : LoseColor;
            }

            string stageName = isSandbox
                ? replaySceneName
                : LevelProgressionManager.GetStageDisplayName(currentLevelIndex);
            string nextStageName = hasNextStage
                ? LevelProgressionManager.GetStageDisplayName(currentLevelIndex + 1)
                : "Neighborhood Map";

            if (outcomeSubtitleText != null)
            {
                string coinTag = coinsEarned > 0 ? $"  •  +{coinsEarned} Eco Coins" : "";
                outcomeSubtitleText.text = isWin
                    ? $"{stageName} Cleared  •  Earned {starsEarned} / 3 Stars{coinTag}"
                    : $"0 / 3 Stars Earned  •  Replay {stageName} to try again!";
            }

            // Star Icons
            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] == null) continue;
                bool lit = i < starsEarned;
                starImages[i].sprite = lit ? starFilledSprite : starEmptySprite;
                starImages[i].color = lit ? Color.white : new Color(0.45f, 0.48f, 0.54f, 0.85f);
            }

            // Detailed Condition Checklist
            SetConditionLine(
                star1StatusText,
                star1,
                $"Star 1 — Collect All Level Trash  ({collectedCount} / {totalLevelTrash})");

            string limitStr = LevelCollectionTimer.FormatTime(starTimeLimit);
            string elapsedStr = LevelCollectionTimer.FormatTime(elapsedTime);
            SetConditionLine(
                star2StatusText,
                star2,
                $"Star 2 — Finish Under {limitStr}  (Your Time: {elapsedStr})");

            string sortingFeedback = GetSortingAccuracyMessage(itemsSortedCount, sortingMistakes, out int accuracyPercent);
            string sortDetail = itemsSortedCount == 0
                ? "0% sorted"
                : $"{accuracyPercent}% sorted ({correctSorts}/{itemsSortedCount})";
            SetConditionLine(
                star3StatusText,
                star3,
                $"Star 3 — {sortingFeedback}  ({sortDetail})");

            // Progression Status Summary
            if (progressionStatusText != null)
            {
                if (isSandbox)
                {
                    progressionStatusText.text = "Sandbox Practice Complete  •  Play from the Neighborhood Map to save stars.";
                    progressionStatusText.color = new Color(0.76f, 0.86f, 0.96f, 1f);
                }
                else if (isWin)
                {
                    string bestTag = isNewBest ? " (NEW BEST!)" : "";
                    string unlockMsg;
                    if (!hasNextStage)
                    {
                        unlockMsg = "ALL NEIGHBORHOOD HOUSES CLEARED!";
                    }
                    else if (unlockedNextNow)
                    {
                        unlockMsg = $"{nextStageName} UNLOCKED!";
                    }
                    else
                    {
                        unlockMsg = $"Unlocked up to: {LevelProgressionManager.GetStageDisplayName(highestUnlocked)}";
                    }

                    progressionStatusText.text = $"Saved Best: {bestStars} / 3 Stars{bestTag}  •  {unlockMsg}";
                    progressionStatusText.color = new Color(0.96f, 0.84f, 0.36f, 1f);
                }
                else
                {
                    string unlockGoal = hasNextStage
                        ? $"Earn at least 1 star to unlock {nextStageName}."
                        : "Earn at least 1 star to complete this house.";
                    progressionStatusText.text = $"Saved Best: {bestStars} / 3 Stars  •  {unlockGoal}";
                    progressionStatusText.color = new Color(0.92f, 0.56f, 0.52f, 1f);
                }
            }

            // Win vs Lose Action Buttons Enforcement:
            // - 1 to 3 Stars (WIN):  Show ONLY [Upgradables Shop] [Map] [Next Level]; hide Replay & Main Menu.
            // - 0 Stars (LOSE):      Show ONLY [Replay Level] [Back to Main Menu]; hide Shop, Map & Next Level.
            if (winButtonsRow != null) winButtonsRow.SetActive(isWin);
            if (loseButtonsRow != null) loseButtonsRow.SetActive(!isWin);

            if (shopButton != null) shopButton.gameObject.SetActive(isWin);
            if (mapButton != null) mapButton.gameObject.SetActive(isWin);
            if (nextLevelButton != null)
            {
                nextLevelButton.gameObject.SetActive(isWin);
                nextLevelButton.interactable = isWin;
                UnityEngine.UI.Image btnImg = nextLevelButton.GetComponent<UnityEngine.UI.Image>();
                if (btnImg != null)
                {
                    btnImg.color = new Color(0.18f, 0.64f, 0.34f, 1f);
                }
            }
            if (nextLevelButtonText != null)
            {
                nextLevelButtonText.text = hasNextStage ? "Next Level" : "All Cleared!";
            }

            if (replayButton != null) replayButton.gameObject.SetActive(!isWin);
            if (mainMenuButton != null) mainMenuButton.gameObject.SetActive(!isWin);
            if (lockedBadgeObject != null) lockedBadgeObject.SetActive(false);

            // Audio feedback for Win / Lose
            AudioClip clip = isWin ? winSfx : loseSfx;
            GameAudioManager.PlaySfx(
                clip,
                isWin ? GameAudioManager.SoundId.WinFanfare : GameAudioManager.SoundId.LoseJingle,
                0.95f);
        }

        private static void SetConditionLine(TextMeshProUGUI field, bool passed, string label)
        {
            if (field == null) return;
            string prefix = passed ? "[PASS]  " : "[MISS]  ";
            field.text = prefix + label;
            field.color = passed ? PassConditionColor : FailConditionColor;
        }

        private void PrepareForSceneExit()
        {
            Time.timeScale = 1f;
            GameAudioManager.PlaySfx(GameAudioManager.SoundId.UiClick, 0.85f);
            if (TrashInventoryManager.Instance != null)
            {
                TrashInventoryManager.Instance.ClearInventory();
            }
        }

        private void HandleShopClicked()
        {
            PrepareForSceneExit();
            LevelProgressionManager.PendingSelectedLevelIndex = 0;
            PowerupsShopController.ReturnSceneNameOverride = LevelProgressionManager.LevelSelectScene;

            if (Application.CanStreamedLevelBeLoaded(LevelProgressionManager.ShopScene))
            {
                SceneManager.LoadScene(LevelProgressionManager.ShopScene);
            }
            else
            {
                Debug.LogError($"[SortingResultsUI] Shop scene '{LevelProgressionManager.ShopScene}' is not enabled in Build Settings.");
            }
        }

        private void HandleMapClicked()
        {
            PrepareForSceneExit();
            LevelProgressionManager.PendingSelectedLevelIndex = 0;

            // Always open the Neighborhood Map (never auto-launch Level 1)
            if (Application.CanStreamedLevelBeLoaded(LevelProgressionManager.LevelSelectScene))
            {
                SceneManager.LoadScene(LevelProgressionManager.LevelSelectScene);
            }
            else
            {
                Debug.LogError($"[SortingResultsUI] Neighborhood Map scene '{LevelProgressionManager.LevelSelectScene}' is not enabled in Build Settings.");
            }
        }

        private void HandleNextLevelClicked()
        {
            PrepareForSceneExit();
            LevelProgressionManager.PendingSelectedLevelIndex = nextLevelStageIndex;

            if (!string.IsNullOrWhiteSpace(nextSceneName) && Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
            }
            else if (Application.CanStreamedLevelBeLoaded(LevelProgressionManager.LevelSelectScene))
            {
                LevelProgressionManager.PendingSelectedLevelIndex = 0;
                SceneManager.LoadScene(LevelProgressionManager.LevelSelectScene);
            }
        }

        private void HandleReplayClicked()
        {
            PrepareForSceneExit();
            LevelProgressionManager.PendingSelectedLevelIndex = currentLevelIndex;

            if (Application.CanStreamedLevelBeLoaded(replaySceneName))
            {
                SceneManager.LoadScene(replaySceneName);
            }
            else
            {
                Debug.LogError($"[SortingResultsUI] Replay scene '{replaySceneName}' is not enabled in Build Settings.");
            }
        }

        private void HandleMainMenuClicked()
        {
            PrepareForSceneExit();
            LevelProgressionManager.PendingSelectedLevelIndex = 0;

            if (Application.CanStreamedLevelBeLoaded(LevelProgressionManager.MainMenuScene))
            {
                SceneManager.LoadScene(LevelProgressionManager.MainMenuScene);
            }
            else
            {
                Debug.LogError($"[SortingResultsUI] Main Menu scene '{LevelProgressionManager.MainMenuScene}' is not enabled in Build Settings.");
            }
        }
    }
}
