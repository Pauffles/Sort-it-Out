using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Controls the Main Menu scene (Assets/Scenes/MainMenu.unity):
    /// - Play -> Opens Play Options panel ("New Game" resets saved progress -> LevelSelect,
    ///           "Continue" keeps saved progress -> LevelSelect)
    /// - Settings -> Opens SettingsPanelUI (Screen Size, Keybinds, Master Volume saved to PlayerPrefs)
    /// - Credits -> Opens Credits panel with Back button
    /// - Quit -> Exits application
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Scene Navigation")]
        [SerializeField] private string levelSelectSceneName = "LevelSelect";
        [SerializeField] private string shopSceneName = "PowerupsShop";

        [Header("Menu Panels")]
        [SerializeField] private GameObject mainButtonsPanel;
        [SerializeField] private GameObject playOptionsPanel;
        [SerializeField] private GameObject settingsPanelObject;
        [SerializeField] private GameObject creditsPanel;

        [Header("Main Buttons")]
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private UnityEngine.UI.Button shopButton;
        [SerializeField] private UnityEngine.UI.Button settingsButton;
        [SerializeField] private UnityEngine.UI.Button creditsButton;
        [SerializeField] private UnityEngine.UI.Button quitButton;

        [Header("Play Sub-Panel Buttons")]
        [SerializeField] private UnityEngine.UI.Button newGameButton;
        [SerializeField] private UnityEngine.UI.Button continueButton;
        [SerializeField] private TextMeshProUGUI continueSubtitleText;
        [SerializeField] private UnityEngine.UI.Button playBackButton;

        [Header("Sub-Panel Controllers")]
        [SerializeField] private SettingsPanelUI settingsPanelUI;
        [SerializeField] private UnityEngine.UI.Button creditsBackButton;

        private void Awake()
        {
            GameSettingsManager.EnsureLoaded();
            GameSettingsManager.ApplyAudioAndDisplay();

            if (playButton != null) playButton.onClick.AddListener(ShowPlayOptions);
            if (shopButton != null) shopButton.onClick.AddListener(OpenShopScene);
            if (settingsButton != null) settingsButton.onClick.AddListener(ShowSettings);
            if (creditsButton != null) creditsButton.onClick.AddListener(ShowCredits);
            if (quitButton != null) quitButton.onClick.AddListener(HandleQuit);

            if (newGameButton != null) newGameButton.onClick.AddListener(HandleNewGame);
            if (continueButton != null) continueButton.onClick.AddListener(HandleContinue);
            if (playBackButton != null) playBackButton.onClick.AddListener(ShowMainPanel);

            if (creditsBackButton != null) creditsBackButton.onClick.AddListener(ShowMainPanel);

            if (settingsPanelUI != null)
            {
                settingsPanelUI.Initialize(ShowMainPanel);
            }
        }

        private void Start()
        {
            Time.timeScale = 1f;
            PowerupsShopController.ReturnSceneNameOverride = null;
            LevelProgressionManager.PendingSelectedLevelIndex = 0;
            SetActivePanels(true, false, false, false);
        }

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;

            if (settingsPanelUI != null &&
                (settingsPanelUI.IsListeningForKeybind || settingsPanelUI.LastCancelledFrame == Time.frameCount))
            {
                return;
            }

            if (mainButtonsPanel != null && !mainButtonsPanel.activeSelf)
            {
                ShowMainPanel();
            }
        }

        private void OnDestroy()
        {
            if (playButton != null) playButton.onClick.RemoveListener(ShowPlayOptions);
            if (shopButton != null) shopButton.onClick.RemoveListener(OpenShopScene);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(ShowSettings);
            if (creditsButton != null) creditsButton.onClick.RemoveListener(ShowCredits);
            if (quitButton != null) quitButton.onClick.RemoveListener(HandleQuit);

            if (newGameButton != null) newGameButton.onClick.RemoveListener(HandleNewGame);
            if (continueButton != null) continueButton.onClick.RemoveListener(HandleContinue);
            if (playBackButton != null) playBackButton.onClick.RemoveListener(ShowMainPanel);
            if (creditsBackButton != null) creditsBackButton.onClick.RemoveListener(ShowMainPanel);
        }

        public void ShowMainPanel()
        {
            GameAudioManager.PlaySfx(GameAudioManager.SoundId.UiClick, 0.78f);
            SetActivePanels(true, false, false, false);
        }

        public void ShowPlayOptions()
        {
            GameAudioManager.PlaySfx(GameAudioManager.SoundId.UiClick, 0.82f);
            SetActivePanels(false, true, false, false);
            RefreshContinueSummary();
        }

        public void ShowSettings()
        {
            GameAudioManager.PlaySfx(GameAudioManager.SoundId.UiClick, 0.82f);
            SetActivePanels(false, false, true, false);
            if (settingsPanelUI != null) settingsPanelUI.RefreshFromSavedSettings();
        }

        public void ShowCredits()
        {
            GameAudioManager.PlaySfx(GameAudioManager.SoundId.UiClick, 0.82f);
            SetActivePanels(false, false, false, true);
        }

        private void SetActivePanels(bool main, bool playOpts, bool settings, bool credits)
        {
            if (mainButtonsPanel != null) mainButtonsPanel.SetActive(main);
            if (playOptionsPanel != null) playOptionsPanel.SetActive(playOpts);
            if (settingsPanelObject != null) settingsPanelObject.SetActive(settings);
            if (creditsPanel != null) creditsPanel.SetActive(credits);
        }

        private void RefreshContinueSummary()
        {
            if (continueSubtitleText == null) return;

            int unlocked = LevelProgressionManager.GetHighestUnlockedLevel();
            int totalStars = LevelProgressionManager.GetTotalStarsEarned(LevelProgressionManager.TotalStages);
            int maxStars = LevelProgressionManager.TotalStages * 3;
            string stageName = LevelProgressionManager.GetStageDisplayName(unlocked);
            continueSubtitleText.text = totalStars > 0 || unlocked > 1
                ? $"Resume progress ({stageName} Unlocked • {totalStars} / {maxStars} Stars)"
                : "Load saved progress (Starts at Tutorial)";
        }

        private void HandleNewGame()
        {
            GameAudioManager.PlaySfx(GameAudioManager.SoundId.UiClick, 0.88f);
            LevelProgressionManager.ResetAllProgress();
            ShopUpgradesManager.ResetAllUpgrades();
            LevelProgressionManager.PendingSelectedLevelIndex = 0;

            if (TrashInventoryManager.Instance != null)
            {
                TrashInventoryManager.Instance.ClearInventory();
            }

            LoadLevelSelect();
        }

        private void OpenShopScene()
        {
            GameAudioManager.PlaySfx(GameAudioManager.SoundId.UiClick, 0.85f);
            PowerupsShopController.ReturnSceneNameOverride = null;
            if (Application.CanStreamedLevelBeLoaded(shopSceneName))
            {
                SceneManager.LoadScene(shopSceneName);
            }
            else
            {
                Debug.LogWarning($"[MainMenuController] Scene '{shopSceneName}' is not in Build Settings.");
            }
        }

        private void HandleContinue()
        {
            GameAudioManager.PlaySfx(GameAudioManager.SoundId.UiClick, 0.88f);
            LoadLevelSelect();
        }

        private void LoadLevelSelect()
        {
            if (Application.CanStreamedLevelBeLoaded(levelSelectSceneName))
            {
                SceneManager.LoadScene(levelSelectSceneName);
            }
            else
            {
                Debug.LogWarning($"[MainMenuController] Scene '{levelSelectSceneName}' is not in Build Settings.");
            }
        }

        private void HandleQuit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
