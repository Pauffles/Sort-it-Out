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

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// Bulletproof builder that:
    /// 1. Generates Empty / Half-Full / Full Trash Bag Bin sprites.
    /// 2. Updates SparkleTrashPickup.prefab with a TrashVisual child & Main Trash Object linking.
    /// 3. Creates the reusable TrashBagBin.prefab (stores player-thrown carried trash + updates visual fill & count badge).
    /// 4. Ensures PowerupsShop.unity exists and is registered in Build Settings.
    /// 5. Rebuilds Assets/Scenes/Interaction.unity cleanly from scratch with verified non-null TrashItemData,
    ///    examples of Main Trash Objects with Sparkles attached as children, standalone Sparkles,
    ///    Interactable Furniture Props (no chest), TrashBagBin, LeashedDog, and fresh TrashHUD.
    /// Never modifies SampleScene.unity.
    /// </summary>
    [InitializeOnLoad]
    public static class TrashBinAndTestAreaBuilder
    {
        private const string BinSpriteFolder = "Assets/Interaction/Sprites/TrashBin";
        private const string ShopSpriteFolder = "Assets/Interaction/Sprites/ShopAndProps";
        private const string PrefabRoot = "Assets/PREFABS/Interaction";

        private const string SparklePrefabPath = PrefabRoot + "/SparkleTrashPickup.prefab";
        private const string TrashBagBinPrefabPath = PrefabRoot + "/TrashBagBin.prefab";
        private const string HudPrefabPath = PrefabRoot + "/TrashHUD.prefab";
        private const string TimerPrefabPath = PrefabRoot + "/LevelCollectionTimer.prefab";
        private const string PropStoragePrefabPath = PrefabRoot + "/InteractablePropStorage.prefab";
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
        private const string SparkleGlintPath = "Assets/Interaction/Sprites/sparkle_glint.png";
        private const string SparkleGlowPath = "Assets/Interaction/Sprites/sparkle_glow.png";
        private const string PromptEPath = "Assets/Interaction/Sprites/prompt_e.png";
        private const string FloorTilePath = "Assets/Interaction/Sprites/test_floor_tile.png";
        private const string WallTilePath = "Assets/Interaction/Sprites/test_wall_tile.png";
        private const string MenuBgSpritePath = "Assets/1.png";

        private const string AutoBuildPrefKey = "SortItOut_TrashBinAndFixes_v3";

        private static readonly Color32 Ink = new Color32(36, 28, 24, 255);
        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        static TrashBinAndTestAreaBuilder()
        {
            if (Application.isBatchMode) return;
            if (EditorPrefs.GetBool(AutoBuildPrefKey, false)) return;

            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (EditorPrefs.GetBool(AutoBuildPrefKey, false)) return;

                Scene active = SceneManager.GetActiveScene();
                if (active.isDirty && active.path == SampleScenePath)
                {
                    Debug.Log("[TrashBinAndTestAreaBuilder] Scripts compiled! Save SampleScene first, then click 'Tools > Sort It Out > Fix Sparkles, Build Trash Bag Bin & Redo Test Area'.");
                    return;
                }

                EditorPrefs.SetBool(AutoBuildPrefKey, true);
                BuildAll();
            };
        }

        [MenuItem("Tools/Sort It Out/Fix Sparkles, Build Trash Bag Bin & Redo Test Area")]
        public static void BuildAll()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);
            Sprite whiteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
            Sprite sparkleGlint = AssetDatabase.LoadAssetAtPath<Sprite>(SparkleGlintPath);
            Sprite sparkleGlow = AssetDatabase.LoadAssetAtPath<Sprite>(SparkleGlowPath);
            Sprite promptE = AssetDatabase.LoadAssetAtPath<Sprite>(PromptEPath);
            Sprite floorTile = AssetDatabase.LoadAssetAtPath<Sprite>(FloorTilePath);
            Sprite wallTile = AssetDatabase.LoadAssetAtPath<Sprite>(WallTilePath);
            Sprite menuBg = AssetDatabase.LoadAssetAtPath<Sprite>(MenuBgSpritePath);

            // Step 1: Generate Trash Bag Bin (Empty / Half-Full / Full) sprites
            Dictionary<string, Sprite> binSprites = GenerateTrashBinSprites();

            // Step 2: Update SparkleTrashPickup.prefab (now supports Main Trash Object linking + standalone icon!)
            GameObject sparklePrefab = RebuildSparklePickupPrefab(sparkleGlint, sparkleGlow, promptE);

            // Step 3: Create reusable TrashBagBin.prefab
            GameObject trashBagBinPrefab = BuildTrashBagBinPrefab(binSprites, promptE, font);

            // Step 4: Ensure PowerupsShop.unity exists cleanly
            try
            {
                BuildPowerupsShopScene(whiteSprite, menuBg, font);
            }
            catch (Exception ex)
            {
                Debug.LogError("[TrashBinAndTestAreaBuilder] PowerupsShop build error: " + ex);
            }

            // Step 5: Rebuild Interaction.unity cleanly with linked Main Trash Objects, TrashBagBin, Furniture Props, Dog, and fresh HUD
            try
            {
                RebuildInteractionScene(floorTile, wallTile, font, sparklePrefab, trashBagBinPrefab);
            }
            catch (Exception ex)
            {
                Debug.LogError("[TrashBinAndTestAreaBuilder] Interaction scene build error: " + ex);
            }

            // Step 6: Ensure all scenes are in Build Settings (SampleScene untouched!)
            EnsureBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (File.Exists(InteractionScenePath))
            {
                EditorSceneManager.OpenScene(InteractionScenePath, OpenSceneMode.Single);
            }

            Debug.Log("[TrashBinAndTestAreaBuilder] Done! Created TrashBagBin.prefab, fixed SparkleTrashPickup.prefab & Interaction.unity counters, and built PowerupsShop.unity!");
        }

        // ---------------- 1. TRASH BAG BIN SPRITES ----------------

        private static Dictionary<string, Sprite> GenerateTrashBinSprites()
        {
            Directory.CreateDirectory(BinSpriteFolder);

            SavePng("trashbag_empty", MakeTrashBagBinSprite(0));
            SavePng("trashbag_mid", MakeTrashBagBinSprite(1));
            SavePng("trashbag_full", MakeTrashBagBinSprite(2));

            AssetDatabase.Refresh();

            string[] files = Directory.GetFiles(BinSpriteFolder, "*.png");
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

            Dictionary<string, Sprite> result = new Dictionary<string, Sprite>();
            foreach (string f in files)
            {
                string path = f.Replace("\\", "/");
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) result[Path.GetFileNameWithoutExtension(path)] = sp;
            }
            return result;
        }

        private static Texture2D MakeTrashBagBinSprite(int fillStage)
        {
            // 40x40 crisp pixel art: outdoor collection bin holding a black/dark-green trash bag that swells as trash is thrown in!
            Texture2D t = NewTex(40, 40, Clear);
            Color32 binGreen = new Color32(48, 152, 82, 255);
            Color32 binHi = new Color32(82, 190, 112, 255);
            Color32 binDark = new Color32(32, 102, 54, 255);
            Color32 bagDark = new Color32(44, 48, 56, 255);
            Color32 bagMid = new Color32(68, 74, 86, 255);
            Color32 bagHi = new Color32(106, 114, 128, 255);
            Color32 tieYellow = new Color32(246, 204, 58, 255);

            // Ground shadow
            Rect(t, 6, 2, 28, 4, new Color32(0, 0, 0, 72));

            // Collection Bin base
            Rect(t, 8, 5, 24, 20, binGreen);
            Rect(t, 9, 7, 4, 16, binHi);
            Rect(t, 27, 7, 5, 16, binDark);
            // Rim
            Rect(t, 5, 24, 30, 5, binHi);
            Rect(t, 7, 25, 26, 3, new Color32(30, 36, 34, 255));

            if (fillStage == 0)
            {
                // Empty open trash bag liner tucked over rim
                Rect(t, 8, 22, 24, 4, bagMid);
                Rect(t, 10, 26, 20, 2, bagDark);
                // White downward drop arrow
                Rect(t, 18, 14, 4, 6, Color.white);
                Rect(t, 15, 12, 10, 3, Color.white);
                Rect(t, 17, 10, 6, 2, Color.white);
            }
            else if (fillStage == 1)
            {
                // Half-full bulging trash bag rising out of the bin
                Circle(t, 20, 27, 9, bagDark);
                Circle(t, 19, 28, 7, bagMid);
                Rect(t, 14, 29, 4, 3, bagHi);
                Rect(t, 16, 34, 8, 3, tieYellow);
            }
            else
            {
                // Stuffed full bulging trash bag + extra tied trash bag leaning right next to bin!
                Circle(t, 20, 29, 10, bagDark);
                Circle(t, 19, 30, 8, bagMid);
                Rect(t, 13, 31, 5, 4, bagHi);
                Rect(t, 15, 36, 10, 3, tieYellow);
                // Side tied sack
                Circle(t, 31, 10, 7, bagDark);
                Circle(t, 30, 11, 5, bagMid);
                Rect(t, 28, 16, 6, 2, tieYellow);
            }

            Outline(t, Ink);
            t.Apply();
            return t;
        }

        // ---------------- 2. REBUILD SPARKLE PICKUP PREFAB ----------------

        private static GameObject RebuildSparklePickupPrefab(Sprite glintSprite, Sprite glowSprite, Sprite promptSprite)
        {
            GameObject root = new GameObject("SparkleTrashPickup");
            SparkleTrashPickup pickup = root.AddComponent<SparkleTrashPickup>();

            // Optional standalone Trash Sprite (automatically hidden when attached to a custom Main Trash Object!)
            GameObject trashVisGo = new GameObject("TrashVisual");
            trashVisGo.transform.SetParent(root.transform, false);
            SpriteRenderer trashVisSr = trashVisGo.AddComponent<SpriteRenderer>();
            trashVisSr.sortingLayerName = "Default";
            trashVisSr.sortingOrder = 5;

            // Soft golden halo
            GameObject glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(root.transform, false);
            SpriteRenderer glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = glowSprite;
            glowSr.color = new Color(1f, 0.94f, 0.52f, 0.4f);
            glowSr.sortingLayerName = "Default";
            glowSr.sortingOrder = 6;

            // Robbery Bob 4-point star glint
            GameObject glintGo = new GameObject("SparkleGlint");
            glintGo.transform.SetParent(root.transform, false);
            SpriteRenderer glintSr = glintGo.AddComponent<SpriteRenderer>();
            glintSr.sprite = glintSprite;
            glintSr.sortingLayerName = "Default";
            glintSr.sortingOrder = 7;

            // Floating [E] prompt
            GameObject promptGo = new GameObject("PromptE");
            promptGo.transform.SetParent(root.transform, false);
            promptGo.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            promptGo.transform.localScale = Vector3.one * 0.85f;
            SpriteRenderer promptSr = promptGo.AddComponent<SpriteRenderer>();
            promptSr.sprite = promptSprite;
            promptSr.sortingLayerName = "Default";
            promptSr.sortingOrder = 20;
            promptGo.SetActive(false);

            TrashItemData defaultItem = AssetDatabase.LoadAssetAtPath<TrashItemData>("Assets/ScriptableObjects/Trash/Recyclable/PlasticBottles.asset");
            if (defaultItem != null && defaultItem.icon != null)
            {
                trashVisSr.sprite = defaultItem.icon;
            }

            SerializedObject so = new SerializedObject(pickup);
            so.FindProperty("trashItem").objectReferenceValue = defaultItem;
            so.FindProperty("useParentWithSpriteAsMainTrash").boolValue = true;
            so.FindProperty("showItemIconWhenStandalone").boolValue = true;
            so.FindProperty("useGlobalInteractKey").boolValue = true;
            so.FindProperty("interactKey").intValue = (int)KeyCode.E;
            so.FindProperty("interactRadius").floatValue = 1.95f;
            so.FindProperty("destroyOnCollect").boolValue = true;
            so.FindProperty("trashVisualRenderer").objectReferenceValue = trashVisSr;
            so.FindProperty("sparkleRenderer").objectReferenceValue = glintSr;
            so.FindProperty("glowRenderer").objectReferenceValue = glowSr;
            so.FindProperty("promptObject").objectReferenceValue = promptGo;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, SparklePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------------- 3. BUILD TRASH BAG BIN PREFAB ----------------

        private static GameObject BuildTrashBagBinPrefab(Dictionary<string, Sprite> binSprites, Sprite promptSprite, TMP_FontAsset font)
        {
            GameObject root = new GameObject("TrashBagBin");
            TrashBagBin binComp = root.AddComponent<TrashBagBin>();

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.75f, 1.35f);
            col.offset = new Vector2(0f, -0.25f);

            GameObject visualGo = new GameObject("BinVisual");
            visualGo.transform.SetParent(root.transform, false);
            SpriteRenderer binSr = visualGo.AddComponent<SpriteRenderer>();
            binSr.sprite = binSprites["trashbag_empty"];
            binSr.sortingLayerName = "Default";
            binSr.sortingOrder = 5;

            GameObject promptGo = new GameObject("PromptE");
            promptGo.transform.SetParent(root.transform, false);
            promptGo.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            promptGo.transform.localScale = Vector3.one * 0.9f;
            SpriteRenderer psr = promptGo.AddComponent<SpriteRenderer>();
            psr.sprite = promptSprite;
            psr.sortingLayerName = "Default";
            psr.sortingOrder = 20;
            promptGo.SetActive(false);

            GameObject badgeGo = new GameObject("StoredCountBadge");
            badgeGo.transform.SetParent(root.transform, false);
            badgeGo.transform.localPosition = new Vector3(0f, -1.35f, 0f);
            TextMeshPro badgeTmp = badgeGo.AddComponent<TextMeshPro>();
            if (font != null) badgeTmp.font = font;
            badgeTmp.text = "Trash Bin";
            badgeTmp.fontSize = 3.6f;
            badgeTmp.fontStyle = FontStyles.Bold;
            badgeTmp.alignment = TextAlignmentOptions.Center;
            badgeTmp.color = new Color(0.14f, 0.24f, 0.16f, 1f);
            badgeTmp.rectTransform.sizeDelta = new Vector2(5f, 1.2f);
            badgeTmp.sortingLayerID = 0;
            badgeTmp.sortingOrder = 15;

            SerializedObject so = new SerializedObject(binComp);
            so.FindProperty("useGlobalInteractKey").boolValue = true;
            so.FindProperty("interactKey").intValue = (int)KeyCode.E;
            so.FindProperty("interactRadius").floatValue = 2.4f;
            so.FindProperty("binRenderer").objectReferenceValue = binSr;
            so.FindProperty("emptySprite").objectReferenceValue = binSprites["trashbag_empty"];
            so.FindProperty("halfFullSprite").objectReferenceValue = binSprites["trashbag_mid"];
            so.FindProperty("fullSprite").objectReferenceValue = binSprites["trashbag_full"];
            so.FindProperty("fullSpriteThreshold").intValue = 4;
            so.FindProperty("promptObject").objectReferenceValue = promptGo;
            so.FindProperty("storedCountBadge").objectReferenceValue = badgeTmp;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TrashBagBinPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------------- 4. UPGRADABLES SHOP SCENE ----------------

        private static void BuildPowerupsShopScene(Sprite whiteSprite, Sprite bgSprite, TMP_FontAsset font)
        {
            Sprite coinSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShopSpriteFolder + "/icon_coin.png");
            Sprite bagSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShopSpriteFolder + "/icon_shop_bag.png");
            Sprite speedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShopSpriteFolder + "/icon_shop_speed.png");
            Sprite timeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShopSpriteFolder + "/icon_shop_time.png");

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

            RectTransform bg = CreateUIPanel("Background", canvasGo.transform, bgSprite != null ? bgSprite : whiteSprite, bgSprite != null ? Color.white : new Color(0.12f, 0.18f, 0.26f, 1f));
            SetStretch(bg, Vector2.zero, Vector2.zero);
            RectTransform scrim = CreateUIPanel("Scrim", canvasGo.transform, whiteSprite, new Color(0.06f, 0.08f, 0.13f, 0.78f));
            SetStretch(scrim, Vector2.zero, Vector2.zero);

            RectTransform header = CreateUIPanel("HeaderBar", canvasGo.transform, whiteSprite, new Color(0.08f, 0.10f, 0.15f, 0.95f));
            SetAnchored(header, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 104f));

            UnityEngine.UI.Button backBtn = CreateButton("BackToMenuButton", header, whiteSprite, font, "< MAIN MENU", 22f, new Color(0.28f, 0.34f, 0.44f, 1f));
            SetAnchored(backBtn.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(220f, 56f));

            TextMeshProUGUI titleTxt = CreateTMP("ShopTitle", header, font, "UPGRADABLES SHOP", 38f, FontStyles.Bold, new Color(0.98f, 0.84f, 0.32f, 1f), TextAlignmentOptions.Center);
            SetAnchored(titleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(720f, 44f));

            TextMeshProUGUI subTxt = CreateTMP("ShopSub", header, font, "PERMANENT UPGRADES THROUGHOUT THE GAME", 17f, FontStyles.Bold, new Color(0.76f, 0.84f, 0.94f, 1f), TextAlignmentOptions.Center);
            SetAnchored(subTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(720f, 26f));

            RectTransform coinPill = CreateUIPanel("CoinsPill", header, whiteSprite, new Color(0.16f, 0.20f, 0.28f, 0.96f));
            SetAnchored(coinPill, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-32f, 0f), new Vector2(290f, 58f));
            AddOutline(coinPill.gameObject, new Color(0.96f, 0.80f, 0.28f, 0.9f), new Vector2(2f, -2f));

            if (coinSprite != null)
            {
                RectTransform coinIcon = CreateUIPanel("CoinIcon", coinPill, coinSprite, Color.white);
                coinIcon.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
                SetAnchored(coinIcon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(36f, 36f));
            }

            TextMeshProUGUI coinsTxt = CreateTMP("CoinsText", coinPill, font, "150 ECO COINS", 23f, FontStyles.Bold, new Color(0.98f, 0.88f, 0.36f, 1f), TextAlignmentOptions.Right);
            coinsTxt.rectTransform.anchorMin = Vector2.zero;
            coinsTxt.rectTransform.anchorMax = Vector2.one;
            coinsTxt.rectTransform.offsetMin = new Vector2(56f, 0f);
            coinsTxt.rectTransform.offsetMax = new Vector2(-16f, 0f);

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
                CreateUpgradeCard("Upgrade_InventorySpace", cardsRow, whiteSprite, bagSprite, font, PowerupType.InventorySpace, "+1 INVENTORY SPACE", "Permanently carry +1 extra trash item before needing to throw it in the Trash Bin.", new Color(0.22f, 0.56f, 0.86f, 1f)),
                CreateUpgradeCard("Upgrade_MovementSpeed", cardsRow, whiteSprite, speedSprite, font, PowerupType.MovementSpeed, "+10% MOVEMENT SPEED", "Permanently increase your walking speed by 10% across all levels.", new Color(0.24f, 0.72f, 0.42f, 1f)),
                CreateUpgradeCard("Upgrade_StarTimeBonus", cardsRow, whiteSprite, timeSprite, font, PowerupType.BonusStarTime, "+15s STAR TIME LIMIT", "Adds +15 seconds to the 1-minute time needed to gain Star 2 (1:00 -> 1:15).", new Color(0.88f, 0.58f, 0.16f, 1f))
            };

            RectTransform statusBar = CreateUIPanel("StatusBar", canvasGo.transform, whiteSprite, new Color(0.08f, 0.10f, 0.15f, 0.92f));
            SetAnchored(statusBar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(1180f, 58f));
            AddOutline(statusBar.gameObject, new Color(0.32f, 0.36f, 0.44f, 0.9f), new Vector2(2f, -2f));
            TextMeshProUGUI statusTxt = CreateTMP("StatusMessage", statusBar, font, "All upgrades are permanent throughout the game!", 21f, FontStyles.Bold, new Color(0.86f, 0.92f, 0.98f, 1f), TextAlignmentOptions.Center);
            SetStretch(statusTxt.rectTransform, new Vector2(20f, 4f), new Vector2(-20f, -4f));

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

        private static PowerupItemCardUI CreateUpgradeCard(string name, Transform parent, Sprite whiteSprite, Sprite iconSprite, TMP_FontAsset font, PowerupType type, string title, string desc, Color accentColor)
        {
            RectTransform card = CreateUIPanel(name, parent, whiteSprite, new Color(0.11f, 0.14f, 0.19f, 0.96f));
            AddOutline(card.gameObject, accentColor, new Vector2(3f, -3f));
            PowerupItemCardUI comp = card.gameObject.AddComponent<PowerupItemCardUI>();

            RectTransform topBar = CreateUIPanel("AccentBar", card, whiteSprite, accentColor);
            SetAnchored(topBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 46f));
            TextMeshProUGUI lvBadge = CreateTMP("LevelBadge", topBar, font, "PERMANENT  •  LV. 0 / 5", 17f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(lvBadge.rectTransform, Vector2.zero, Vector2.zero);

            RectTransform iconBg = CreateUIPanel("IconPlate", card, whiteSprite, new Color(0.16f, 0.20f, 0.27f, 0.95f));
            SetAnchored(iconBg, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(138f, 138f));
            if (iconSprite != null)
            {
                RectTransform iconR = CreateUIPanel("Icon", iconBg, iconSprite, Color.white);
                iconR.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
                SetStretch(iconR, new Vector2(16f, 16f), new Vector2(-16f, -16f));
            }

            TextMeshProUGUI titleTxt = CreateTMP("Title", card, font, title, 28f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetAnchored(titleTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(-32f, 40f));

            TextMeshProUGUI descTxt = CreateTMP("Description", card, font, desc, 19f, FontStyles.Normal, new Color(0.82f, 0.86f, 0.92f, 1f), TextAlignmentOptions.Center);
            SetAnchored(descTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -280f), new Vector2(-42f, 82f));

            RectTransform statBox = CreateUIPanel("StatStrip", card, whiteSprite, new Color(0.08f, 0.10f, 0.14f, 0.95f));
            SetAnchored(statBox, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 118f), new Vector2(-44f, 50f));
            TextMeshProUGUI statTxt = CreateTMP("CurrentStat", statBox, font, "Carry Space: 3 -> 4", 22f, FontStyles.Bold, new Color(0.98f, 0.88f, 0.36f, 1f), TextAlignmentOptions.Center);
            SetStretch(statTxt.rectTransform, new Vector2(10f, 4f), new Vector2(-10f, -4f));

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

        // ---------------- 5. REBUILD INTERACTION TEST SCENE ----------------

        private static void RebuildInteractionScene(
            Sprite floorTile,
            Sprite wallTile,
            TMP_FontAsset font,
            GameObject sparklePrefab,
            GameObject trashBagBinPrefab)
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

            // Redone 32x20 Testing Area
            GameObject arena = new GameObject("TestingArea");
            CreateTiled("CourtyardFloor", floorTile, Vector2.zero, new Vector2(32f, 20f), -20, arena.transform);
            GameObject walkway = CreateTiled("CenterWalkway", floorTile, Vector2.zero, new Vector2(6f, 18f), -18, arena.transform);
            walkway.GetComponent<SpriteRenderer>().color = new Color(0.86f, 0.84f, 0.78f, 1f);

            CreateWall("Wall_North", wallTile, new Vector2(0f, 10.5f), new Vector2(34f, 1.2f), arena.transform);
            CreateWall("Wall_South", wallTile, new Vector2(0f, -10.5f), new Vector2(34f, 1.2f), arena.transform);
            CreateWall("Wall_West", wallTile, new Vector2(-16.5f, 0f), new Vector2(1.2f, 22f), arena.transform);
            CreateWall("Wall_East", wallTile, new Vector2(16.5f, 0f), new Vector2(1.2f, 22f), arena.transform);

            CreateWorldLabel("TRASH + SPARKLES\nPress [E] to Pick Up", new Vector2(-10.5f, 8.2f), font, arena.transform);
            CreateWorldLabel("INTERACTABLE FURNITURE\nPress [E] to Search Inside", new Vector2(0f, 8.4f), font, arena.transform);
            CreateWorldLabel("TRASH BAG BIN\nThrow Carried Trash [E]", new Vector2(0f, -0.3f), font, arena.transform);
            CreateWorldLabel("LEASHED GUARD DOG\nBite = -3 Trash!", new Vector2(10.0f, 8.2f), font, arena.transform);

            // Fresh Manager, Timer & HUD instances (zero stale overrides!)
            GameObject invPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(InventoryPrefabPath);
            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
            GameObject timerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TimerPrefabPath);
            if (invPrefab != null) PrefabUtility.InstantiatePrefab(invPrefab);
            if (hudPrefab != null) PrefabUtility.InstantiatePrefab(hudPrefab);
            if (timerPrefab != null) PrefabUtility.InstantiatePrefab(timerPrefab);

            // Player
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

            // Trash Bag Bin Prefab (stores all carried trash thrown into it!)
            GameObject binObj = (GameObject)PrefabUtility.InstantiatePrefab(trashBagBinPrefab);
            binObj.transform.position = new Vector3(0f, -2.5f, 0f);

            // 3 Main Trash Objects WITH Sparkle attached as a child (exact example of connecting Sparkle -> Main Trash Object!)
            GameObject trashGroup = new GameObject("TrashPickups");
            PlaceMainTrashWithSparkleChild(sparklePrefab, "Assets/ScriptableObjects/Trash/Recyclable/PlasticBottles.asset", new Vector2(-12.5f, 4.5f), trashGroup.transform);
            PlaceMainTrashWithSparkleChild(sparklePrefab, "Assets/ScriptableObjects/Trash/Nabubulok/BananaPeel.asset", new Vector2(-8.5f, 4.5f), trashGroup.transform);
            PlaceMainTrashWithSparkleChild(sparklePrefab, "Assets/ScriptableObjects/Trash/DiNabubulok/StyrofoamCup.asset", new Vector2(-12.5f, 0.0f), trashGroup.transform);

            // 3 Standalone SparkleTrashPickup prefabs (auto-showing their trash icon + glint!)
            PlaceStandaloneSparkle(sparklePrefab, "Assets/ScriptableObjects/Trash/Recyclable/TinCans.asset", new Vector2(-8.5f, 0.0f), trashGroup.transform);
            PlaceStandaloneSparkle(sparklePrefab, "Assets/ScriptableObjects/Trash/SpecialWaste/UsedAABattery.asset", new Vector2(-10.5f, -4.5f), trashGroup.transform);
            PlaceStandaloneSparkle(sparklePrefab, "Assets/ScriptableObjects/Trash/Recyclable/GlassJars.asset", new Vector2(6.8f, 0.5f), trashGroup.transform);

            // 2 Interactable Furniture Props (Cabinet & Desk — NO Minecraft chest!)
            GameObject propPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PropStoragePrefabPath);
            Sprite cabClosed = AssetDatabase.LoadAssetAtPath<Sprite>(ShopSpriteFolder + "/prop_cabinet_closed.png");
            Sprite cabOpen = AssetDatabase.LoadAssetAtPath<Sprite>(ShopSpriteFolder + "/prop_cabinet_open.png");
            Sprite deskClosed = AssetDatabase.LoadAssetAtPath<Sprite>(ShopSpriteFolder + "/prop_desk_closed.png");
            Sprite deskOpen = AssetDatabase.LoadAssetAtPath<Sprite>(ShopSpriteFolder + "/prop_desk_open.png");

            GameObject propsGroup = new GameObject("InteractableFurnitureProps");
            PlaceFurnitureProp(propPrefab, "WoodenCabinet", "Wooden Cabinet", cabClosed, cabOpen, new Vector2(-3.2f, 5.6f),
                new[] { "Assets/ScriptableObjects/Trash/Recyclable/Cardboard.asset", "Assets/ScriptableObjects/Trash/Nabubulok/FishBones.asset" }, propsGroup.transform);
            PlaceFurnitureProp(propPrefab, "OfficeDesk", "Drawer Desk", deskClosed, deskOpen, new Vector2(3.2f, 5.6f),
                new[] { "Assets/ScriptableObjects/Trash/Recyclable/Magazines.asset", "Assets/ScriptableObjects/Trash/SpecialWaste/BrokenLightBulb.asset" }, propsGroup.transform);

            // Leashed Guard Dog
            GameObject dogPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DogPrefabPath);
            if (dogPrefab != null)
            {
                GameObject dogObj = (GameObject)PrefabUtility.InstantiatePrefab(dogPrefab);
                dogObj.transform.position = new Vector3(10.0f, -0.5f, 0f);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, InteractionScenePath);
        }

        private static void PlaceMainTrashWithSparkleChild(GameObject sparklePrefab, string trashAssetPath, Vector2 pos, Transform parent)
        {
            TrashItemData item = AssetDatabase.LoadAssetAtPath<TrashItemData>(trashAssetPath);
            if (item == null)
            {
                Debug.LogError("[TrashBinAndTestAreaBuilder] Missing TrashItemData at: " + trashAssetPath);
                return;
            }

            // Main Trash Object in the scene (e.g., PlasticBottles sprite)
            GameObject mainTrash = new GameObject($"Trash_{item.itemName.Replace(" ", "")}");
            mainTrash.transform.SetParent(parent, false);
            mainTrash.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = mainTrash.AddComponent<SpriteRenderer>();
            sr.sprite = item.icon;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = 5;

            // Attach SparkleTrashPickup as a CHILD of the Main Trash Object!
            GameObject sparkle = (GameObject)PrefabUtility.InstantiatePrefab(sparklePrefab);
            sparkle.name = "SparkleEffect";
            sparkle.transform.SetParent(mainTrash.transform, false);
            sparkle.transform.localPosition = Vector3.zero;

            SparkleTrashPickup pickup = sparkle.GetComponent<SparkleTrashPickup>();
            SerializedObject so = new SerializedObject(pickup);
            so.FindProperty("trashItem").objectReferenceValue = item;
            so.FindProperty("mainTrashObject").objectReferenceValue = mainTrash;
            so.FindProperty("useParentWithSpriteAsMainTrash").boolValue = true;
            so.FindProperty("useGlobalInteractKey").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            pickup.RefreshTrashVisual();
        }

        private static void PlaceStandaloneSparkle(GameObject sparklePrefab, string trashAssetPath, Vector2 pos, Transform parent)
        {
            TrashItemData item = AssetDatabase.LoadAssetAtPath<TrashItemData>(trashAssetPath);
            if (item == null)
            {
                Debug.LogError("[TrashBinAndTestAreaBuilder] Missing TrashItemData at: " + trashAssetPath);
                return;
            }

            GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(sparklePrefab);
            obj.name = $"Trash_{item.itemName.Replace(" ", "")}";
            obj.transform.SetParent(parent, false);
            obj.transform.position = new Vector3(pos.x, pos.y, 0f);

            SparkleTrashPickup pickup = obj.GetComponent<SparkleTrashPickup>();
            SerializedObject so = new SerializedObject(pickup);
            so.FindProperty("trashItem").objectReferenceValue = item;
            so.FindProperty("showItemIconWhenStandalone").boolValue = true;
            so.FindProperty("useGlobalInteractKey").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            pickup.RefreshTrashVisual();
        }

        private static void PlaceFurnitureProp(GameObject prefab, string objName, string title, Sprite closedSprite, Sprite openSprite, Vector2 pos, string[] trashPaths, Transform parent)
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

        // ---------------- 6. BUILD SETTINGS ----------------

        private static void EnsureBuildSettings()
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

        // ---------------- HELPERS ----------------

        private static void SavePng(string name, Texture2D tex)
        {
            File.WriteAllBytes(Path.Combine(BinSpriteFolder, name + ".png"), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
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
