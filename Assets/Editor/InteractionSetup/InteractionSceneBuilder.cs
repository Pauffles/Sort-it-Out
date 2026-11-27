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
    /// Creates all 20 TrashItemData ScriptableObjects, reusable Prefabs
    /// (TrashInventoryManager, SparkleTrashPickup, StorageChest, LeashedDog, TrashHUD),
    /// and the playable Assets/Scenes/Interaction.unity test scene.
    /// Never modifies SampleScene.unity or existing Midterm scripts.
    /// </summary>
    [InitializeOnLoad]
    public static class InteractionSceneBuilder
    {
        private const string InteractionScenePath = "Assets/Scenes/Interaction.unity";
        private const string TrashAssetRoot = "Assets/ScriptableObjects/Trash";
        private const string PrefabRoot = "Assets/PREFABS/Interaction";
        private const string PlayerPrefabPath = "Assets/PREFABS/Idle.prefab";
        private const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string AutoBuildPrefKey = "SortItOut_InteractionBuilt_v1";

        private struct TrashSeed
        {
            public string FileName;
            public string DisplayName;
            public TrashCategory Category;
            public string IconKey;
            public string Description;

            public TrashSeed(string fileName, string displayName, TrashCategory category, string iconKey, string description)
            {
                FileName = fileName;
                DisplayName = displayName;
                Category = category;
                IconKey = iconKey;
                Description = description;
            }
        }

        private static readonly TrashSeed[] AllTrashSeeds =
        {
            // Nabubulok (Green Bin) — 5 items
            new TrashSeed("BananaPeel", "Banana Peel", TrashCategory.Nabubulok, "icon_banana_peel", "Biodegradable fruit peel."),
            new TrashSeed("FishBones", "Fish Bones", TrashCategory.Nabubulok, "icon_fish_bones", "Biodegradable kitchen food scrap."),
            new TrashSeed("DriedLeaves", "Dried Leaves", TrashCategory.Nabubulok, "icon_dried_leaves", "Compostable yard waste."),
            new TrashSeed("CoffeeGrounds", "Coffee Grounds", TrashCategory.Nabubulok, "icon_coffee_grounds", "Organic compostable coffee grounds."),
            new TrashSeed("LeftoverRice", "Leftover Rice", TrashCategory.Nabubulok, "icon_leftover_rice", "Spoiled biodegradable food waste."),

            // Di-Nabubulok (Blue Bin) — 5 items
            new TrashSeed("StyrofoamCup", "Styrofoam Cup", TrashCategory.DiNabubulok, "icon_styrofoam_cup", "Non-biodegradable foam cup."),
            new TrashSeed("CandyWrapper", "Candy Wrapper", TrashCategory.DiNabubulok, "icon_candy_wrapper", "Single-use foil plastic wrapper."),
            new TrashSeed("DirtyDiaper", "Dirty Diaper", TrashCategory.DiNabubulok, "icon_dirty_diaper", "Residual sanitary waste."),
            new TrashSeed("BrokenCeramicPlate", "Broken Ceramic Plate", TrashCategory.DiNabubulok, "icon_broken_ceramic", "Non-recyclable broken dishware."),
            new TrashSeed("UsedTissue", "Used Tissue", TrashCategory.DiNabubulok, "icon_used_tissue", "Soiled paper tissue (residual waste)."),

            // Recyclable (Red Bin) — exact 5 required items
            new TrashSeed("PlasticBottles", "Plastic Bottles", TrashCategory.Recyclable, "icon_plastic_bottles", "Cleanable PET plastic bottles."),
            new TrashSeed("GlassJars", "Glass Jars", TrashCategory.Recyclable, "icon_glass_jars", "Reusable and recyclable glass jars."),
            new TrashSeed("Cardboard", "Cardboard", TrashCategory.Recyclable, "icon_cardboard", "Corrugated cardboard box material."),
            new TrashSeed("Magazines", "Magazines", TrashCategory.Recyclable, "icon_magazines", "Glossy paper magazines for recycling."),
            new TrashSeed("TinCans", "Tin Cans", TrashCategory.Recyclable, "icon_tin_cans", "Recyclable metal food and drink cans."),

            // Special Waste (Black Bin) — 5 items
            new TrashSeed("UsedAABattery", "Used AA Battery", TrashCategory.SpecialWaste, "icon_aa_battery", "Hazardous alkaline battery."),
            new TrashSeed("BrokenLightBulb", "Broken Light Bulb", TrashCategory.SpecialWaste, "icon_broken_bulb", "Hazardous glass and filament bulb."),
            new TrashSeed("ExpiredMedicine", "Expired Medicine", TrashCategory.SpecialWaste, "icon_expired_medicine", "Hazardous pharmaceutical waste."),
            new TrashSeed("PaintCan", "Paint Can", TrashCategory.SpecialWaste, "icon_paint_can", "Chemical paint residue container."),
            new TrashSeed("EWasteCharger", "E-Waste Charger", TrashCategory.SpecialWaste, "icon_ewaste_charger", "Broken electronic charger unit.")
        };

        static InteractionSceneBuilder()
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
                    Debug.Log("[InteractionSceneBuilder] Scripts compiled! Save your open scene, then click 'Tools > Sort It Out > Build Interaction Scene & Prefabs'.");
                    return;
                }

                EditorPrefs.SetBool(AutoBuildPrefKey, true);
                BuildAll();
            };
        }

        [MenuItem("Tools/Sort It Out/Build Interaction Scene & Prefabs")]
        public static void BuildAll()
        {
            // 1. Generate pixel-art icons and world/UI sprites
            Dictionary<string, Sprite> sprites = InteractionSpriteFactory.GenerateAllSprites();
            TMP_FontAsset tmpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);

            // 2. Create all 20 TrashItemData ScriptableObjects
            Dictionary<string, TrashItemData> trashItems = CreateAllTrashAssets(sprites);

            // 3. Create all reusable Prefabs
            Directory.CreateDirectory(PrefabRoot);
            GameObject inventoryPrefab = BuildInventoryManagerPrefab();
            GameObject sparklePrefab = BuildSparklePickupPrefab(sprites, trashItems["PlasticBottles"]);
            GameObject chestPrefab = BuildStorageChestPrefab(sprites, new List<TrashItemData>
            {
                trashItems["PlasticBottles"],
                trashItems["Cardboard"],
                trashItems["TinCans"]
            });
            GameObject dogPrefab = BuildLeashedDogPrefab(sprites);
            GameObject hudPrefab = BuildTrashHUDPrefab(sprites, tmpFont);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 4. Create the new Interaction scene (never touching SampleScene)
            BuildInteractionScene(
                sprites,
                tmpFont,
                trashItems,
                inventoryPrefab,
                sparklePrefab,
                chestPrefab,
                dogPrefab,
                hudPrefab);

            Debug.Log("[InteractionSceneBuilder] Successfully generated 20 Trash ScriptableObjects, 5 reusable Prefabs, and Assets/Scenes/Interaction.unity!");
        }

        // ---------------- 1. 20 SCRIPTABLEOBJECTS ----------------

        private static Dictionary<string, TrashItemData> CreateAllTrashAssets(Dictionary<string, Sprite> sprites)
        {
            Dictionary<string, TrashItemData> map = new Dictionary<string, TrashItemData>();

            foreach (TrashSeed seed in AllTrashSeeds)
            {
                string folder = $"{TrashAssetRoot}/{seed.Category}";
                Directory.CreateDirectory(folder);
                string assetPath = $"{folder}/{seed.FileName}.asset";

                TrashItemData asset = AssetDatabase.LoadAssetAtPath<TrashItemData>(assetPath);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<TrashItemData>();
                    AssetDatabase.CreateAsset(asset, assetPath);
                }

                asset.itemName = seed.DisplayName;
                asset.category = seed.Category;
                asset.description = seed.Description;
                if (sprites.TryGetValue(seed.IconKey, out Sprite iconSprite))
                {
                    asset.icon = iconSprite;
                }

                EditorUtility.SetDirty(asset);
                map[seed.FileName] = asset;
            }

            AssetDatabase.SaveAssets();
            return map;
        }

        // ---------------- 2. REUSABLE PREFABS ----------------

        private static GameObject BuildInventoryManagerPrefab()
        {
            GameObject root = new GameObject("TrashInventoryManager");
            root.AddComponent<TrashInventoryManager>();

            string path = $"{PrefabRoot}/TrashInventoryManager.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildSparklePickupPrefab(Dictionary<string, Sprite> sprites, TrashItemData defaultItem)
        {
            GameObject root = new GameObject("SparkleTrashPickup");
            SparkleTrashPickup pickup = root.AddComponent<SparkleTrashPickup>();

            // Soft golden ground glow
            GameObject glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(root.transform, false);
            SpriteRenderer glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = sprites["sparkle_glow"];
            glowSr.color = new Color(1f, 0.94f, 0.52f, 0.4f);
            glowSr.sortingLayerName = "Default";
            glowSr.sortingOrder = 4;

            // Main Robbery Bob glint star
            GameObject glintGo = new GameObject("SparkleGlint");
            glintGo.transform.SetParent(root.transform, false);
            SpriteRenderer glintSr = glintGo.AddComponent<SpriteRenderer>();
            glintSr.sprite = sprites["sparkle_glint"];
            glintSr.sortingLayerName = "Default";
            glintSr.sortingOrder = 6;

            // Floating [E] prompt
            GameObject promptGo = new GameObject("PromptE");
            promptGo.transform.SetParent(root.transform, false);
            promptGo.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            promptGo.transform.localScale = Vector3.one * 0.85f;
            SpriteRenderer promptSr = promptGo.AddComponent<SpriteRenderer>();
            promptSr.sprite = sprites["prompt_e"];
            promptSr.sortingLayerName = "Default";
            promptSr.sortingOrder = 20;
            promptGo.SetActive(false);

            SerializedObject so = new SerializedObject(pickup);
            so.FindProperty("trashItem").objectReferenceValue = defaultItem;
            so.FindProperty("interactKey").intValue = (int)KeyCode.E;
            so.FindProperty("interactRadius").floatValue = 1.85f;
            so.FindProperty("destroyOnCollect").boolValue = true;
            so.FindProperty("sparkleRenderer").objectReferenceValue = glintSr;
            so.FindProperty("glowRenderer").objectReferenceValue = glowSr;
            so.FindProperty("promptObject").objectReferenceValue = promptGo;
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{PrefabRoot}/SparkleTrashPickup.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildStorageChestPrefab(Dictionary<string, Sprite> sprites, List<TrashItemData> defaultItems)
        {
            GameObject root = new GameObject("StorageChest");
            StorageChestInteractable chest = root.AddComponent<StorageChestInteractable>();

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.55f, 1.15f);
            col.offset = new Vector2(0f, -0.15f);

            GameObject visualGo = new GameObject("ChestVisual");
            visualGo.transform.SetParent(root.transform, false);
            SpriteRenderer chestSr = visualGo.AddComponent<SpriteRenderer>();
            chestSr.sprite = sprites["chest_closed"];
            chestSr.sortingLayerName = "Default";
            chestSr.sortingOrder = 5;

            GameObject promptGo = new GameObject("PromptE");
            promptGo.transform.SetParent(root.transform, false);
            promptGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            promptGo.transform.localScale = Vector3.one * 0.9f;
            SpriteRenderer promptSr = promptGo.AddComponent<SpriteRenderer>();
            promptSr.sprite = sprites["prompt_e"];
            promptSr.sortingLayerName = "Default";
            promptSr.sortingOrder = 20;
            promptGo.SetActive(false);

            SerializedObject so = new SerializedObject(chest);
            so.FindProperty("storageTitle").stringValue = "Storage Chest";
            so.FindProperty("interactRadius").floatValue = 2.15f;
            so.FindProperty("chestRenderer").objectReferenceValue = chestSr;
            so.FindProperty("closedSprite").objectReferenceValue = sprites["chest_closed"];
            so.FindProperty("openSprite").objectReferenceValue = sprites["chest_open"];
            so.FindProperty("promptObject").objectReferenceValue = promptGo;

            SerializedProperty listProp = so.FindProperty("storedTrash");
            listProp.arraySize = defaultItems.Count;
            for (int i = 0; i < defaultItems.Count; i++)
            {
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = defaultItems[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{PrefabRoot}/StorageChest.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildLeashedDogPrefab(Dictionary<string, Sprite> sprites)
        {
            GameObject root = new GameObject("LeashedDog");
            LeashedDogObstacle dogComp = root.AddComponent<LeashedDogObstacle>();

            // Anchor Post
            GameObject postGo = new GameObject("AnchorPost");
            postGo.transform.SetParent(root.transform, false);
            SpriteRenderer postSr = postGo.AddComponent<SpriteRenderer>();
            postSr.sprite = sprites["leash_post"];
            postSr.sortingLayerName = "Default";
            postSr.sortingOrder = 5;
            BoxCollider2D postCol = postGo.AddComponent<BoxCollider2D>();
            postCol.size = new Vector2(0.55f, 0.5f);
            postCol.offset = new Vector2(0f, -0.35f);

            // Ground Danger Radius Indicator
            GameObject ringGo = new GameObject("RadiusIndicator");
            ringGo.transform.SetParent(root.transform, false);
            SpriteRenderer ringSr = ringGo.AddComponent<SpriteRenderer>();
            ringSr.sprite = sprites["radius_ring"];
            ringSr.sortingLayerName = "Default";
            ringSr.sortingOrder = -5;
            float ringDiameter = sprites["radius_ring"].bounds.size.x;
            float defaultRadius = 3.8f;
            float ringScale = (defaultRadius * 2f) / Mathf.Max(0.01f, ringDiameter);
            ringGo.transform.localScale = new Vector3(ringScale, ringScale, 1f);

            // Live Leash LineRenderer
            GameObject lineGo = new GameObject("LeashLine");
            lineGo.transform.SetParent(root.transform, false);
            LineRenderer lr = lineGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 3;
            lr.startWidth = 0.085f;
            lr.endWidth = 0.075f;
            lr.numCapVertices = 3;
            lr.numCornerVertices = 3;
            Shader spriteShader = Shader.Find("Sprites/Default");
            Material leashMat = new Material(spriteShader != null ? spriteShader : Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
            string matPath = $"{PrefabRoot}/LeashLineMaterial.mat";
            Material existingMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (existingMat == null)
            {
                AssetDatabase.CreateAsset(leashMat, matPath);
                existingMat = leashMat;
            }
            else
            {
                Object.DestroyImmediate(leashMat);
            }
            lr.sharedMaterial = existingMat;
            lr.startColor = new Color(0.45f, 0.28f, 0.14f, 1f);
            lr.endColor = new Color(0.38f, 0.22f, 0.10f, 1f);
            lr.sortingLayerName = "Default";
            lr.sortingOrder = 4;

            // Moving Dog Child
            GameObject dogGo = new GameObject("Dog");
            dogGo.transform.SetParent(root.transform, false);
            dogGo.transform.localPosition = new Vector3(1.6f, 0f, 0f);

            GameObject dogVisual = new GameObject("DogVisual");
            dogVisual.transform.SetParent(dogGo.transform, false);
            SpriteRenderer dogSr = dogVisual.AddComponent<SpriteRenderer>();
            dogSr.sprite = sprites["dog_sprite"];
            dogSr.sortingLayerName = "Default";
            dogSr.sortingOrder = 8;

            GameObject alertGo = new GameObject("AlertIndicator");
            alertGo.transform.SetParent(dogGo.transform, false);
            alertGo.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            alertGo.transform.localScale = Vector3.one * 0.85f;
            SpriteRenderer alertSr = alertGo.AddComponent<SpriteRenderer>();
            alertSr.sprite = sprites["alert_bang"];
            alertSr.sortingLayerName = "Default";
            alertSr.sortingOrder = 18;
            alertGo.SetActive(false);

            SerializedObject so = new SerializedObject(dogComp);
            so.FindProperty("anchorPoint").objectReferenceValue = postGo.transform;
            so.FindProperty("dogTransform").objectReferenceValue = dogGo.transform;
            so.FindProperty("dogRenderer").objectReferenceValue = dogSr;
            so.FindProperty("leashLine").objectReferenceValue = lr;
            so.FindProperty("radiusIndicator").objectReferenceValue = ringSr;
            so.FindProperty("alertIndicator").objectReferenceValue = alertGo;
            so.FindProperty("leashRadius").floatValue = defaultRadius;
            so.FindProperty("patrolSpeed").floatValue = 1.6f;
            so.FindProperty("chaseSpeed").floatValue = 4.2f;
            so.FindProperty("biteRange").floatValue = 1.15f;
            so.FindProperty("trashPenalty").intValue = 3;
            so.FindProperty("biteCooldown").floatValue = 2.0f;
            so.FindProperty("showRadiusIndicator").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{PrefabRoot}/LeashedDog.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildTrashHUDPrefab(Dictionary<string, Sprite> sprites, TMP_FontAsset font)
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
            StorageChestUI chestUI = canvasGo.AddComponent<StorageChestUI>();

            Sprite whiteSprite = sprites["ui_white"];
            Sprite mcPanel = sprites["mc_panel_bg"];
            Sprite mcSlot = sprites["mc_slot_bg"];

            // ---- 1. TOP-LEFT TRASH COUNTER CARD ----
            RectTransform counterCard = CreateUIPanel("TrashCounterCard", canvasGo.transform, whiteSprite, new Color(0.11f, 0.13f, 0.17f, 0.92f));
            SetAnchored(counterCard, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -28f), new Vector2(360f, 152f));
            AddOutline(counterCard.gameObject, new Color(0.32f, 0.36f, 0.44f, 0.9f), new Vector2(2f, -2f));

            TextMeshProUGUI captionTxt = CreateTMP("Caption", counterCard, font, "TRASH COLLECTED", 16f, FontStyles.Bold, new Color(0.95f, 0.80f, 0.32f, 1f), TextAlignmentOptions.Left);
            SetAnchored(captionTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(-36f, 24f));

            TextMeshProUGUI countTxt = CreateTMP("CountText", counterCard, font, "0 / 0", 40f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            SetAnchored(countTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(18f, -38f), new Vector2(-36f, 48f));

            // Progress Bar
            RectTransform barBg = CreateUIPanel("ProgressBarBG", counterCard, whiteSprite, new Color(0.22f, 0.25f, 0.30f, 1f));
            SetAnchored(barBg, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(18f, -92f), new Vector2(-36f, 14f));

            RectTransform barFillRect = CreateUIPanel("ProgressFill", barBg, whiteSprite, new Color(0.95f, 0.72f, 0.18f, 1f));
            SetStretch(barFillRect, Vector2.zero, Vector2.zero);
            UnityEngine.UI.Image barFillImg = barFillRect.GetComponent<UnityEngine.UI.Image>();
            barFillImg.type = UnityEngine.UI.Image.Type.Filled;
            barFillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            barFillImg.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            barFillImg.fillAmount = 0f;

            // 4 Waste Category Count Pills (Green / Blue / Red / Black)
            RectTransform pillsRow = CreateEmptyRect("CategoryPills", counterCard);
            SetAnchored(pillsRow, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(-36f, 28f));
            UnityEngine.UI.HorizontalLayoutGroup pillLayout = pillsRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            pillLayout.spacing = 8f;
            pillLayout.childControlWidth = true;
            pillLayout.childControlHeight = true;
            pillLayout.childForceExpandWidth = true;
            pillLayout.childForceExpandHeight = true;

            TextMeshProUGUI nabCount = CreateCategoryPill("GreenBinPill", pillsRow, whiteSprite, font, TrashCategoryUtility.GetBinColor(TrashCategory.Nabubulok), "G");
            TextMeshProUGUI diNabCount = CreateCategoryPill("BlueBinPill", pillsRow, whiteSprite, font, TrashCategoryUtility.GetBinColor(TrashCategory.DiNabubulok), "B");
            TextMeshProUGUI recCount = CreateCategoryPill("RedBinPill", pillsRow, whiteSprite, font, TrashCategoryUtility.GetBinColor(TrashCategory.Recyclable), "R");
            TextMeshProUGUI specCount = CreateCategoryPill("BlackBinPill", pillsRow, whiteSprite, font, TrashCategoryUtility.GetBinColor(TrashCategory.SpecialWaste), "S");

            // ---- 2. TOP-CENTER TOAST FEEDBACK ----
            RectTransform toastRect = CreateUIPanel("ToastContainer", canvasGo.transform, whiteSprite, new Color(0.14f, 0.44f, 0.24f, 0.94f));
            SetAnchored(toastRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(620f, 54f));
            AddOutline(toastRect.gameObject, new Color(1f, 1f, 1f, 0.25f), new Vector2(2f, -2f));
            TextMeshProUGUI toastTxt = CreateTMP("ToastText", toastRect, font, "+ Trash Collected", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(toastTxt.rectTransform, new Vector2(16f, 6f), new Vector2(-16f, -6f));
            toastRect.gameObject.SetActive(false);

            // ---- 3. BOTTOM-CENTER INVENTORY HUD BAR ----
            RectTransform invPanel = CreateUIPanel("InventoryBar", canvasGo.transform, whiteSprite, new Color(0.11f, 0.13f, 0.17f, 0.92f));
            SetAnchored(invPanel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(960f, 134f));
            AddOutline(invPanel.gameObject, new Color(0.32f, 0.36f, 0.44f, 0.9f), new Vector2(2f, -2f));

            TextMeshProUGUI invTitle = CreateTMP("InventoryTitle", invPanel, font, "INVENTORY  (CARRIES OVER TO SORTING MINIGAME)", 15f, FontStyles.Bold, new Color(0.76f, 0.80f, 0.88f, 1f), TextAlignmentOptions.Left);
            SetAnchored(invTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(16f, -8f), new Vector2(-32f, 22f));

            RectTransform invRow = CreateEmptyRect("InventorySlotsRow", invPanel);
            SetAnchored(invRow, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(928f, 92f));
            UnityEngine.UI.HorizontalLayoutGroup invHlg = invRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            invHlg.spacing = 8f;
            invHlg.childAlignment = TextAnchor.MiddleCenter;
            invHlg.childControlWidth = true;
            invHlg.childControlHeight = true;
            invHlg.childForceExpandWidth = true;
            invHlg.childForceExpandHeight = true;

            List<InventorySlotUI> invSlots = new List<InventorySlotUI>();
            for (int i = 0; i < 10; i++)
            {
                invSlots.Add(CreateInventorySlot($"InvSlot_{i:00}", invRow, whiteSprite, font));
            }

            TextMeshProUGUI emptyHint = CreateTMP("EmptyHintText", invPanel, font, "Inventory empty — press [E] near sparkles or storage chests to collect trash!", 18f, FontStyles.Italic, new Color(0.70f, 0.74f, 0.80f, 0.9f), TextAlignmentOptions.Center);
            SetAnchored(emptyHint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(-32f, 28f));

            // ---- 4. MINECRAFT CHEST STORAGE MODAL UI (3x9 = 27 SLOTS) ----
            RectTransform modalRoot = CreateUIPanel("StorageChestModal", canvasGo.transform, whiteSprite, new Color(0f, 0f, 0f, 0.58f));
            SetStretch(modalRoot, Vector2.zero, Vector2.zero);
            modalRoot.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            RectTransform chestWin = CreateUIPanel("MinecraftChestWindow", modalRoot, mcPanel, Color.white);
            chestWin.GetComponent<UnityEngine.UI.Image>().type = UnityEngine.UI.Image.Type.Sliced;
            chestWin.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            SetAnchored(chestWin, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(736f, 404f));

            TextMeshProUGUI chestTitle = CreateTMP("ChestTitle", chestWin, font, "Storage Chest", 28f, FontStyles.Bold, new Color(0.24f, 0.24f, 0.24f, 1f), TextAlignmentOptions.Left);
            SetAnchored(chestTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(28f, -18f), new Vector2(-100f, 38f));

            // Close [X] Button
            RectTransform closeRect = CreateUIPanel("CloseButton", chestWin, mcSlot, new Color(0.86f, 0.34f, 0.34f, 1f));
            UnityEngine.UI.Image closeImg = closeRect.GetComponent<UnityEngine.UI.Image>();
            closeImg.type = UnityEngine.UI.Image.Type.Sliced;
            closeImg.raycastTarget = true;
            SetAnchored(closeRect, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -16f), new Vector2(40f, 40f));
            UnityEngine.UI.Button closeBtn = closeRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            closeBtn.targetGraphic = closeImg;
            TextMeshProUGUI closeTxt = CreateTMP("X", closeRect, font, "X", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(closeTxt.rectTransform, Vector2.zero, Vector2.zero);

            // 3x9 Minecraft Slot Grid
            RectTransform gridRect = CreateEmptyRect("ChestGrid", chestWin);
            SetAnchored(gridRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(680f, 224f));
            UnityEngine.UI.GridLayoutGroup grid = gridRect.gameObject.AddComponent<UnityEngine.UI.GridLayoutGroup>();
            grid.cellSize = new Vector2(68f, 68f);
            grid.spacing = new Vector2(6f, 6f);
            grid.padding = new RectOffset(8, 8, 4, 4);
            grid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 9;
            grid.childAlignment = TextAnchor.UpperCenter;

            List<StorageChestSlotUI> chestSlots = new List<StorageChestSlotUI>();
            for (int i = 0; i < 27; i++)
            {
                chestSlots.Add(CreateMinecraftChestSlot($"ChestSlot_{i:00}", gridRect, mcSlot, whiteSprite));
            }

            // Item Detail Strip (shows hovered Trash name + Bin category)
            RectTransform detailBg = CreateUIPanel("ItemDetailStrip", chestWin, whiteSprite, new Color(0.18f, 0.19f, 0.22f, 0.94f));
            SetAnchored(detailBg, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(-56f, 42f));
            TextMeshProUGUI detailTxt = CreateTMP("ItemDetailText", detailBg, font, "Hover an item to inspect • Click to take", 20f, FontStyles.Normal, Color.white, TextAlignmentOptions.Center);
            SetStretch(detailTxt.rectTransform, new Vector2(12f, 4f), new Vector2(-12f, -4f));

            TextMeshProUGUI footerHint = CreateTMP("FooterHint", chestWin, font, "Click an item to take it  •  [E / Esc] Close", 17f, FontStyles.Bold, new Color(0.28f, 0.28f, 0.28f, 1f), TextAlignmentOptions.Center);
            SetAnchored(footerHint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(-56f, 26f));

            modalRoot.gameObject.SetActive(false);

            // Wire TrashHUDController serialized fields
            SerializedObject hudSo = new SerializedObject(hudCtrl);
            hudSo.FindProperty("trashCountText").objectReferenceValue = countTxt;
            hudSo.FindProperty("progressFillImage").objectReferenceValue = barFillImg;
            hudSo.FindProperty("nabubulokCountText").objectReferenceValue = nabCount;
            hudSo.FindProperty("diNabubulokCountText").objectReferenceValue = diNabCount;
            hudSo.FindProperty("recyclableCountText").objectReferenceValue = recCount;
            hudSo.FindProperty("specialWasteCountText").objectReferenceValue = specCount;
            hudSo.FindProperty("emptyInventoryHintText").objectReferenceValue = emptyHint;
            hudSo.FindProperty("toastContainer").objectReferenceValue = toastRect.gameObject;
            hudSo.FindProperty("toastBackground").objectReferenceValue = toastRect.GetComponent<UnityEngine.UI.Image>();
            hudSo.FindProperty("toastText").objectReferenceValue = toastTxt;
            SerializedProperty invListProp = hudSo.FindProperty("inventorySlots");
            invListProp.arraySize = invSlots.Count;
            for (int i = 0; i < invSlots.Count; i++)
            {
                invListProp.GetArrayElementAtIndex(i).objectReferenceValue = invSlots[i];
            }
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire StorageChestUI serialized fields
            SerializedObject chestSo = new SerializedObject(chestUI);
            chestSo.FindProperty("modalRoot").objectReferenceValue = modalRoot.gameObject;
            chestSo.FindProperty("titleText").objectReferenceValue = chestTitle;
            chestSo.FindProperty("itemDetailText").objectReferenceValue = detailTxt;
            chestSo.FindProperty("footerHintText").objectReferenceValue = footerHint;
            chestSo.FindProperty("closeButton").objectReferenceValue = closeBtn;
            SerializedProperty chestListProp = chestSo.FindProperty("slots");
            chestListProp.arraySize = chestSlots.Count;
            for (int i = 0; i < chestSlots.Count; i++)
            {
                chestListProp.GetArrayElementAtIndex(i).objectReferenceValue = chestSlots[i];
            }
            chestSo.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{PrefabRoot}/TrashHUD.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(canvasGo, path);
            Object.DestroyImmediate(canvasGo);
            return prefab;
        }

        // ---------------- 3. INTERACTION TEST SCENE ----------------

        private static void BuildInteractionScene(
            Dictionary<string, Sprite> sprites,
            TMP_FontAsset font,
            Dictionary<string, TrashItemData> trashItems,
            GameObject inventoryPrefab,
            GameObject sparklePrefab,
            GameObject chestPrefab,
            GameObject dogPrefab,
            GameObject hudPrefab)
        {
            // Creates a clean new scene without touching SampleScene.unity
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Global Light 2D (URP 2D)
            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = Color.white;
            globalLight.intensity = 1f;

            // EventSystem using InputSystemUIInputModule (matches SampleScene)
            GameObject eventGo = new GameObject("EventSystem");
            eventGo.AddComponent<EventSystem>();
            eventGo.AddComponent<InputSystemUIInputModule>();

            // Test Arena Floor + Perimeter Walls
            GameObject arenaRoot = new GameObject("TestArena");
            CreateTiledSprite("CourtyardFloor", sprites["test_floor_tile"], Vector2.zero, new Vector2(26f, 16f), -20, arenaRoot.transform);
            CreateWall("Wall_North", sprites["test_wall_tile"], new Vector2(0f, 8.5f), new Vector2(28f, 1.2f), arenaRoot.transform);
            CreateWall("Wall_South", sprites["test_wall_tile"], new Vector2(0f, -8.5f), new Vector2(28f, 1.2f), arenaRoot.transform);
            CreateWall("Wall_West", sprites["test_wall_tile"], new Vector2(-13.5f, 0f), new Vector2(1.2f, 18f), arenaRoot.transform);
            CreateWall("Wall_East", sprites["test_wall_tile"], new Vector2(13.5f, 0f), new Vector2(1.2f, 18f), arenaRoot.transform);

            // Clear World-Space Test Zone Labels
            CreateWorldLabel("SPARKLE PICKUPS\nPress [E] to Collect", new Vector2(-7.2f, 6.2f), font, arenaRoot.transform);
            CreateWorldLabel("STORAGE CHEST\nPress [E] • Click to Take Out", new Vector2(0f, 6.2f), font, arenaRoot.transform);
            CreateWorldLabel("GUARD DOG ON LEASH\nBite = -3 Collected Trash!", new Vector2(7.2f, 6.2f), font, arenaRoot.transform);

            // Persistent Inventory Manager + HUD Prefabs
            PrefabUtility.InstantiatePrefab(inventoryPrefab);
            PrefabUtility.InstantiatePrefab(hudPrefab);

            // Player (existing Midterm Idle.prefab, unmodified scripts!)
            GameObject player = SpawnPlayer(new Vector3(0f, -3.5f, 0f));

            // Main Camera with CameraFollow targeting Player
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.backgroundColor = new Color(0.16f, 0.18f, 0.22f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, -3.5f, -10f);
            CameraFollow follow = camGo.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.smoothSpeed = 6f;
            follow.offset = new Vector3(0f, 0f, -10f);

            // 6 Sparkle Trash Pickups across all 4 categories (placed for immediate testing)
            GameObject pickupsGroup = new GameObject("SparklePickups");
            PlaceSparkle(sparklePrefab, trashItems["PlasticBottles"], new Vector2(-9.5f, 2.5f), pickupsGroup.transform);
            PlaceSparkle(sparklePrefab, trashItems["TinCans"], new Vector2(-6.5f, 2.5f), pickupsGroup.transform);
            PlaceSparkle(sparklePrefab, trashItems["BananaPeel"], new Vector2(-9.5f, -1.0f), pickupsGroup.transform);
            PlaceSparkle(sparklePrefab, trashItems["StyrofoamCup"], new Vector2(-6.5f, -1.0f), pickupsGroup.transform);
            PlaceSparkle(sparklePrefab, trashItems["UsedAABattery"], new Vector2(-8.0f, -4.2f), pickupsGroup.transform);
            // Risk/reward pickup just inside the dog's outer leash radius!
            PlaceSparkle(sparklePrefab, trashItems["GlassJars"], new Vector2(4.4f, 0.2f), pickupsGroup.transform);

            // Storage Chest populated with 6 Trash ScriptableObjects (Total Level Trash = 6 + 6 = 12)
            GameObject chestObj = (GameObject)PrefabUtility.InstantiatePrefab(chestPrefab);
            chestObj.transform.position = new Vector3(0f, 3.6f, 0f);
            StorageChestInteractable chestComp = chestObj.GetComponent<StorageChestInteractable>();
            SerializedObject chestSo = new SerializedObject(chestComp);
            chestSo.FindProperty("storageTitle").stringValue = "Trash Storage Chest";
            SerializedProperty storedProp = chestSo.FindProperty("storedTrash");
            TrashItemData[] chestItems =
            {
                trashItems["PlasticBottles"],
                trashItems["GlassJars"],
                trashItems["Cardboard"],
                trashItems["Magazines"],
                trashItems["FishBones"],
                trashItems["BrokenLightBulb"]
            };
            storedProp.arraySize = chestItems.Length;
            for (int i = 0; i < chestItems.Length; i++)
            {
                storedProp.GetArrayElementAtIndex(i).objectReferenceValue = chestItems[i];
            }
            chestSo.ApplyModifiedPropertiesWithoutUndo();

            // Leashed Dog Obstacle on the right side of the test arena
            GameObject dogObj = (GameObject)PrefabUtility.InstantiatePrefab(dogPrefab);
            dogObj.transform.position = new Vector3(7.4f, -0.5f, 0f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, InteractionScenePath);
            AssetDatabase.SaveAssets();

            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.LookAt(Vector3.zero, Quaternion.identity, 16f);
            }
        }

        private static GameObject SpawnPlayer(Vector3 pos)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            GameObject player;
            if (prefab != null)
            {
                player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                player.name = "Player";
            }
            else
            {
                player = new GameObject("Player");
                player.AddComponent<Rigidbody2D>();
                player.AddComponent<BoxCollider2D>();
                player.AddComponent<PlayerMovement>();
            }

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

        private static void PlaceSparkle(GameObject sparklePrefab, TrashItemData item, Vector2 pos, Transform parent)
        {
            GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(sparklePrefab);
            obj.name = $"Sparkle_{item.itemName.Replace(" ", "")}";
            obj.transform.SetParent(parent, false);
            obj.transform.position = new Vector3(pos.x, pos.y, 0f);

            SparkleTrashPickup pickup = obj.GetComponent<SparkleTrashPickup>();
            SerializedObject so = new SerializedObject(pickup);
            so.FindProperty("trashItem").objectReferenceValue = item;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------- UI & SCENE HELPER BUILDERS ----------------

        private static TextMeshProUGUI CreateCategoryPill(string name, Transform parent, Sprite bgSprite, TMP_FontAsset font, Color binColor, string shortTag)
        {
            RectTransform pill = CreateUIPanel(name, parent, bgSprite, binColor);
            AddOutline(pill.gameObject, new Color(1f, 1f, 1f, 0.25f), new Vector2(1f, -1f));

            TextMeshProUGUI label = CreateTMP("Label", pill, font, shortTag, 14f, FontStyles.Bold, new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.Left);
            label.rectTransform.anchorMin = new Vector2(0f, 0f);
            label.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            label.rectTransform.offsetMin = new Vector2(8f, 0f);
            label.rectTransform.offsetMax = Vector2.zero;

            TextMeshProUGUI value = CreateTMP("Value", pill, font, "0", 16f, FontStyles.Bold, Color.white, TextAlignmentOptions.Right);
            value.rectTransform.anchorMin = new Vector2(0.45f, 0f);
            value.rectTransform.anchorMax = new Vector2(1f, 1f);
            value.rectTransform.offsetMin = Vector2.zero;
            value.rectTransform.offsetMax = new Vector2(-8f, 0f);
            return value;
        }

        private static InventorySlotUI CreateInventorySlot(string name, Transform parent, Sprite whiteSprite, TMP_FontAsset font)
        {
            RectTransform slotRect = CreateUIPanel(name, parent, whiteSprite, new Color(0.14f, 0.16f, 0.20f, 0.72f));
            AddOutline(slotRect.gameObject, new Color(0.28f, 0.32f, 0.38f, 0.9f), new Vector2(1.5f, -1.5f));
            InventorySlotUI slotComp = slotRect.gameObject.AddComponent<InventorySlotUI>();

            RectTransform accentRect = CreateUIPanel("CategoryAccent", slotRect, whiteSprite, Color.white);
            SetAnchored(accentRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 5f));
            UnityEngine.UI.Image accentImg = accentRect.GetComponent<UnityEngine.UI.Image>();
            accentImg.enabled = false;

            RectTransform iconRect = CreateUIPanel("Icon", slotRect, null, Color.white);
            SetAnchored(iconRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(46f, 46f));
            UnityEngine.UI.Image iconImg = iconRect.GetComponent<UnityEngine.UI.Image>();
            iconImg.enabled = false;
            iconImg.preserveAspect = true;

            TextMeshProUGUI countTxt = CreateTMP("Count", slotRect, font, "", 16f, FontStyles.Bold, new Color(1f, 0.94f, 0.55f, 1f), TextAlignmentOptions.TopRight);
            countTxt.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            countTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            countTxt.rectTransform.offsetMin = Vector2.zero;
            countTxt.rectTransform.offsetMax = new Vector2(-5f, -6f);

            TextMeshProUGUI nameTxt = CreateTMP("ItemName", slotRect, font, "", 12f, FontStyles.Normal, new Color(0.92f, 0.94f, 0.98f, 1f), TextAlignmentOptions.Bottom);
            nameTxt.textWrappingMode = TextWrappingModes.NoWrap;
            nameTxt.overflowMode = TextOverflowModes.Ellipsis;
            SetAnchored(nameTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(-8f, 18f));

            SerializedObject so = new SerializedObject(slotComp);
            so.FindProperty("backgroundImage").objectReferenceValue = slotRect.GetComponent<UnityEngine.UI.Image>();
            so.FindProperty("iconImage").objectReferenceValue = iconImg;
            so.FindProperty("categoryAccentImage").objectReferenceValue = accentImg;
            so.FindProperty("countText").objectReferenceValue = countTxt;
            so.FindProperty("nameText").objectReferenceValue = nameTxt;
            so.ApplyModifiedPropertiesWithoutUndo();

            return slotComp;
        }

        private static StorageChestSlotUI CreateMinecraftChestSlot(string name, Transform parent, Sprite mcSlotSprite, Sprite whiteSprite)
        {
            RectTransform slotRect = CreateUIPanel(name, parent, mcSlotSprite, Color.white);
            UnityEngine.UI.Image slotImg = slotRect.GetComponent<UnityEngine.UI.Image>();
            slotImg.type = UnityEngine.UI.Image.Type.Sliced;
            slotImg.raycastTarget = true;

            UnityEngine.UI.Button btn = slotRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = slotImg;
            UnityEngine.UI.ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.95f, 0.98f, 1f, 1f);
            cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            cb.disabledColor = Color.white;
            btn.colors = cb;

            StorageChestSlotUI slotComp = slotRect.gameObject.AddComponent<StorageChestSlotUI>();

            RectTransform iconRect = CreateUIPanel("Icon", slotRect, null, Color.white);
            SetStretch(iconRect, new Vector2(8f, 10f), new Vector2(-8f, -8f));
            UnityEngine.UI.Image iconImg = iconRect.GetComponent<UnityEngine.UI.Image>();
            iconImg.enabled = false;
            iconImg.preserveAspect = true;

            RectTransform catRect = CreateUIPanel("CategoryBar", slotRect, whiteSprite, Color.white);
            SetAnchored(catRect, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 3f), new Vector2(-8f, 5f));
            UnityEngine.UI.Image catImg = catRect.GetComponent<UnityEngine.UI.Image>();
            catImg.enabled = false;

            RectTransform hoverRect = CreateUIPanel("HoverHighlight", slotRect, whiteSprite, new Color(1f, 1f, 1f, 0.32f));
            SetStretch(hoverRect, new Vector2(3f, 3f), new Vector2(-3f, -3f));
            UnityEngine.UI.Image hoverImg = hoverRect.GetComponent<UnityEngine.UI.Image>();
            hoverImg.enabled = false;

            SerializedObject so = new SerializedObject(slotComp);
            so.FindProperty("slotButton").objectReferenceValue = btn;
            so.FindProperty("iconImage").objectReferenceValue = iconImg;
            so.FindProperty("categoryBarImage").objectReferenceValue = catImg;
            so.FindProperty("hoverHighlightImage").objectReferenceValue = hoverImg;
            so.ApplyModifiedPropertiesWithoutUndo();

            return slotComp;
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

        private static GameObject CreateTiledSprite(string name, Sprite sprite, Vector2 pos, Vector2 size, int order, Transform parent)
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
            GameObject wall = CreateTiledSprite(name, sprite, pos, size, 2, parent);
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
            tmp.fontSize = 4.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.18f, 0.16f, 0.14f, 0.92f);
            tmp.rectTransform.sizeDelta = new Vector2(8f, 2f);
            tmp.sortingLayerID = 0;
            tmp.sortingOrder = 15;
        }
    }
}
