using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Real-time elapsed stopwatch timer (counts UP from 00:00) for the collection phase.
    /// Tracks:
    /// 1. Whether all trash in the level (sparkles + interactable props) was collected.
    /// 2. Whether the player finished within the Star 2 time limit (base 1:00 + Shop +15s upgrades).
    /// Passing the 1-minute mark does NOT fail the level—it only forfeits Star 2.
    /// Transitions automatically to SortingMinigame once no trash remains in the level.
    /// </summary>
    public class LevelCollectionTimer : MonoBehaviour
    {
        public static LevelCollectionTimer Instance { get; private set; }

        [Header("Level Configuration")]
        [Tooltip("1-based level number used for PlayerPrefs star & unlock saving.")]
        [SerializeField] private int levelIndex = 1;

        [Tooltip("Leave blank to automatically use the current scene name for Replay.")]
        [SerializeField] private string replaySceneNameOverride = "";

        [Tooltip("Scene name loaded when clicking 'Next Level' after winning (>= 1 star).")]
        [SerializeField] private string nextLevelSceneName = "LevelSelect";

        [Tooltip("Target sorting minigame scene name (must be in Build Settings).")]
        [SerializeField] private string sortingMinigameSceneName = "SortingMinigame";

        [Header("Real-Time Star Threshold")]
        [Tooltip("Base time threshold in seconds to earn Star 2 (60s = 1 minute). Shop +15s upgrades add on top of this.")]
        [SerializeField] private float baseStarTimeLimitSeconds = 60f;
        [SerializeField] private float transitionDelaySeconds = 0.85f;

        public float ElapsedTime { get; private set; }
        public float StarTimeLimitSeconds => Mathf.Max(1f, baseStarTimeLimitSeconds) + ShopUpgradesManager.BonusStarTimeSeconds;
        public bool IsWithinStarTime => ElapsedTime <= StarTimeLimitSeconds;
        public bool IsFinished { get; private set; }
        public int LevelIndex => levelIndex;

        public event Action<float, float> OnTimerUpdated;

        private TrashInventoryManager inventory;
        private bool initialized;
        private bool warnedOverTime;
        private bool promptedFinalThrowIn;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ElapsedTime = 0f;
        }

        private void Start()
        {
            Time.timeScale = 1f;
            inventory = TrashInventoryManager.EnsureInstance();

            string activeScene = SceneManager.GetActiveScene().name;
            string currentScene = string.IsNullOrWhiteSpace(replaySceneNameOverride)
                ? activeScene
                : replaySceneNameOverride;

            // Always align stage index and next-level target with canonical gameflow so levels can never misalign
            int canonicalStage = LevelProgressionManager.GetStageIndexForScene(activeScene);
            if (canonicalStage > 0)
            {
                levelIndex = canonicalStage;
                nextLevelSceneName = LevelProgressionManager.GetNextStageSceneName(canonicalStage);
                LevelProgressionManager.PendingSelectedLevelIndex = 0;
            }
            else if (LevelProgressionManager.IsSandboxScene(activeScene))
            {
                levelIndex = 0;
                nextLevelSceneName = LevelProgressionManager.LevelSelectScene;
                LevelProgressionManager.PendingSelectedLevelIndex = 0;
            }
            else if (LevelProgressionManager.PendingSelectedLevelIndex > 0)
            {
                levelIndex = LevelProgressionManager.PendingSelectedLevelIndex;
                LevelProgressionManager.PendingSelectedLevelIndex = 0;
            }

            inventory.BeginNewLevelRun(levelIndex, currentScene, nextLevelSceneName);
            inventory.OnInventoryChanged += HandleInventoryChanged;

            initialized = true;
            OnTimerUpdated?.Invoke(ElapsedTime, StarTimeLimitSeconds);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (inventory != null)
            {
                inventory.OnInventoryChanged -= HandleInventoryChanged;
            }
        }

        private void Update()
        {
            if (!initialized || IsFinished) return;

            ElapsedTime += Time.deltaTime;
            float starLimit = StarTimeLimitSeconds;
            OnTimerUpdated?.Invoke(ElapsedTime, starLimit);

            if (!warnedOverTime && ElapsedTime > starLimit)
            {
                warnedOverTime = true;
                GameAudioManager.PlaySfx(GameAudioManager.SoundId.TimeWarning, 0.85f);
                if (TrashHUDController.Instance != null)
                {
                    TrashHUDController.Instance.ShowWarningToast($"Past {FormatTime(starLimit)} — Time Star missed! Keep collecting!");
                }
            }
        }

        private void HandleInventoryChanged()
        {
            if (!initialized || IsFinished || inventory == null) return;
            if (inventory.TotalLevelTrash <= 0) return;

            int remainingInLevel = inventory.GetRemainingTrashInActiveScene();
            if (remainingInLevel > 0) return;

            // If there is a TrashBagBin or TrashDropOffZone in the scene and the player is still carrying trash,
            // prompt them to throw the final batch into the bin before starting the Sorting Minigame.
            bool hasBinInScene =
                FindFirstObjectByType<TrashBagBin>() != null ||
                FindFirstObjectByType<TrashDropOffZone>() != null;

            if (hasBinInScene && inventory.CarriedCount > 0)
            {
                if (!promptedFinalThrowIn)
                {
                    promptedFinalThrowIn = true;
                    if (TrashHUDController.Instance != null)
                    {
                        TrashHUDController.Instance.ShowInfoToast(
                            $"All trash grabbed! Throw it in the Trash Bin [{GameSettingsManager.InteractKey}] to start Sorting!");
                    }
                }
                return;
            }

            bool allCollected = inventory.CollectedCount >= inventory.TotalLevelTrash;
            bool withinTimeLimit = ElapsedTime <= StarTimeLimitSeconds;
            string msg = allCollected
                ? "All Trash Stored in Bin! Heading to Sorting..."
                : "Area Cleared! Heading to Sorting...";

            FinishCollectionPhase(allCollected, withinTimeLimit, msg);
        }

        public void FinishCollectionPhase(bool allTrashCollected, bool finishedWithinTimeLimit, string transitionMessage)
        {
            if (IsFinished) return;
            IsFinished = true;

            if (StorageChestUI.Instance != null && StorageChestUI.Instance.IsOpen)
            {
                StorageChestUI.Instance.Close();
            }

            if (inventory != null)
            {
                inventory.CompleteCollectionPhase(allTrashCollected, finishedWithinTimeLimit, ElapsedTime, StarTimeLimitSeconds);
            }

            if (TrashHUDController.Instance != null)
            {
                if (allTrashCollected) TrashHUDController.Instance.ShowInfoToast(transitionMessage);
                else TrashHUDController.Instance.ShowWarningToast(transitionMessage);
            }

            StartCoroutine(TransitionToSortingRoutine());
        }

        private IEnumerator TransitionToSortingRoutine()
        {
            yield return new WaitForSecondsRealtime(transitionDelaySeconds);
            Time.timeScale = 1f;
            string target = string.IsNullOrWhiteSpace(sortingMinigameSceneName)
                ? LevelProgressionManager.SortingMinigameScene
                : sortingMinigameSceneName;

            if (Application.CanStreamedLevelBeLoaded(target))
            {
                SceneManager.LoadScene(target);
            }
            else
            {
                Debug.LogError($"[LevelCollectionTimer] Scene '{target}' is not enabled in Build Settings! Run 'Tools > Sort It Out > Fix Build Settings Scene Flow'.");
            }
        }

        public static string FormatTime(float seconds)
        {
            int totalSecs = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int mins = totalSecs / 60;
            int secs = totalSecs % 60;
            return $"{mins:00}:{secs:00}";
        }
    }
}
