using UnityEngine;
using UnityEngine.SceneManagement;

namespace SortItOut.Interaction
{
    /// <summary>
    /// In-game Pause & Settings Menu controller embedded inside the unified Gameplay HUD.
    /// Triggered by clicking the Top-Left Settings Gear Icon OR pressing the ESC keybind.
    /// Provides:
    /// - Continue (resumes gameplay)
    /// - Settings (opens the exact same SettingsPanelUI used in MainMenu: Resolution, Fullscreen, Volume, Keybinds)
    /// - Exit Level (restores timeScale, resets in-progress run inventory, and returns to LevelSelect)
    /// </summary>
    public class PauseMenuController : MonoBehaviour
    {
        public static PauseMenuController Instance { get; private set; }
        public static bool IsPaused { get; private set; }

        [Header("Top-Left Gear Button")]
        [SerializeField] private UnityEngine.UI.Button settingsGearButton;

        [Header("Pause Modal Hierarchy")]
        [SerializeField] private GameObject pauseModalRoot;
        [SerializeField] private GameObject pauseMainPanel;
        [SerializeField] private GameObject settingsPanelObject;
        [SerializeField] private SettingsPanelUI settingsPanelUI;

        [Header("Pause Menu Buttons")]
        [SerializeField] private UnityEngine.UI.Button continueButton;
        [SerializeField] private UnityEngine.UI.Button settingsButton;
        [SerializeField] private UnityEngine.UI.Button exitLevelButton;

        [Header("Navigation")]
        [SerializeField] private string exitLevelSceneName = "LevelSelect";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            GameSettingsManager.EnsureLoaded();

            if (settingsGearButton != null) settingsGearButton.onClick.AddListener(HandleGearButtonClicked);
            if (continueButton != null) continueButton.onClick.AddListener(ResumeGame);
            if (settingsButton != null) settingsButton.onClick.AddListener(ShowSettingsPanel);
            if (exitLevelButton != null) exitLevelButton.onClick.AddListener(ExitLevel);

            if (settingsPanelUI != null)
            {
                settingsPanelUI.Initialize(ShowPauseMainPanel);
            }

            // Ensure gameplay always starts unpaused
            IsPaused = false;
            Time.timeScale = 1f;
            if (settingsPanelObject != null) settingsPanelObject.SetActive(false);
            if (pauseMainPanel != null) pauseMainPanel.SetActive(false);
            if (pauseModalRoot != null) pauseModalRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;

            if (IsPaused)
            {
                IsPaused = false;
                Time.timeScale = 1f;
            }

            if (settingsGearButton != null) settingsGearButton.onClick.RemoveListener(HandleGearButtonClicked);
            if (continueButton != null) continueButton.onClick.RemoveListener(ResumeGame);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(ShowSettingsPanel);
            if (exitLevelButton != null) exitLevelButton.onClick.RemoveListener(ExitLevel);
        }

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;

            // Do not intercept ESC while Settings is actively listening for (or just cancelled) a keybind rebind
            if (settingsPanelUI != null &&
                (settingsPanelUI.IsListeningForKeybind || settingsPanelUI.LastCancelledFrame == Time.frameCount))
            {
                return;
            }

            // Do not open Pause Menu on the same ESC press that closes an open Prop/Storage UI
            if (StorageChestUI.IsAnyChestOpen || StorageChestUI.LastClosedFrame == Time.frameCount)
            {
                return;
            }

            // Do not open Pause Menu while transitioning out to the Sorting Minigame
            if (LevelCollectionTimer.Instance != null && LevelCollectionTimer.Instance.IsFinished)
            {
                return;
            }

            if (!IsPaused)
            {
                OpenPauseMenu();
            }
            else if (settingsPanelObject != null && settingsPanelObject.activeSelf)
            {
                ShowPauseMainPanel();
            }
            else
            {
                ResumeGame();
            }
        }

        private void HandleGearButtonClicked()
        {
            if (LevelCollectionTimer.Instance != null && LevelCollectionTimer.Instance.IsFinished)
            {
                return;
            }

            if (IsPaused)
            {
                ResumeGame();
            }
            else
            {
                OpenPauseMenu();
            }
        }

        public void OpenPauseMenu()
        {
            if (StorageChestUI.Instance != null && StorageChestUI.Instance.IsOpen)
            {
                StorageChestUI.Instance.Close();
            }

            GameAudioManager.PlaySfx(GameAudioManager.SoundId.PauseToggle, 0.85f);
            IsPaused = true;
            Time.timeScale = 0f;

            if (pauseModalRoot != null) pauseModalRoot.SetActive(true);
            ShowPauseMainPanel();
        }

        public void ShowPauseMainPanel()
        {
            GameAudioManager.PlaySfx(GameAudioManager.SoundId.UiClick, 0.72f);
            if (pauseMainPanel != null) pauseMainPanel.SetActive(true);
            if (settingsPanelObject != null) settingsPanelObject.SetActive(false);
        }

        public void ShowSettingsPanel()
        {
            GameAudioManager.PlaySfx(GameAudioManager.SoundId.UiClick, 0.8f);
            if (pauseMainPanel != null) pauseMainPanel.SetActive(false);
            if (settingsPanelObject != null) settingsPanelObject.SetActive(true);
            if (settingsPanelUI != null) settingsPanelUI.RefreshFromSavedSettings();
        }

        public void ResumeGame()
        {
            GameAudioManager.PlaySfx(GameAudioManager.SoundId.PauseToggle, 0.85f);
            IsPaused = false;
            Time.timeScale = 1f;

            if (settingsPanelObject != null) settingsPanelObject.SetActive(false);
            if (pauseMainPanel != null) pauseMainPanel.SetActive(false);
            if (pauseModalRoot != null) pauseModalRoot.SetActive(false);
            PlayerPrefs.Save();
        }

        public void ExitLevel()
        {
            GameAudioManager.PlaySfx(GameAudioManager.SoundId.UiClick, 0.82f);
            IsPaused = false;
            Time.timeScale = 1f;

            if (StorageChestUI.Instance != null && StorageChestUI.Instance.IsOpen)
            {
                StorageChestUI.Instance.Close();
            }

            if (TrashInventoryManager.Instance != null)
            {
                TrashInventoryManager.Instance.ClearInventory();
            }

            LevelProgressionManager.PendingSelectedLevelIndex = 0;
            PlayerPrefs.Save();

            string target = string.IsNullOrWhiteSpace(exitLevelSceneName)
                ? LevelProgressionManager.LevelSelectScene
                : exitLevelSceneName;

            if (Application.CanStreamedLevelBeLoaded(target))
            {
                SceneManager.LoadScene(target);
            }
            else if (Application.CanStreamedLevelBeLoaded(LevelProgressionManager.MainMenuScene))
            {
                SceneManager.LoadScene(LevelProgressionManager.MainMenuScene);
            }
        }
    }
}
