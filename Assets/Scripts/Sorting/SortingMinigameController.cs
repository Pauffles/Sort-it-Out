using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Controls the Sorting Minigame scene.
    /// Reads all collected TrashItemData from the persistent TrashInventoryManager,
    /// presents each item to sort into the 4 waste bins (click or drag-and-drop),
    /// tracks mistakes, and displays the 3-Star Win/Lose Results screen upon completion.
    /// </summary>
    public class SortingMinigameController : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private DraggableTrashCard activeTrashCard;
        [SerializeField] private List<SortingBinUI> sortingBins = new List<SortingBinUI>();
        [SerializeField] private List<UnityEngine.UI.Image> upcomingQueueIcons = new List<UnityEngine.UI.Image>();
        [SerializeField] private TextMeshProUGUI queueCountText;
        [SerializeField] private TextMeshProUGUI sortedProgressText;
        [SerializeField] private TextMeshProUGUI mistakesText;
        [SerializeField] private TextMeshProUGUI collectionSummaryText;
        [SerializeField] private GameObject feedbackBanner;
        [SerializeField] private UnityEngine.UI.Image feedbackBannerBg;
        [SerializeField] private TextMeshProUGUI feedbackBannerText;
        [SerializeField] private SortingResultsUI resultsUI;

        [Header("Standalone Editor Testing Fallback")]
        [Tooltip("Used ONLY when pressing Play directly inside SortingMinigame without coming from a collection level.")]
        [SerializeField] private bool useDemoItemsWhenLaunchedDirectly = true;
        [SerializeField] private List<TrashItemData> standaloneDemoItems = new List<TrashItemData>();

        [Header("Optional Audio")]
        [SerializeField] private AudioClip correctSortSfx;
        [SerializeField] private AudioClip wrongSortSfx;

        private readonly List<TrashItemData> itemsToSort = new List<TrashItemData>();
        private int currentIndex;
        private int sortingMistakes;
        private bool sortingCompleted;

        // Captured collection phase metadata
        private int levelIndex = 1;
        private string sourceLevelScene = "Interaction";
        private string nextLevelScene = "LevelSelect";
        private int collectedCount;
        private int totalLevelTrash;
        private bool allTrashCollected;
        private bool finishedWithinTimeLimit;
        private float elapsedTimeAtEnd;
        private float starTimeLimitUsed = 60f;
        private float feedbackHideTime;

        private static readonly Color CorrectBgColor = new Color(0.14f, 0.46f, 0.25f, 0.95f);
        private static readonly Color WrongBgColor = new Color(0.66f, 0.16f, 0.16f, 0.96f);

        private void Start()
        {
            Time.timeScale = 1f;
            if (feedbackBanner != null) feedbackBanner.SetActive(false);

            foreach (SortingBinUI bin in sortingBins)
            {
                if (bin != null) bin.Initialize(HandleBinSortAttempt);
            }

            LoadSessionItems();
            RefreshHeaderUI();

            if (itemsToSort.Count == 0)
            {
                // Player reached sorting with 0 collected trash -> straight to Results (0 stars / LOSE)
                if (activeTrashCard != null) activeTrashCard.SetItem(null);
                RefreshQueuePreview();
                CompleteSortingPhase();
            }
            else
            {
                PresentCurrentItem();
            }
        }

        private void Update()
        {
            if (feedbackBanner != null && feedbackBanner.activeSelf && Time.time >= feedbackHideTime)
            {
                feedbackBanner.SetActive(false);
            }
        }

        private void LoadSessionItems()
        {
            itemsToSort.Clear();
            currentIndex = 0;
            sortingMistakes = 0;
            sortingCompleted = false;

            TrashInventoryManager manager = TrashInventoryManager.Instance;
            if (manager != null && manager.HasCollectionSession)
            {
                levelIndex = manager.CurrentLevelIndex;
                sourceLevelScene = manager.SourceLevelSceneName;
                nextLevelScene = manager.NextLevelSceneName;
                totalLevelTrash = manager.TotalLevelTrash;
                allTrashCollected = manager.AllTrashCollected;
                finishedWithinTimeLimit = manager.FinishedWithinTimeLimit;
                elapsedTimeAtEnd = manager.ElapsedTimeAtEnd;
                starTimeLimitUsed = manager.StarTimeLimitUsed;

                List<TrashItemData> carried = manager.GetAllCollectedTrash();
                for (int i = 0; i < carried.Count; i++)
                {
                    if (carried[i] != null) itemsToSort.Add(carried[i]);
                }

                collectedCount = itemsToSort.Count;
                return;
            }

            // Direct Play in SortingMinigame scene (standalone testing convenience)
            if (useDemoItemsWhenLaunchedDirectly && standaloneDemoItems != null && standaloneDemoItems.Count > 0)
            {
                for (int i = 0; i < standaloneDemoItems.Count; i++)
                {
                    if (standaloneDemoItems[i] != null) itemsToSort.Add(standaloneDemoItems[i]);
                }
                levelIndex = 1;
                sourceLevelScene = LevelProgressionManager.TutorialScene;
                nextLevelScene = LevelProgressionManager.Level1Scene;
                collectedCount = itemsToSort.Count;
                totalLevelTrash = itemsToSort.Count;
                allTrashCollected = true;
                finishedWithinTimeLimit = true;
                elapsedTimeAtEnd = 38f;
                starTimeLimitUsed = ShopUpgradesManager.StarTimeLimitSeconds;
            }
        }

        private void PresentCurrentItem()
        {
            if (currentIndex >= itemsToSort.Count)
            {
                if (activeTrashCard != null) activeTrashCard.SetItem(null);
                RefreshQueuePreview();
                CompleteSortingPhase();
                return;
            }

            if (activeTrashCard != null)
            {
                activeTrashCard.SetItem(itemsToSort[currentIndex]);
            }

            RefreshQueuePreview();
            RefreshHeaderUI();
        }

        private void HandleBinSortAttempt(TrashCategory chosenCategory, SortingBinUI binUI)
        {
            if (sortingCompleted) return;
            if (currentIndex < 0 || currentIndex >= itemsToSort.Count) return;

            TrashItemData item = itemsToSort[currentIndex];
            bool isCorrect = item != null && item.category == chosenCategory;

            if (!isCorrect)
            {
                sortingMistakes++;
            }

            if (binUI != null)
            {
                binUI.RecordPlacement(isCorrect);
            }

            ShowSortFeedback(item, chosenCategory, isCorrect);

            AudioClip clip = isCorrect ? correctSortSfx : wrongSortSfx;
            GameAudioManager.SoundId fallbackId = isCorrect
                ? GameAudioManager.SoundId.SortCorrect
                : GameAudioManager.SoundId.SortWrong;
            GameAudioManager.PlaySfx(clip, fallbackId, 0.9f);

            currentIndex++;
            PresentCurrentItem();
        }

        private void ShowSortFeedback(TrashItemData item, TrashCategory chosenCategory, bool isCorrect)
        {
            if (feedbackBanner == null || feedbackBannerText == null || item == null) return;

            if (isCorrect)
            {
                feedbackBannerText.text = $"Correct!  {item.itemName}  ->  {item.CategoryDisplayName} ({item.BinName})";
                if (feedbackBannerBg != null) feedbackBannerBg.color = CorrectBgColor;
            }
            else
            {
                feedbackBannerText.text = $"Wrong Bin!  {item.itemName} belongs in {item.CategoryDisplayName} ({item.BinName})!";
                if (feedbackBannerBg != null) feedbackBannerBg.color = WrongBgColor;
            }

            feedbackBanner.SetActive(true);
            feedbackHideTime = Time.time + 2.0f;
        }

        private void RefreshHeaderUI()
        {
            if (sortedProgressText != null)
            {
                sortedProgressText.text = $"SORTED:  {currentIndex} / {itemsToSort.Count}";
            }

            if (mistakesText != null)
            {
                mistakesText.text = $"MISTAKES: {sortingMistakes}";
                mistakesText.color = sortingMistakes == 0
                    ? new Color(0.45f, 0.92f, 0.54f, 1f)
                    : new Color(0.95f, 0.42f, 0.42f, 1f);
            }

            if (collectionSummaryText != null)
            {
                string trashTag = allTrashCollected ? "ALL TRASH: PASS" : $"TRASH: {collectedCount}/{totalLevelTrash}";
                string timeTag = $"TIME: {LevelCollectionTimer.FormatTime(elapsedTimeAtEnd)} / {LevelCollectionTimer.FormatTime(starTimeLimitUsed)}";
                collectionSummaryText.text = $"{trashTag}   |   {timeTag}";
            }
        }

        private void RefreshQueuePreview()
        {
            int remainingAfterCurrent = Mathf.Max(0, itemsToSort.Count - currentIndex - 1);
            if (queueCountText != null)
            {
                queueCountText.text = $"UP NEXT ({remainingAfterCurrent})";
            }

            for (int i = 0; i < upcomingQueueIcons.Count; i++)
            {
                UnityEngine.UI.Image img = upcomingQueueIcons[i];
                if (img == null) continue;

                int itemIdx = currentIndex + 1 + i;
                if (itemIdx < itemsToSort.Count && itemsToSort[itemIdx] != null && itemsToSort[itemIdx].icon != null)
                {
                    img.enabled = true;
                    img.sprite = itemsToSort[itemIdx].icon;
                    img.preserveAspect = true;
                }
                else
                {
                    img.enabled = false;
                    img.sprite = null;
                }
            }
        }

        private void CompleteSortingPhase()
        {
            if (sortingCompleted) return;
            sortingCompleted = true;
            RefreshHeaderUI();

            if (resultsUI != null)
            {
                resultsUI.ShowResults(
                    levelIndex,
                    sourceLevelScene,
                    nextLevelScene,
                    collectedCount,
                    totalLevelTrash,
                    allTrashCollected,
                    finishedWithinTimeLimit,
                    elapsedTimeAtEnd,
                    starTimeLimitUsed,
                    itemsToSort.Count,
                    sortingMistakes);
            }
        }
    }
}
