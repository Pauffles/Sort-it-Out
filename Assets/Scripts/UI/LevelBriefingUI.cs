using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SortItOut.Interaction
{
    /// <summary>
    /// 5-second pre-level Mission Briefing overlay displayed when selecting an unlocked level.
    /// Shows the 3-star winning conditions and counts down 5 seconds before loading the gameplay scene.
    /// </summary>
    public class LevelBriefingUI : MonoBehaviour
    {
        [Header("Briefing Settings")]
        [SerializeField] private float countdownDuration = 5f;

        [Header("UI References")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private TextMeshProUGUI levelHeaderText;
        [SerializeField] private TextMeshProUGUI levelTitleText;
        [SerializeField] private TextMeshProUGUI condition1Text;
        [SerializeField] private TextMeshProUGUI condition2Text;
        [SerializeField] private TextMeshProUGUI condition3Text;
        [SerializeField] private TextMeshProUGUI countdownText;
        [SerializeField] private UnityEngine.UI.Image countdownFillBar;
        [SerializeField] private UnityEngine.UI.Button cancelButton;

        public bool IsBriefingActive { get; private set; }

        private Coroutine briefingRoutine;

        private void Awake()
        {
            if (cancelButton != null) cancelButton.onClick.AddListener(CancelBriefing);
            if (modalRoot != null) modalRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (cancelButton != null) cancelButton.onClick.RemoveListener(CancelBriefing);
        }

        public void StartBriefing(int levelIndex, string levelName, string targetSceneName)
        {
            if (IsBriefingActive) return;

            IsBriefingActive = true;
            if (modalRoot != null) modalRoot.SetActive(true);

            if (levelHeaderText != null) levelHeaderText.text = levelIndex == 1 ? "TUTORIAL BRIEFING" : "MISSION BRIEFING";
            if (levelTitleText != null) levelTitleText.text = levelName;

            string starTimeStr = LevelCollectionTimer.FormatTime(ShopUpgradesManager.StarTimeLimitSeconds);
            string bonusTag = ShopUpgradesManager.BonusStarTimeLevel > 0 ? " (Shop Upgraded!)" : "";

            if (condition1Text != null) condition1Text.text = "1. Collect all trash  (ground sparkles & interactable props)";
            if (condition2Text != null) condition2Text.text = $"2. Finish under {starTimeStr}{bonusTag}  (real-time stopwatch)";
            if (condition3Text != null) condition3Text.text = "3. Sort all trash accurately — 100% SORTED OUT! (0 mistakes)";

            if (briefingRoutine != null) StopCoroutine(briefingRoutine);
            briefingRoutine = StartCoroutine(CountdownAndLoadRoutine(levelIndex, targetSceneName));
        }

        private bool skipCountdownRequested;

        private void Update()
        {
            if (IsBriefingActive && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
            {
                skipCountdownRequested = true;
            }
        }

        public void CancelBriefing()
        {
            if (briefingRoutine != null)
            {
                StopCoroutine(briefingRoutine);
                briefingRoutine = null;
            }

            GameAudioManager.PlaySfx(GameAudioManager.SoundId.UiClick, 0.78f);
            IsBriefingActive = false;
            if (modalRoot != null) modalRoot.SetActive(false);
        }

        private IEnumerator CountdownAndLoadRoutine(int levelIndex, string targetSceneName)
        {
            skipCountdownRequested = false;
            float duration = Mathf.Max(1f, countdownDuration);
            float remaining = duration;
            int lastDisplayedSec = -1;

            while (remaining > 0f && !skipCountdownRequested)
            {
                int displaySec = Mathf.CeilToInt(remaining);
                if (displaySec != lastDisplayedSec)
                {
                    lastDisplayedSec = displaySec;
                    GameAudioManager.PlaySfx(GameAudioManager.SoundId.CountdownTick, 0.8f);
                }

                if (countdownText != null)
                {
                    countdownText.text = $"STARTING IN  {displaySec}...  (SPACE TO START)";
                }

                if (countdownFillBar != null)
                {
                    countdownFillBar.fillAmount = Mathf.Clamp01(remaining / duration);
                }

                yield return null;
                remaining -= Time.unscaledDeltaTime;
            }

            GameAudioManager.PlaySfx(GameAudioManager.SoundId.CountdownGo, 0.9f);
            if (countdownText != null) countdownText.text = "GO!";
            if (countdownFillBar != null) countdownFillBar.fillAmount = 0f;

            Time.timeScale = 1f;
            LevelProgressionManager.PendingSelectedLevelIndex = levelIndex;
            if (TrashInventoryManager.Instance != null)
            {
                TrashInventoryManager.Instance.ClearInventory();
            }

            string sceneToLoad = !string.IsNullOrWhiteSpace(targetSceneName)
                ? targetSceneName
                : LevelProgressionManager.GetStageSceneName(levelIndex);

            if (!Application.CanStreamedLevelBeLoaded(sceneToLoad))
            {
                Debug.LogError($"[LevelBriefingUI] Scene '{sceneToLoad}' is not enabled in Build Settings! Run 'Tools > Sort It Out > Fix Build Settings Scene Flow'.");
                IsBriefingActive = false;
                if (modalRoot != null) modalRoot.SetActive(false);
                yield break;
            }

            SceneManager.LoadScene(sceneToLoad);
        }
    }
}
