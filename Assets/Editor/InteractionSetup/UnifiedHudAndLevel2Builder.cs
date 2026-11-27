using System;
using System.Collections.Generic;
using System.IO;
using SortItOut.Interaction;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// Builds and applies the Unified Gameplay HUD + Designs Level 2: MJ's House:
    /// 1. Generates crisp pixel-art Settings Gear icon (Assets/Interaction/Sprites/Menu/icon_gear.png).
    /// 2. Rebuilds Assets/PREFABS/Interaction/TrashHUD.prefab:
    ///    - Top-Left: ONLY the clickable Settings Gear Icon (also toggled by ESC)
    ///    - Top-Center: Real-Time Stopwatch (counts UP from 00:00 + Star Goal)
    ///    - Top-Right: "Trash Collected : X" (goal hidden, no trash categories)
    ///    - Right Side (below Top-Right): Carry Capacity UI ("0 / 3" -> "3/3 FULL")
    ///    - Embedded Pause Menu (Continue, Settings, Exit Level) reusing the exact same SettingsPanelUI from MainMenu
    /// 3. Applies ONLY the unified HUD to Level 1 - Paul's House.unity (leaves map/tiles/furniture/player/camera 100% untouched!)
    ///    and refreshes TrashHUD in Tutorial.unity & Interaction.unity.
    /// 4. Designs Assets/Levels/Level 2 - MJ's House.unity (44x34 tiles, 2.3x larger than Level 1) using
    ///    Assets/Imported tile maps/ floors, walls, doors, windows, and furniture props + unified HUD & CameraFollow.
    /// 5. Wires Node_Level2_MJsHouse in LevelSelect.unity -> "Level 2 - MJ's House" and updates Build Settings.
    /// </summary>
    [InitializeOnLoad]
    public static class UnifiedHudAndLevel2Builder
    {
        private const string AutoBuildPrefKey = "SortItOut_UnifiedHudAndLevel2_v1";

        // Paths - Prefabs & Sprites
        private const string PrefabRoot = "Assets/PREFABS/Interaction";
        private const string HudPrefabPath = PrefabRoot + "/TrashHUD.prefab";
        private const string TimerPrefabPath = PrefabRoot + "/LevelCollectionTimer.prefab";
        private const string InventoryPrefabPath = PrefabRoot + "/TrashInventoryManager.prefab";
        private const string Level1PlayerPrefabPath = "Assets/PREFABS/Idle Variant.prefab";
        private const string FallbackPlayerPrefabPath = "Assets/PREFABS/Idle.prefab";

        private const string MenuSpritesFolder = "Assets/Interaction/Sprites/Menu";
        private const string GearIconPath = MenuSpritesFolder + "/icon_gear.png";
        private const string CheckmarkPath = MenuSpritesFolder + "/ui_checkmark.png";
        private const string SliderHandlePath = MenuSpritesFolder + "/ui_slider_handle.png";
        private const string DropdownArrowPath = MenuSpritesFolder + "/ui_dropdown_arrow.png";

        private const string WhiteSpritePath = "Assets/Interaction/Sprites/ui_white.png";
        private const string McPanelPath = "Assets/Interaction/Sprites/mc_panel_bg.png";
        private const string McSlotPath = "Assets/Interaction/Sprites/mc_slot_bg.png";
        private const string ClockIconPath = "Assets/Interaction/Sprites/Sorting/icon_clock.png";
        private const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        // Paths - Scenes
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string ShopScenePath = "Assets/Scenes/PowerupsShop.unity";
        private const string LevelSelectScenePath = "Assets/Scenes/LevelSelect.unity";
        private const string TutorialScenePath = "Assets/Levels/Tutorial.unity";
        private const string Level1ScenePath = "Assets/Levels/Level 1 - Paul's House.unity";
        private const string Level2ScenePath = "Assets/Levels/Level 2 - MJ's House.unity";
        private const string SortingScenePath = "Assets/Scenes/SortingMinigame.unity";
        private const string InteractionScenePath = "Assets/Scenes/Interaction.unity";
        private const string BlackScenePath = "Assets/Scenes/Black.unity";

        // Paths - Level 2 Art & Tiles
        private const string ImportedTilemapsRoot = "Assets/Imported tile maps";
        private const string FloorsTileFolder = ImportedTilemapsRoot + "/floors";
        private const string Level2ArtRoot = "Assets/Map/Level2_MJsHouse";
        private const string Level2PropsFolder = Level2ArtRoot + "/Props";
        private const string Level2TilesFolder = Level2ArtRoot + "/Tiles";

        static UnifiedHudAndLevel2Builder()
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
                    Debug.Log("[UnifiedHudAndLevel2Builder] Scripts compiled! Save your current scene, then run 'Tools > Sort It Out > Apply Unified HUD & Build Level 2 (MJ's House)'.");
                    return;
                }

                EditorPrefs.SetBool(AutoBuildPrefKey, true);
                BuildAll();
            };
        }

        [MenuItem("Tools/Sort It Out/Apply Unified HUD & Build Level 2 (MJ's House)")]
        public static void BuildAll()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Levels"))
            {
                AssetDatabase.CreateFolder("Assets", "Levels");
            }

            // 1. Ensure Menu UI control sprites + crisp Settings Gear Icon exist
            Sprite gearIcon = GenerateGearIconSprite();
            EnsureMenuControlSprites();

            Sprite whiteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
            Sprite mcPanel = AssetDatabase.LoadAssetAtPath<Sprite>(McPanelPath);
            Sprite mcSlot = AssetDatabase.LoadAssetAtPath<Sprite>(McSlotPath);
            Sprite clockIcon = AssetDatabase.LoadAssetAtPath<Sprite>(ClockIconPath);
            Sprite checkSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CheckmarkPath);
            Sprite sliderHandle = AssetDatabase.LoadAssetAtPath<Sprite>(SliderHandlePath);
            Sprite dropdownArrow = AssetDatabase.LoadAssetAtPath<Sprite>(DropdownArrowPath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);

            // 2. Rebuild unified TrashHUD.prefab
            GameObject hudPrefab = null;
            try
            {
                hudPrefab = RebuildUnifiedTrashHudPrefab(
                    gearIcon,
                    whiteSprite,
                    mcPanel,
                    mcSlot,
                    clockIcon,
                    checkSprite,
                    sliderHandle,
                    dropdownArrow,
                    font);
            }
            catch (Exception ex)
            {
                Debug.LogError("[UnifiedHudAndLevel2Builder] Failed rebuilding TrashHUD.prefab: " + ex);
                return;
            }

            // 3. Apply ONLY the unified HUD to Level 1 - Paul's House.unity (map untouched!)
            try
            {
                ApplyHudOnlyToLevel1(hudPrefab);
            }
            catch (Exception ex)
            {
                Debug.LogError("[UnifiedHudAndLevel2Builder] Failed applying HUD to Level 1: " + ex);
            }

            // 4. Refresh TrashHUD in Tutorial.unity and Interaction.unity
            try
            {
                RefreshHudInScene(TutorialScenePath, hudPrefab);
                RefreshHudInScene(InteractionScenePath, hudPrefab);
            }
            catch (Exception ex)
            {
                Debug.LogError("[UnifiedHudAndLevel2Builder] Failed refreshing HUD in Tutorial/Interaction: " + ex);
            }

            // 5. Build Level 2: MJ's House (44x34 multi-room interior using Assets/Imported tile maps/)
            try
            {
                BuildLevel2MJsHouseScene(hudPrefab);
            }
            catch (Exception ex)
            {
                Debug.LogError("[UnifiedHudAndLevel2Builder] Failed building Level 2 - MJ's House: " + ex);
            }

            // 6. Wire LevelSelect Node_Level2_MJsHouse -> "Level 2 - MJ's House" & update Build Settings
            try
            {
                WireLevel2InLevelSelect();
                EnsureBuildSettings();
            }
            catch (Exception ex)
            {
                Debug.LogError("[UnifiedHudAndLevel2Builder] Failed wiring LevelSelect / Build Settings: " + ex);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (File.Exists(Level2ScenePath))
            {
                EditorSceneManager.OpenScene(Level2ScenePath, OpenSceneMode.Single);
            }

            Debug.Log("[UnifiedHudAndLevel2Builder] Completed! Unified HUD (Top-Left Gear/ESC Pause+Settings, Top-Center Timer, Top-Right Trash Collected, Right Carry) applied to all levels, and Level 2 - MJ's House created in Assets/Levels/!");
        }

        // =========================================================================
        // 1. PIXEL-ART SETTINGS GEAR ICON SPRITE
        // =========================================================================

        private static Sprite GenerateGearIconSprite()
        {
            Directory.CreateDirectory(MenuSpritesFolder);

            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32[] pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

            Color32 outline = new Color32(28, 34, 44, 255);
            Color32 bodyLight = new Color32(242, 246, 252, 255);
            Color32 bodyMid = new Color32(206, 214, 226, 255);
            Color32 bodyShade = new Color32(162, 174, 192, 255);

            float cx = (size - 1) * 0.5f;
            float cy = (size - 1) * 0.5f;

            // Evaluate gear signed shape: 8 crisp teeth + outer ring + center hole
            bool[,] solid = new bool[size, size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float toothWave = Mathf.Cos(ang * 8f);
                    float outerR = toothWave > 0.25f ? 13.4f : 10.2f;
                    bool inGear = (r <= outerR) && (r >= 4.4f);
                    solid[x, y] = inGear;
                }
            }

            // Paint dark 1px outline around solid pixels, then shade gear body top-to-bottom
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (solid[x, y])
                    {
                        float t = (float)y / (size - 1);
                        Color32 c = t > 0.65f ? bodyLight : (t > 0.32f ? bodyMid : bodyShade);
                        pixels[y * size + x] = c;
                    }
                    else
                    {
                        bool adj =
                            (x > 0 && solid[x - 1, y]) ||
                            (x < size - 1 && solid[x + 1, y]) ||
                            (y > 0 && solid[x, y - 1]) ||
                            (y < size - 1 && solid[x, y + 1]);
                        if (adj) pixels[y * size + x] = outline;
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(GearIconPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.Refresh();
            ConfigureSpriteImporter(GearIconPath, 16f);
            AssetDatabase.Refresh();
            return AssetDatabase.LoadAssetAtPath<Sprite>(GearIconPath);
        }

        private static void EnsureMenuControlSprites()
        {
            if (File.Exists(CheckmarkPath) && File.Exists(SliderHandlePath) && File.Exists(DropdownArrowPath))
            {
                return;
            }
            MenuSpriteFactory.GenerateAllSprites();
        }

        // =========================================================================
        // 2. REBUILD UNIFIED TRASHHUD.PREFAB (TOP-LEFT GEAR, TOP-CENTER TIMER,
        //    TOP-RIGHT TRASH COLLECTED, RIGHT CARRY, PAUSE + MAINMENU SETTINGS)
        // =========================================================================

        private static GameObject RebuildUnifiedTrashHudPrefab(
            Sprite gearIcon,
            Sprite whiteSprite,
            Sprite mcPanel,
            Sprite mcSlot,
            Sprite clockIcon,
            Sprite checkSprite,
            Sprite sliderHandle,
            Sprite dropdownArrow,
            TMP_FontAsset font)
        {
            GameObject canvasGo = new GameObject("TrashHUD");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            UnityEngine.UI.CanvasScaler scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            TrashHUDController hudCtrl = canvasGo.AddComponent<TrashHUDController>();
            StorageChestUI propGridUI = canvasGo.AddComponent<StorageChestUI>();
            PauseMenuController pauseCtrl = canvasGo.AddComponent<PauseMenuController>();

            // ---- A. TOP-LEFT: ONLY THE SETTINGS GEAR ICON BUTTON (Click or ESC) ----
            RectTransform gearBtnRect = CreateUIPanel("SettingsGearButton", canvasGo.transform, whiteSprite, new Color(0.11f, 0.13f, 0.17f, 0.94f));
            SetAnchored(gearBtnRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(68f, 68f));
            AddOutline(gearBtnRect.gameObject, new Color(0.42f, 0.48f, 0.58f, 0.92f), new Vector2(2f, -2f));

            UnityEngine.UI.Image gearBtnImg = gearBtnRect.GetComponent<UnityEngine.UI.Image>();
            gearBtnImg.raycastTarget = true;
            UnityEngine.UI.Button gearBtn = gearBtnRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            gearBtn.targetGraphic = gearBtnImg;
            UnityEngine.UI.ColorBlock gearColors = gearBtn.colors;
            gearColors.normalColor = Color.white;
            gearColors.highlightedColor = new Color(1.18f, 1.18f, 1.25f, 1f);
            gearColors.pressedColor = new Color(0.82f, 0.86f, 0.94f, 1f);
            gearBtn.colors = gearColors;

            RectTransform gearIconRect = CreateUIPanel("GearIcon", gearBtnRect, gearIcon != null ? gearIcon : whiteSprite, Color.white);
            UnityEngine.UI.Image gearIconImg = gearIconRect.GetComponent<UnityEngine.UI.Image>();
            gearIconImg.preserveAspect = true;
            gearIconImg.raycastTarget = false;
            SetAnchored(gearIconRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));

            // ---- B. TOP-CENTER: REAL-TIME STOPWATCH ----
            RectTransform timerCard = CreateUIPanel("RealTimeTimerCard", canvasGo.transform, whiteSprite, new Color(0.11f, 0.13f, 0.17f, 0.92f));
            SetAnchored(timerCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(310f, 100f));
            AddOutline(timerCard.gameObject, new Color(0.32f, 0.36f, 0.44f, 0.9f), new Vector2(2f, -2f));

            if (clockIcon != null)
            {
                RectTransform clk = CreateUIPanel("ClockIcon", timerCard, clockIcon, Color.white);
                clk.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
                SetAnchored(clk, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -16f), new Vector2(34f, 34f));
            }

            TextMeshProUGUI timerVal = CreateTMP("TimerValue", timerCard, font, "00:00", 44f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetAnchored(timerVal.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(12f, -10f), new Vector2(-40f, 52f));

            TextMeshProUGUI starGoalTxt = CreateTMP("StarTimeGoal", timerCard, font, "STAR GOAL: UNDER 01:00", 15f, FontStyles.Bold, new Color(0.70f, 0.86f, 0.96f, 1f), TextAlignmentOptions.Center);
            SetAnchored(starGoalTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(-24f, 24f));

            // ---- C. TOP-RIGHT: "Trash Collected : X" ONLY (Goal Hidden, No Trash Types) ----
            RectTransform collectedCard = CreateUIPanel("TrashCollectedCard", canvasGo.transform, whiteSprite, new Color(0.11f, 0.13f, 0.17f, 0.92f));
            SetAnchored(collectedCard, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(356f, 74f));
            AddOutline(collectedCard.gameObject, new Color(0.32f, 0.36f, 0.44f, 0.9f), new Vector2(2f, -2f));

            TextMeshProUGUI countTxt = CreateTMP("TrashCountText", collectedCard, font, "Trash Collected : 0", 30f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(countTxt.rectTransform, new Vector2(16f, 6f), new Vector2(-16f, -6f));

            // ---- D. RIGHT SIDE (BELOW TOP-RIGHT): CARRY CAPACITY UI ("0 / 3" -> "3/3 FULL") ----
            RectTransform carryBorder = CreateUIPanel("CarryCapacityCard", canvasGo.transform, whiteSprite, new Color(0.32f, 0.36f, 0.44f, 0.9f));
            SetAnchored(carryBorder, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -114f), new Vector2(268f, 134f));

            RectTransform carryInner = CreateUIPanel("InnerBG", carryBorder, whiteSprite, new Color(0.11f, 0.13f, 0.17f, 0.95f));
            SetStretch(carryInner, new Vector2(3f, 3f), new Vector2(-3f, -3f));

            TextMeshProUGUI carryStatus = CreateTMP("CarryStatus", carryInner, font, "CARRIED TRASH", 15f, FontStyles.Bold, new Color(0.74f, 0.84f, 0.94f, 1f), TextAlignmentOptions.Center);
            SetAnchored(carryStatus.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-18f, 24f));

            TextMeshProUGUI carryCount = CreateTMP("CarryCount", carryInner, font, "0 / 3", 42f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetAnchored(carryCount.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(-18f, 52f));

            RectTransform carryBarBg = CreateUIPanel("CarryBarBG", carryInner, whiteSprite, new Color(0.22f, 0.25f, 0.30f, 1f));
            SetAnchored(carryBarBg, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(-36f, 14f));

            RectTransform carryFillRect = CreateUIPanel("CarryFill", carryBarBg, whiteSprite, new Color(0.24f, 0.72f, 0.88f, 1f));
            SetStretch(carryFillRect, Vector2.zero, Vector2.zero);
            UnityEngine.UI.Image carryFillImg = carryFillRect.GetComponent<UnityEngine.UI.Image>();
            carryFillImg.type = UnityEngine.UI.Image.Type.Filled;
            carryFillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            carryFillImg.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            carryFillImg.fillAmount = 0f;

            // ---- E. TOAST FEEDBACK (Below Top-Center Timer) ----
            RectTransform toastRect = CreateUIPanel("ToastContainer", canvasGo.transform, whiteSprite, new Color(0.14f, 0.44f, 0.24f, 0.94f));
            SetAnchored(toastRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(660f, 50f));
            AddOutline(toastRect.gameObject, new Color(1f, 1f, 1f, 0.25f), new Vector2(2f, -2f));
            TextMeshProUGUI toastTxt = CreateTMP("ToastText", toastRect, font, "+ Trash", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(toastTxt.rectTransform, new Vector2(16f, 4f), new Vector2(-16f, -4f));
            toastRect.gameObject.SetActive(false);

            // ---- F. PROP INTERACT STORAGE MODAL ----
            BuildPropStorageModal(canvasGo.transform, propGridUI, mcPanel, mcSlot, whiteSprite, font);

            // ---- G. PAUSE & MAIN-MENU SETTINGS MODAL (Highest sibling order!) ----
            BuildPauseAndSettingsModal(
                canvasGo.transform,
                pauseCtrl,
                gearBtn,
                whiteSprite,
                checkSprite,
                sliderHandle,
                dropdownArrow,
                font);

            // Wire TrashHUDController
            SerializedObject hudSo = new SerializedObject(hudCtrl);
            hudSo.FindProperty("trashCountText").objectReferenceValue = countTxt;
            hudSo.FindProperty("timerPanel").objectReferenceValue = timerCard.gameObject;
            hudSo.FindProperty("timerText").objectReferenceValue = timerVal;
            hudSo.FindProperty("starTimeGoalText").objectReferenceValue = starGoalTxt;
            hudSo.FindProperty("carryPanel").objectReferenceValue = carryBorder.gameObject;
            hudSo.FindProperty("carryCountText").objectReferenceValue = carryCount;
            hudSo.FindProperty("carryStatusText").objectReferenceValue = carryStatus;
            hudSo.FindProperty("carryFillImage").objectReferenceValue = carryFillImg;
            hudSo.FindProperty("carryPanelBorder").objectReferenceValue = carryBorder.GetComponent<UnityEngine.UI.Image>();
            hudSo.FindProperty("toastContainer").objectReferenceValue = toastRect.gameObject;
            hudSo.FindProperty("toastBackground").objectReferenceValue = toastRect.GetComponent<UnityEngine.UI.Image>();
            hudSo.FindProperty("toastText").objectReferenceValue = toastTxt;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(PrefabRoot);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(canvasGo, HudPrefabPath);
            UnityEngine.Object.DestroyImmediate(canvasGo);
            return prefab;
        }

        private static void BuildPropStorageModal(
            Transform parent,
            StorageChestUI chestUI,
            Sprite mcPanel,
            Sprite mcSlot,
            Sprite whiteSprite,
            TMP_FontAsset font)
        {
            RectTransform modalRoot = CreateUIPanel("StorageChestModal", parent, whiteSprite, new Color(0f, 0f, 0f, 0.58f));
            SetStretch(modalRoot, Vector2.zero, Vector2.zero);
            modalRoot.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            RectTransform win = CreateUIPanel("PropStorageWindow", modalRoot, mcPanel != null ? mcPanel : whiteSprite, Color.white);
            UnityEngine.UI.Image winImg = win.GetComponent<UnityEngine.UI.Image>();
            if (mcPanel != null) winImg.type = UnityEngine.UI.Image.Type.Sliced;
            winImg.raycastTarget = true;
            SetAnchored(win, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(736f, 404f));

            TextMeshProUGUI titleTxt = CreateTMP("PropTitle", win, font, "Storage Prop", 26f, FontStyles.Bold, new Color(0.18f, 0.18f, 0.18f, 1f), TextAlignmentOptions.Left);
            SetAnchored(titleTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(28f, -18f), new Vector2(-120f, 36f));

            // Close button
            RectTransform closeBtnRect = CreateUIPanel("CloseButton", win, whiteSprite, new Color(0.68f, 0.22f, 0.22f, 1f));
            closeBtnRect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            SetAnchored(closeBtnRect, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -16f), new Vector2(40f, 36f));
            UnityEngine.UI.Button closeBtn = closeBtnRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            closeBtn.targetGraphic = closeBtnRect.GetComponent<UnityEngine.UI.Image>();
            TextMeshProUGUI closeX = CreateTMP("X", closeBtnRect, font, "X", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(closeX.rectTransform, Vector2.zero, Vector2.zero);

            // 3x9 Minecraft-style grid
            RectTransform gridRect = CreateEmptyRect("SlotGrid", win);
            SetAnchored(gridRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(684f, 232f));
            UnityEngine.UI.GridLayoutGroup grid = gridRect.gameObject.AddComponent<UnityEngine.UI.GridLayoutGroup>();
            grid.cellSize = new Vector2(70f, 70f);
            grid.spacing = new Vector2(6f, 6f);
            grid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 9;
            grid.childAlignment = TextAnchor.MiddleCenter;

            List<StorageChestSlotUI> slotList = new List<StorageChestSlotUI>(27);
            for (int i = 0; i < 27; i++)
            {
                RectTransform slotRect = CreateUIPanel($"Slot_{i:00}", gridRect, mcSlot != null ? mcSlot : whiteSprite, Color.white);
                UnityEngine.UI.Image slotImg = slotRect.GetComponent<UnityEngine.UI.Image>();
                if (mcSlot != null) slotImg.type = UnityEngine.UI.Image.Type.Sliced;
                slotImg.raycastTarget = true;

                UnityEngine.UI.Button slotBtn = slotRect.gameObject.AddComponent<UnityEngine.UI.Button>();
                slotBtn.targetGraphic = slotImg;

                RectTransform iconRect = CreateUIPanel("ItemIcon", slotRect, whiteSprite, Color.white);
                UnityEngine.UI.Image iconImg = iconRect.GetComponent<UnityEngine.UI.Image>();
                iconImg.preserveAspect = true;
                iconImg.enabled = false;
                SetStretch(iconRect, new Vector2(9f, 9f), new Vector2(-9f, -9f));

                RectTransform hlRect = CreateUIPanel("HoverHighlight", slotRect, whiteSprite, new Color(1f, 1f, 1f, 0.28f));
                UnityEngine.UI.Image hlImg = hlRect.GetComponent<UnityEngine.UI.Image>();
                hlImg.enabled = false;
                SetStretch(hlRect, new Vector2(3f, 3f), new Vector2(-3f, -3f));

                StorageChestSlotUI slotComp = slotRect.gameObject.AddComponent<StorageChestSlotUI>();
                SerializedObject sSo = new SerializedObject(slotComp);
                sSo.FindProperty("slotButton").objectReferenceValue = slotBtn;
                sSo.FindProperty("iconImage").objectReferenceValue = iconImg;
                sSo.FindProperty("hoverHighlightImage").objectReferenceValue = hlImg;
                sSo.ApplyModifiedPropertiesWithoutUndo();
                slotList.Add(slotComp);
            }

            // Detail bar & Footer hint
            RectTransform detailBg = CreateUIPanel("DetailBar", win, whiteSprite, new Color(0.14f, 0.16f, 0.20f, 0.92f));
            SetAnchored(detailBg, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(684f, 40f));
            TextMeshProUGUI detailTxt = CreateTMP("DetailText", detailBg, font, "Click an item to take it", 19f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center);
            SetStretch(detailTxt.rectTransform, new Vector2(12f, 2f), new Vector2(-12f, -2f));

            TextMeshProUGUI hintTxt = CreateTMP("FooterHint", win, font, "Click an item to take it  •  [E / Esc] Close", 16f, FontStyles.Bold, new Color(0.24f, 0.24f, 0.24f, 1f), TextAlignmentOptions.Center);
            SetAnchored(hintTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(684f, 26f));

            modalRoot.gameObject.SetActive(false);

            SerializedObject so = new SerializedObject(chestUI);
            so.FindProperty("modalRoot").objectReferenceValue = modalRoot.gameObject;
            so.FindProperty("titleText").objectReferenceValue = titleTxt;
            so.FindProperty("itemDetailText").objectReferenceValue = detailTxt;
            so.FindProperty("footerHintText").objectReferenceValue = hintTxt;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            SerializedProperty slotsProp = so.FindProperty("slots");
            slotsProp.arraySize = slotList.Count;
            for (int i = 0; i < slotList.Count; i++)
            {
                slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = slotList[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildPauseAndSettingsModal(
            Transform parent,
            PauseMenuController pauseCtrl,
            UnityEngine.UI.Button gearBtn,
            Sprite whiteSprite,
            Sprite checkSprite,
            Sprite sliderHandle,
            Sprite dropdownArrow,
            TMP_FontAsset font)
        {
            // Full-screen dim scrim (blocks gameplay raycasts while paused)
            RectTransform modalRoot = CreateUIPanel("PauseMenuModal", parent, whiteSprite, new Color(0.04f, 0.06f, 0.10f, 0.72f));
            SetStretch(modalRoot, Vector2.zero, Vector2.zero);
            modalRoot.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            // ---- PAUSE MAIN PANEL (Continue, Settings, Exit Level) ----
            RectTransform pauseCard = CreateCard("PauseMainPanel", modalRoot, whiteSprite, Vector2.zero, new Vector2(460f, 400f));

            TextMeshProUGUI titleTxt = CreateTMP("PauseTitle", pauseCard, font, "PAUSED", 38f, FontStyles.Bold, new Color(0.96f, 0.84f, 0.34f, 1f), TextAlignmentOptions.Center);
            SetAnchored(titleTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(-48f, 46f));

            TextMeshProUGUI subTxt = CreateTMP("PauseHint", pauseCard, font, "Press ESC to resume", 16f, FontStyles.Italic, new Color(0.74f, 0.84f, 0.94f, 1f), TextAlignmentOptions.Center);
            SetAnchored(subTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(-48f, 24f));

            RectTransform btnStack = CreateEmptyRect("ButtonStack", pauseCard);
            SetStretch(btnStack, new Vector2(36f, 32f), new Vector2(-36f, -112f));
            UnityEngine.UI.VerticalLayoutGroup vlg = btnStack.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.spacing = 16f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            UnityEngine.UI.Button continueBtn = CreateMenuButton("ContinueButton", btnStack, whiteSprite, font, "CONTINUE", 28f, new Color(0.18f, 0.64f, 0.34f, 1f));
            UnityEngine.UI.Button settingsBtn = CreateMenuButton("SettingsButton", btnStack, whiteSprite, font, "SETTINGS", 28f, new Color(0.20f, 0.44f, 0.74f, 1f));
            UnityEngine.UI.Button exitBtn = CreateMenuButton("ExitLevelButton", btnStack, whiteSprite, font, "EXIT LEVEL", 26f, new Color(0.58f, 0.22f, 0.24f, 1f));

            // ---- EXACT SAME SETTINGS PANEL AS MAIN MENU ----
            SettingsPanelUI settingsUI = BuildMainMenuSettingsPanel(modalRoot, whiteSprite, checkSprite, sliderHandle, dropdownArrow, font);
            settingsUI.gameObject.SetActive(false);
            pauseCard.gameObject.SetActive(false);
            modalRoot.gameObject.SetActive(false);

            // Wire PauseMenuController
            SerializedObject pSo = new SerializedObject(pauseCtrl);
            pSo.FindProperty("settingsGearButton").objectReferenceValue = gearBtn;
            pSo.FindProperty("pauseModalRoot").objectReferenceValue = modalRoot.gameObject;
            pSo.FindProperty("pauseMainPanel").objectReferenceValue = pauseCard.gameObject;
            pSo.FindProperty("settingsPanelObject").objectReferenceValue = settingsUI.gameObject;
            pSo.FindProperty("settingsPanelUI").objectReferenceValue = settingsUI;
            pSo.FindProperty("continueButton").objectReferenceValue = continueBtn;
            pSo.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            pSo.FindProperty("exitLevelButton").objectReferenceValue = exitBtn;
            pSo.FindProperty("exitLevelSceneName").stringValue = "LevelSelect";
            pSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SettingsPanelUI BuildMainMenuSettingsPanel(
            Transform parent,
            Sprite whiteSprite,
            Sprite checkSprite,
            Sprite sliderHandle,
            Sprite dropdownArrow,
            TMP_FontAsset font)
        {
            RectTransform panel = CreateCard("SettingsPanel", parent, whiteSprite, Vector2.zero, new Vector2(920f, 700f));
            SettingsPanelUI settingsUI = panel.gameObject.AddComponent<SettingsPanelUI>();

            TextMeshProUGUI title = CreateTMP("SettingsTitle", panel, font, "SETTINGS", 36f, FontStyles.Bold, new Color(0.96f, 0.84f, 0.34f, 1f), TextAlignmentOptions.Center);
            SetAnchored(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(-48f, 44f));

            // ---- DISPLAY SECTION ----
            RectTransform displayBox = CreateSubCard("DisplaySection", panel, whiteSprite, new Vector2(0f, -78f), new Vector2(848f, 112f));
            TextMeshProUGUI dispHdr = CreateTMP("DisplayHeader", displayBox, font, "SCREEN SIZE", 16f, FontStyles.Bold, new Color(0.62f, 0.82f, 0.96f, 1f), TextAlignmentOptions.Left);
            SetAnchored(dispHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(20f, -10f), new Vector2(-40f, 22f));

            TextMeshProUGUI resLabel = CreateTMP("ResLabel", displayBox, font, "Resolution:", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            SetAnchored(resLabel.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 22f), new Vector2(160f, 44f));

            TMP_Dropdown resDropdown = CreateTMPDropdown("ResolutionDropdown", displayBox, whiteSprite, dropdownArrow, checkSprite, font);
            SetAnchored(resDropdown.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(180f, 20f), new Vector2(300f, 48f));

            UnityEngine.UI.Toggle fullscreenToggle = CreateCheckboxToggle("FullscreenToggle", displayBox, whiteSprite, checkSprite, font, "Fullscreen");
            SetAnchored(fullscreenToggle.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 22f), new Vector2(250f, 44f));

            // ---- AUDIO SECTION ----
            RectTransform audioBox = CreateSubCard("AudioSection", panel, whiteSprite, new Vector2(0f, -204f), new Vector2(848f, 96f));
            TextMeshProUGUI audHdr = CreateTMP("AudioHeader", audioBox, font, "VOLUME", 16f, FontStyles.Bold, new Color(0.62f, 0.82f, 0.96f, 1f), TextAlignmentOptions.Left);
            SetAnchored(audHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(20f, -10f), new Vector2(-40f, 22f));

            TextMeshProUGUI volLabel = CreateTMP("VolumeLabel", audioBox, font, "Master Volume:", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            SetAnchored(volLabel.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 18f), new Vector2(200f, 38f));

            UnityEngine.UI.Slider volSlider = CreateVolumeSlider("MasterVolumeSlider", audioBox, whiteSprite, sliderHandle);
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
                CreateKeybindRow("Key_Interact", keysBox, whiteSprite, font, "Interact (Pickup/Prop)", KeybindAction.Interact, new Vector2(24f, -172f), 800f)
            };

            // Status bar
            TextMeshProUGUI statusTxt = CreateTMP("StatusText", panel, font, "All settings save automatically to PlayerPrefs.", 18f, FontStyles.Italic, new Color(0.76f, 0.84f, 0.92f, 1f), TextAlignmentOptions.Center);
            SetAnchored(statusTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 94f), new Vector2(-48f, 28f));

            // Footer buttons
            UnityEngine.UI.Button resetBtn = CreateMenuButton("ResetDefaultsButton", panel, whiteSprite, font, "RESET DEFAULTS", 22f, new Color(0.58f, 0.36f, 0.16f, 1f));
            SetAnchored(resetBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36f, 22f), new Vector2(270f, 58f));

            UnityEngine.UI.Button backBtn = CreateMenuButton("SettingsBackButton", panel, whiteSprite, font, "BACK", 24f, new Color(0.20f, 0.56f, 0.34f, 1f));
            SetAnchored(backBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 22f), new Vector2(240f, 58f));

            // Keep DisplaySection on top of Audio/Keybinds so open Resolution dropdown is never obscured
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

        // =========================================================================
        // 3. APPLY ONLY THE UNIFIED HUD TO LEVEL 1 (AND REFRESH TUTORIAL/INTERACTION)
        // =========================================================================

        private static void ApplyHudOnlyToLevel1(GameObject hudPrefab)
        {
            if (!File.Exists(Level1ScenePath) || hudPrefab == null) return;

            // Backup Level 1 to Temp/restore before touching its HUD Canvas
            Directory.CreateDirectory("Temp/restore");
            string backupPath = "Temp/restore/Level 1 - Paul's House.unity";
            if (!File.Exists(backupPath))
            {
                File.Copy(Level1ScenePath, backupPath, false);
            }

            Scene scene = EditorSceneManager.OpenScene(Level1ScenePath, OpenSceneMode.Single);

            // ONLY remove legacy UI Canvas / previous TrashHUD root objects — touch ZERO map, tilemap, light, camera, or player objects!
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];
                if (root == null) continue;
                bool isUiCanvasRoot = root.GetComponent<Canvas>() != null || root.GetComponent<TrashHUDController>() != null;
                if (isUiCanvasRoot)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }

            // Instantiate unified TrashHUD.prefab
            PrefabUtility.InstantiatePrefab(hudPrefab, scene);

            // Ensure TrashInventoryManager & LevelCollectionTimer exist so the HUD counters & stopwatch run cleanly
            if (UnityEngine.Object.FindFirstObjectByType<TrashInventoryManager>() == null)
            {
                GameObject invPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(InventoryPrefabPath);
                if (invPrefab != null) PrefabUtility.InstantiatePrefab(invPrefab, scene);
            }

            LevelCollectionTimer existingTimer = UnityEngine.Object.FindFirstObjectByType<LevelCollectionTimer>();
            if (existingTimer == null)
            {
                GameObject timerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TimerPrefabPath);
                if (timerPrefab != null)
                {
                    GameObject tInst = (GameObject)PrefabUtility.InstantiatePrefab(timerPrefab, scene);
                    existingTimer = tInst.GetComponent<LevelCollectionTimer>();
                }
            }
            if (existingTimer != null)
            {
                SerializedObject tSo = new SerializedObject(existingTimer);
                tSo.FindProperty("levelIndex").intValue = 2; // 2 = Level 1: Paul's House
                tSo.FindProperty("replaySceneNameOverride").stringValue = "Level 1 - Paul's House";
                tSo.FindProperty("nextLevelSceneName").stringValue = "LevelSelect";
                tSo.FindProperty("sortingMinigameSceneName").stringValue = "SortingMinigame";
                tSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // Ensure EventSystem has InputSystemUIInputModule (Level 1 already has one, verify cleanly)
            EnsureEventSystemInScene(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level1ScenePath);
            Debug.Log("[UnifiedHudAndLevel2Builder] Replaced ONLY the HUD in Level 1 - Paul's House.unity (map untouched).");
        }

        private static void RefreshHudInScene(string scenePath, GameObject hudPrefab)
        {
            if (!File.Exists(scenePath) || hudPrefab == null) return;

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];
                if (root == null) continue;
                if (root.GetComponent<TrashHUDController>() != null || root.name == "TrashHUD")
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }

            PrefabUtility.InstantiatePrefab(hudPrefab, scene);
            EnsureEventSystemInScene(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void EnsureEventSystemInScene(Scene scene)
        {
            EventSystem es = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject go = new GameObject("EventSystem");
                SceneManager.MoveGameObjectToScene(go, scene);
                go.AddComponent<EventSystem>();
                go.AddComponent<InputSystemUIInputModule>();
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                StandaloneInputModule legacy = es.GetComponent<StandaloneInputModule>();
                if (legacy != null) UnityEngine.Object.DestroyImmediate(legacy);
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        // =========================================================================
        // 4. DESIGN LEVEL 2: MJ'S HOUSE (44x34 TILES, BIGGER THAN LEVEL 1)
        // =========================================================================

        private struct PropCropDef
        {
            public string Name;
            public string SheetRelPath;
            public int Col;
            public int Row;
            public int WidthTiles;
            public int HeightTiles;

            public PropCropDef(string name, string sheetRelPath, int col, int row, int w, int h)
            {
                Name = name;
                SheetRelPath = sheetRelPath;
                Col = col;
                Row = row;
                WidthTiles = w;
                HeightTiles = h;
            }
        }

        public static void BuildLevel2MJsHouseScene(GameObject hudPrefab)
        {
            // Extract crisp pixel-exact prop sprites directly from Assets/Imported tile maps/
            Dictionary<string, Sprite> props = ExtractLevel2PropSprites();
            Tile wallTrimTile = GenerateWallTrimTile();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Global Light 2D (matches Level 1 URP 2D bright interior lighting)
            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1f;
            globalLight.color = Color.white;

            // ---- TILEMAP GRID (44 x 34 tiles: X = -22..21, Y = -17..16) ----
            // UNIQUE LAYOUT (East-West Split-Wing Ranch):
            // - Top-Left: Spacious Kitchen & Dining Hall     - Top-Right: Master Bedroom Suite
            // - Middle: Full-Width East-West Gallery Corridor
            // - Bottom-Left: Grand Living Room & Entry Foyer (Front Door on Bottom-Left!)
            // - Bottom-Center: Full Bathroom                 - Bottom-Right: Cozy Guest Bedroom
            GameObject gridGo = new GameObject("Grid");
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            Tilemap floorMap = CreateTilemapLayer("Floors", gridGo.transform, 1, false);
            Tilemap wallFaceMap = CreateTilemapLayer("WallFaces", gridGo.transform, 3, false);
            Tilemap wallMap = CreateTilemapLayer("Walls", gridGo.transform, 8, true);

            // Load real floorswalls_LRK_*.asset tiles (index = row * 14 + col)
            Tile[] warmWood = { LoadFloorTile(86), LoadFloorTile(87), LoadFloorTile(100), LoadFloorTile(101) };
            Tile[] stoneBrick = { LoadFloorTile(90), LoadFloorTile(91), LoadFloorTile(104), LoadFloorTile(105) };
            Tile[] darkWood = { LoadFloorTile(94), LoadFloorTile(95), LoadFloorTile(108), LoadFloorTile(109) };
            Tile[] whiteBathTile = { LoadFloorTile(184), LoadFloorTile(185), LoadFloorTile(198), LoadFloorTile(199) };
            Tile[] grayLivingTile = { LoadFloorTile(188), LoadFloorTile(189), LoadFloorTile(202), LoadFloorTile(203) };
            Tile[] charcoalFoyer = { LoadFloorTile(192), LoadFloorTile(193), LoadFloorTile(206), LoadFloorTile(207) };

            Tile wallMintTop = LoadFloorTile(20), wallMintBody = LoadFloorTile(34);
            Tile wallWhiteTop = LoadFloorTile(24), wallWhiteBody = LoadFloorTile(38);
            Tile wallPinkTop = LoadFloorTile(142), wallPinkBody = LoadFloorTile(156);
            Tile wallSageTop = LoadFloorTile(146), wallSageBody = LoadFloorTile(160);
            Tile wallGrayTop = LoadFloorTile(150), wallGrayBody = LoadFloorTile(164);

            // --- A. PAINT FLOORS & WALL FACES ---
            // 1. Top-Left: Spacious Kitchen & Dining Hall (X=-21..-4, Y=4..15)
            FillFloorPattern(floorMap, -21, 4, -4, 12, stoneBrick);
            PaintNorthWallFace(wallFaceMap, -21, -4, 13, 15, wallWhiteTop, wallWhiteBody);

            // 2. Top-Right: Master Bedroom Suite (X=-2..20, Y=4..15)
            FillFloorPattern(floorMap, -2, 4, 20, 12, warmWood);
            PaintNorthWallFace(wallFaceMap, -2, 20, 13, 15, wallSageTop, wallSageBody);

            // 3. Middle East-West Central Gallery Corridor (X=-21..20, Y=-2..2 — 5 full tiles tall!)
            FillFloorPattern(floorMap, -21, -2, 20, 2, grayLivingTile);

            // 4. Bottom-Left: Grand Living Room, Fireplace & Entry Foyer (X=-21..-5, Y=-12..-4)
            FillFloorPattern(floorMap, -21, -12, -5, -4, grayLivingTile);
            FillFloorPattern(floorMap, -16, -12, -10, -10, charcoalFoyer); // Bottom-Left Entry Vestibule!
            PaintNorthWallFace(wallFaceMap, -21, -16, -5, -4, wallGrayTop, wallGrayBody);
            PaintNorthWallFace(wallFaceMap, -10, -5, -5, -4, wallGrayTop, wallGrayBody);

            // 5. Bottom-Center: Full Bathroom (X=-3..5, Y=-12..-4)
            FillFloorPattern(floorMap, -3, -12, 5, -4, whiteBathTile);
            PaintNorthWallFace(wallFaceMap, -3, -2, -5, -4, wallMintTop, wallMintBody);
            PaintNorthWallFace(wallFaceMap, 3, 5, -5, -4, wallMintTop, wallMintBody);

            // 6. Bottom-Right: Cozy Guest Bedroom (X=7..20, Y=-12..-4)
            FillFloorPattern(floorMap, 7, -12, 20, -4, darkWood);
            PaintNorthWallFace(wallFaceMap, 7, 10, -5, -4, wallPinkTop, wallPinkBody);
            PaintNorthWallFace(wallFaceMap, 15, 20, -5, -4, wallPinkTop, wallPinkBody);

            // Walkable floor bridges inside all 5 wide doorways (zero dark seams!)
            FillFloorPattern(floorMap, -15, 3, -11, 3, stoneBrick);     // Kitchen <-> Corridor (5 wide)
            FillFloorPattern(floorMap, 4, 3, 8, 3, warmWood);           // Master Bed <-> Corridor (5 wide)
            FillFloorPattern(floorMap, -15, -3, -11, -3, grayLivingTile);// Living <-> Corridor (5 wide)
            FillFloorPattern(floorMap, -1, -3, 2, -3, whiteBathTile);   // Bathroom <-> Corridor (4 wide)
            FillFloorPattern(floorMap, 11, -3, 14, -3, darkWood);       // Guest Bed <-> Corridor (4 wide)

            // 7. Front Exterior House Facade (Y=-17..-14, X=-22..21)
            PaintNorthWallFace(wallFaceMap, -22, 21, -17, -14, wallGrayTop, wallGrayBody);

            // --- B. SOLID ARCHITECTURAL WALLS (WITH COMPOSITE COLLIDER!) ---
            FillWallLine(wallMap, -22, 16, 21, 16, wallTrimTile);   // Top outer wall
            FillWallLine(wallMap, -22, -13, 21, -13, wallTrimTile); // Bottom interior/facade wall
            FillWallLine(wallMap, -22, -13, -22, 16, wallTrimTile); // Left outer wall
            FillWallLine(wallMap, 21, -13, 21, 16, wallTrimTile);   // Right outer wall

            // North Wing Vertical Divider between Kitchen & Master Bedroom (X=-3, Y=4..15)
            FillWallLine(wallMap, -3, 4, -3, 15, wallTrimTile);

            // Corridor North Wall (Y=3): Doorway Kitchen X=-15..-11 (5 wide), Master X=4..8 (5 wide)
            FillWallLine(wallMap, -21, 3, -16, 3, wallTrimTile);
            FillWallLine(wallMap, -10, 3, 3, 3, wallTrimTile);
            FillWallLine(wallMap, 9, 3, 20, 3, wallTrimTile);

            // Corridor South Wall (Y=-3): Doorways Living X=-15..-11, Bath X=-1..2, Guest X=11..14
            FillWallLine(wallMap, -21, -3, -16, -3, wallTrimTile);
            FillWallLine(wallMap, -10, -3, -2, -3, wallTrimTile);
            FillWallLine(wallMap, 3, -3, 10, -3, wallTrimTile);
            FillWallLine(wallMap, 15, -3, 20, -3, wallTrimTile);

            // South Wing Vertical Dividers (X=-4 between Living & Bath, X=6 between Bath & Guest)
            FillWallLine(wallMap, -4, -12, -4, -4, wallTrimTile);
            FillWallLine(wallMap, 6, -12, 6, -4, wallTrimTile);

            // Exact tile-aligned baseboard colliders [center = (min + max + 1) * 0.5f]
            GameObject wallCollidersRoot = new GameObject("WallBaseboardColliders");
            AddColliderBox(wallCollidersRoot.transform, "Kitchen_NorthWall", new Vector2(-12.0f, 14.5f), new Vector2(18f, 3f));
            AddColliderBox(wallCollidersRoot.transform, "MasterBed_NorthWall", new Vector2(9.5f, 14.5f), new Vector2(23f, 3f));
            AddColliderBox(wallCollidersRoot.transform, "Living_NorthStubLeft", new Vector2(-18.0f, -4.5f), new Vector2(6f, 2f));
            AddColliderBox(wallCollidersRoot.transform, "Living_NorthStubRight", new Vector2(-7.0f, -4.5f), new Vector2(6f, 2f));
            AddColliderBox(wallCollidersRoot.transform, "Bath_NorthStubLeft", new Vector2(-2.0f, -4.5f), new Vector2(2f, 2f));
            AddColliderBox(wallCollidersRoot.transform, "Bath_NorthStubRight", new Vector2(4.5f, -4.5f), new Vector2(3f, 2f));
            AddColliderBox(wallCollidersRoot.transform, "Guest_NorthStubLeft", new Vector2(9.0f, -4.5f), new Vector2(4f, 2f));
            AddColliderBox(wallCollidersRoot.transform, "Guest_NorthStubRight", new Vector2(18.0f, -4.5f), new Vector2(6f, 2f));

            // --- C. FURNISH ALL 6 DISTINCT ROOMS + FRONT EXTERIOR ---
            GameObject propsRoot = new GameObject("HouseFurnitureAndProps");

            // -- 1. TOP-LEFT: SPACIOUS KITCHEN & DINING HALL (X=-21..-4, Y=4..12) --
            Transform kitchenRoom = CreateFolder("Room_KitchenDining", propsRoot.transform);
            PlaceProp(props, "kitchen_u_modern", kitchenRoom, new Vector2(-15.8f, 11.4f), 6, true, new Vector2(9.2f, 3.0f), new Vector2(0f, -0.5f));
            PlaceProp(props, "kitchen_wall_cabinets_modern", kitchenRoom, new Vector2(-15.8f, 14.4f), 4, false);
            PlaceProp(props, "fridge_stainless", kitchenRoom, new Vector2(-8.8f, 12.2f), 6, true, new Vector2(1.8f, 2.2f), new Vector2(0f, -0.6f));
            PlaceProp(props, "wall_clock", kitchenRoom, new Vector2(-5.8f, 14.5f), 4, false);
            PlaceProp(props, "rug_round_gray", kitchenRoom, new Vector2(-15.8f, 8.6f), 2, false);
            PlaceProp(props, "plant_bushy", kitchenRoom, new Vector2(-4.8f, 11.6f), 6, true, new Vector2(0.8f, 0.8f), new Vector2(0f, -0.4f));

            // Dining Zone (East side of Kitchen, well clear of Doorway X=-15..-11!)
            PlaceProp(props, "rug_cream_dots", kitchenRoom, new Vector2(-7.0f, 7.0f), 2, false);
            PlaceProp(props, "dining_table_wood", kitchenRoom, new Vector2(-7.0f, 7.2f), 6, true, new Vector2(3.2f, 1.4f), new Vector2(0f, -0.1f));
            PlaceProp(props, "chair_white_down", kitchenRoom, new Vector2(-8.2f, 8.6f), 5, true, new Vector2(0.75f, 0.75f), new Vector2(0f, -0.3f));
            PlaceProp(props, "chair_white_down", kitchenRoom, new Vector2(-7.0f, 8.6f), 5, true, new Vector2(0.75f, 0.75f), new Vector2(0f, -0.3f));
            PlaceProp(props, "chair_white_down", kitchenRoom, new Vector2(-5.8f, 8.6f), 5, true, new Vector2(0.75f, 0.75f), new Vector2(0f, -0.3f));
            PlaceProp(props, "chair_white_up", kitchenRoom, new Vector2(-8.2f, 5.6f), 7, true, new Vector2(0.75f, 0.75f), new Vector2(0f, -0.2f));
            PlaceProp(props, "chair_white_up", kitchenRoom, new Vector2(-7.0f, 5.6f), 7, true, new Vector2(0.75f, 0.75f), new Vector2(0f, -0.2f));
            PlaceProp(props, "chair_white_up", kitchenRoom, new Vector2(-5.8f, 5.6f), 7, true, new Vector2(0.75f, 0.75f), new Vector2(0f, -0.2f));
            PlaceProp(props, "chair_white_left", kitchenRoom, new Vector2(-4.4f, 7.3f), 6, true, new Vector2(0.75f, 0.75f), new Vector2(0f, -0.3f));

            // -- 2. TOP-RIGHT: MASTER BEDROOM SUITE (X=-2..20, Y=4..12) --
            Transform masterRoom = CreateFolder("Room_MasterBedroom", propsRoot.transform);
            PlaceProp(props, "rug_navy_large", masterRoom, new Vector2(15.2f, 8.2f), 2, false);
            PlaceProp(props, "bed_dark_double", masterRoom, new Vector2(15.2f, 11.2f), 6, true, new Vector2(2.7f, 2.8f), new Vector2(0f, -0.3f));
            PlaceProp(props, "nightstand_white", masterRoom, new Vector2(12.6f, 12.2f), 6, true, new Vector2(0.85f, 1.2f), new Vector2(0f, -0.2f));
            PlaceProp(props, "nightstand_white", masterRoom, new Vector2(17.8f, 12.2f), 6, true, new Vector2(0.85f, 1.2f), new Vector2(0f, -0.2f));
            PlaceProp(props, "table_lamp", masterRoom, new Vector2(17.8f, 13.3f), 7, false);
            PlaceProp(props, "painting_sunset", masterRoom, new Vector2(15.2f, 14.5f), 4, false);
            PlaceProp(props, "fairy_lights", masterRoom, new Vector2(9.2f, 14.9f), 4, false);
            PlaceProp(props, "wardrobe_white", masterRoom, new Vector2(1.4f, 12.4f), 6, true, new Vector2(2.7f, 2.2f), new Vector2(0f, -0.7f));
            PlaceProp(props, "dresser_white", masterRoom, new Vector2(6.8f, 12.2f), 6, true, new Vector2(2.6f, 1.5f), new Vector2(0f, -0.4f));
            PlaceProp(props, "bench_white", masterRoom, new Vector2(15.2f, 7.0f), 6, true, new Vector2(2.4f, 0.9f), Vector2.zero);
            PlaceProp(props, "vanity_white", masterRoom, new Vector2(19.0f, 6.4f), 6, true, new Vector2(2.0f, 1.4f), new Vector2(0f, -0.6f));
            PlaceProp(props, "stool_white", masterRoom, new Vector2(16.6f, 5.8f), 6, true, new Vector2(0.85f, 0.75f), Vector2.zero);
            PlaceProp(props, "plant_broadleaf", masterRoom, new Vector2(-1.0f, 11.4f), 6, true, new Vector2(0.8f, 0.8f), new Vector2(0f, -0.4f));
            PlaceProp(props, "floor_lamp_modern", masterRoom, new Vector2(-1.0f, 7.2f), 6, true, new Vector2(0.7f, 0.7f), new Vector2(0f, -0.8f));

            // -- 3. MIDDLE: EAST-WEST GALLERY CORRIDOR (X=-21..20, Y=-2..2) --
            Transform hallRoom = CreateFolder("Room_EastWestGallery", propsRoot.transform);
            PlaceProp(props, "rug_runner_cream", hallRoom, new Vector2(-6.5f, 0.5f), 2, false);
            PlaceProp(props, "rug_runner_cream", hallRoom, new Vector2(1.5f, 0.5f), 2, false);
            PlaceProp(props, "rug_runner_cream", hallRoom, new Vector2(14.0f, 0.5f), 2, false);
            PlaceProp(props, "sofa_beige_down", hallRoom, new Vector2(-18.8f, 1.6f), 6, true, new Vector2(2.6f, 1.3f), new Vector2(0f, -0.1f));
            PlaceProp(props, "coffee_table_wood", hallRoom, new Vector2(18.0f, 1.2f), 6, true, new Vector2(2.2f, 1.0f), Vector2.zero);
            PlaceProp(props, "plant_broadleaf", hallRoom, new Vector2(-20.2f, -1.2f), 6, true, new Vector2(0.8f, 0.8f), new Vector2(0f, -0.4f));
            PlaceProp(props, "floor_lamp_modern", hallRoom, new Vector2(19.8f, -0.8f), 6, true, new Vector2(0.7f, 0.7f), new Vector2(0f, -0.8f));

            // -- 4. BOTTOM-LEFT: GRAND LIVING ROOM, FIREPLACE & ENTRY FOYER (X=-21..-5, Y=-12..-4) --
            Transform livingRoom = CreateFolder("Room_LivingLounge", propsRoot.transform);
            PlaceProp(props, "fireplace_stone_lit", livingRoom, new Vector2(-19.2f, -5.2f), 6, true, new Vector2(1.8f, 1.6f), new Vector2(0f, -0.5f));
            PlaceProp(props, "painting_hills", livingRoom, new Vector2(-16.8f, -4.3f), 4, false);
            PlaceProp(props, "tv_screen_on", livingRoom, new Vector2(-7.2f, -4.4f), 4, false);
            PlaceProp(props, "soundbar_dark", livingRoom, new Vector2(-7.2f, -5.5f), 4, false);
            PlaceProp(props, "speaker_dark", livingRoom, new Vector2(-9.1f, -5.2f), 6, true, new Vector2(0.7f, 1.0f), new Vector2(0f, -0.4f));
            PlaceProp(props, "speaker_dark", livingRoom, new Vector2(-5.4f, -5.2f), 6, true, new Vector2(0.7f, 1.0f), new Vector2(0f, -0.4f));

            PlaceProp(props, "rug_round_cream", livingRoom, new Vector2(-13.0f, -11.0f), 2, false);
            PlaceProp(props, "rug_red_stripe", livingRoom, new Vector2(-7.8f, -9.2f), 2, false);
            PlaceProp(props, "coffee_table_white", livingRoom, new Vector2(-7.8f, -9.2f), 6, true, new Vector2(2.2f, 1.1f), new Vector2(0f, -0.1f));
            PlaceProp(props, "sofa_gray_up", livingRoom, new Vector2(-7.8f, -11.4f), 6, true, new Vector2(2.7f, 1.3f), new Vector2(0f, -0.1f));
            PlaceProp(props, "sofa_gray_right", livingRoom, new Vector2(-19.4f, -9.2f), 6, true, new Vector2(1.5f, 2.6f), Vector2.zero);
            PlaceProp(props, "armchair_gray", livingRoom, new Vector2(-5.3f, -9.2f), 6, true, new Vector2(1.5f, 1.4f), Vector2.zero);
            PlaceProp(props, "floor_lamp_tripod", livingRoom, new Vector2(-20.4f, -10.8f), 6, true, new Vector2(0.7f, 0.7f), new Vector2(0f, -0.8f));
            PlaceProp(props, "plant_broadleaf", livingRoom, new Vector2(-16.5f, -11.0f), 6, true, new Vector2(0.8f, 0.8f), new Vector2(0f, -0.4f));

            // -- 5. BOTTOM-CENTER: FULL BATHROOM (X=-3..5, Y=-12..-4) --
            Transform bathRoom = CreateFolder("Room_Bathroom", propsRoot.transform);
            PlaceProp(props, "rug_round_cream", bathRoom, new Vector2(1.0f, -8.2f), 2, false);
            PlaceProp(props, "bathtub_water", bathRoom, new Vector2(-0.6f, -11.2f), 6, true, new Vector2(3.7f, 1.5f), new Vector2(0f, -0.2f));
            PlaceProp(props, "toilet", bathRoom, new Vector2(4.2f, -10.8f), 6, true, new Vector2(1.3f, 1.8f), new Vector2(0f, -0.3f));
            PlaceProp(props, "bath_sink", bathRoom, new Vector2(4.2f, -7.2f), 6, true, new Vector2(2.2f, 1.2f), new Vector2(0f, -0.2f));
            PlaceProp(props, "bath_cabinet_tall_white", bathRoom, new Vector2(-2.4f, -7.2f), 6, true, new Vector2(0.9f, 1.4f), new Vector2(0f, -0.6f));
            PlaceProp(props, "bath_cabinet_low_white", bathRoom, new Vector2(4.4f, -5.0f), 6, true, new Vector2(1.8f, 1.0f), new Vector2(0f, -0.2f));

            // -- 6. BOTTOM-RIGHT: COZY GUEST BEDROOM (X=7..20, Y=-12..-4) --
            Transform guestRoom = CreateFolder("Room_GuestBedroom", propsRoot.transform);
            PlaceProp(props, "rug_oval_cream", guestRoom, new Vector2(13.8f, -8.8f), 2, false);
            PlaceProp(props, "bed_blue_double", guestRoom, new Vector2(18.2f, -6.6f), 6, true, new Vector2(2.7f, 2.8f), new Vector2(0f, -0.3f));
            PlaceProp(props, "nightstand_brown", guestRoom, new Vector2(15.6f, -5.8f), 6, true, new Vector2(0.85f, 1.2f), new Vector2(0f, -0.2f));
            PlaceProp(props, "table_lamp", guestRoom, new Vector2(15.6f, -4.7f), 7, false);
            PlaceProp(props, "painting_city", guestRoom, new Vector2(18.2f, -4.3f), 4, false);
            PlaceProp(props, "wardrobe_dark", guestRoom, new Vector2(8.8f, -6.2f), 6, true, new Vector2(2.7f, 2.2f), new Vector2(0f, -0.7f));
            PlaceProp(props, "dresser_brown", guestRoom, new Vector2(9.4f, -10.8f), 6, true, new Vector2(2.6f, 1.5f), new Vector2(0f, -0.4f));
            PlaceProp(props, "vanity_brown", guestRoom, new Vector2(18.6f, -10.8f), 6, true, new Vector2(2.0f, 1.4f), new Vector2(0f, -0.6f));
            PlaceProp(props, "tall_mirror", guestRoom, new Vector2(20.3f, -8.8f), 6, true, new Vector2(0.7f, 1.0f), new Vector2(0f, -0.8f));
            PlaceProp(props, "round_table_wood", guestRoom, new Vector2(14.0f, -11.4f), 6, true, new Vector2(1.4f, 1.2f), Vector2.zero);
            PlaceProp(props, "plant_bushy", guestRoom, new Vector2(7.6f, -11.4f), 6, true, new Vector2(0.8f, 0.8f), new Vector2(0f, -0.4f));

            // -- 7. FRONT EXTERIOR FACADE (Front Door on Bottom-Left!) --
            Transform exterior = CreateFolder("ExteriorFacade", propsRoot.transform);
            PlaceProp(props, "door_wood_closed", exterior, new Vector2(-13.0f, -15.5f), 5, false);
            PlaceProp(props, "window_double_white", exterior, new Vector2(-19.0f, -15.2f), 5, false);
            PlaceProp(props, "window_double_white", exterior, new Vector2(-7.0f, -15.2f), 5, false);
            PlaceProp(props, "window_double_white", exterior, new Vector2(4.0f, -15.2f), 5, false);
            PlaceProp(props, "window_double_white", exterior, new Vector2(15.0f, -15.2f), 5, false);

            // ---- PLAYER (Spawns in Bottom-Left Entry Foyer!) ----
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Level1PlayerPrefabPath);
            if (playerPrefab == null) playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FallbackPlayerPrefabPath);
            GameObject playerInst = null;
            if (playerPrefab != null)
            {
                playerInst = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
                playerInst.transform.position = new Vector3(-13.0f, -7.2f, 0f);
            }

            // ---- MAIN CAMERA WITH CAMERAFOLLOW ----
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 11.5f;
            cam.backgroundColor = new Color(0.14f, 0.16f, 0.20f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.transform.position = new Vector3(-13.0f, -6.0f, -10f);

            CameraFollow camFollow = camGo.AddComponent<CameraFollow>();
            if (playerInst != null)
            {
                camFollow.target = playerInst.transform;
                camFollow.smoothSpeed = 6f;
                camFollow.offset = new Vector3(0f, 0f, -10f);
            }

            // ---- EVENT SYSTEM + UNIFIED HUD + INVENTORY + TIMER ----
            EnsureEventSystemInScene(scene);

            if (hudPrefab != null) PrefabUtility.InstantiatePrefab(hudPrefab, scene);

            GameObject invPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(InventoryPrefabPath);
            if (invPrefab != null) PrefabUtility.InstantiatePrefab(invPrefab, scene);

            GameObject timerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TimerPrefabPath);
            if (timerPrefab != null)
            {
                GameObject timerInst = (GameObject)PrefabUtility.InstantiatePrefab(timerPrefab, scene);
                LevelCollectionTimer timer = timerInst.GetComponent<LevelCollectionTimer>();
                if (timer != null)
                {
                    SerializedObject tSo = new SerializedObject(timer);
                    tSo.FindProperty("levelIndex").intValue = 3; // 3 = Level 2: MJ's House
                    tSo.FindProperty("replaySceneNameOverride").stringValue = "Level 2 - MJ's House";
                    tSo.FindProperty("nextLevelSceneName").stringValue = "LevelSelect";
                    tSo.FindProperty("sortingMinigameSceneName").stringValue = "SortingMinigame";
                    tSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level2ScenePath);
            Debug.Log("[UnifiedHudAndLevel2Builder] Redesigned Level 2: MJ's House (unique East-West Split-Wing Ranch) at " + Level2ScenePath);
        }

        private static Dictionary<string, Sprite> ExtractLevel2PropSprites()
        {
            Directory.CreateDirectory(Level2PropsFolder);

            PropCropDef[] defs =
            {
                // Doors & Windows (doorswindowsstairs_LRK.png)
                new PropCropDef("door_wood_closed", "doorswindowsstairs_LRK.png", 7, 1, 2, 3),
                new PropCropDef("window_double_white", "doorswindowsstairs_LRK.png", 13, 11, 3, 2),

                // Beds (beds_BR.png)
                new PropCropDef("bed_dark_double", "beds_BR.png", 11, 6, 3, 4),
                new PropCropDef("bed_blue_double", "beds_BR.png", 4, 11, 3, 4),

                // Wardrobes, Dressers, Vanities, Nightstands (wardrobes_BR.png)
                new PropCropDef("wardrobe_dark", "wardrobes_BR.png", 1, 2, 3, 4),
                new PropCropDef("wardrobe_white", "wardrobes_BR.png", 1, 12, 3, 4),
                new PropCropDef("dresser_brown", "wardrobes_BR.png", 13, 1, 3, 3),
                new PropCropDef("dresser_white", "wardrobes_BR.png", 13, 13, 3, 3),
                new PropCropDef("nightstand_brown", "wardrobes_BR.png", 10, 1, 1, 2),
                new PropCropDef("nightstand_white", "wardrobes_BR.png", 10, 13, 1, 2),
                new PropCropDef("vanity_brown", "wardrobes_BR.png", 1, 19, 3, 3),
                new PropCropDef("vanity_white", "wardrobes_BR.png", 7, 19, 3, 3),
                new PropCropDef("bench_white", "wardrobes_BR.png", 1, 17, 3, 2),
                new PropCropDef("stool_white", "wardrobes_BR.png", 5, 18, 2, 1),

                // Kitchen (kitchen_LRK.png)
                new PropCropDef("kitchen_u_modern", "kitchen_LRK.png", 1, 16, 10, 5),
                new PropCropDef("kitchen_wall_cabinets_modern", "kitchen_LRK.png", 12, 16, 8, 2),
                new PropCropDef("fridge_stainless", "kitchen_LRK.png", 22, 11, 2, 4),

                // Living Room & Dining (livingroom_LRK.png)
                new PropCropDef("sofa_gray_up", "livingroom_LRK.png", 5, 6, 4, 2),
                new PropCropDef("sofa_gray_right", "livingroom_LRK.png", 9, 5, 2, 3),
                new PropCropDef("armchair_gray", "livingroom_LRK.png", 15, 6, 2, 2),
                new PropCropDef("sofa_beige_down", "livingroom_LRK.png", 1, 2, 3, 2),
                new PropCropDef("fireplace_stone_lit", "livingroom_LRK.png", 30, 1, 2, 3),
                new PropCropDef("dining_table_wood", "livingroom_LRK.png", 17, 10, 4, 2),
                new PropCropDef("chair_white_down", "livingroom_LRK.png", 4, 13, 1, 2),
                new PropCropDef("chair_white_up", "livingroom_LRK.png", 7, 13, 1, 2),
                new PropCropDef("chair_white_left", "livingroom_LRK.png", 12, 13, 1, 2),
                new PropCropDef("round_table_wood", "livingroom_LRK.png", 14, 13, 2, 2),
                new PropCropDef("coffee_table_white", "livingroom_LRK.png", 35, 13, 3, 2),
                new PropCropDef("coffee_table_wood", "livingroom_LRK.png", 35, 15, 3, 2),
                new PropCropDef("tv_screen_on", "livingroom_LRK.png", 22, 23, 3, 2),
                new PropCropDef("speaker_dark", "livingroom_LRK.png", 18, 22, 1, 2),
                new PropCropDef("soundbar_dark", "livingroom_LRK.png", 19, 22, 3, 1),
                new PropCropDef("rug_cream_dots", "livingroom_LRK.png", 9, 16, 4, 2),
                new PropCropDef("rug_red_stripe", "livingroom_LRK.png", 1, 21, 4, 2),
                new PropCropDef("rug_runner_cream", "livingroom_LRK.png", 21, 16, 4, 1),
                new PropCropDef("rug_round_cream", "livingroom_LRK.png", 26, 16, 3, 2),
                new PropCropDef("rug_round_gray", "livingroom_LRK.png", 26, 20, 3, 2),

                // Bathroom Fixtures & Cabinets (fixtures_BA.png & cabinets_BA.png)
                new PropCropDef("bathtub_water", "fixtures_BA.png", 1, 4, 4, 2),
                new PropCropDef("bath_sink", "fixtures_BA.png", 6, 1, 3, 2),
                new PropCropDef("toilet", "fixtures_BA.png", 10, 1, 2, 3),
                new PropCropDef("bath_cabinet_tall_white", "cabinets_BA.png", 6, 1, 1, 3),
                new PropCropDef("bath_cabinet_low_white", "cabinets_BA.png", 1, 4, 2, 2),

                // Decorations (decorations_LRK.png & decorations_BR.png)
                new PropCropDef("floor_lamp_modern", "decorations_LRK.png", 5, 1, 1, 3),
                new PropCropDef("floor_lamp_tripod", "decorations_LRK.png", 1, 1, 1, 3),
                new PropCropDef("table_lamp", "decorations_LRK.png", 7, 1, 2, 2),
                new PropCropDef("plant_broadleaf", "decorations_LRK.png", 1, 5, 1, 2),
                new PropCropDef("plant_bushy", "decorations_LRK.png", 5, 5, 1, 2),
                new PropCropDef("painting_city", "decorations_LRK.png", 7, 4, 2, 1),
                new PropCropDef("painting_hills", "decorations_LRK.png", 7, 6, 2, 1),
                new PropCropDef("tall_mirror", "decorations_LRK.png", 10, 4, 1, 3),
                new PropCropDef("wall_clock", "decorations_LRK.png", 1, 8, 1, 1),
                new PropCropDef("painting_sunset", "decorations_BR.png", 8, 1, 3, 2),
                new PropCropDef("rug_navy_large", "decorations_BR.png", 6, 8, 4, 3),
                new PropCropDef("rug_oval_cream", "decorations_BR.png", 1, 8, 4, 3),
                new PropCropDef("fairy_lights", "decorations_BR.png", 6, 5, 3, 2)
            };

            // Cache raw Texture2Ds loaded from disk so each sheet is read only once without modifying original import settings
            Dictionary<string, Texture2D> sheetCache = new Dictionary<string, Texture2D>();
            List<string> createdPaths = new List<string>(defs.Length);

            try
            {
                for (int i = 0; i < defs.Length; i++)
                {
                    PropCropDef def = defs[i];
                    string sheetPath = ImportedTilemapsRoot + "/" + def.SheetRelPath;
                    if (!File.Exists(sheetPath)) continue;

                    if (!sheetCache.TryGetValue(sheetPath, out Texture2D srcTex))
                    {
                        srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        srcTex.LoadImage(File.ReadAllBytes(sheetPath));
                        sheetCache[sheetPath] = srcTex;
                    }

                    int px = def.Col * 16;
                    int pw = def.WidthTiles * 16;
                    int ph = def.HeightTiles * 16;
                    int py = srcTex.height - (def.Row + def.HeightTiles) * 16;

                    // Clamp safely inside texture bounds
                    if (px < 0) px = 0;
                    if (py < 0) py = 0;
                    if (px + pw > srcTex.width) pw = srcTex.width - px;
                    if (py + ph > srcTex.height) ph = srcTex.height - py;
                    if (pw <= 0 || ph <= 0) continue;

                    Color[] cropPixels = srcTex.GetPixels(px, py, pw, ph);
                    Texture2D dstTex = new Texture2D(pw, ph, TextureFormat.RGBA32, false);
                    dstTex.SetPixels(cropPixels);
                    if (def.Name == "kitchen_u_modern")
                    {
                        // Remove the lower-row sink faucet tip peeking into the bottom 6px of the open U-center gap
                        for (int y = 0; y < 6 && y < ph; y++)
                        {
                            for (int x = 34; x < pw - 34; x++)
                            {
                                dstTex.SetPixel(x, y, Color.clear);
                            }
                        }
                    }
                    dstTex.Apply();

                    string outPath = Level2PropsFolder + "/" + def.Name + ".png";
                    File.WriteAllBytes(outPath, dstTex.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(dstTex);
                    createdPaths.Add(outPath);
                }
            }
            finally
            {
                foreach (Texture2D cached in sheetCache.Values)
                {
                    if (cached != null) UnityEngine.Object.DestroyImmediate(cached);
                }
            }

            AssetDatabase.Refresh();
            AssetDatabase.StartAssetEditing();
            try
            {
                for (int i = 0; i < createdPaths.Count; i++)
                {
                    ConfigureSpriteImporter(createdPaths[i], 16f);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();

            Dictionary<string, Sprite> result = new Dictionary<string, Sprite>();
            for (int i = 0; i < createdPaths.Count; i++)
            {
                string path = createdPaths[i];
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) result[Path.GetFileNameWithoutExtension(path)] = sp;
            }
            return result;
        }

        private static Tile GenerateWallTrimTile()
        {
            Directory.CreateDirectory(Level2TilesFolder);
            string texPath = Level2TilesFolder + "/wall_trim_cap.png";
            string tilePath = Level2TilesFolder + "/wall_trim_cap.asset";

            // Warm stone/wood dark-taupe architectural wall top cap matching Level 1's exact wall palette
            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            Color32 darkEdge = new Color32(72, 58, 48, 255);
            Color32 midStone = new Color32(118, 102, 88, 255);
            Color32 hiStone = new Color32(142, 126, 110, 255);
            Color32 seam = new Color32(88, 72, 60, 255);

            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    bool border = (x == 0 || x == 15 || y == 0 || y == 15);
                    if (border) tex.SetPixel(x, y, darkEdge);
                    else if (y == 14) tex.SetPixel(x, y, hiStone);
                    else if (x == 8 && (y >= 2 && y <= 13)) tex.SetPixel(x, y, seam);
                    else tex.SetPixel(x, y, midStone);
                }
            }
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.Refresh();
            ConfigureSpriteImporter(texPath, 16f);
            AssetDatabase.Refresh();

            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(texPath);
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, tilePath);
            }
            tile.sprite = sp;
            tile.colliderType = Tile.ColliderType.Grid;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static Tile LoadFloorTile(int index)
        {
            return AssetDatabase.LoadAssetAtPath<Tile>($"{FloorsTileFolder}/floorswalls_LRK_{index}.asset");
        }

        private static Tilemap CreateTilemapLayer(string name, Transform parent, int sortingOrder, bool addWallCollider)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Tilemap tm = go.AddComponent<Tilemap>();
            TilemapRenderer tr = go.AddComponent<TilemapRenderer>();
            tr.sortingOrder = sortingOrder;

            if (addWallCollider)
            {
                Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Static;

                TilemapCollider2D tmc = go.AddComponent<TilemapCollider2D>();
                tmc.compositeOperation = Collider2D.CompositeOperation.Merge;

                CompositeCollider2D cc = go.AddComponent<CompositeCollider2D>();
                cc.geometryType = CompositeCollider2D.GeometryType.Polygons;
            }
            return tm;
        }

        private static void FillFloorPattern(Tilemap map, int xMin, int yMin, int xMax, int yMax, Tile[] quad)
        {
            if (quad == null || quad.Length == 0) return;
            for (int y = yMin; y <= yMax; y++)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    int idx = ((Mathf.Abs(y) % 2) * 2 + (Mathf.Abs(x) % 2)) % quad.Length;
                    Tile t = quad[idx] != null ? quad[idx] : quad[0];
                    if (t != null) map.SetTile(new Vector3Int(x, y, 0), t);
                }
            }
        }

        private static void PaintNorthWallFace(Tilemap map, int xMin, int xMax, int yMin, int yMax, Tile topTile, Tile bodyTile)
        {
            for (int y = yMin; y <= yMax; y++)
            {
                Tile chosen = (y == yMax && topTile != null) ? topTile : bodyTile;
                if (chosen == null) continue;
                for (int x = xMin; x <= xMax; x++)
                {
                    map.SetTile(new Vector3Int(x, y, 0), chosen);
                }
            }
        }

        private static void FillWallLine(Tilemap map, int x0, int y0, int x1, int y1, Tile wallTile)
        {
            if (wallTile == null) return;
            int minX = Mathf.Min(x0, x1), maxX = Mathf.Max(x0, x1);
            int minY = Mathf.Min(y0, y1), maxY = Mathf.Max(y0, y1);
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    map.SetTile(new Vector3Int(x, y, 0), wallTile);
                }
            }
        }

        private static void AddColliderBox(Transform parent, string name, Vector2 center, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            bc.size = size;
        }

        private static Transform CreateFolder(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void PlaceProp(
            Dictionary<string, Sprite> props,
            string spriteName,
            Transform parent,
            Vector2 pos,
            int sortingOrder,
            bool addCollider,
            Vector2 colliderSize = default,
            Vector2 colliderOffset = default)
        {
            if (!props.TryGetValue(spriteName, out Sprite sp) || sp == null) return;

            GameObject go = new GameObject(spriteName);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = sortingOrder;

            if (addCollider)
            {
                BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
                bc.size = colliderSize != default ? colliderSize : new Vector2(sp.bounds.size.x * 0.85f, sp.bounds.size.y * 0.65f);
                bc.offset = colliderOffset;
            }
        }

        // =========================================================================
        // 5. WIRE LEVEL 2 IN LEVELSELECT.UNITY & UPDATE BUILD SETTINGS
        // =========================================================================

        private static void WireLevel2InLevelSelect()
        {
            if (!File.Exists(LevelSelectScenePath)) return;

            Scene scene = EditorSceneManager.OpenScene(LevelSelectScenePath, OpenSceneMode.Single);
            LevelNodeUI[] nodes = UnityEngine.Object.FindObjectsByType<LevelNodeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (LevelNodeUI node in nodes)
            {
                if (node == null) continue;
                SerializedObject so = new SerializedObject(node);
                SerializedProperty lvlProp = so.FindProperty("levelIndex");
                if (lvlProp != null && lvlProp.intValue == 3) // Stage 3 = Level 2: MJ's House
                {
                    so.FindProperty("gameplaySceneName").stringValue = "Level 2 - MJ's House";
                    so.ApplyModifiedPropertiesWithoutUndo();
                    Debug.Log("[UnifiedHudAndLevel2Builder] Wired LevelSelect node 'Level 2: MJ's House' -> 'Level 2 - MJ's House'.");
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, LevelSelectScenePath);
        }

        private static void EnsureBuildSettings()
        {
            string[] orderedPaths =
            {
                MainMenuScenePath,
                ShopScenePath,
                LevelSelectScenePath,
                TutorialScenePath,
                Level1ScenePath,
                Level2ScenePath,
                SortingScenePath,
                InteractionScenePath,
                BlackScenePath
            };

            List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>();
            foreach (string path in orderedPaths)
            {
                if (File.Exists(path))
                {
                    list.Add(new EditorBuildSettingsScene(path, true));
                }
            }

            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            {
                if (File.Exists(existing.path) && !list.Exists(s => s.path == existing.path))
                {
                    list.Add(existing);
                }
            }

            EditorBuildSettings.scenes = list.ToArray();
        }

        // =========================================================================
        // SHARED IMPORTER & UGUI WIDGET HELPERS (MATCHING MAINMENU STYLE)
        // =========================================================================

        private static void ConfigureSpriteImporter(string assetPath, float ppu)
        {
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.spritePixelsToUnits = ppu;
            ti.wrapMode = TextureWrapMode.Clamp;

            TextureImporterSettings st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(st);
            ti.SaveAndReimport();
        }

        private static RectTransform CreateCard(string name, Transform parent, Sprite whiteSprite, Vector2 pos, Vector2 size)
        {
            RectTransform card = CreateUIPanel(name, parent, whiteSprite, new Color(0.11f, 0.14f, 0.19f, 0.96f));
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

            RectTransform checkRect = CreateUIPanel("Checkmark", boxBg, checkSprite != null ? checkSprite : whiteSprite, new Color(0.28f, 0.86f, 0.44f, 1f));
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
            RectTransform handle = CreateUIPanel("Handle", handleArea, handleSprite != null ? handleSprite : whiteSprite, Color.white);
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

            RectTransform arrow = CreateUIPanel("Arrow", root, arrowSprite != null ? arrowSprite : whiteSprite, Color.white);
            arrow.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
            SetAnchored(arrow, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(20f, 20f));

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

            RectTransform itemRect = CreateEmptyRect("Item", content);
            SetAnchored(itemRect, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 40f));
            UnityEngine.UI.Toggle itemToggle = itemRect.gameObject.AddComponent<UnityEngine.UI.Toggle>();

            RectTransform itemBg = CreateUIPanel("Item Background", itemRect, whiteSprite, new Color(0.18f, 0.22f, 0.28f, 1f));
            itemBg.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            SetStretch(itemBg, Vector2.zero, Vector2.zero);

            RectTransform itemCheck = CreateUIPanel("Item Checkmark", itemRect, checkSprite != null ? checkSprite : whiteSprite, new Color(0.32f, 0.88f, 0.46f, 1f));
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
