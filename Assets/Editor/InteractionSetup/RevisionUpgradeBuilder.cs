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

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// Applies the full gameplay & UI revision cleanly without touching SampleScene.unity:
    /// 1. Generates crisp pixel-art sprites for Furniture Props (Cabinet/Desk), Drop-Off Bin, and Shop Powerups.
    /// 2. Rebuilds TrashHUD.prefab:
    ///    - Top-Left: "Trash Collected : X" ONLY (total goal hidden, trash types removed)
    ///    - Top-Center: Real-time elapsed stopwatch (counts UP from 00:00)
    ///    - Right Side: Carry capacity indicator ("0 / 3" -> "3/3 FULL")
    ///    - Bottom inventory slots completely removed
    /// 3. Creates InteractablePropStorage.prefab & TrashDropOffZone.prefab; updates LevelCollectionTimer.prefab.
    /// 4. Adds SHOP button to MainMenu.unity & creates PowerupsShop.unity (permanent upgrades).
    /// 5. Redoes the Assets/Scenes/Interaction.unity testing area (no chest — uses interactable furniture props,
    ///    drop-off bin, ground sparkles, and leashed dog).
    /// 6. Registers PowerupsShop.unity in Build Settings.
    /// </summary>
    [InitializeOnLoad]
    public static class RevisionUpgradeBuilder
    {
        private const string SpriteFolder = "Assets/Interaction/Sprites/ShopAndProps";
        private const string PrefabRoot = "Assets/PREFABS/Interaction";
        private const string HudPrefabPath = PrefabRoot + "/TrashHUD.prefab";
        private const string TimerPrefabPath = PrefabRoot + "/LevelCollectionTimer.prefab";
        private const string PropStoragePrefabPath = PrefabRoot + "/InteractablePropStorage.prefab";
        private const string DropOffPrefabPath = PrefabRoot + "/TrashDropOffZone.prefab";
        private const string SparklePrefabPath = PrefabRoot + "/SparkleTrashPickup.prefab";
        private const string DogPrefabPath = PrefabRoot + "/LeashedDog.prefab";
        private const string InventoryPrefabPath = PrefabRoot + "/TrashInventoryManager.prefab";
        private const string PlayerPrefabPath = "Assets/PREFABS/Idle.prefab";

        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string ShopScenePath = "Assets/Scenes/PowerupsShop.unity";
        private const string LevelSelectScenePath = "Assets/Scenes/LevelSelect.unity";
        private const string InteractionScenePath = "Assets/Scenes/Interaction.unity";
        private const string SortingScenePath = "Assets/Scenes/SortingMinigame.unity";
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        private const string BlackScenePath = "Assets/Scenes/Black.unity";

        private const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string WhiteSpritePath = "Assets/Interaction/Sprites/ui_white.png";
        private const string McPanelPath = "Assets/Interaction/Sprites/mc_panel_bg.png";
        private const string McSlotPath = "Assets/Interaction/Sprites/mc_slot_bg.png";
        private const string PromptEPath = "Assets/Interaction/Sprites/prompt_e.png";
        private const string FloorTilePath = "Assets/Interaction/Sprites/test_floor_tile.png";
        private const string WallTilePath = "Assets/Interaction/Sprites/test_wall_tile.png";
        private const string ClockIconPath = "Assets/Interaction/Sprites/Sorting/icon_clock.png";
        private const string MenuBgSpritePath = "Assets/1.png";

        private const string AutoBuildPrefKey = "SortItOut_RevisionUpgradesBuilt_v1";

        private static readonly Color32 Ink = new Color32(38, 30, 26, 255);
        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        static RevisionUpgradeBuilder()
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
                    Debug.Log("[RevisionUpgradeBuilder] Scripts compiled! Save your open scene, then run 'Tools > Sort It Out > Apply Timer, Shop & Test Area Revision'.");
                    return;
                }

                EditorPrefs.SetBool(AutoBuildPrefKey, true);
                BuildAll();
            };
        }

        [MenuItem("Tools/Sort It Out/Apply Timer, Shop & Test Area Revision")]
        public static void BuildAll()
        {
            Dictionary<string, Sprite> newSprites = GenerateShopAndPropSprites();

            Sprite whiteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
            Sprite mcPanel = AssetDatabase.LoadAssetAtPath<Sprite>(McPanelPath);
            Sprite mcSlot = AssetDatabase.LoadAssetAtPath<Sprite>(McSlotPath);
            Sprite promptE = AssetDatabase.LoadAssetAtPath<Sprite>(PromptEPath);
            Sprite floorTile = AssetDatabase.LoadAssetAtPath<Sprite>(FloorTilePath);
            Sprite wallTile = AssetDatabase.LoadAssetAtPath<Sprite>(WallTilePath);
            Sprite clockIcon = AssetDatabase.LoadAssetAtPath<Sprite>(ClockIconPath);
            Sprite menuBg = AssetDatabase.LoadAssetAtPath<Sprite>(MenuBgSpritePath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);

            // 1. Rebuild TrashHUD.prefab (Top-Left Trash Collected only, Top-Center Real-Time Timer, Right-Side Carry 3/3, NO bottom slots!)
            GameObject hudPrefab = RebuildTrashHUDPrefab(whiteSprite, mcPanel, mcSlot, clockIcon, font);

            // 2. Update LevelCollectionTimer.prefab for Real-Time stopwatch (base 60s -> SortingMinigame -> LevelSelect)
            GameObject timerPrefab = RebuildRealTimeTimerPrefab();

            // 3. Create Reusable InteractablePropStorage.prefab (Furniture Cabinet/Desk) & TrashDropOffZone.prefab
            GameObject propStoragePrefab = BuildInteractablePropPrefab(newSprites["prop_cabinet_closed"], newSprites["prop_cabinet_open"], promptE);
            GameObject dropOffPrefab = BuildDropOffZonePrefab(newSprites["dropoff_bin"], promptE);

            // 4. Add SHOP button to MainMenu.unity
            AddShopButtonToMainMenu(whiteSprite, font);

            // 5. Build PowerupsShop.unity scene
            BuildPowerupsShopScene(newSprites, whiteSprite, menuBg, font);

            // 6. Redo Assets/Scenes/Interaction.unity test area (no chest — uses interactable furniture props, drop-off bin, sparkles, dog!)
            RedoInteractionTestArea(
                newSprites,
                floorTile,
                wallTile,
                font,
                hudPrefab,
                timerPrefab,
                propStoragePrefab,
                dropOffPrefab);

            // 7. Register all scenes including PowerupsShop.unity in Build Settings
            EnsureAllBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(InteractionScenePath, OpenSceneMode.Single);
            Debug.Log("[RevisionUpgradeBuilder] Successfully rebuilt TrashHUD, added PowerupsShop scene & MainMenu Shop button, updated real-time stopwatch, and redid Interaction.unity!");
        }

        [MenuItem("Tools/Sort It Out/Reset Shop Upgrades & Coins (PlayerPrefs)")]
        public static void ResetShopMenu()
        {
            ShopUpgradesManager.ResetAllUpgrades();
            Debug.Log("[ShopUpgradesManager] Reset all permanent shop upgrades and restored starter Eco Coins.");
        }

        // ---------------- 1. NEW SPRITES (FURNITURE PROPS, DROP-OFF BIN, SHOP ICONS) ----------------

        private static Dictionary<string, Sprite> GenerateShopAndPropSprites()
        {
            Directory.CreateDirectory(SpriteFolder);

            Save("prop_cabinet_closed", MakeFurnitureCabinet(false));
            Save("prop_cabinet_open", MakeFurnitureCabinet(true));
            Save("prop_desk_closed", MakeFurnitureDesk(false));
            Save("prop_desk_open", MakeFurnitureDesk(true));
            Save("dropoff_bin", MakeDropOffBin());
            Save("icon_coin", MakeEcoCoin());
            Save("icon_shop_bag", MakeShopBagIcon());
            Save("icon_shop_speed", MakeShopSpeedIcon());
            Save("icon_shop_time", MakeShopTimeIcon());

            AssetDatabase.Refresh();

            string[] files = Directory.GetFiles(SpriteFolder, "*.png");
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string f in files)
                {
                    string path = f.Replace("\\", "/");
                    TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti == null) continue;
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.filterMode = FilterMode.Point;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.mipmapEnabled = false;
                    ti.alphaIsTransparency = true;
                    ti.spritePixelsPerUnit = 16f;
                    ti.wrapMode = TextureWrapMode.Clamp;

                    TextureImporterSettings st = new TextureImporterSettings();
                    ti.ReadTextureSettings(st);
                    st.spriteMeshType = SpriteMeshType.FullRect;
                    st.spriteAlignment = (int)SpriteAlignment.Center;
                    ti.SetTextureSettings(st);
                    ti.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh();

            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>();
            foreach (string f in files)
            {
                string path = f.Replace("\\", "/");
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) map[Path.GetFileNameWithoutExtension(path)] = sp;
            }
            return map;
        }

        // ---------------- 2. REBUILD TRASH HUD PREFAB ----------------

        private static GameObject RebuildTrashHUDPrefab(Sprite whiteSprite, Sprite mcPanel, Sprite mcSlot, Sprite clockIcon, TMP_FontAsset font)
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

            // ---- A. TOP-LEFT: "Trash Collected : X" ONLY (goal hidden, trash types removed!) ----
            RectTransform collectedCard = CreateUIPanel("TrashCollectedCard", canvasGo.transform, whiteSprite, new Color(0.11f, 0.13f, 0.17f, 0.92f));
            SetAnchored(collectedCard, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -28f), new Vector2(360f, 76f));
            AddOutline(collectedCard.gameObject, new Color(0.32f, 0.36f, 0.44f, 0.9f), new Vector2(2f, -2f));

            TextMeshProUGUI countTxt = CreateTMP("TrashCountText", collectedCard, font, "Trash Collected : 0", 30f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            SetStretch(countTxt.rectTransform, new Vector2(22f, 6f), new Vector2(-18f, -6f));

            // ---- B. TOP-CENTER: REAL-TIME STOPWATCH (Middle Top of UI!) ----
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

            // ---- C. RIGHT SIDE: CARRY CAPACITY UI ("0 / 3" -> "3/3 FULL") ----
            RectTransform carryBorder = CreateUIPanel("CarryCapacityCard", canvasGo.transform, whiteSprite, new Color(0.32f, 0.36f, 0.44f, 0.9f));
            SetAnchored(carryBorder, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 40f), new Vector2(268f, 134f));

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

            // ---- D. TOAST FEEDBACK (below top-center timer so zero overlap) ----
            RectTransform toastRect = CreateUIPanel("ToastContainer", canvasGo.transform, whiteSprite, new Color(0.14f, 0.44f, 0.24f, 0.94f));
            SetAnchored(toastRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(660f, 50f));
            AddOutline(toastRect.gameObject, new Color(1f, 1f, 1f, 0.25f), new Vector2(2f, -2f));
            TextMeshProUGUI toastTxt = CreateTMP("ToastText", toastRect, font, "+ Trash", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(toastTxt.rectTransform, new Vector2(16f, 4f), new Vector2(-16f, -4f));
            toastRect.gameObject.SetActive(false);

            // ---- E. PROP INTERACT STORAGE MODAL (reusable for any cabinet/furniture prop) ----
            BuildPropStorageModal(canvasGo.transform, propGridUI, mcPanel, mcSlot, whiteSprite, font);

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

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(canvasGo, HudPrefabPath);
            Object.DestroyImmediate(canvasGo);
            return prefab;
        }

        private static void BuildPropStorageModal(Transform parent, StorageChestUI chestUI, Sprite mcPanel, Sprite mcSlot, Sprite whiteSprite, TMP_FontAsset font)
        {
            RectTransform modalRoot = CreateUIPanel("StorageChestModal", parent, whiteSprite, new Color(0f, 0f, 0f, 0.58f));
            SetStretch(modalRoot, Vector2.zero, Vector2.zero);
            modalRoot.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            RectTransform win = CreateUIPanel("PropStorageWindow", modalRoot, mcPanel != null ? mcPanel : whiteSprite, Color.white);
            UnityEngine.UI.Image winImg = win.GetComponent<UnityEngine.UI.Image>();
            if (mcPanel != null) winImg.type = UnityEngine.UI.Image.Type.Sliced;
            winImg.raycastTarget = true;
            SetAnchored(win, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(736f, 404f));

            TextMeshProUGUI titleTxt = CreateTMP("StorageTitle", win, font, "Furniture Storage", 28f, FontStyles.Bold, new Color(0.24f, 0.24f, 0.24f, 1f), TextAlignmentOptions.Left);
            SetAnchored(titleTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(28f, -18f), new Vector2(-100f, 38f));

            RectTransform closeRect = CreateUIPanel("CloseButton", win, mcSlot != null ? mcSlot : whiteSprite, new Color(0.86f, 0.34f, 0.34f, 1f));
            UnityEngine.UI.Image closeImg = closeRect.GetComponent<UnityEngine.UI.Image>();
            if (mcSlot != null) closeImg.type = UnityEngine.UI.Image.Type.Sliced;
            closeImg.raycastTarget = true;
            SetAnchored(closeRect, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -16f), new Vector2(40f, 40f));
            UnityEngine.UI.Button closeBtn = closeRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            closeBtn.targetGraphic = closeImg;
            TextMeshProUGUI closeTxt = CreateTMP("X", closeRect, font, "X", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(closeTxt.rectTransform, Vector2.zero, Vector2.zero);

            RectTransform gridRect = CreateEmptyRect("StorageGrid", win);
            SetAnchored(gridRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(680f, 224f));
            UnityEngine.UI.GridLayoutGroup grid = gridRect.gameObject.AddComponent<UnityEngine.UI.GridLayoutGroup>();
            grid.cellSize = new Vector2(68f, 68f);
            grid.spacing = new Vector2(6f, 6f);
            grid.padding = new RectOffset(8, 8, 4, 4);
            grid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 9;
            grid.childAlignment = TextAnchor.UpperCenter;

            List<StorageChestSlotUI> slots = new List<StorageChestSlotUI>();
            for (int i = 0; i < 27; i++)
            {
                RectTransform slotR = CreateUIPanel($"Slot_{i:00}", gridRect, mcSlot != null ? mcSlot : whiteSprite, Color.white);
                UnityEngine.UI.Image sImg = slotR.GetComponent<UnityEngine.UI.Image>();
                if (mcSlot != null) sImg.type = UnityEngine.UI.Image.Type.Sliced;
                sImg.raycastTarget = true;

                UnityEngine.UI.Button sBtn = slotR.gameObject.AddComponent<UnityEngine.UI.Button>();
                sBtn.targetGraphic = sImg;

                StorageChestSlotUI slotComp = slotR.gameObject.AddComponent<StorageChestSlotUI>();

                RectTransform iconR = CreateUIPanel("Icon", slotR, null, Color.white);
                SetStretch(iconR, new Vector2(8f, 8f), new Vector2(-8f, -8f));
                UnityEngine.UI.Image iconImg = iconR.GetComponent<UnityEngine.UI.Image>();
                iconImg.enabled = false;
                iconImg.preserveAspect = true;

                RectTransform hoverR = CreateUIPanel("HoverHighlight", slotR, whiteSprite, new Color(1f, 1f, 1f, 0.32f));
                SetStretch(hoverR, new Vector2(3f, 3f), new Vector2(-3f, -3f));
                UnityEngine.UI.Image hoverImg = hoverR.GetComponent<UnityEngine.UI.Image>();
                hoverImg.enabled = false;

                SerializedObject slotSo = new SerializedObject(slotComp);
                slotSo.FindProperty("slotButton").objectReferenceValue = sBtn;
                slotSo.FindProperty("iconImage").objectReferenceValue = iconImg;
                slotSo.FindProperty("hoverHighlightImage").objectReferenceValue = hoverImg;
                slotSo.ApplyModifiedPropertiesWithoutUndo();

                slots.Add(slotComp);
            }

            RectTransform detailBg = CreateUIPanel("ItemDetailStrip", win, whiteSprite, new Color(0.18f, 0.19f, 0.22f, 0.94f));
            SetAnchored(detailBg, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(-56f, 42f));
            TextMeshProUGUI detailTxt = CreateTMP("ItemDetailText", detailBg, font, "Click an item to take it", 20f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center);
            SetStretch(detailTxt.rectTransform, new Vector2(12f, 4f), new Vector2(-12f, -4f));

            TextMeshProUGUI footerHint = CreateTMP("FooterHint", win, font, "Click an item to take it  •  [E / Esc] Close", 17f, FontStyles.Bold, new Color(0.28f, 0.28f, 0.28f, 1f), TextAlignmentOptions.Center);
            SetAnchored(footerHint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(-56f, 26f));

            modalRoot.gameObject.SetActive(false);

            SerializedObject so = new SerializedObject(chestUI);
            so.FindProperty("modalRoot").objectReferenceValue = modalRoot.gameObject;
            so.FindProperty("titleText").objectReferenceValue = titleTxt;
            so.FindProperty("itemDetailText").objectReferenceValue = detailTxt;
            so.FindProperty("footerHintText").objectReferenceValue = footerHint;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            SerializedProperty listProp = so.FindProperty("slots");
            listProp.arraySize = slots.Count;
            for (int i = 0; i < slots.Count; i++) listProp.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------- 3. TIMER, FURNITURE PROP & DROP-OFF PREFABS ----------------

        private static GameObject RebuildRealTimeTimerPrefab()
        {
            GameObject root = new GameObject("LevelCollectionTimer");
            LevelCollectionTimer timer = root.AddComponent<LevelCollectionTimer>();

            SerializedObject so = new SerializedObject(timer);
            so.FindProperty("levelIndex").intValue = 1;
            so.FindProperty("replaySceneNameOverride").stringValue = "";
            so.FindProperty("nextLevelSceneName").stringValue = "LevelSelect";
            so.FindProperty("sortingMinigameSceneName").stringValue = "SortingMinigame";
            so.FindProperty("baseStarTimeLimitSeconds").floatValue = 60f;
            so.FindProperty("transitionDelaySeconds").floatValue = 0.85f;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TimerPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildInteractablePropPrefab(Sprite closedSprite, Sprite openSprite, Sprite promptSprite)
        {
            GameObject root = new GameObject("InteractablePropStorage");
            StorageChestInteractable interactable = root.AddComponent<StorageChestInteractable>();

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.75f, 1.35f);
            col.offset = new Vector2(0f, -0.2f);

            GameObject vis = new GameObject("PropVisual");
            vis.transform.SetParent(root.transform, false);
            SpriteRenderer sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = closedSprite;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = 5;

            GameObject promptGo = new GameObject("PromptE");
            promptGo.transform.SetParent(root.transform, false);
            promptGo.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            promptGo.transform.localScale = Vector3.one * 0.9f;
            SpriteRenderer psr = promptGo.AddComponent<SpriteRenderer>();
            psr.sprite = promptSprite;
            psr.sortingLayerName = "Default";
            psr.sortingOrder = 20;
            promptGo.SetActive(false);

            SerializedObject so = new SerializedObject(interactable);
            so.FindProperty("storageTitle").stringValue = "Cabinet";
            so.FindProperty("useGlobalInteractKey").boolValue = true;
            so.FindProperty("interactRadius").floatValue = 2.2f;
            so.FindProperty("chestRenderer").objectReferenceValue = sr;
            so.FindProperty("closedSprite").objectReferenceValue = closedSprite;
            so.FindProperty("openSprite").objectReferenceValue = openSprite;
            so.FindProperty("promptObject").objectReferenceValue = promptGo;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PropStoragePrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildDropOffZonePrefab(Sprite binSprite, Sprite promptSprite)
        {
            GameObject root = new GameObject("TrashDropOffZone");
            TrashDropOffZone zone = root.AddComponent<TrashDropOffZone>();

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.6f, 1.2f);
            col.offset = new Vector2(0f, -0.25f);

            GameObject vis = new GameObject("DropOffVisual");
            vis.transform.SetParent(root.transform, false);
            SpriteRenderer sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = binSprite;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = 5;

            GameObject promptGo = new GameObject("PromptE");
            promptGo.transform.SetParent(root.transform, false);
            promptGo.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            promptGo.transform.localScale = Vector3.one * 0.9f;
            SpriteRenderer psr = promptGo.AddComponent<SpriteRenderer>();
            psr.sprite = promptSprite;
            psr.sortingLayerName = "Default";
            psr.sortingOrder = 20;
            promptGo.SetActive(false);

            SerializedObject so = new SerializedObject(zone);
            so.FindProperty("useGlobalInteractKey").boolValue = true;
            so.FindProperty("interactRadius").floatValue = 2.35f;
            so.FindProperty("promptObject").objectReferenceValue = promptGo;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, DropOffPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------------- 4. ADD SHOP BUTTON TO MAIN MENU ----------------

        private static void AddShopButtonToMainMenu(Sprite whiteSprite, TMP_FontAsset font)
        {
            if (!File.Exists(MainMenuScenePath)) return;

            Scene scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            MainMenuController ctrl = Object.FindFirstObjectByType<MainMenuController>();
            if (ctrl == null) return;

            Transform mainPanel = ctrl.transform.Find("MainButtonsPanel");
            if (mainPanel == null) return;

            // Remove old ShopButton if re-running
            Transform oldShop = mainPanel.Find("ShopButton");
            if (oldShop != null) Object.DestroyImmediate(oldShop.gameObject);

            RectTransform mainRect = mainPanel.GetComponent<RectTransform>();
            mainRect.sizeDelta = new Vector2(460f, 476f);
            mainRect.anchoredPosition = new Vector2(0f, -72f);

            UnityEngine.UI.Button shopBtn = CreateButton("ShopButton", mainPanel, whiteSprite, font, "UPGRADABLES SHOP", 28f, new Color(0.84f, 0.54f, 0.14f, 1f));
            // Place right below PlayButton (index 1)
            shopBtn.transform.SetSiblingIndex(1);

            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("shopSceneName").stringValue = "PowerupsShop";
            so.FindProperty("shopButton").objectReferenceValue = shopBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        // ---------------- 5. BUILD UPGRADABLES SHOP SCENE ----------------

        private static void BuildPowerupsShopScene(Dictionary<string, Sprite> sprites, Sprite whiteSprite, Sprite bgSprite, TMP_FontAsset font)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.backgroundColor = new Color(0.10f, 0.13f, 0.18f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            GameObject eventGo = new GameObject("EventSystem");
            eventGo.AddComponent<EventSystem>();
            eventGo.AddComponent<InputSystemUIInputModule>();

            GameObject canvasGo = new GameObject("PowerupsShopCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            UnityEngine.UI.CanvasScaler scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            PowerupsShopController shopCtrl = canvasGo.AddComponent<PowerupsShopController>();

            // Backdrop + Scrim
            RectTransform bg = CreateUIPanel("Background", canvasGo.transform, bgSprite != null ? bgSprite : whiteSprite, bgSprite != null ? Color.white : new Color(0.12f, 0.18f, 0.26f, 1f));
            SetStretch(bg, Vector2.zero, Vector2.zero);
            RectTransform scrim = CreateUIPanel("Scrim", canvasGo.transform, whiteSprite, new Color(0.06f, 0.08f, 0.13f, 0.78f));
            SetStretch(scrim, Vector2.zero, Vector2.zero);

            // Header Bar
            RectTransform header = CreateUIPanel("HeaderBar", canvasGo.transform, whiteSprite, new Color(0.08f, 0.10f, 0.15f, 0.95f));
            SetAnchored(header, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 104f));

            UnityEngine.UI.Button backBtn = CreateButton("BackToMenuButton", header, whiteSprite, font, "< MAIN MENU", 22f, new Color(0.28f, 0.34f, 0.44f, 1f));
            SetAnchored(backBtn.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(220f, 56f));

            TextMeshProUGUI titleTxt = CreateTMP("ShopTitle", header, font, "UPGRADABLES SHOP", 38f, FontStyles.Bold, new Color(0.98f, 0.84f, 0.32f, 1f), TextAlignmentOptions.Center);
            SetAnchored(titleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(720f, 44f));

            TextMeshProUGUI subTxt = CreateTMP("ShopSub", header, font, "PERMANENT UPGRADES THROUGHOUT THE GAME", 17f, FontStyles.Bold, new Color(0.76f, 0.84f, 0.94f, 1f), TextAlignmentOptions.Center);
            SetAnchored(subTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(720f, 26f));

            // Eco Coins Pill (Top-Right)
            RectTransform coinPill = CreateUIPanel("CoinsPill", header, whiteSprite, new Color(0.16f, 0.20f, 0.28f, 0.96f));
            SetAnchored(coinPill, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-32f, 0f), new Vector2(290f, 58f));
            AddOutline(coinPill.gameObject, new Color(0.96f, 0.80f, 0.28f, 0.9f), new Vector2(2f, -2f));

            RectTransform coinIcon = CreateUIPanel("CoinIcon", coinPill, sprites["icon_coin"], Color.white);
            coinIcon.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
            SetAnchored(coinIcon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(36f, 36f));

            TextMeshProUGUI coinsTxt = CreateTMP("CoinsText", coinPill, font, "150 ECO COINS", 23f, FontStyles.Bold, new Color(0.98f, 0.88f, 0.36f, 1f), TextAlignmentOptions.Right);
            coinsTxt.rectTransform.anchorMin = Vector2.zero;
            coinsTxt.rectTransform.anchorMax = Vector2.one;
            coinsTxt.rectTransform.offsetMin = new Vector2(56f, 0f);
            coinsTxt.rectTransform.offsetMax = new Vector2(-16f, 0f);

            // 3 Permanent Upgrade Cards Row
            RectTransform cardsRow = CreateEmptyRect("UpgradesRow", canvasGo.transform);
            SetAnchored(cardsRow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -12f), new Vector2(1580f, 560f));
            UnityEngine.UI.HorizontalLayoutGroup hlg = cardsRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 34f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            List<PowerupItemCardUI> cards = new List<PowerupItemCardUI>
            {
                CreateUpgradeCard(
                    "Upgrade_InventorySpace",
                    cardsRow,
                    whiteSprite,
                    sprites["icon_shop_bag"],
                    font,
                    PowerupType.InventorySpace,
                    "+1 INVENTORY SPACE",
                    "Carry +1 extra piece of trash in your hands before needing to drop off.",
                    new Color(0.22f, 0.56f, 0.86f, 1f)),

                CreateUpgradeCard(
                    "Upgrade_MovementSpeed",
                    cardsRow,
                    whiteSprite,
                    sprites["icon_shop_speed"],
                    font,
                    PowerupType.MovementSpeed,
                    "+10% MOVEMENT SPEED",
                    "Permanently increase your movement speed by 10% across all levels.",
                    new Color(0.24f, 0.72f, 0.42f, 1f)),

                CreateUpgradeCard(
                    "Upgrade_StarTimeBonus",
                    cardsRow,
                    whiteSprite,
                    sprites["icon_shop_time"],
                    font,
                    PowerupType.BonusStarTime,
                    "+15s STAR TIME LIMIT",
                    "Adds +15 seconds to the 1-minute time goal needed to earn the Time Star (e.g., 1:00 -> 1:15).",
                    new Color(0.88f, 0.58f, 0.16f, 1f))
            };

            // Bottom Status Bar
            RectTransform statusBar = CreateUIPanel("StatusBar", canvasGo.transform, whiteSprite, new Color(0.08f, 0.10f, 0.15f, 0.92f));
            SetAnchored(statusBar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(1180f, 58f));
            AddOutline(statusBar.gameObject, new Color(0.32f, 0.36f, 0.44f, 0.9f), new Vector2(2f, -2f));
            TextMeshProUGUI statusTxt = CreateTMP("StatusMessage", statusBar, font, "All upgrades are permanent throughout the game!", 21f, FontStyles.Bold, new Color(0.86f, 0.92f, 0.98f, 1f), TextAlignmentOptions.Center);
            SetStretch(statusTxt.rectTransform, new Vector2(20f, 4f), new Vector2(-20f, -4f));

            // Wire PowerupsShopController
            SerializedObject so = new SerializedObject(shopCtrl);
            so.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
            so.FindProperty("coinsBalanceText").objectReferenceValue = coinsTxt;
            so.FindProperty("statusMessageText").objectReferenceValue = statusTxt;
            so.FindProperty("backToMenuButton").objectReferenceValue = backBtn;
            SerializedProperty cardsProp = so.FindProperty("upgradeCards");
            cardsProp.arraySize = cards.Count;
            for (int i = 0; i < cards.Count; i++) cardsProp.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ShopScenePath);
        }

        private static PowerupItemCardUI CreateUpgradeCard(
            string name,
            Transform parent,
            Sprite whiteSprite,
            Sprite iconSprite,
            TMP_FontAsset font,
            PowerupType type,
            string title,
            string desc,
            Color accentColor)
        {
            RectTransform card = CreateUIPanel(name, parent, whiteSprite, new Color(0.11f, 0.14f, 0.19f, 0.96f));
            AddOutline(card.gameObject, accentColor, new Vector2(3f, -3f));
            PowerupItemCardUI comp = card.gameObject.AddComponent<PowerupItemCardUI>();

            // Top accent header
            RectTransform topBar = CreateUIPanel("AccentBar", card, whiteSprite, accentColor);
            SetAnchored(topBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 46f));

            TextMeshProUGUI lvBadge = CreateTMP("LevelBadge", topBar, font, "PERMANENT  •  LV. 0 / 5", 17f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(lvBadge.rectTransform, Vector2.zero, Vector2.zero);

            // Icon plate
            RectTransform iconBg = CreateUIPanel("IconPlate", card, whiteSprite, new Color(0.16f, 0.20f, 0.27f, 0.95f));
            SetAnchored(iconBg, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(138f, 138f));
            AddOutline(iconBg.gameObject, new Color(1f, 1f, 1f, 0.18f), new Vector2(2f, -2f));

            RectTransform iconR = CreateUIPanel("Icon", iconBg, iconSprite, Color.white);
            iconR.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
            SetStretch(iconR, new Vector2(16f, 16f), new Vector2(-16f, -16f));

            TextMeshProUGUI titleTxt = CreateTMP("Title", card, font, title, 28f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetAnchored(titleTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(-32f, 40f));

            TextMeshProUGUI descTxt = CreateTMP("Description", card, font, desc, 19f, FontStyles.Normal, new Color(0.82f, 0.86f, 0.92f, 1f), TextAlignmentOptions.Center);
            SetAnchored(descTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -280f), new Vector2(-42f, 82f));

            // Current stat highlight strip
            RectTransform statBox = CreateUIPanel("StatStrip", card, whiteSprite, new Color(0.08f, 0.10f, 0.14f, 0.95f));
            SetAnchored(statBox, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 118f), new Vector2(-44f, 50f));
            TextMeshProUGUI statTxt = CreateTMP("CurrentStat", statBox, font, "Carry Space: 3 -> 4", 22f, FontStyles.Bold, new Color(0.98f, 0.88f, 0.36f, 1f), TextAlignmentOptions.Center);
            SetStretch(statTxt.rectTransform, new Vector2(10f, 4f), new Vector2(-10f, -4f));

            // Buy Button
            UnityEngine.UI.Button buyBtn = CreateButton("BuyButton", card, whiteSprite, font, "BUY  (100 COINS)", 24f, new Color(0.18f, 0.64f, 0.34f, 1f));
            SetAnchored(buyBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(-44f, 68f));

            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("powerupType").intValue = (int)type;
            so.FindProperty("titleText").objectReferenceValue = titleTxt;
            so.FindProperty("descriptionText").objectReferenceValue = descTxt;
            so.FindProperty("currentStatText").objectReferenceValue = statTxt;
            so.FindProperty("levelBadgeText").objectReferenceValue = lvBadge;
            so.FindProperty("buyButton").objectReferenceValue = buyBtn;
            so.FindProperty("buyButtonImage").objectReferenceValue = buyBtn.GetComponent<UnityEngine.UI.Image>();
            so.FindProperty("buyButtonText").objectReferenceValue = buyBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.ApplyModifiedPropertiesWithoutUndo();

            return comp;
        }

        // ---------------- 6. REDO INTERACTION TEST AREA (NO CHEST — FURNITURE PROPS + DROP-OFF + SPARKLES + DOG) ----------------

        private static void RedoInteractionTestArea(
            Dictionary<string, Sprite> sprites,
            Sprite floorTile,
            Sprite wallTile,
            TMP_FontAsset font,
            GameObject hudPrefab,
            GameObject timerPrefab,
            GameObject propStoragePrefab,
            GameObject dropOffPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Global Light 2D
            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = Color.white;
            globalLight.intensity = 1f;

            // EventSystem
            GameObject eventGo = new GameObject("EventSystem");
            eventGo.AddComponent<EventSystem>();
            eventGo.AddComponent<InputSystemUIInputModule>();

            // Redone Spacious 32x20 Testing Courtyard
            GameObject arena = new GameObject("RedoneTestArea");
            CreateTiled("CourtyardFloor", floorTile, Vector2.zero, new Vector2(32f, 20f), -20, arena.transform);
            // Subtle center walkway mat leading from spawn/drop-off to furniture props
            GameObject walkway = CreateTiled("CenterWalkway", floorTile, new Vector2(0f, 0f), new Vector2(6f, 18f), -18, arena.transform);
            walkway.GetComponent<SpriteRenderer>().color = new Color(0.86f, 0.84f, 0.78f, 1f);

            // Perimeter Walls with solid BoxCollider2D
            CreateWall("Wall_North", wallTile, new Vector2(0f, 10.5f), new Vector2(34f, 1.2f), arena.transform);
            CreateWall("Wall_South", wallTile, new Vector2(0f, -10.5f), new Vector2(34f, 1.2f), arena.transform);
            CreateWall("Wall_West", wallTile, new Vector2(-16.5f, 0f), new Vector2(1.2f, 22f), arena.transform);
            CreateWall("Wall_East", wallTile, new Vector2(16.5f, 0f), new Vector2(1.2f, 22f), arena.transform);

            // Clear Section Labels
            CreateWorldLabel("GROUND SPARKLES\nPress [Interact] to Collect", new Vector2(-10.5f, 8.0f), font, arena.transform);
            CreateWorldLabel("INTERACTABLE FURNITURE PROPS\nPress [Interact] to Loot Inside", new Vector2(0f, 8.4f), font, arena.transform);
            CreateWorldLabel("DROP-OFF BIN\nEmpty Full Hands [Interact]", new Vector2(0f, -0.3f), font, arena.transform);
            CreateWorldLabel("GUARD DOG ON LEASH\nBite = -3 Trash!", new Vector2(10.0f, 8.0f), font, arena.transform);

            // Managers & HUD
            GameObject invPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(InventoryPrefabPath);
            if (invPrefab != null) PrefabUtility.InstantiatePrefab(invPrefab);
            if (hudPrefab != null) PrefabUtility.InstantiatePrefab(hudPrefab);
            if (timerPrefab != null) PrefabUtility.InstantiatePrefab(timerPrefab);

            // Player spawn near Drop-Off Bin
            GameObject player = SpawnPlayer(new Vector3(0f, -6.2f, 0f));

            // Main Camera with CameraFollow
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8.0f;
            cam.backgroundColor = new Color(0.14f, 0.16f, 0.20f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, -6.2f, -10f);
            CameraFollow follow = camGo.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.smoothSpeed = 6f;
            follow.offset = new Vector3(0f, 0f, -10f);

            // Drop-Off Bin (Center-South so player empties 3/3 hands quickly!)
            GameObject dropOffObj = (GameObject)PrefabUtility.InstantiatePrefab(dropOffPrefab);
            dropOffObj.transform.position = new Vector3(0f, -2.5f, 0f);

            // 6 Ground Sparkles (5 in West Zone + 1 guarded near Dog's perimeter)
            GameObject sparklePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SparklePrefabPath);
            GameObject sparklesGroup = new GameObject("SparklePickups");
            PlaceSparkle(sparklePrefab, "Assets/ScriptableObjects/Trash/Recyclable/PlasticBottles.asset", new Vector2(-12.5f, 4.5f), sparklesGroup.transform);
            PlaceSparkle(sparklePrefab, "Assets/ScriptableObjects/Trash/Nabubulok/BananaPeel.asset", new Vector2(-8.5f, 4.5f), sparklesGroup.transform);
            PlaceSparkle(sparklePrefab, "Assets/ScriptableObjects/Trash/DiNabubulok/StyrofoamCup.asset", new Vector2(-12.5f, 0.0f), sparklesGroup.transform);
            PlaceSparkle(sparklePrefab, "Assets/ScriptableObjects/Trash/Recyclable/TinCans.asset", new Vector2(-8.5f, 0.0f), sparklesGroup.transform);
            PlaceSparkle(sparklePrefab, "Assets/ScriptableObjects/Trash/SpecialWaste/UsedAABattery.asset", new Vector2(-10.5f, -4.5f), sparklesGroup.transform);
            // Risk/reward sparkle near the Dog's leash circle
            PlaceSparkle(sparklePrefab, "Assets/ScriptableObjects/Trash/Recyclable/GlassJars.asset", new Vector2(6.8f, 0.5f), sparklesGroup.transform);

            // 2 Interactable Furniture Props (Cabinet & Desk — NO Minecraft chest!)
            GameObject propsGroup = new GameObject("InteractableFurnitureProps");
            PlaceFurnitureProp(
                propStoragePrefab,
                "WoodenCabinet",
                "Wooden Cabinet",
                sprites["prop_cabinet_closed"],
                sprites["prop_cabinet_open"],
                new Vector2(-3.2f, 5.6f),
                new[]
                {
                    "Assets/ScriptableObjects/Trash/Recyclable/Cardboard.asset",
                    "Assets/ScriptableObjects/Trash/Nabubulok/FishBones.asset"
                },
                propsGroup.transform);

            PlaceFurnitureProp(
                propStoragePrefab,
                "OfficeDesk",
                "Drawer Desk",
                sprites["prop_desk_closed"],
                sprites["prop_desk_open"],
                new Vector2(3.2f, 5.6f),
                new[]
                {
                    "Assets/ScriptableObjects/Trash/Recyclable/Magazines.asset",
                    "Assets/ScriptableObjects/Trash/SpecialWaste/BrokenLightBulb.asset"
                },
                propsGroup.transform);

            // Leashed Guard Dog in East Zone
            GameObject dogPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DogPrefabPath);
            if (dogPrefab != null)
            {
                GameObject dogObj = (GameObject)PrefabUtility.InstantiatePrefab(dogPrefab);
                dogObj.transform.position = new Vector3(10.0f, -0.5f, 0f);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, InteractionScenePath);
        }

        private static void PlaceSparkle(GameObject prefab, string trashAssetPath, Vector2 pos, Transform parent)
        {
            if (prefab == null) return;
            TrashItemData item = AssetDatabase.LoadAssetAtPath<TrashItemData>(trashAssetPath);
            GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            obj.name = item != null ? $"Sparkle_{item.itemName.Replace(" ", "")}" : "SparklePickup";
            obj.transform.SetParent(parent, false);
            obj.transform.position = new Vector3(pos.x, pos.y, 0f);

            SparkleTrashPickup pickup = obj.GetComponent<SparkleTrashPickup>();
            SerializedObject so = new SerializedObject(pickup);
            so.FindProperty("trashItem").objectReferenceValue = item;
            so.FindProperty("useGlobalInteractKey").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void PlaceFurnitureProp(
            GameObject prefab,
            string objName,
            string title,
            Sprite closedSprite,
            Sprite openSprite,
            Vector2 pos,
            string[] trashPaths,
            Transform parent)
        {
            if (prefab == null) return;
            GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            obj.name = objName;
            obj.transform.SetParent(parent, false);
            obj.transform.position = new Vector3(pos.x, pos.y, 0f);

            StorageChestInteractable comp = obj.GetComponent<StorageChestInteractable>();
            SpriteRenderer sr = obj.GetComponentInChildren<SpriteRenderer>();
            if (sr != null && closedSprite != null) sr.sprite = closedSprite;

            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("storageTitle").stringValue = title;
            so.FindProperty("closedSprite").objectReferenceValue = closedSprite;
            so.FindProperty("openSprite").objectReferenceValue = openSprite;

            List<TrashItemData> items = new List<TrashItemData>();
            foreach (string p in trashPaths)
            {
                TrashItemData t = AssetDatabase.LoadAssetAtPath<TrashItemData>(p);
                if (t != null) items.Add(t);
            }

            SerializedProperty listProp = so.FindProperty("storedTrash");
            listProp.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++) listProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject SpawnPlayer(Vector3 pos)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            GameObject player = prefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(prefab)
                : new GameObject("Player");
            player.name = "Player";
            player.transform.position = pos;

            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.gravityScale = 0f;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            }
            foreach (SpriteRenderer sr in player.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.sortingLayerName = "Default";
                sr.sortingOrder = 10;
            }
            return player;
        }

        // ---------------- 7. BUILD SETTINGS ----------------

        private static void EnsureAllBuildSettings()
        {
            string[] ordered =
            {
                MainMenuScenePath,
                ShopScenePath,
                LevelSelectScenePath,
                InteractionScenePath,
                SortingScenePath,
                SampleScenePath,
                BlackScenePath
            };

            List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>();
            foreach (string p in ordered)
            {
                if (File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
            }
            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            {
                if (!list.Exists(s => s.path == existing.path)) list.Add(existing);
            }
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ---------------- PIXEL ART SPRITE PAINTERS ----------------

        private static void Save(string name, Texture2D tex)
        {
            File.WriteAllBytes(Path.Combine(SpriteFolder, name + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static Texture2D NewTex(int w, int h, Color32 fill)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] arr = new Color32[w * h];
            for (int i = 0; i < arr.Length; i++) arr[i] = fill;
            t.SetPixels32(arr);
            return t;
        }

        private static void Rect(Texture2D t, int x, int y, int w, int h, Color32 c)
        {
            for (int py = Mathf.Max(0, y); py < Mathf.Min(t.height, y + h); py++)
                for (int px = Mathf.Max(0, x); px < Mathf.Min(t.width, x + w); px++)
                    t.SetPixel(px, py, c);
        }

        private static void Circle(Texture2D t, int cx, int cy, int r, Color32 c)
        {
            int r2 = r * r;
            for (int py = Mathf.Max(0, cy - r); py <= Mathf.Min(t.height - 1, cy + r); py++)
                for (int px = Mathf.Max(0, cx - r); px <= Mathf.Min(t.width - 1, cx + r); px++)
                    if ((px - cx) * (px - cx) + (py - cy) * (py - cy) <= r2)
                        t.SetPixel(px, py, c);
        }

        private static void Outline(Texture2D t, Color32 ink)
        {
            int w = t.width, h = t.height;
            Color32[] src = t.GetPixels32();
            Color32[] dst = (Color32[])src.Clone();
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (src[y * w + x].a != 0) continue;
                    bool near =
                        (x > 0 && src[y * w + x - 1].a != 0) ||
                        (x < w - 1 && src[y * w + x + 1].a != 0) ||
                        (y > 0 && src[(y - 1) * w + x].a != 0) ||
                        (y < h - 1 && src[(y + 1) * w + x].a != 0);
                    if (near) dst[y * w + x] = ink;
                }
            }
            t.SetPixels32(dst);
        }

        private static Texture2D MakeFurnitureCabinet(bool open)
        {
            Texture2D t = NewTex(32, 36, Clear);
            Color32 wood = new Color32(154, 114, 78, 255);
            Color32 woodHi = new Color32(184, 142, 102, 255);
            Color32 woodDark = new Color32(106, 74, 48, 255);
            Color32 handle = new Color32(72, 52, 36, 255);

            Rect(t, 4, 2, 24, 4, new Color32(0, 0, 0, 65));
            Rect(t, 5, 4, 22, 28, wood);
            Rect(t, 4, 27, 24, 6, woodHi);
            Rect(t, 5, 4, 22, 4, woodDark);

            if (open)
            {
                // Open cabinet doors showing dark interior shelf
                Rect(t, 7, 10, 18, 16, new Color32(58, 42, 32, 255));
                Rect(t, 7, 17, 18, 2, woodDark);
                Rect(t, 2, 10, 4, 16, woodHi);
                Rect(t, 26, 10, 4, 16, woodHi);
            }
            else
            {
                // Two neat wardrobe/cabinet doors matching Level 1 furniture style
                Rect(t, 7, 10, 8, 16, woodHi);
                Rect(t, 17, 10, 8, 16, woodHi);
                Rect(t, 15, 10, 2, 16, woodDark);
                Rect(t, 13, 16, 2, 4, handle);
                Rect(t, 17, 16, 2, 4, handle);
            }

            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeFurnitureDesk(bool open)
        {
            Texture2D t = NewTex(36, 32, Clear);
            Color32 wood = new Color32(166, 122, 80, 255);
            Color32 woodHi = new Color32(196, 152, 106, 255);
            Color32 woodDark = new Color32(114, 78, 48, 255);

            Rect(t, 3, 2, 30, 4, new Color32(0, 0, 0, 65));
            // Legs
            Rect(t, 5, 4, 4, 10, woodDark);
            Rect(t, 27, 4, 4, 10, woodDark);
            // Body & drawers
            Rect(t, 5, 10, 26, 12, wood);
            Rect(t, 3, 20, 30, 8, woodHi);

            if (open)
            {
                Rect(t, 10, 6, 16, 9, woodHi);
                Rect(t, 12, 9, 12, 5, new Color32(56, 42, 32, 255));
            }
            else
            {
                Rect(t, 8, 12, 20, 4, woodHi);
                Rect(t, 8, 17, 20, 3, woodHi);
                Rect(t, 16, 13, 4, 2, woodDark);
                Rect(t, 16, 18, 4, 1, woodDark);
            }

            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeDropOffBin()
        {
            Texture2D t = NewTex(36, 36, Clear);
            Color32 green = new Color32(52, 158, 86, 255);
            Color32 light = new Color32(84, 194, 114, 255);
            Color32 dark = new Color32(34, 108, 58, 255);

            Rect(t, 5, 2, 26, 4, new Color32(0, 0, 0, 70));
            Rect(t, 7, 5, 22, 21, green);
            Rect(t, 8, 7, 4, 17, light);
            Rect(t, 24, 7, 4, 17, dark);
            // Wide drop-off chute rim
            Rect(t, 4, 25, 28, 6, light);
            Rect(t, 6, 27, 24, 3, new Color32(36, 44, 40, 255));
            // Downward drop arrow emblem
            Rect(t, 16, 14, 4, 7, Color.white);
            Rect(t, 13, 12, 10, 3, Color.white);
            Rect(t, 15, 10, 6, 2, Color.white);
            Rect(t, 17, 8, 2, 2, Color.white);

            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeEcoCoin()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Circle(t, 12, 12, 9, new Color32(236, 176, 36, 255));
            Circle(t, 12, 12, 7, new Color32(252, 214, 68, 255));
            Circle(t, 10, 14, 3, new Color32(255, 240, 150, 255));
            Rect(t, 11, 8, 2, 8, new Color32(184, 124, 20, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeShopBagIcon()
        {
            Texture2D t = NewTex(32, 32, Clear);
            Color32 blue = new Color32(56, 136, 214, 255);
            Color32 hi = new Color32(98, 174, 242, 255);
            Color32 dark = new Color32(36, 92, 156, 255);

            // Backpack body
            Rect(t, 7, 5, 18, 19, blue);
            Rect(t, 9, 20, 14, 5, hi);
            Rect(t, 12, 25, 8, 3, dark);
            // Front pocket + "+1" gold buckle
            Rect(t, 9, 7, 14, 9, dark);
            Rect(t, 10, 8, 12, 7, hi);
            Rect(t, 14, 10, 4, 4, new Color32(250, 210, 64, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeShopSpeedIcon()
        {
            Texture2D t = NewTex(32, 32, Clear);
            Color32 green = new Color32(52, 182, 92, 255);
            Color32 hi = new Color32(110, 224, 138, 255);
            Color32 sole = new Color32(246, 246, 242, 255);

            // Running sneaker
            Rect(t, 8, 7, 18, 4, sole);
            Rect(t, 9, 11, 16, 7, green);
            Rect(t, 9, 18, 9, 6, green);
            Rect(t, 11, 14, 10, 3, hi);
            // Speed lines behind shoe
            Rect(t, 3, 18, 5, 2, new Color32(252, 216, 68, 255));
            Rect(t, 2, 13, 6, 2, new Color32(252, 216, 68, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeShopTimeIcon()
        {
            Texture2D t = NewTex(32, 32, Clear);
            Color32 gold = new Color32(242, 184, 48, 255);
            Color32 face = new Color32(250, 250, 246, 255);

            // Stopwatch crown + ring
            Rect(t, 13, 25, 6, 4, gold);
            Circle(t, 16, 14, 10, gold);
            Circle(t, 16, 14, 8, face);
            // Hands + "+15" emerald wedge
            Rect(t, 16, 14, 5, 5, new Color32(62, 198, 104, 255));
            Rect(t, 15, 14, 2, 6, Ink);
            Rect(t, 15, 13, 6, 2, new Color32(216, 56, 52, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        // ---------------- UI & SCENE HELPERS ----------------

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

        private static UnityEngine.UI.Button CreateButton(string name, Transform parent, Sprite whiteSprite, TMP_FontAsset font, string label, float size, Color bgColor)
        {
            RectTransform rect = CreateUIPanel(name, parent, whiteSprite, bgColor);
            UnityEngine.UI.Image img = rect.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = true;
            AddOutline(rect.gameObject, new Color(1f, 1f, 1f, 0.25f), new Vector2(2f, -2f));
            UnityEngine.UI.Button btn = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            TextMeshProUGUI txt = CreateTMP("Label", rect, font, label, size, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(txt.rectTransform, new Vector2(10f, 4f), new Vector2(-10f, -4f));
            return btn;
        }

        private static void AddOutline(GameObject go, Color color, Vector2 dist)
        {
            UnityEngine.UI.Outline o = go.AddComponent<UnityEngine.UI.Outline>();
            o.effectColor = color;
            o.effectDistance = dist;
        }

        private static void SetAnchored(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void SetStretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        private static GameObject CreateTiled(string name, Sprite sprite, Vector2 pos, Vector2 size, int order, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = order;
            return go;
        }

        private static void CreateWall(string name, Sprite sprite, Vector2 pos, Vector2 size, Transform parent)
        {
            GameObject wall = CreateTiled(name, sprite, pos, size, 2, parent);
            BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static void CreateWorldLabel(string text, Vector2 pos, TMP_FontAsset font, Transform parent)
        {
            GameObject go = new GameObject("ZoneLabel");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 4.0f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.18f, 0.16f, 0.14f, 0.92f);
            tmp.rectTransform.sizeDelta = new Vector2(9f, 2f);
            tmp.sortingLayerID = 0;
            tmp.sortingOrder = 15;
        }
    }
}
