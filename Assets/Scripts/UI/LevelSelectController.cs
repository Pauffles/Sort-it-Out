using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Controls the Robbery Bob-style Neighborhood Map scene (Assets/Scenes/LevelSelect.unity).
    /// Displays all 5 stages (Tutorial -> Level 1..4 Houses) with unlocked/locked status, 0-3 earned stars per house,
    /// total stars earned, direct access to Upgradables Shop & Main Menu, and the 5-second Mission Briefing overlay.
    /// </summary>
    public class LevelSelectController : MonoBehaviour
    {
        [Header("Scene Navigation")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private string shopSceneName = "PowerupsShop";

        [Header("UI References")]
        [SerializeField] private List<LevelNodeUI> levelNodes = new List<LevelNodeUI>();
        [SerializeField] private TextMeshProUGUI totalStarsText;
        [SerializeField] private TextMeshProUGUI progressSubtitleText;
        [SerializeField] private UnityEngine.UI.Button backToMenuButton;
        [SerializeField] private UnityEngine.UI.Button shopButton;
        [SerializeField] private LevelBriefingUI briefingUI;
        [SerializeField] private GameObject mapNoticeBanner;
        [SerializeField] private TextMeshProUGUI mapNoticeText;

        private float noticeHideTime;

        private void Awake()
        {
            GameSettingsManager.EnsureLoaded();
            GameSettingsManager.ApplyAudioAndDisplay();

            if (backToMenuButton != null) backToMenuButton.onClick.AddListener(HandleBackToMenu);
            if (shopButton != null) shopButton.onClick.AddListener(HandleOpenShop);
        }

        private void OnDestroy()
        {
            if (backToMenuButton != null) backToMenuButton.onClick.RemoveListener(HandleBackToMenu);
            if (shopButton != null) shopButton.onClick.RemoveListener(HandleOpenShop);
        }

        private void Start()
        {
            Time.timeScale = 1f;
            LevelProgressionManager.PendingSelectedLevelIndex = 0;
            if (mapNoticeBanner != null) mapNoticeBanner.SetActive(false);
            RefreshMap();
        }

        private void Update()
        {
            if (mapNoticeBanner != null && mapNoticeBanner.activeSelf && Time.time >= noticeHideTime)
            {
                mapNoticeBanner.SetActive(false);
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HandleBackToMenu();
            }
        }

        public void RefreshMap()
        {
            int earnedTotal = 0;
            int maxPossible = levelNodes.Count * 3;

            foreach (LevelNodeUI node in levelNodes)
            {
                if (node == null) continue;
                node.Initialize(HandleLevelSelected);
                earnedTotal += node.EarnedStars;
            }

            if (totalStarsText != null)
            {
                totalStarsText.text = $"{earnedTotal} / {maxPossible} STARS";
            }

            if (progressSubtitleText != null)
            {
                int highest = LevelProgressionManager.GetHighestUnlockedLevel();
                if (highest >= LevelProgressionManager.TotalStages)
                {
                    progressSubtitleText.text = "All Houses Unlocked!  •  Complete every house to earn 15 / 15 Stars!";
                }
                else
                {
                    string unlockedName = LevelProgressionManager.GetStageDisplayName(highest);
                    progressSubtitleText.text = $"Unlocked up to: {unlockedName}  •  Finish each house with 1+ Star to unlock the next!";
                }
            }
        }

        private void HandleLevelSelected(LevelNodeUI node)
        {
            if (node == null) return;
            if (!node.IsUnlocked)
            {
                GameAudioManager.PlaySfx(GameAudioManager.SoundId.CarryFull, 0.7f);
                return;
            }

            GameAudioManager.PlaySfx(GameAudioManager.SoundId.UiClick, 0.85f);

            string targetScene = !string.IsNullOrWhiteSpace(node.GameplaySceneName)
                ? node.GameplaySceneName
                : LevelProgressionManager.GetStageSceneName(node.LevelIndex);

            if (string.IsNullOrWhiteSpace(targetScene) || !Application.CanStreamedLevelBeLoaded(targetScene))
            {
                ShowMapNotice($"{node.LevelDisplayName} — Scene '{targetScene}' is not enabled in Build Settings.");
                return;
            }

            if (briefingUI != null)
            {
                briefingUI.StartBriefing(node.LevelIndex, node.LevelDisplayName, targetScene);
            }
            else
            {
                LevelProgressionManager.PendingSelectedLevelIndex = node.LevelIndex;
                SceneManager.LoadScene(targetScene);
            }
        }

        private void HandleOpenShop()
        {
            GameAudioManager.PlaySfx(GameAudioManager.SoundId.UiClick, 0.85f);
            if (briefingUI != null && briefingUI.IsBriefingActive)
            {
                briefingUI.CancelBriefing();
            }

            PowerupsShopController.ReturnSceneNameOverride = LevelProgressionManager.LevelSelectScene;
            string target = string.IsNullOrWhiteSpace(shopSceneName) ? LevelProgressionManager.ShopScene : shopSceneName;
            if (Application.CanStreamedLevelBeLoaded(target))
            {
                SceneManager.LoadScene(target);
            }
            else
            {
                ShowMapNotice($"Shop scene '{target}' is not enabled in Build Settings.");
            }
        }

        private void ShowMapNotice(string msg)
        {
            if (mapNoticeBanner == null || mapNoticeText == null)
            {
                Debug.Log("[LevelSelectController] " + msg);
                return;
            }

            mapNoticeText.text = msg;
            mapNoticeBanner.SetActive(true);
            noticeHideTime = Time.time + 3.0f;
        }

        private void HandleBackToMenu()
        {
            GameAudioManager.PlaySfx(GameAudioManager.SoundId.UiClick, 0.8f);
            if (briefingUI != null && briefingUI.IsBriefingActive)
            {
                briefingUI.CancelBriefing();
                return;
            }

            string target = string.IsNullOrWhiteSpace(mainMenuSceneName) ? LevelProgressionManager.MainMenuScene : mainMenuSceneName;
            if (Application.CanStreamedLevelBeLoaded(target))
            {
                SceneManager.LoadScene(target);
            }
        }
    }
}
