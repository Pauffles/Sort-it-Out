using System.Collections.Generic;
using System.IO;
using SortItOut.Interaction;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// Builds the complete uGUI Main Menu (Play: New Game/Continue, Settings with Screen Size/Keybinds/Volume,
    /// Credits), the Robbery Bob-style Level Select Map (Level 1/2/3 nodes + earned 0-3 stars),
    /// and the 5-Second Pre-Level Briefing screen.
    /// Registers all scenes in Build Settings. Never modifies SampleScene.unity.
    /// </summary>
    [InitializeOnLoad]
    public static class MenuAndLevelSelectBuilder
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string LevelSelectScenePath = "Assets/Scenes/LevelSelect.unity";
        private const string InteractionScenePath = "Assets/Scenes/Interaction.unity";
        private const string SortingScenePath = "Assets/Scenes/SortingMinigame.unity";
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        private const string BlackScenePath = "Assets/Scenes/Black.unity";

        private const string TimerPrefabPath = "Assets/PREFABS/Interaction/LevelCollectionTimer.prefab";
        private const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string WhiteSpritePath = "Assets/Interaction/Sprites/ui_white.png";
        private const string StarFilledPath = "Assets/Interaction/Sprites/Sorting/star_filled.png";
        private const string StarEmptyPath = "Assets/Interaction/Sprites/Sorting/star_empty.png";
        private const string LockIconPath = "Assets/Interaction/Sprites/Sorting/icon_lock.png";
        private const string LogoSpritePath = "Assets/Gamename (1).png";
        private const string MenuBgSpritePath = "Assets/1.png";
        private const string AutoBuildPrefKey = "SortItOut_MenusAndLevelSelectBuilt_v1";

        static MenuAndLevelSelectBuilder()
        {
            if (Application.isBatchMode) return;
            if (EditorPrefs.GetBool(AutoBuildPrefKey, false)) return;

            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (EditorPrefs.GetBool(AutoBuildPrefKey, false)) return;

                Scene active = SceneManager.GetActiveScene();
                if (active.isDirty)
                {
                    Debug.Log("[MenuAndLevelSelectBuilder] Scripts compiled! Save your open scene, then run 'Tools > Sort It Out > Build Main Menu & Level Select'.");
                    return;
                }

                EditorPrefs.SetBool(AutoBuildPrefKey, true);
                BuildAll();
            };
        }

        [MenuItem("Tools/Sort It Out/Build Main Menu & Level Select")]
        public static void BuildAll()
        {
            Dictionary<string, Sprite> menuSprites = MenuSpriteFactory.GenerateAllSprites();

            Sprite whiteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
            if (whiteSprite == null)
            {
                Dictionary<string, Sprite> baseSprites = InteractionSpriteFactory.GenerateAllSprites();
                baseSprites.TryGetValue("ui_white", out whiteSprite);
            }

            Sprite starFilled = AssetDatabase.LoadAssetAtPath<Sprite>(StarFilledPath);
            Sprite starEmpty = AssetDatabase.LoadAssetAtPath<Sprite>(StarEmptyPath);
            Sprite lockIcon = AssetDatabase.LoadAssetAtPath<Sprite>(LockIconPath);
            if (starFilled == null || starEmpty == null || lockIcon == null)
            {
                Dictionary<string, Sprite> sortSprites = SortingSpriteFactory.GenerateAllSprites();
                sortSprites.TryGetValue("star_filled", out starFilled);
                sortSprites.TryGetValue("star_empty", out starEmpty);
                sortSprites.TryGetValue("icon_lock", out lockIcon);
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);
            Sprite logoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LogoSpritePath);
            Sprite menuBgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MenuBgSpritePath);

            // 1. Point LevelCollectionTimer.prefab's Next Level target to LevelSelect for seamless full-loop progression
            UpdateTimerNextSceneToLevelSelect();

            // 2. Build Assets/Scenes/MainMenu.unity
            BuildMainMenuScene(menuSprites, whiteSprite, logoSprite, menuBgSprite, font);

            // 3. Build Assets/Scenes/LevelSelect.unity (Robbery Bob Map + 5-Second Briefing Screen)
            BuildLevelSelectScene(menuSprites, whiteSprite, starFilled, starEmpty, lockIcon, font);

            // 4. Register Build Settings (never modifying SampleScene.unity)
            ConfigureBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Open MainMenu so user can press Play immediately and walk through the whole flow!
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            Debug.Log("[MenuAndLevelSelectBuilder] Built MainMenu.unity, LevelSelect.unity (with 5-second Briefing), and updated Build Settings!");
        }

        private static void UpdateTimerNextSceneToLevelSelect()
        {
            if (!File.Exists(TimerPrefabPath)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(TimerPrefabPath);
            try
            {
                LevelCollectionTimer timer = root.GetComponent<LevelCollectionTimer>();
                if (timer != null)
                {
                    SerializedObject so = new SerializedObject(timer);
                    so.FindProperty("nextLevelSceneName").stringValue = "LevelSelect";
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, TimerPrefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---------------- 1. MAIN MENU SCENE ----------------

        private static void BuildMainMenuScene(
            Dictionary<string, Sprite> menuSprites,
            Sprite whiteSprite,
            Sprite logoSprite,
            Sprite bgSprite,
            TMP_FontAsset font)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera(new Color(0.10f, 0.16f, 0.24f, 1f));
            CreateEventSystem();
            GameObject canvasGo = CreateRootCanvas("MainMenuCanvas");
            MainMenuController menuCtrl = canvasGo.AddComponent<MainMenuController>();

            // Background skyline (reuses project's Assets/1.png if present) + soft readability scrim
            RectTransform bgRect = CreateUIPanel("Background", canvasGo.transform, bgSprite != null ? bgSprite : whiteSprite, bgSprite != null ? Color.white : new Color(0.14f, 0.24f, 0.34f, 1f));
            SetStretch(bgRect, Vector2.zero, Vector2.zero);

            RectTransform scrim = CreateUIPanel("ReadabilityScrim", canvasGo.transform, whiteSprite, new Color(0.05f, 0.09f, 0.14f, 0.56f));
            SetStretch(scrim, Vector2.zero, Vector2.zero);

            // Top Game Logo ("SORT IT OUT!" from Assets/Gamename (1).png)
            if (logoSprite != null)
            {
                RectTransform logoRect = CreateUIPanel("GameLogo", canvasGo.transform, logoSprite, Color.white);
                logoRect.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
                SetAnchored(logoRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(580f, 155f));
            }
            else
            {
                TextMeshProUGUI logoFallback = CreateTMP("GameTitle", canvasGo.transform, font, "SORT IT OUT!", 72f, FontStyles.Bold, new Color(0.96f, 0.84f, 0.32f, 1f), TextAlignmentOptions.Center);
                SetAnchored(logoFallback.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(720f, 96f));
            }

            // ---- PANEL A: MAIN BUTTONS ----
            RectTransform mainPanel = CreateCard("MainButtonsPanel", canvasGo.transform, whiteSprite, new Vector2(0f, -72f), new Vector2(460f, 476f));
            UnityEngine.UI.VerticalLayoutGroup mainVlg = mainPanel.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            mainVlg.padding = new RectOffset(32, 32, 32, 32);
            mainVlg.spacing = 16f;
            mainVlg.childAlignment = TextAnchor.MiddleCenter;
            mainVlg.childControlWidth = true;
            mainVlg.childControlHeight = true;
            mainVlg.childForceExpandWidth = true;
            mainVlg.childForceExpandHeight = true;

            UnityEngine.UI.Button playBtn = CreateMenuButton("PlayButton", mainPanel, whiteSprite, font, "PLAY", 30f, new Color(0.18f, 0.64f, 0.34f, 1f));
            UnityEngine.UI.Button shopBtn = CreateMenuButton("ShopButton", mainPanel, whiteSprite, font, "UPGRADABLES SHOP", 28f, new Color(0.84f, 0.54f, 0.14f, 1f));
            UnityEngine.UI.Button settingsBtn = CreateMenuButton("SettingsButton", mainPanel, whiteSprite, font, "SETTINGS", 28f, new Color(0.20f, 0.44f, 0.74f, 1f));
            UnityEngine.UI.Button creditsBtn = CreateMenuButton("CreditsButton", mainPanel, whiteSprite, font, "CREDITS", 28f, new Color(0.18f, 0.50f, 0.54f, 1f));
            UnityEngine.UI.Button quitBtn = CreateMenuButton("QuitButton", mainPanel, whiteSprite, font, "QUIT", 26f, new Color(0.58f, 0.22f, 0.24f, 1f));

            // ---- PANEL B: PLAY OPTIONS (NEW GAME / CONTINUE) ----
            RectTransform playPanel = CreateCard("PlayOptionsPanel", canvasGo.transform, whiteSprite, new Vector2(0f, -62f), new Vector2(580f, 420f));
            TextMeshProUGUI playTitle = CreateTMP("PlayTitle", playPanel, font, "CHOOSE MODE", 34f, FontStyles.Bold, new Color(0.96f, 0.84f, 0.34f, 1f), TextAlignmentOptions.Center);
            SetAnchored(playTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(-48f, 44f));

            // New Game button
            UnityEngine.UI.Button newGameBtn = CreateRichButton("NewGameButton", playPanel, whiteSprite, font, "NEW GAME", "Resets saved progress and starts fresh at Tutorial", new Color(0.18f, 0.64f, 0.34f, 1f), out _);
            SetAnchored(newGameBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(500f, 96f));

            // Continue button
            UnityEngine.UI.Button continueBtn = CreateRichButton("ContinueButton", playPanel, whiteSprite, font, "CONTINUE", "Load saved progress", new Color(0.20f, 0.46f, 0.78f, 1f), out TextMeshProUGUI continueSubTxt);
            SetAnchored(continueBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -206f), new Vector2(500f, 96f));

            // Back button
            UnityEngine.UI.Button playBackBtn = CreateMenuButton("PlayBackButton", playPanel, whiteSprite, font, "BACK", 24f, new Color(0.32f, 0.36f, 0.44f, 1f));
            SetAnchored(playBackBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(240f, 58f));
            playPanel.gameObject.SetActive(false);

            // ---- PANEL C: SETTINGS PANEL ----
            SettingsPanelUI settingsPanelUI = BuildSettingsPanel(canvasGo.transform, menuSprites, whiteSprite, font);
            settingsPanelUI.gameObject.SetActive(false);

            // ---- PANEL D: CREDITS PANEL ----
            RectTransform creditsPanel = CreateCard("CreditsPanel", canvasGo.transform, whiteSprite, new Vector2(0f, -52f), new Vector2(700f, 480f));
            TextMeshProUGUI credTitle = CreateTMP("CreditsTitle", creditsPanel, font, "CREDITS", 36f, FontStyles.Bold, new Color(0.96f, 0.84f, 0.34f, 1f), TextAlignmentOptions.Center);
            SetAnchored(credTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(-48f, 46f));

            string creditsBody =
                "<b>SORT IT OUT!</b>\n" +
                "Waste Segregation & Cleanup Adventure\n\n" +
                "<b>Developed By</b>\n" +
                "John Paul E. Pescuela\n" +
                "Kevin Ryan Alabarca\n" +
                "Mareon Jhan S. Pacete\n" +
                "Francis Adrianne S. Pulot\n\n" +
                "<b>Inspired By</b>\n" +
                "Robbery Bob";

            TextMeshProUGUI credText = CreateTMP("CreditsBody", creditsPanel, font, creditsBody, 21f, FontStyles.Normal, new Color(0.90f, 0.93f, 0.98f, 1f), TextAlignmentOptions.Center);
            SetAnchored(credText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(-64f, -180f));

            UnityEngine.UI.Button creditsBackBtn = CreateMenuButton("CreditsBackButton", creditsPanel, whiteSprite, font, "BACK", 24f, new Color(0.32f, 0.36f, 0.44f, 1f));
            SetAnchored(creditsBackBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(240f, 58f));
            creditsPanel.gameObject.SetActive(false);

            // Wire MainMenuController
            SerializedObject so = new SerializedObject(menuCtrl);
            so.FindProperty("levelSelectSceneName").stringValue = "LevelSelect";
            so.FindProperty("shopSceneName").stringValue = "PowerupsShop";
            so.FindProperty("mainButtonsPanel").objectReferenceValue = mainPanel.gameObject;
            so.FindProperty("playOptionsPanel").objectReferenceValue = playPanel.gameObject;
            so.FindProperty("settingsPanelObject").objectReferenceValue = settingsPanelUI.gameObject;
            so.FindProperty("creditsPanel").objectReferenceValue = creditsPanel.gameObject;
            so.FindProperty("playButton").objectReferenceValue = playBtn;
            so.FindProperty("shopButton").objectReferenceValue = shopBtn;
            so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            so.FindProperty("creditsButton").objectReferenceValue = creditsBtn;
            so.FindProperty("quitButton").objectReferenceValue = quitBtn;
            so.FindProperty("newGameButton").objectReferenceValue = newGameBtn;
            so.FindProperty("continueButton").objectReferenceValue = continueBtn;
            so.FindProperty("continueSubtitleText").objectReferenceValue = continueSubTxt;
            so.FindProperty("playBackButton").objectReferenceValue = playBackBtn;
            so.FindProperty("settingsPanelUI").objectReferenceValue = settingsPanelUI;
            so.FindProperty("creditsBackButton").objectReferenceValue = creditsBackBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static SettingsPanelUI BuildSettingsPanel(
            Transform parent,
            Dictionary<string, Sprite> menuSprites,
            Sprite whiteSprite,
            TMP_FontAsset font)
        {
            RectTransform panel = CreateCard("SettingsPanel", parent, whiteSprite, new Vector2(0f, -68f), new Vector2(920f, 700f));
            SettingsPanelUI settingsUI = panel.gameObject.AddComponent<SettingsPanelUI>();

            TextMeshProUGUI title = CreateTMP("SettingsTitle", panel, font, "SETTINGS", 36f, FontStyles.Bold, new Color(0.96f, 0.84f, 0.34f, 1f), TextAlignmentOptions.Center);
            SetAnchored(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(-48f, 44f));

            // ---- DISPLAY SECTION ----
            RectTransform displayBox = CreateSubCard("DisplaySection", panel, whiteSprite, new Vector2(0f, -78f), new Vector2(848f, 112f));
            TextMeshProUGUI dispHdr = CreateTMP("DisplayHeader", displayBox, font, "SCREEN SIZE", 16f, FontStyles.Bold, new Color(0.62f, 0.82f, 0.96f, 1f), TextAlignmentOptions.Left);
            SetAnchored(dispHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(20f, -10f), new Vector2(-40f, 22f));

            TextMeshProUGUI resLabel = CreateTMP("ResLabel", displayBox, font, "Resolution:", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            SetAnchored(resLabel.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 22f), new Vector2(160f, 44f));

            TMP_Dropdown resDropdown = CreateTMPDropdown("ResolutionDropdown", displayBox, whiteSprite, menuSprites["ui_dropdown_arrow"], menuSprites["ui_checkmark"], font);
            SetAnchored(resDropdown.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(180f, 20f), new Vector2(300f, 48f));

            UnityEngine.UI.Toggle fullscreenToggle = CreateCheckboxToggle("FullscreenToggle", displayBox, whiteSprite, menuSprites["ui_checkmark"], font, "Fullscreen");
            SetAnchored(fullscreenToggle.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 22f), new Vector2(250f, 44f));

            // ---- AUDIO SECTION ----
            RectTransform audioBox = CreateSubCard("AudioSection", panel, whiteSprite, new Vector2(0f, -204f), new Vector2(848f, 96f));
            TextMeshProUGUI audHdr = CreateTMP("AudioHeader", audioBox, font, "VOLUME", 16f, FontStyles.Bold, new Color(0.62f, 0.82f, 0.96f, 1f), TextAlignmentOptions.Left);
            SetAnchored(audHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(20f, -10f), new Vector2(-40f, 22f));

            TextMeshProUGUI volLabel = CreateTMP("VolumeLabel", audioBox, font, "Master Volume:", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            SetAnchored(volLabel.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 18f), new Vector2(200f, 38f));

            UnityEngine.UI.Slider volSlider = CreateVolumeSlider("MasterVolumeSlider", audioBox, whiteSprite, menuSprites["ui_slider_handle"]);
            SetAnchored(volSlider.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(230f, 22f), new Vector2(490f, 30f));

            TextMeshProUGUI volValTxt = CreateTMP("VolumeValue", audioBox, font, "100%", 24f, FontStyles.Bold, new Color(0.96f, 0.84f, 0.34f, 1f), TextAlignmentOptions.Right);
            SetAnchored(volValTxt.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-22f, 18f), new Vector2(96f, 38f));

            // ---- KEYBINDS SECTION ----
            RectTransform keysBox = CreateSubCard("KeybindsSection", panel, whiteSprite, new Vector2(0f, -314f), new Vector2(848f, 248f));
            TextMeshProUGUI keyHdr = CreateTMP("KeybindsHeader", keysBox, font, "KEYBINDS  (CLICK ANY KEY TO REBIND)", 16f, FontStyles.Bold, new Color(0.62f, 0.82f, 0.96f, 1f), TextAlignmentOptions.Left);
            SetAnchored(keyHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(20f, -10f), new Vector2(-40f, 22f));

            List<KeybindRebindButton> keyBtns = new List<KeybindRebindButton>
            {
                CreateKeybindRow("Key_MoveUp", keysBox, whiteSprite, font, "Move Up", KeybindAction.MoveUp, new Vector2(24f, -46f)),
                CreateKeybindRow("Key_MoveDown", keysBox, whiteSprite, font, "Move Down", KeybindAction.MoveDown, new Vector2(438f, -46f)),
                CreateKeybindRow("Key_MoveLeft", keysBox, whiteSprite, font, "Move Left", KeybindAction.MoveLeft, new Vector2(24f, -108f)),
                CreateKeybindRow("Key_MoveRight", keysBox, whiteSprite, font, "Move Right", KeybindAction.MoveRight, new Vector2(438f, -108f)),
                CreateKeybindRow("Key_Interact", keysBox, whiteSprite, font, "Interact (Pickup/Chest)", KeybindAction.Interact, new Vector2(24f, -172f), 800f)
            };

            // Status bar
            TextMeshProUGUI statusTxt = CreateTMP("StatusText", panel, font, "All settings save automatically to PlayerPrefs.", 18f, FontStyles.Italic, new Color(0.76f, 0.84f, 0.92f, 1f), TextAlignmentOptions.Center);
            SetAnchored(statusTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 94f), new Vector2(-48f, 28f));

            // Footer buttons
            UnityEngine.UI.Button resetBtn = CreateMenuButton("ResetDefaultsButton", panel, whiteSprite, font, "RESET DEFAULTS", 22f, new Color(0.58f, 0.36f, 0.16f, 1f));
            SetAnchored(resetBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36f, 22f), new Vector2(270f, 58f));

            UnityEngine.UI.Button backBtn = CreateMenuButton("SettingsBackButton", panel, whiteSprite, font, "BACK", 24f, new Color(0.20f, 0.56f, 0.34f, 1f));
            SetAnchored(backBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 22f), new Vector2(240f, 58f));

            // Keep DisplaySection last among content boxes so the open Resolution dropdown list renders on top of Audio/Keybinds!
            displayBox.SetAsLastSibling();

            SerializedObject so = new SerializedObject(settingsUI);
            so.FindProperty("resolutionDropdown").objectReferenceValue = resDropdown;
            so.FindProperty("fullscreenToggle").objectReferenceValue = fullscreenToggle;
            so.FindProperty("volumeSlider").objectReferenceValue = volSlider;
            so.FindProperty("volumeValueText").objectReferenceValue = volValTxt;
            so.FindProperty("rebindStatusText").objectReferenceValue = statusTxt;
            so.FindProperty("resetDefaultsButton").objectReferenceValue = resetBtn;
            so.FindProperty("backButton").objectReferenceValue = backBtn;

            SerializedProperty keysProp = so.FindProperty("keybindButtons");
            keysProp.arraySize = keyBtns.Count;
            for (int i = 0; i < keyBtns.Count; i++) keysProp.GetArrayElementAtIndex(i).objectReferenceValue = keyBtns[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            return settingsUI;
        }

        // ---------------- 2. ROBBERY BOB LEVEL SELECT MAP + 5s BRIEFING SCENE ----------------

        private static void BuildLevelSelectScene(
            Dictionary<string, Sprite> menuSprites,
            Sprite whiteSprite,
            Sprite starFilled,
            Sprite starEmpty,
            Sprite lockIcon,
            TMP_FontAsset font)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera(new Color(0.10f, 0.14f, 0.12f, 1f));
            CreateEventSystem();
            GameObject canvasGo = CreateRootCanvas("LevelSelectCanvas");

            LevelSelectController mapCtrl = canvasGo.AddComponent<LevelSelectController>();
            LevelBriefingUI briefingUI = canvasGo.AddComponent<LevelBriefingUI>();

            // Robbery Bob Top-Down Neighborhood Map Backdrop
            RectTransform mapBg = CreateUIPanel("RobberyBobMapBG", canvasGo.transform, menuSprites["level_map_bg"], Color.white);
            SetStretch(mapBg, Vector2.zero, Vector2.zero);

            // Top Header Bar
            RectTransform header = CreateUIPanel("HeaderBar", canvasGo.transform, whiteSprite, new Color(0.08f, 0.10f, 0.14f, 0.92f));
            SetAnchored(header, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 96f));

            UnityEngine.UI.Button backBtn = CreateMenuButton("BackToMenuButton", header, whiteSprite, font, "< MAIN MENU", 22f, new Color(0.28f, 0.34f, 0.44f, 1f));
            SetAnchored(backBtn.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(220f, 54f));

            TextMeshProUGUI mapTitle = CreateTMP("MapTitle", header, font, "NEIGHBORHOOD MAP — SELECT LEVEL", 32f, FontStyles.Bold, new Color(0.96f, 0.84f, 0.34f, 1f), TextAlignmentOptions.Center);
            SetAnchored(mapTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(820f, 40f));

            TextMeshProUGUI mapSub = CreateTMP("ProgressSubtitle", header, font, "Earn at least 1 Star to unlock the next neighborhood!", 18f, FontStyles.Normal, new Color(0.82f, 0.88f, 0.94f, 1f), TextAlignmentOptions.Center);
            SetAnchored(mapSub.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(820f, 26f));

            // Total Stars Counter Pill (Top-Right)
            RectTransform totalPill = CreateUIPanel("TotalStarsPill", header, whiteSprite, new Color(0.16f, 0.20f, 0.28f, 0.96f));
            SetAnchored(totalPill, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(246f, 56f));
            AddOutline(totalPill.gameObject, new Color(0.95f, 0.78f, 0.26f, 0.85f), new Vector2(2f, -2f));

            RectTransform totalStarIcon = CreateUIPanel("StarIcon", totalPill, starFilled, Color.white);
            totalStarIcon.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
            SetAnchored(totalStarIcon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(36f, 36f));

            TextMeshProUGUI totalStarsTxt = CreateTMP("TotalStarsText", totalPill, font, "0 / 9 STARS", 24f, FontStyles.Bold, new Color(0.98f, 0.88f, 0.36f, 1f), TextAlignmentOptions.Right);
            totalStarsTxt.rectTransform.anchorMin = Vector2.zero;
            totalStarsTxt.rectTransform.anchorMax = Vector2.one;
            totalStarsTxt.rectTransform.offsetMin = new Vector2(56f, 0f);
            totalStarsTxt.rectTransform.offsetMax = new Vector2(-16f, 0f);

            // ---- 3 LEVEL NODES ON THE DOTTED MAP TRAIL ----
            // Anchors align directly with the curved golden heist trail painted in MenuSpriteFactory!
            List<LevelNodeUI> nodes = new List<LevelNodeUI>
            {
                CreateLevelNode("LevelNode_1", canvasGo.transform, 1, "Training Courtyard", "Interaction", new Vector2(0.22f, 0.42f), menuSprites["map_pin"], whiteSprite, starFilled, starEmpty, lockIcon, font),
                CreateLevelNode("LevelNode_2", canvasGo.transform, 2, "GenSan City Plaza", "Interaction", new Vector2(0.50f, 0.60f), menuSprites["map_pin"], whiteSprite, starFilled, starEmpty, lockIcon, font),
                CreateLevelNode("LevelNode_3", canvasGo.transform, 3, "Downtown Cleanup", "Interaction", new Vector2(0.78f, 0.42f), menuSprites["map_pin"], whiteSprite, starFilled, starEmpty, lockIcon, font)
            };

            // ---- 5-SECOND PRE-LEVEL BRIEFING OVERLAY ----
            BuildBriefingModal(canvasGo.transform, briefingUI, whiteSprite, starFilled, font);

            // Wire LevelSelectController
            SerializedObject ctrlSo = new SerializedObject(mapCtrl);
            ctrlSo.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
            ctrlSo.FindProperty("totalStarsText").objectReferenceValue = totalStarsTxt;
            ctrlSo.FindProperty("progressSubtitleText").objectReferenceValue = mapSub;
            ctrlSo.FindProperty("backToMenuButton").objectReferenceValue = backBtn;
            ctrlSo.FindProperty("briefingUI").objectReferenceValue = briefingUI;
            SerializedProperty nodesProp = ctrlSo.FindProperty("levelNodes");
            nodesProp.arraySize = nodes.Count;
            for (int i = 0; i < nodes.Count; i++) nodesProp.GetArrayElementAtIndex(i).objectReferenceValue = nodes[i];
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, LevelSelectScenePath);
        }

        private static LevelNodeUI CreateLevelNode(
            string objName,
            Transform parent,
            int levelIndex,
            string displayName,
            string targetScene,
            Vector2 normalizedPos,
            Sprite pinSprite,
            Sprite whiteSprite,
            Sprite starFilled,
            Sprite starEmpty,
            Sprite lockIcon,
            TMP_FontAsset font)
        {
            RectTransform nodeRoot = CreateEmptyRect(objName, parent);
            SetAnchored(nodeRoot, normalizedPos, normalizedPos, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 230f));
            LevelNodeUI nodeComp = nodeRoot.gameObject.AddComponent<LevelNodeUI>();

            // Circular Map Pin Button
            RectTransform pinRect = CreateUIPanel("PinButton", nodeRoot, pinSprite, new Color(0.20f, 0.72f, 0.38f, 1f));
            UnityEngine.UI.Image pinImg = pinRect.GetComponent<UnityEngine.UI.Image>();
            pinImg.preserveAspect = true;
            pinImg.raycastTarget = true;
            SetAnchored(pinRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(118f, 118f));

            UnityEngine.UI.Button btn = pinRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = pinImg;

            TextMeshProUGUI numTxt = CreateTMP("LevelNumber", pinRect, font, levelIndex.ToString(), 52f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(numTxt.rectTransform, Vector2.zero, Vector2.zero);

            RectTransform lockRect = CreateUIPanel("LockIcon", pinRect, lockIcon, Color.white);
            lockRect.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
            SetAnchored(lockRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54f, 54f));
            lockRect.gameObject.SetActive(false);

            // Name Plaque below pin
            RectTransform plaque = CreateUIPanel("NamePlaque", nodeRoot, whiteSprite, new Color(0.10f, 0.12f, 0.17f, 0.92f));
            SetAnchored(plaque, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 56f), new Vector2(276f, 40f));
            AddOutline(plaque.gameObject, new Color(0.95f, 0.80f, 0.32f, 0.75f), new Vector2(1.5f, -1.5f));

            TextMeshProUGUI nameTxt = CreateTMP("LevelName", plaque, font, $"Level {levelIndex}: {displayName}", 18f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(nameTxt.rectTransform, new Vector2(8f, 2f), new Vector2(-8f, -2f));

            // 3 Earned Stars Row underneath the level node
            RectTransform starsRow = CreateUIPanel("StarsTray", nodeRoot, whiteSprite, new Color(0.08f, 0.10f, 0.14f, 0.86f));
            SetAnchored(starsRow, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(174f, 46f));
            UnityEngine.UI.HorizontalLayoutGroup hlg = starsRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 4, 4);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            UnityEngine.UI.Image[] starImgs = new UnityEngine.UI.Image[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform sRect = CreateUIPanel($"Star_{i + 1}", starsRow, starEmpty, Color.white);
                UnityEngine.UI.Image sImg = sRect.GetComponent<UnityEngine.UI.Image>();
                sImg.preserveAspect = true;
                starImgs[i] = sImg;
            }

            SerializedObject so = new SerializedObject(nodeComp);
            so.FindProperty("levelIndex").intValue = levelIndex;
            so.FindProperty("levelDisplayName").stringValue = displayName;
            so.FindProperty("gameplaySceneName").stringValue = targetScene;
            so.FindProperty("nodeButton").objectReferenceValue = btn;
            so.FindProperty("pinImage").objectReferenceValue = pinImg;
            so.FindProperty("levelNumberText").objectReferenceValue = numTxt;
            so.FindProperty("levelNameText").objectReferenceValue = nameTxt;
            so.FindProperty("lockIconObject").objectReferenceValue = lockRect.gameObject;
            so.FindProperty("starFilledSprite").objectReferenceValue = starFilled;
            so.FindProperty("starEmptySprite").objectReferenceValue = starEmpty;

            SerializedProperty starsProp = so.FindProperty("starImages");
            starsProp.arraySize = 3;
            for (int i = 0; i < 3; i++) starsProp.GetArrayElementAtIndex(i).objectReferenceValue = starImgs[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            return nodeComp;
        }

        private static void BuildBriefingModal(
            Transform parent,
            LevelBriefingUI briefingUI,
            Sprite whiteSprite,
            Sprite starFilled,
            TMP_FontAsset font)
        {
            RectTransform backdrop = CreateUIPanel("BriefingModal", parent, whiteSprite, new Color(0f, 0f, 0f, 0.78f));
            SetStretch(backdrop, Vector2.zero, Vector2.zero);
            backdrop.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            RectTransform card = CreateCard("BriefingCard", backdrop, whiteSprite, Vector2.zero, new Vector2(880f, 620f));
            card.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            TextMeshProUGUI hdrTxt = CreateTMP("MissionHeader", card, font, "MISSION BRIEFING — LEVEL 1", 36f, FontStyles.Bold, new Color(0.96f, 0.84f, 0.34f, 1f), TextAlignmentOptions.Center);
            SetAnchored(hdrTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(-48f, 48f));

            TextMeshProUGUI titleTxt = CreateTMP("LevelTitle", card, font, "Training Courtyard", 24f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetAnchored(titleTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(-48f, 34f));

            // 3 Star Winning Conditions Card
            RectTransform goalsBox = CreateSubCard("StarConditionsBox", card, whiteSprite, new Vector2(0f, -130f), new Vector2(780f, 248f));
            TextMeshProUGUI goalsHdr = CreateTMP("GoalsHeader", goalsBox, font, "3-STAR WINNING CONDITIONS", 18f, FontStyles.Bold, new Color(0.62f, 0.84f, 0.96f, 1f), TextAlignmentOptions.Left);
            SetAnchored(goalsHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(24f, -14f), new Vector2(-48f, 26f));

            TextMeshProUGUI cond1 = CreateBriefingStarRow("Condition1", goalsBox, starFilled, font, "1. Collect all trash  (ground sparkles & storage chests)", -56f);
            TextMeshProUGUI cond2 = CreateBriefingStarRow("Condition2", goalsBox, starFilled, font, "2. Finish within 1 minute  (beat the 01:00 timer)", -118f);
            TextMeshProUGUI cond3 = CreateBriefingStarRow("Condition3", goalsBox, starFilled, font, "3. Perfect sorting  (0 sorting mistakes, at least 1 item)", -180f);

            // 5-Second Countdown Display + Fill Bar
            TextMeshProUGUI countdownTxt = CreateTMP("CountdownText", card, font, "STARTING IN  5...", 42f, FontStyles.Bold, new Color(0.32f, 0.90f, 0.48f, 1f), TextAlignmentOptions.Center);
            SetAnchored(countdownTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 146f), new Vector2(-48f, 52f));

            RectTransform barBg = CreateUIPanel("CountdownBarBG", card, whiteSprite, new Color(0.20f, 0.24f, 0.30f, 1f));
            SetAnchored(barBg, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 114f), new Vector2(680f, 20f));

            RectTransform barFillRect = CreateUIPanel("CountdownBarFill", barBg, whiteSprite, new Color(0.96f, 0.76f, 0.20f, 1f));
            SetStretch(barFillRect, Vector2.zero, Vector2.zero);
            UnityEngine.UI.Image barFill = barFillRect.GetComponent<UnityEngine.UI.Image>();
            barFill.type = UnityEngine.UI.Image.Type.Filled;
            barFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            barFill.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            barFill.fillAmount = 1f;

            UnityEngine.UI.Button cancelBtn = CreateMenuButton("CancelBriefingButton", card, whiteSprite, font, "CANCEL", 22f, new Color(0.42f, 0.24f, 0.26f, 1f));
            SetAnchored(cancelBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(220f, 54f));

            backdrop.gameObject.SetActive(false);

            SerializedObject so = new SerializedObject(briefingUI);
            so.FindProperty("countdownDuration").floatValue = 5f;
            so.FindProperty("modalRoot").objectReferenceValue = backdrop.gameObject;
            so.FindProperty("levelHeaderText").objectReferenceValue = hdrTxt;
            so.FindProperty("levelTitleText").objectReferenceValue = titleTxt;
            so.FindProperty("condition1Text").objectReferenceValue = cond1;
            so.FindProperty("condition2Text").objectReferenceValue = cond2;
            so.FindProperty("condition3Text").objectReferenceValue = cond3;
            so.FindProperty("countdownText").objectReferenceValue = countdownTxt;
            so.FindProperty("countdownFillBar").objectReferenceValue = barFill;
            so.FindProperty("cancelButton").objectReferenceValue = cancelBtn;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TextMeshProUGUI CreateBriefingStarRow(string name, Transform parent, Sprite starSprite, TMP_FontAsset font, string label, float yOffset)
        {
            RectTransform row = CreateEmptyRect(name, parent);
            SetAnchored(row, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(24f, yOffset), new Vector2(-48f, 48f));

            RectTransform star = CreateUIPanel("Star", row, starSprite, Color.white);
            star.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
            SetAnchored(star, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(40f, 40f));

            TextMeshProUGUI txt = CreateTMP("Text", row, font, label, 23f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            txt.rectTransform.anchorMin = new Vector2(0f, 0f);
            txt.rectTransform.anchorMax = new Vector2(1f, 1f);
            txt.rectTransform.offsetMin = new Vector2(56f, 0f);
            txt.rectTransform.offsetMax = Vector2.zero;
            return txt;
        }

        // ---------------- 3. BUILD SETTINGS ----------------

        private static void ConfigureBuildSettings()
        {
            string[] orderedPaths =
            {
                MainMenuScenePath,
                LevelSelectScenePath,
                InteractionScenePath,
                SortingScenePath,
                SampleScenePath,
                BlackScenePath
            };

            List<EditorBuildSettingsScene> result = new List<EditorBuildSettingsScene>();
            foreach (string path in orderedPaths)
            {
                if (File.Exists(path))
                {
                    result.Add(new EditorBuildSettingsScene(path, true));
                }
            }

            // Preserve any additional user scenes that were already in Build Settings
            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            {
                if (!result.Exists(s => s.path == existing.path))
                {
                    result.Add(existing);
                }
            }

            EditorBuildSettings.scenes = result.ToArray();
        }

        // ---------------- REUSABLE UGUI WIDGET HELPERS ----------------

        private static void CreateCamera(Color bg)
        {
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.backgroundColor = bg;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 0f, -10f);
        }

        private static void CreateEventSystem()
        {
            GameObject eventGo = new GameObject("EventSystem");
            eventGo.AddComponent<EventSystem>();
            eventGo.AddComponent<InputSystemUIInputModule>();
        }

        private static GameObject CreateRootCanvas(string name)
        {
            GameObject go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            UnityEngine.UI.CanvasScaler scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            return go;
        }

        private static RectTransform CreateCard(string name, Transform parent, Sprite whiteSprite, Vector2 pos, Vector2 size)
        {
            RectTransform card = CreateUIPanel(name, parent, whiteSprite, new Color(0.11f, 0.14f, 0.19f, 0.95f));
            SetAnchored(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            AddOutline(card.gameObject, new Color(0.95f, 0.80f, 0.30f, 0.85f), new Vector2(3f, -3f));
            return card;
        }

        private static RectTransform CreateSubCard(string name, Transform parent, Sprite whiteSprite, Vector2 posFromTop, Vector2 size)
        {
            RectTransform box = CreateUIPanel(name, parent, whiteSprite, new Color(0.08f, 0.10f, 0.14f, 0.92f));
            SetAnchored(box, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), posFromTop, size);
            AddOutline(box.gameObject, new Color(0.26f, 0.30f, 0.38f, 0.9f), new Vector2(1.5f, -1.5f));
            return box;
        }

        private static UnityEngine.UI.Button CreateMenuButton(string name, Transform parent, Sprite whiteSprite, TMP_FontAsset font, string text, float fontSize, Color bgColor)
        {
            RectTransform rect = CreateUIPanel(name, parent, whiteSprite, bgColor);
            UnityEngine.UI.Image img = rect.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = true;
            AddOutline(rect.gameObject, new Color(1f, 1f, 1f, 0.25f), new Vector2(2f, -2f));

            UnityEngine.UI.Button btn = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;

            TextMeshProUGUI label = CreateTMP("Label", rect, font, text, fontSize, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(label.rectTransform, new Vector2(10f, 4f), new Vector2(-10f, -4f));
            return btn;
        }

        private static UnityEngine.UI.Button CreateRichButton(string name, Transform parent, Sprite whiteSprite, TMP_FontAsset font, string heading, string subtitle, Color bgColor, out TextMeshProUGUI subtitleOut)
        {
            RectTransform rect = CreateUIPanel(name, parent, whiteSprite, bgColor);
            UnityEngine.UI.Image img = rect.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = true;
            AddOutline(rect.gameObject, new Color(1f, 1f, 1f, 0.28f), new Vector2(2f, -2f));

            UnityEngine.UI.Button btn = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;

            TextMeshProUGUI hTxt = CreateTMP("Heading", rect, font, heading, 28f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetAnchored(hTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-24f, 36f));

            subtitleOut = CreateTMP("Subtitle", rect, font, subtitle, 16f, FontStyles.Normal, new Color(0.92f, 0.96f, 1f, 0.92f), TextAlignmentOptions.Center);
            SetAnchored(subtitleOut.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(-24f, 26f));
            return btn;
        }

        private static KeybindRebindButton CreateKeybindRow(string name, Transform parent, Sprite whiteSprite, TMP_FontAsset font, string displayLabel, KeybindAction action, Vector2 pos, float rowWidth = 386f)
        {
            RectTransform row = CreateUIPanel(name, parent, whiteSprite, new Color(0.14f, 0.17f, 0.22f, 0.95f));
            SetAnchored(row, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), pos, new Vector2(rowWidth, 50f));
            KeybindRebindButton comp = row.gameObject.AddComponent<KeybindRebindButton>();

            TextMeshProUGUI lbl = CreateTMP("ActionLabel", row, font, displayLabel, 20f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(1f, 1f);
            lbl.rectTransform.offsetMin = new Vector2(16f, 0f);
            lbl.rectTransform.offsetMax = new Vector2(-176f, 0f);

            RectTransform btnRect = CreateUIPanel("KeyButton", row, whiteSprite, new Color(0.20f, 0.24f, 0.30f, 1f));
            UnityEngine.UI.Image btnImg = btnRect.GetComponent<UnityEngine.UI.Image>();
            btnImg.raycastTarget = true;
            SetAnchored(btnRect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(156f, 38f));
            AddOutline(btnRect.gameObject, new Color(0.95f, 0.80f, 0.32f, 0.65f), new Vector2(1.5f, -1.5f));

            UnityEngine.UI.Button btn = btnRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = btnImg;

            TextMeshProUGUI keyTxt = CreateTMP("KeyText", btnRect, font, GameSettingsManager.GetKeybind(action).ToString(), 20f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(keyTxt.rectTransform, Vector2.zero, Vector2.zero);

            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("action").intValue = (int)action;
            so.FindProperty("rebindButton").objectReferenceValue = btn;
            so.FindProperty("buttonBackground").objectReferenceValue = btnImg;
            so.FindProperty("keyLabelText").objectReferenceValue = keyTxt;
            so.ApplyModifiedPropertiesWithoutUndo();

            return comp;
        }

        private static UnityEngine.UI.Toggle CreateCheckboxToggle(string name, Transform parent, Sprite whiteSprite, Sprite checkSprite, TMP_FontAsset font, string labelText)
        {
            RectTransform root = CreateEmptyRect(name, parent);
            UnityEngine.UI.Toggle toggle = root.gameObject.AddComponent<UnityEngine.UI.Toggle>();

            RectTransform boxBg = CreateUIPanel("BoxBG", root, whiteSprite, new Color(0.20f, 0.24f, 0.30f, 1f));
            UnityEngine.UI.Image bgImg = boxBg.GetComponent<UnityEngine.UI.Image>();
            bgImg.raycastTarget = true;
            SetAnchored(boxBg, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(36f, 36f));
            AddOutline(boxBg.gameObject, new Color(0.60f, 0.72f, 0.88f, 0.85f), new Vector2(1.5f, -1.5f));

            RectTransform checkRect = CreateUIPanel("Checkmark", boxBg, checkSprite, new Color(0.28f, 0.86f, 0.44f, 1f));
            UnityEngine.UI.Image checkImg = checkRect.GetComponent<UnityEngine.UI.Image>();
            checkImg.preserveAspect = true;
            SetStretch(checkRect, new Vector2(5f, 5f), new Vector2(-5f, -5f));

            TextMeshProUGUI lbl = CreateTMP("Label", root, font, labelText, 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(1f, 1f);
            lbl.rectTransform.offsetMin = new Vector2(50f, 0f);
            lbl.rectTransform.offsetMax = Vector2.zero;

            toggle.targetGraphic = bgImg;
            toggle.graphic = checkImg;
            toggle.isOn = true;
            return toggle;
        }

        private static UnityEngine.UI.Slider CreateVolumeSlider(string name, Transform parent, Sprite whiteSprite, Sprite handleSprite)
        {
            RectTransform root = CreateEmptyRect(name, parent);
            UnityEngine.UI.Slider slider = root.gameObject.AddComponent<UnityEngine.UI.Slider>();

            RectTransform track = CreateUIPanel("Background", root, whiteSprite, new Color(0.22f, 0.26f, 0.32f, 1f));
            SetAnchored(track, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 12f));

            RectTransform fillArea = CreateEmptyRect("FillArea", root);
            SetStretch(fillArea, new Vector2(0f, 9f), new Vector2(0f, -9f));
            RectTransform fill = CreateUIPanel("Fill", fillArea, whiteSprite, new Color(0.22f, 0.72f, 0.42f, 1f));
            SetStretch(fill, Vector2.zero, Vector2.zero);

            RectTransform handleArea = CreateEmptyRect("HandleSlideArea", root);
            SetStretch(handleArea, new Vector2(12f, 0f), new Vector2(-12f, 0f));
            RectTransform handle = CreateUIPanel("Handle", handleArea, handleSprite, Color.white);
            UnityEngine.UI.Image handleImg = handle.GetComponent<UnityEngine.UI.Image>();
            handleImg.raycastTarget = true;
            handleImg.preserveAspect = true;
            SetAnchored(handle, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        private static TMP_Dropdown CreateTMPDropdown(string name, Transform parent, Sprite whiteSprite, Sprite arrowSprite, Sprite checkSprite, TMP_FontAsset font)
        {
            RectTransform root = CreateUIPanel(name, parent, whiteSprite, new Color(0.20f, 0.24f, 0.30f, 1f));
            UnityEngine.UI.Image bgImg = root.GetComponent<UnityEngine.UI.Image>();
            bgImg.raycastTarget = true;
            AddOutline(root.gameObject, new Color(0.60f, 0.72f, 0.88f, 0.85f), new Vector2(1.5f, -1.5f));

            TMP_Dropdown dropdown = root.gameObject.AddComponent<TMP_Dropdown>();
            dropdown.targetGraphic = bgImg;

            TextMeshProUGUI captionTxt = CreateTMP("Label", root, font, "1920 x 1080", 20f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            captionTxt.rectTransform.anchorMin = Vector2.zero;
            captionTxt.rectTransform.anchorMax = Vector2.one;
            captionTxt.rectTransform.offsetMin = new Vector2(14f, 4f);
            captionTxt.rectTransform.offsetMax = new Vector2(-38f, -4f);

            RectTransform arrow = CreateUIPanel("Arrow", root, arrowSprite, Color.white);
            arrow.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
            SetAnchored(arrow, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(20f, 20f));

            // Dropdown Template List
            RectTransform template = CreateUIPanel("Template", root, whiteSprite, new Color(0.14f, 0.17f, 0.22f, 0.98f));
            template.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            SetAnchored(template, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(0f, 220f));
            AddOutline(template.gameObject, new Color(0.95f, 0.80f, 0.32f, 0.85f), new Vector2(2f, -2f));

            UnityEngine.UI.ScrollRect scroll = template.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;

            RectTransform viewport = CreateUIPanel("Viewport", template, whiteSprite, Color.white);
            viewport.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            SetStretch(viewport, Vector2.zero, Vector2.zero);
            UnityEngine.UI.Mask mask = viewport.gameObject.AddComponent<UnityEngine.UI.Mask>();
            mask.showMaskGraphic = false;

            RectTransform content = CreateEmptyRect("Content", viewport);
            SetAnchored(content, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 40f));

            // Item Template
            RectTransform itemRect = CreateEmptyRect("Item", content);
            SetAnchored(itemRect, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 40f));
            UnityEngine.UI.Toggle itemToggle = itemRect.gameObject.AddComponent<UnityEngine.UI.Toggle>();

            RectTransform itemBg = CreateUIPanel("Item Background", itemRect, whiteSprite, new Color(0.18f, 0.22f, 0.28f, 1f));
            itemBg.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            SetStretch(itemBg, Vector2.zero, Vector2.zero);

            RectTransform itemCheck = CreateUIPanel("Item Checkmark", itemRect, checkSprite, new Color(0.32f, 0.88f, 0.46f, 1f));
            itemCheck.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
            SetAnchored(itemCheck, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(20f, 20f));

            TextMeshProUGUI itemLbl = CreateTMP("Item Label", itemRect, font, "1920 x 1080", 19f, FontStyles.Normal, Color.white, TextAlignmentOptions.Left);
            itemLbl.rectTransform.anchorMin = Vector2.zero;
            itemLbl.rectTransform.anchorMax = Vector2.one;
            itemLbl.rectTransform.offsetMin = new Vector2(38f, 2f);
            itemLbl.rectTransform.offsetMax = new Vector2(-10f, -2f);

            itemToggle.targetGraphic = itemBg.GetComponent<UnityEngine.UI.Image>();
            itemToggle.graphic = itemCheck.GetComponent<UnityEngine.UI.Image>();
            itemToggle.isOn = true;

            scroll.viewport = viewport;
            scroll.content = content;

            dropdown.template = template;
            dropdown.captionText = captionTxt;
            dropdown.itemText = itemLbl;

            template.gameObject.SetActive(false);
            return dropdown;
        }

        private static RectTransform CreateEmptyRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static RectTransform CreateUIPanel(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return go.GetComponent<RectTransform>();
        }

        private static TextMeshProUGUI CreateTMP(string name, Transform parent, TMP_FontAsset font, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void AddOutline(GameObject go, Color color, Vector2 distance)
        {
            UnityEngine.UI.Outline outline = go.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
        }

        private static void SetAnchored(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }

        private static void SetStretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }
    }
}
