using System;
using System.Collections.Generic;
using System.IO;
using SortItOut.Experimental;
using SortItOut.Interaction;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// Master V3 Builder:
    /// 1. Resizes Player BoxCollider2D on Idle / Idle Variant prefabs & all levels into a clean bottom-feet rectangle.
    /// 2. Shrinks SparkleTrashPickup ground glints & trash icons outside storage to a neat compact scale.
    /// 3. Ensures CameraFollow follows the character across EVERY level (including Level 1 without touching Level 1's map!).
    /// 4. Rebuilds Tutorial.unity as a 1-Room Open Box (zero interior walls): pick up trash -> Black Bin -> Dog bite tutorial -> Segregation Phase.
    /// 5. Rebuilds Level 2: MJ's House with an original custom 2-Floor layout + working StaircasePortal (1F <-> 2F) + strictly 1 Trash Bin per floor (30 trash).
    /// 6. Rebuilds Level 3: Benggg's House matching the user's exact blueprint (Parents Room, Sky-Blue Brother Room w/ Gaming PC, Pink Girly Sister Room, Toilet, Hallway w/ Dog in middle, Bottom Kitchen + Half-Wall + Living Room — 35 trash).
    /// 7. Builds Assets/Levels/TEST AREA.unity with 5 rooms in a box and the experimental RoomLightingFocusController (ONLY in TEST AREA!).
    /// </summary>
    [InitializeOnLoad]
    public static class CustomLayoutsAndExperimentalBuilder
    {
        private const string AutoBuildPrefKey = "SortItOut_CompleteGameflowAlignment_v6";

        private struct RoomZoneDef
        {
            public string Name;
            public Rect MainBounds;
            public Rect[] ExtraBounds;

            public RoomZoneDef(string name, Rect mainBounds, params Rect[] extraBounds)
            {
                Name = name;
                MainBounds = mainBounds;
                ExtraBounds = extraBounds;
            }
        }

        private const string CustomPropsFolder = "Assets/Map/CustomPropsV3";
        private const string CustomTilesFolder = "Assets/Map/CustomPropsV3/Tiles";

        private const string IdlePrefabPath = "Assets/PREFABS/Idle.prefab";
        private const string IdleVariantPrefabPath = "Assets/PREFABS/Idle Variant.prefab";
        private const string IdleVariant1PrefabPath = "Assets/PREFABS/Idle Variant 1.prefab";
        private const string SparklePrefabPath = "Assets/PREFABS/Interaction/SparkleTrashPickup.prefab";
        private const string PromptESpritePath = "Assets/Interaction/Sprites/prompt_e.png";
        private const string WhiteSpritePath = "Assets/Interaction/Sprites/ui_white.png";
        private const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string SfxStairsPath = "Assets/Resources/Audio/sfx_stairs_step.wav";

        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string ShopScenePath = "Assets/Scenes/PowerupsShop.unity";
        private const string LevelSelectScenePath = "Assets/Scenes/LevelSelect.unity";
        private const string TutorialScenePath = "Assets/Levels/Tutorial.unity";
        private const string Level1ScenePath = "Assets/Levels/Level 1 - Paul's House.unity";
        private const string Level2ScenePath = "Assets/Levels/Level 2 - MJ's House.unity";
        private const string Level3ScenePath = "Assets/Levels/Level 3 - Benggg's House.unity";
        private const string Level4ScenePath = "Assets/Levels/Level 4 - Adrianne's House.unity";
        private const string TestAreaScenePath = "Assets/Levels/TEST AREA.unity";
        private const string SortingScenePath = "Assets/Scenes/SortingMinigame.unity";
        private const string InteractionScenePath = "Assets/Scenes/Interaction.unity";
        private const string BlackScenePath = "Assets/Scenes/Black.unity";

        // Bottom-of-character feet rectangle in Idle local space (character body spans y=0..0.34)
        private static readonly Vector2 FeetColliderSize = new Vector2(0.17f, 0.085f);
        private static readonly Vector2 FeetColliderOffset = new Vector2(0f, 0.055f);

        static CustomLayoutsAndExperimentalBuilder()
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
                    Debug.Log("[CustomLayoutsAndExperimentalBuilder] Scripts compiled! Save active scene and run Tools > Sort It Out > Build V6 (Complete Gameflow Alignment: Scenes, UI & Levels).");
                    return;
                }

                EditorPrefs.SetBool(AutoBuildPrefKey, true);
                BuildAll();
            };
        }

        [MenuItem("Tools/Sort It Out/Build V6 (Complete Gameflow Alignment: Scenes, UI & Levels)")]
        public static void BuildAll()
        {
            // Prevent older superseded auto-builders from firing
            EditorPrefs.SetBool("SortItOut_UniqueLayoutsLevels2To4_v2", true);
            EditorPrefs.SetBool("SortItOut_UnifiedHudAndLevel2_v1", true);
            EditorPrefs.SetBool("SortItOut_TrashBinAndFixes_v3", true);
            EditorPrefs.SetBool("SortItOut_HouseToHouseLevelsBuilt_v1", true);
            EditorPrefs.SetBool("SortItOut_PaulConceptAudioDogTutorial_v1", true);
            EditorPrefs.SetBool("SortItOut_PaulConceptBlackBinBark_v2", true);
            EditorPrefs.SetBool("SortItOut_CustomL2L3TutTestArea_v3", true);
            EditorPrefs.SetBool("SortItOut_ResultsShopDarkGlintsLockCam_v4", true);
            EditorPrefs.SetBool("SortItOut_FixedFloorsWallsAndRoomLightingL1ToL4_v5", true);
            EditorPrefs.SetBool(AutoBuildPrefKey, true);

            // 1. Ensure 40 TrashItemData + Provided Props + Custom V3 Sprites & Tile .assets exist on disk
            //    (NOTE: Each scene builder reloads props & tiles FRESH AFTER NewScene so Unity's Resources.UnloadUnusedAssets() can NEVER null out custom floor/wall tiles!)
            TrashCatalogExpansionBuilder.Ensure40TrashItems();
            ProvidedTilesetHouseLibrary.EnsureProvidedPropSprites();
            EnsureCustomSpritesAndTilesOnDisk();

            // 2. Rebuild SortingMinigame Results UI (Upgradables Shop | Map | Next Level vs Replay | Back to Main Menu)
            //    and align Main Menu / Upgradables Shop labels & navigation
            SortingMinigameBuilder.RebuildSortingMinigameSceneOnly();
            RenameShopToUpgradablesShop();

            // 3. Update Plastic Black Auto-Lid Bin, Barking Guard Dog, Shared Audio (including SortingMinigame!), Smaller Glints, & Feet Colliders
            TraditionalBinAndDogPrefabBuilder.RebuildTraditionalTrashBinPrefab();
            TraditionalBinAndDogPrefabBuilder.BuildGuardDogObstaclePrefab();
            TraditionalBinAndDogPrefabBuilder.WirePrefabAndSharedSceneAudio();
            ShrinkSparklePickupPrefab();
            ResizePlayerPrefabsToFeetRectangle();

            // 4. Build Tutorial (1-Room Box), Fixed 2-Floor Level 2 (+ 8-Room Lighting), Fixed Blueprint Level 3 (+ 7-Room Lighting), and TEST AREA (+ 5-Room Lighting)
            BuildTutorialOneRoomBox();
            BuildLevel2TwoFloorCustom();
            BuildLevel3BlueprintHouse();
            BuildExperimentalTestArea5Rooms();

            // 5. Apply Room Lighting + Locked CameraFollow + Feet Collider + Canonical Timer Flow to Level 1 (WITHOUT modifying Level 1's map/tiles/furniture!) and Level 4 (+ wall gap seals!)
            UpgradeLevel1WithRoomLightingAndCamera();
            UpgradeLevel4WithWallSealsLightingAndCamera();
            EnsureCameraAndColliderInExistingScene(InteractionScenePath, true);

            // 6. Align Neighborhood Map (5 House Nodes + Upgradables Shop button + Briefing copy) & Enable ALL Build Settings Scenes in exact flow order
            WireAllLevelsInLevelSelect();
            EnsureAllBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (File.Exists(MainMenuScenePath))
            {
                EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            }

            Debug.Log("[CustomLayoutsAndExperimentalBuilder] V6 Complete! Aligned full Gameflow: all Build Settings scenes enabled in exact order (MainMenu -> Upgradables Shop -> Neighborhood Map -> Tutorial -> Levels 1-4 -> SortingMinigame -> TEST AREA), aligned UI navigation & ESC flow, fixed Level 1 duplicate camera & timer next-stage target, and verified all floors, walls & room lighting!");
        }

        private static void RenameShopToUpgradablesShop()
        {
            string[] scenesToRename = { MainMenuScenePath, ShopScenePath };
            foreach (string scenePath in scenesToRename)
            {
                if (!File.Exists(scenePath)) continue;
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                bool modified = false;

                TextMeshProUGUI[] labels = UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < labels.Length; i++)
                {
                    TextMeshProUGUI tmp = labels[i];
                    if (tmp == null || string.IsNullOrEmpty(tmp.text)) continue;

                    if (tmp.text.IndexOf("POWERUPS SHOP", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        bool isAllUpper = tmp.text == tmp.text.ToUpperInvariant();
                        tmp.text = isAllUpper ? "UPGRADABLES SHOP" : "Upgradables Shop";
                        modified = true;
                    }
                    else if (tmp.text.IndexOf("starts fresh at Level 1", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        tmp.text = "Resets saved progress and starts fresh at Tutorial";
                        modified = true;
                    }
                }

                if (scenePath == MainMenuScenePath)
                {
                    MainMenuController mm = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
                    if (mm != null)
                    {
                        SerializedObject mmSo = new SerializedObject(mm);
                        mmSo.FindProperty("levelSelectSceneName").stringValue = LevelProgressionManager.LevelSelectScene;
                        mmSo.FindProperty("shopSceneName").stringValue = LevelProgressionManager.ShopScene;
                        mmSo.ApplyModifiedPropertiesWithoutUndo();
                        modified = true;
                    }
                }
                else if (scenePath == ShopScenePath)
                {
                    PowerupsShopController shop = UnityEngine.Object.FindAnyObjectByType<PowerupsShopController>();
                    if (shop != null)
                    {
                        SerializedObject shSo = new SerializedObject(shop);
                        shSo.FindProperty("mainMenuSceneName").stringValue = LevelProgressionManager.MainMenuScene;
                        shSo.ApplyModifiedPropertiesWithoutUndo();
                        modified = true;
                    }
                }

                if (modified)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene, scenePath);
                }
            }
        }

        // =========================================================================
        // PREFAB UPDATES: BOTTOM-FEET PLAYER COLLIDER & SMALLER GROUND GLINTS
        // =========================================================================

        private static void ResizePlayerPrefabsToFeetRectangle()
        {
            string[] prefabPaths = { IdlePrefabPath, IdleVariantPrefabPath, IdleVariant1PrefabPath };
            foreach (string path in prefabPaths)
            {
                if (!File.Exists(path)) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    BoxCollider2D bc = root.GetComponent<BoxCollider2D>();
                    if (bc == null) bc = root.AddComponent<BoxCollider2D>();
                    bc.size = FeetColliderSize;
                    bc.offset = FeetColliderOffset;
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static void ShrinkSparklePickupPrefab()
        {
            if (!File.Exists(SparklePrefabPath)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(SparklePrefabPath);
            try
            {
                SparkleTrashPickup pickup = root.GetComponent<SparkleTrashPickup>();
                if (pickup != null)
                {
                    SerializedObject so = new SerializedObject(pickup);
                    so.FindProperty("minScale").floatValue = 0.36f;
                    so.FindProperty("maxScale").floatValue = 0.62f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                Transform tv = root.transform.Find("TrashVisual");
                if (tv != null) tv.localScale = new Vector3(0.52f, 0.52f, 1f);

                Transform sg = root.transform.Find("SparkleGlint");
                if (sg != null) sg.localScale = new Vector3(0.48f, 0.48f, 1f);

                Transform gl = root.transform.Find("Glow");
                if (gl != null) gl.localScale = new Vector3(0.54f, 0.54f, 1f);

                Transform pr = root.transform.Find("PromptE");
                if (pr != null)
                {
                    pr.localPosition = new Vector3(0f, 0.85f, 0f);
                    pr.localScale = new Vector3(0.75f, 0.75f, 1f);
                }

                PrefabUtility.SaveAsPrefabAsset(root, SparklePrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void EnsureCameraAndColliderInExistingScene(string scenePath, bool alsoShrinkSparkles)
        {
            if (!File.Exists(scenePath)) return;
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            PlayerMovement player = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>();
            if (player != null)
            {
                BoxCollider2D bc = player.GetComponent<BoxCollider2D>();
                if (bc != null)
                {
                    bc.size = FeetColliderSize;
                    bc.offset = FeetColliderOffset;
                }
            }

            Camera cam = Camera.main;
            if (cam == null) cam = UnityEngine.Object.FindAnyObjectByType<Camera>();
            if (cam != null)
            {
                cam.tag = "MainCamera";
                CameraFollow follow = cam.GetComponent<CameraFollow>();
                if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
                follow.lockToTarget = true;
                if (player != null)
                {
                    follow.target = player.transform;
                }
                follow.smoothSpeed = 6f;
                follow.offset = new Vector3(0f, 0f, -10f);
            }

            if (alsoShrinkSparkles)
            {
                SparkleTrashPickup[] sparkles = UnityEngine.Object.FindObjectsByType<SparkleTrashPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < sparkles.Length; i++)
                {
                    if (sparkles[i] != null && sparkles[i].transform.localScale.x > 1.05f)
                    {
                        sparkles[i].transform.localScale = new Vector3(0.92f, 0.92f, 1f);
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        // =========================================================================
        // CUSTOM V3 SPRITES & TILES IMPORTER (FRESH PER-SCENE LOADING!)
        // =========================================================================

        private static void EnsureCustomSpritesAndTilesOnDisk()
        {
            if (!Directory.Exists(CustomPropsFolder)) return;

            AssetDatabase.Refresh();
            string[] files = Directory.GetFiles(CustomPropsFolder, "*.png", SearchOption.TopDirectoryOnly);

            AssetDatabase.StartAssetEditing();
            try
            {
                for (int i = 0; i < files.Length; i++)
                {
                    string assetPath = files[i].Replace("\\", "/");
                    float ppu = Path.GetFileNameWithoutExtension(assetPath).StartsWith("tile_", StringComparison.Ordinal) ? 32f : 16f;
                    ProvidedTilesetHouseLibrary.ConfigureSpriteImporter(assetPath, ppu);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();

            Directory.CreateDirectory(CustomTilesFolder);
            for (int i = 0; i < files.Length; i++)
            {
                string assetPath = files[i].Replace("\\", "/");
                string key = Path.GetFileNameWithoutExtension(assetPath);
                if (!key.StartsWith("tile_", StringComparison.Ordinal)) continue;

                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sp == null)
                {
                    Debug.LogError($"[CustomLayoutsAndExperimentalBuilder] Failed to load Sprite for custom tile '{assetPath}'.");
                    continue;
                }

                string tilePath = $"{CustomTilesFolder}/{key}.asset";
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.sprite = sp;
                    tile.color = Color.white;
                    tile.colliderType = Tile.ColliderType.None;
                    AssetDatabase.CreateAsset(tile, tilePath);
                }
                else
                {
                    tile.sprite = sp;
                    tile.color = Color.white;
                    tile.colliderType = Tile.ColliderType.None;
                    EditorUtility.SetDirty(tile);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        /// <summary>
        /// Loads all provided + custom prop sprites FRESH after NewScene so Resources.UnloadUnusedAssets() can never null them.
        /// </summary>
        private static Dictionary<string, Sprite> LoadAllPropsFresh()
        {
            Dictionary<string, Sprite> props = ProvidedTilesetHouseLibrary.LoadProvidedPropsFresh();
            if (Directory.Exists(CustomPropsFolder))
            {
                string[] files = Directory.GetFiles(CustomPropsFolder, "*.png", SearchOption.TopDirectoryOnly);
                for (int i = 0; i < files.Length; i++)
                {
                    string assetPath = files[i].Replace("\\", "/");
                    Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                    if (sp != null)
                    {
                        props[Path.GetFileNameWithoutExtension(assetPath)] = sp;
                    }
                }
            }
            return props;
        }

        /// <summary>
        /// Loads all custom floor/wall Tile assets FRESH after NewScene so Unity's scene unload can NEVER leave null Tile references!
        /// </summary>
        private static Dictionary<string, Tile> LoadCustomTilesFresh()
        {
            Dictionary<string, Tile> tiles = new Dictionary<string, Tile>();
            if (!Directory.Exists(CustomTilesFolder)) return tiles;

            string[] tileFiles = Directory.GetFiles(CustomTilesFolder, "*.asset", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < tileFiles.Length; i++)
            {
                string tilePath = tileFiles[i].Replace("\\", "/");
                string key = Path.GetFileNameWithoutExtension(tilePath);
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                if (tile != null)
                {
                    if (tile.sprite == null)
                    {
                        Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{CustomPropsFolder}/{key}.png");
                        if (sp != null)
                        {
                            tile.sprite = sp;
                            tile.color = Color.white;
                            EditorUtility.SetDirty(tile);
                        }
                    }
                    tiles[key] = tile;
                }
            }
            return tiles;
        }

        private static Tile RequireTile(Dictionary<string, Tile> customTiles, string key, Tile fallback)
        {
            if (customTiles != null && customTiles.TryGetValue(key, out Tile t) && t != null)
            {
                return t;
            }
            Debug.LogError($"[CustomLayoutsAndExperimentalBuilder] Custom tile '{key}' failed to load; using fallback tile so no floor/wall hole appears.");
            return fallback;
        }

        private static void VerifyLevelFloorsAndWalls(string label, ProvidedTilesetHouseLibrary.HouseCanvas hc, int minFloorCells, int minWallCells)
        {
            int floorCount = CountTiles(hc.FloorMap);
            int wallCount = CountTiles(hc.WallFaceMap);
            int hozCount = CountTiles(hc.HozWallMap);
            int vertCount = CountTiles(hc.VertWallMap);

            if (floorCount < minFloorCells || wallCount < minWallCells)
            {
                Debug.LogError($"[VerifyLevelFloorsAndWalls] {label} FAILED COVERAGE CHECK! Floor={floorCount} (min {minFloorCells}), Walls={wallCount} (min {minWallCells}), Hoz={hozCount}, Vert={vertCount}");
            }
            else
            {
                Debug.Log($"[VerifyLevelFloorsAndWalls] {label} OK — Floor={floorCount}, Walls={wallCount}, Hoz={hozCount}, Vert={vertCount}");
            }
        }

        private static int CountTiles(Tilemap map)
        {
            if (map == null) return 0;
            map.CompressBounds();
            BoundsInt b = map.cellBounds;
            TileBase[] all = map.GetTilesBlock(b);
            int count = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null) count++;
            }
            return count;
        }

        private static Tile[] SingleQuad(Tile t)
        {
            return new Tile[] { t, t, t, t };
        }

        private static ProvidedTilesetHouseLibrary.WallFacePalette SolidWall(Tile t)
        {
            return new ProvidedTilesetHouseLibrary.WallFacePalette(t, t, t);
        }

        private static List<List<TrashItemData>> SplitItems(List<TrashItemData> pool, int startIdx, int totalStorageTrash, int numStorages)
        {
            List<List<TrashItemData>> buckets = new List<List<TrashItemData>>(numStorages);
            for (int i = 0; i < numStorages; i++) buckets.Add(new List<TrashItemData>());
            for (int i = 0; i < totalStorageTrash; i++)
            {
                if (startIdx + i < pool.Count)
                {
                    buckets[i % numStorages].Add(pool[startIdx + i]);
                }
            }
            return buckets;
        }

        private static void SpawnSparkles(Transform root, string prefix, List<TrashItemData> pool, int startIdx, Vector2[] pts)
        {
            for (int i = 0; i < pts.Length; i++)
            {
                TrashItemData item = pool[(startIdx + i) % pool.Count];
                ProvidedTilesetHouseLibrary.SpawnGroundSparkle(root, $"{prefix}_{i + 1:00}_{item.name}", pts[i], item);
            }
        }

        // =========================================================================
        // 1. TUTORIAL: 1 SINGLE OPEN BOX ROOM (NO INSIDE WALLS!)
        //    Pick up trash -> Put in Black Bin -> Search Furniture -> Dog Bite Tutorial -> Segregation Phase
        // =========================================================================

        private static void BuildTutorialOneRoomBox()
        {
            Directory.CreateDirectory("Assets/Levels");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Dictionary<string, Sprite> props = LoadAllPropsFresh();
            ProvidedTilesetHouseLibrary.HouseCanvas hc = ProvidedTilesetHouseLibrary.CreateHouseCanvas(scene, props);

            // 1 SINGLE OPEN BOX (34x20: X=-17..16, Y=-10..9) — ZERO interior partition walls!
            ProvidedTilesetHouseLibrary.FillBaseHouseFloor(hc, -17, -10, 16, 9, hc.GrayDiamond);
            ProvidedTilesetHouseLibrary.PaintWallBand(hc.WallFaceMap, -17, 16, 7, 9, hc.WallPaulWhite);
            ProvidedTilesetHouseLibrary.FillFloor(hc.FloorMap, -16, -10, -11, -7, hc.CharcoalSlate); // Entry mat

            // Outer box walls + 4-tile Front Exterior Facade
            ProvidedTilesetHouseLibrary.BuildOuterPerimeterAndFrontFacade(
                hc, -17, -10, 16, 9,
                -13.5f,
                new float[] { -5.5f, 3.5f, 11.5f });

            // Exact 8 balanced trash items (4 ground + 4 inside searchable furniture -> Segregation Phase!)
            List<TrashItemData> pool = TrashCatalogExpansionBuilder.BuildBalancedTrashPool(8, 0);
            List<List<TrashItemData>> stor = SplitItems(pool, 0, 4, 3);

            // Clean furniture lined neatly along the open box perimeter (NO inside walls!)
            Transform furn = ProvidedTilesetHouseLibrary.CreateFolder("OpenBoxFurniture", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "painting_city", furn, new Vector2(-12.5f, 8.4f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "wall_clock", furn, new Vector2(-8.2f, 8.2f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "sofa_gray_down", furn, new Vector2(-12.5f, 5.6f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "plant_broadleaf", furn, new Vector2(-15.8f, 6.0f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_cream_dots", furn, new Vector2(-12.5f, 2.2f), 1, false);

            // Center-North Searchable Storage Props (Fridge, Kitchen Counter, Dresser)
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "kitchen_wallcab_brown", furn, new Vector2(0.0f, 8.4f), 4, false);
            GameObject tutCounter = ProvidedTilesetHouseLibrary.PlaceProp(hc, "kitchen_counter_brown", furn, new Vector2(-0.5f, 5.6f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(tutCounter, "Kitchen Cabinets", stor[0], null, props, 2.8f);

            GameObject tutFridge = ProvidedTilesetHouseLibrary.PlaceProp(hc, "fridge_white", furn, new Vector2(6.0f, 5.5f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(tutFridge, "Refrigerator", stor[1], "fridge_white_open", props);

            GameObject tutDresser = ProvidedTilesetHouseLibrary.PlaceProp(hc, "dresser_dark", furn, new Vector2(11.0f, 5.6f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(tutDresser, "Drawer Dresser", stor[2], "dresser_dark_open", props);

            ProvidedTilesetHouseLibrary.PlaceProp(hc, "plant_bushy", furn, new Vector2(15.2f, 6.0f), 5, true);

            // Playable: Ground Sparkles (left first + 1 past the Dog), 1 Plastic Black Auto-Lid Bin, 1 Guard Dog!
            Transform playable = ProvidedTilesetHouseLibrary.CreateFolder("PlayableTrashAndBins", null);
            SceneManager.MoveGameObjectToScene(playable.gameObject, scene);
            Transform sparkRoot = ProvidedTilesetHouseLibrary.CreateFolder("ScatteredGroundTrash", playable);
            Transform binRoot = ProvidedTilesetHouseLibrary.CreateFolder("TrashBins", playable);
            Transform dogRoot = ProvidedTilesetHouseLibrary.CreateFolder("GuardDogs", playable);

            Vector2[] tutSparkles =
            {
                new Vector2(-10.5f, -5.2f),  // Step 1: right ahead of player spawn
                new Vector2(-7.8f, -2.5f),   // Step 1: 2nd ground trash
                new Vector2(-5.5f, -5.5f),   // Step 1: 3rd ground trash (fills 3/3 carry!)
                new Vector2(14.2f, 0.8f)     // Step 3: past the Guard Dog!
            };
            SpawnSparkles(sparkRoot, "TutSparkle", pool, 4, tutSparkles);

            // Plastic Black Auto-Lid Trash Bin right in open center-left
            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "BlackPlasticBin_Tutorial", new Vector2(-2.2f, -2.5f));

            // Guard Dog Tutorial on right side of open box (barks in radius, removes Carried Trash on bite!)
            ProvidedTilesetHouseLibrary.SpawnGuardDog(dogRoot, "GuardDog_Tutorial", new Vector2(9.2f, -3.5f), 3.3f, 3.5f);

            // Player Spawn + CameraFollow + Unified HUD + Timer (auto-transitions to SortingMinigame Segregation Phase!)
            ProvidedTilesetHouseLibrary.SetupGameplayCore(
                scene,
                new Vector2(-13.8f, -6.2f),
                10.5f,
                1,
                "Tutorial",
                "Level 1 - Paul's House",
                60f);
            ProvidedTilesetHouseLibrary.AddTutorialObjectiveHUD(scene);

            VerifyLevelFloorsAndWalls("Tutorial", hc, 680, 230);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, TutorialScenePath);
        }

        // =========================================================================
        // 2. LEVEL 2: MJ'S HOUSE — CUSTOM 2-FLOOR HOUSE WITH WORKING STAIRS
        //    Strictly 1 Trash Bin per floor (2 bins total) • 30 Total Trash (15 per floor)
        //    + 8-Room Lighting & Hidden Dark-Room Glints (4 on 1F + 4 on 2F)
        // =========================================================================

        private static void BuildLevel2TwoFloorCustom()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Dictionary<string, Sprite> props = LoadAllPropsFresh();
            Dictionary<string, Tile> customTiles = LoadCustomTilesFresh();
            ProvidedTilesetHouseLibrary.HouseCanvas hc = ProvidedTilesetHouseLibrary.CreateHouseCanvas(scene, props);

            Tile[] oakFloor = SingleQuad(RequireTile(customTiles, "tile_floor_l2_oak", hc.WarmWood[0]));
            Tile[] walnutFloor = SingleQuad(RequireTile(customTiles, "tile_floor_l2_walnut", hc.DarkWood[0]));
            Tile[] marbleFloor = SingleQuad(RequireTile(customTiles, "tile_floor_l2_marble", hc.OffWhiteBath[0]));
            ProvidedTilesetHouseLibrary.WallFacePalette modernWall = SolidWall(RequireTile(customTiles, "tile_wall_l2_modern", hc.WallPaulWhite.BodyA));
            ProvidedTilesetHouseLibrary.WallFacePalette slateWall = SolidWall(RequireTile(customTiles, "tile_wall_l2_slate", hc.WainscotGray.BodyA));

            // ================= FLOOR 1 (GROUND FLOOR: X = -34..-4, Y = -12..11) =================
            ProvidedTilesetHouseLibrary.FillBaseHouseFloor(hc, -34, -12, -4, 11, oakFloor);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -34, 1, -18, 11, marbleFloor, modernWall, 3);  // F1 NW Modern Kitchen & Dining
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -17, 1, -4, 11, oakFloor, slateWall, 3);       // F1 NE Stairwell Hall
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -34, -12, -16, 0, oakFloor, modernWall, 0);    // F1 SW Living Lounge & Foyer
            ProvidedTilesetHouseLibrary.FillFloor(hc.FloorMap, -31, -12, -26, -9, hc.CharcoalSlate); // Entry doormat
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -15, -12, -4, 0, marbleFloor, hc.WallMint, 0); // F1 SE Ground Bath

            ProvidedTilesetHouseLibrary.BuildOuterPerimeterAndFrontFacade(
                hc, -34, -12, -4, 11,
                -28.5f,
                new float[] { -21.0f, -10.5f },
                slateWall);

            ProvidedTilesetHouseLibrary.AddHorizontalPartition(hc, "L2F1_MidHoz", -34, -4, 1, modernWall, oakFloor,
                new ProvidedTilesetHouseLibrary.DoorGap(-27, -24, false),
                new ProvidedTilesetHouseLibrary.DoorGap(-12, -9, true));
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L2F1_TopDiv", -17, 1, 11, marbleFloor,
                new ProvidedTilesetHouseLibrary.DoorGap(3, 6));
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L2F1_BotDiv", -15, -12, 0, oakFloor,
                new ProvidedTilesetHouseLibrary.DoorGap(-9, -6));

            // ================= FLOOR 2 (SECOND FLOOR: X = 16..46, Y = -12..11) =================
            ProvidedTilesetHouseLibrary.FillBaseHouseFloor(hc, 16, -12, 46, 11, oakFloor);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 16, 1, 31, 11, walnutFloor, modernWall, 3);     // F2 NW Master Bedroom
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 32, 1, 46, 11, oakFloor, slateWall, 3);         // F2 NE Upstairs Landing & Stairs
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 16, -12, 31, 0, oakFloor, modernWall, 0);       // F2 SW Study & Guest Suite
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 32, -12, 46, 0, marbleFloor, hc.WallMint, 0);   // F2 SE Upstairs Full Bath

            // Clean outer walls around Floor 2 (2nd floor has windows only — float.NaN skips front yard door!)
            ProvidedTilesetHouseLibrary.BuildOuterPerimeterAndFrontFacade(
                hc, 16, -12, 46, 11,
                float.NaN,
                new float[] { 22.0f, 31.0f, 40.0f },
                slateWall);

            ProvidedTilesetHouseLibrary.AddHorizontalPartition(hc, "L2F2_MidHoz", 16, 46, 1, modernWall, oakFloor,
                new ProvidedTilesetHouseLibrary.DoorGap(22, 25, false),
                new ProvidedTilesetHouseLibrary.DoorGap(36, 39, true));
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L2F2_TopDiv", 32, 1, 11, oakFloor,
                new ProvidedTilesetHouseLibrary.DoorGap(3, 6));
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L2F2_BotDiv", 32, -12, 0, oakFloor,
                new ProvidedTilesetHouseLibrary.DoorGap(-9, -6));

            // Exact 30 Trash = 21 across 11 Storage Props + 9 Ground Sparkles (split 15 Floor 1 + 15 Floor 2)
            List<TrashItemData> pool = TrashCatalogExpansionBuilder.BuildBalancedTrashPool(30, 1);
            List<List<TrashItemData>> stor = SplitItems(pool, 0, 21, 11);

            // --- FLOOR 1 FURNITURE ---
            Transform f1Props = ProvidedTilesetHouseLibrary.CreateFolder("Floor1_Props", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "kitchen_wallcab_white", f1Props, new Vector2(-26.5f, 10.4f), 4, false);
            GameObject f1Kit = ProvidedTilesetHouseLibrary.PlaceProp(hc, "kitchen_u_white", f1Props, new Vector2(-26.5f, 7.6f), 5, true, new Vector2(9.2f, 2.8f), new Vector2(0f, -0.5f));
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(f1Kit, "1F Kitchen Cabinets", stor[0], null, props, 2.9f);

            GameObject f1Fridge = ProvidedTilesetHouseLibrary.PlaceProp(hc, "fridge_stainless", f1Props, new Vector2(-19.5f, 7.8f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(f1Fridge, "1F Refrigerator", stor[1], "fridge_stainless_open", props);

            ProvidedTilesetHouseLibrary.PlaceProp(hc, "dining_table_wood", f1Props, new Vector2(-31.0f, 3.2f), 5, true);

            GameObject f1HallCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "sideboard_white", f1Props, new Vector2(-13.8f, 8.0f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(f1HallCab, "1F Hallway Sideboard", stor[2], null, props);

            // F1 Living Lounge
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_red_stripe", f1Props, new Vector2(-21.5f, -6.5f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "sofa_gray_up", f1Props, new Vector2(-21.5f, -9.8f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "coffee_table_white", f1Props, new Vector2(-21.5f, -6.5f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "fireplace_stone", f1Props, new Vector2(-32.2f, -3.5f), 5, true);

            GameObject f1Media = ProvidedTilesetHouseLibrary.PlaceProp(hc, "media_cab_white", f1Props, new Vector2(-19.5f, -3.2f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(f1Media, "1F Living Media Cabinet", stor[3], null, props);

            // F1 Ground Bath
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_mat_mint", f1Props, new Vector2(-9.5f, -6.5f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "toilet", f1Props, new Vector2(-5.5f, -9.8f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_sink_light", f1Props, new Vector2(-12.5f, -9.8f), 5, true);

            GameObject f1BathCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_cab_low_white", f1Props, new Vector2(-5.8f, -3.4f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(f1BathCab, "1F Bathroom Cabinet", stor[4], null, props);

            // --- FLOOR 2 FURNITURE ---
            Transform f2Props = ProvidedTilesetHouseLibrary.CreateFolder("Floor2_Props", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bed_gold_double", f2Props, new Vector2(18.8f, 7.6f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "nightstand_dark", f2Props, new Vector2(21.4f, 8.2f), 5, true);

            GameObject f2Ward = ProvidedTilesetHouseLibrary.PlaceProp(hc, "wardrobe_dark", f2Props, new Vector2(29.2f, 7.8f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(f2Ward, "2F Master Wardrobe", stor[5], null, props);

            GameObject f2Dress = ProvidedTilesetHouseLibrary.PlaceProp(hc, "dresser_dark", f2Props, new Vector2(25.2f, 8.0f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(f2Dress, "2F Master Dresser", stor[6], "dresser_dark_open", props);

            ProvidedTilesetHouseLibrary.PlaceProp(hc, "vanity_white", f2Props, new Vector2(18.6f, 2.8f), 5, true);

            GameObject f2LandingCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "credenza_med", f2Props, new Vector2(35.2f, 8.0f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(f2LandingCab, "2F Upstairs Credenza", stor[7], null, props);

            // F2 Study & Guest Suite
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bed_blue_single", f2Props, new Vector2(18.2f, -4.2f), 5, true);
            GameObject f2Book = ProvidedTilesetHouseLibrary.PlaceProp(hc, "bookcase_brown", f2Props, new Vector2(29.2f, -3.4f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(f2Book, "2F Study Bookcase", stor[8], null, props);

            GameObject f2Desk = ProvidedTilesetHouseLibrary.PlaceProp(hc, "drawer_desk_brown", f2Props, new Vector2(19.2f, -10.0f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(f2Desk, "2F Study Desk Drawers", stor[9], null, props);

            // F2 Upstairs Bath
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_mat_blue", f2Props, new Vector2(39.0f, -6.5f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bathtub_water", f2Props, new Vector2(43.2f, -9.8f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "toilet", f2Props, new Vector2(35.0f, -9.8f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_sink_dark", f2Props, new Vector2(43.4f, -3.4f), 5, true);

            GameObject f2BathCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_cab_tall_white", f2Props, new Vector2(34.2f, -3.6f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(f2BathCab, "2F Bath Supply Cabinet", stor[10], null, props);

            // --- WORKING STAIRCASE PORTALS (Floor 1 <-> Floor 2!) ---
            Transform stairsRoot = ProvidedTilesetHouseLibrary.CreateFolder("StaircasePortals", hc.PropsRoot);
            CreateConnectedStairsPair(
                hc, stairsRoot,
                new Vector2(-7.0f, 6.8f), new Vector2(-10.8f, 5.2f), "2nd Floor",
                new Vector2(43.0f, 6.8f), new Vector2(39.2f, 5.2f), "1st Floor");

            // --- GROUND SPARKLES (9), STRICTLY 1 BLACK TRASH BIN PER FLOOR (2 TOTAL), 2 GUARD DOGS ---
            Transform playable = ProvidedTilesetHouseLibrary.CreateFolder("PlayableTrashAndBins", null);
            SceneManager.MoveGameObjectToScene(playable.gameObject, scene);
            Transform sparkRoot = ProvidedTilesetHouseLibrary.CreateFolder("ScatteredGroundTrash", playable);
            Transform binRoot = ProvidedTilesetHouseLibrary.CreateFolder("TrashBins", playable);
            Transform dogRoot = ProvidedTilesetHouseLibrary.CreateFolder("GuardDogs", playable);

            Vector2[] l2Sparkles =
            {
                // Floor 1 (5 ground sparkles)
                new Vector2(-24.0f, 3.6f),
                new Vector2(-13.2f, 3.5f),
                new Vector2(-31.2f, -7.8f),
                new Vector2(-17.8f, -9.8f),
                new Vector2(-9.2f, -6.5f),
                // Floor 2 (4 ground sparkles)
                new Vector2(24.0f, 3.8f),
                new Vector2(35.5f, 3.5f),
                new Vector2(26.0f, -9.2f),
                new Vector2(39.0f, -6.5f)
            };
            SpawnSparkles(sparkRoot, "L2_Sparkle", pool, 21, l2Sparkles);

            // STRICTLY 1 Plastic Black Auto-Lid Trash Bin on Floor 1 AND 1 on Floor 2!
            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L2_Bin_Floor1_Only", new Vector2(-19.8f, 3.0f));
            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L2_Bin_Floor2_Only", new Vector2(34.5f, 3.2f));

            // Guard Dogs (1 per floor with generous clear bypass!)
            ProvidedTilesetHouseLibrary.SpawnGuardDog(dogRoot, "L2_GuardDog_Floor1", new Vector2(-28.0f, -3.5f), 3.1f, 3.8f);
            ProvidedTilesetHouseLibrary.SpawnGuardDog(dogRoot, "L2_GuardDog_Floor2", new Vector2(24.5f, -5.8f), 3.1f, 3.8f);

            ProvidedTilesetHouseLibrary.SetupGameplayCore(
                scene,
                new Vector2(-28.5f, -9.8f),
                11.0f,
                3,
                "Level 2 - MJ's House",
                "Level 3 - Benggg's House",
                60f);

            // Apply Room Lighting & Hidden Dark-Room Glints across all 8 rooms (4 on 1F + 4 on 2F)
            RoomZoneDef[] l2Rooms =
            {
                new RoomZoneDef("1F Kitchen & Dining", new Rect(-34f,   1f, 17f, 11f)),
                new RoomZoneDef("1F Stairwell Hall",   new Rect(-17f,   1f, 14f, 11f)),
                new RoomZoneDef("1F Living Lounge",    new Rect(-34f, -12f, 19f, 13f)),
                new RoomZoneDef("1F Ground Bath",      new Rect(-15f, -12f, 12f, 13f)),
                new RoomZoneDef("2F Master Bedroom",   new Rect( 16f,   1f, 16f, 11f)),
                new RoomZoneDef("2F Upstairs Landing", new Rect( 32f,   1f, 15f, 11f)),
                new RoomZoneDef("2F Study & Guest",    new Rect( 16f, -12f, 16f, 13f)),
                new RoomZoneDef("2F Upstairs Bath",    new Rect( 32f, -12f, 15f, 13f)),
            };
            Rect[] l2Ext =
            {
                new Rect(-85f,  12f, 185f, 48f), // North outside
                new Rect(-85f, -60f, 185f, 48f), // South outside
                new Rect(-85f, -12f,  51f, 24f), // West outside
                new Rect( -3f, -12f,  19f, 24f), // Center void between Floor 1 and Floor 2
                new Rect( 47f, -12f,  53f, 24f), // East outside
            };
            InstallRoomLightingSystem(scene, "RoomLightingSystem", l2Rooms, l2Ext, null);

            VerifyLevelFloorsAndWalls("Level 2 - MJ's House", hc, 1480, 500);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level2ScenePath);
        }

        private static void CreateConnectedStairsPair(
            ProvidedTilesetHouseLibrary.HouseCanvas hc,
            Transform parent,
            Vector2 f1StairPos, Vector2 f1ArrivalPos, string f1DestLabel,
            Vector2 f2StairPos, Vector2 f2ArrivalPos, string f2DestLabel)
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);
            Sprite promptE = AssetDatabase.LoadAssetAtPath<Sprite>(PromptESpritePath);
            AudioClip stairsClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxStairsPath);

            GameObject f1Stairs = ProvidedTilesetHouseLibrary.PlaceProp(hc, "stairs_up_modern", parent, f1StairPos, 4, false, default, default, "Stairs_To_Floor2");
            GameObject f2Stairs = ProvidedTilesetHouseLibrary.PlaceProp(hc, "stairs_down_modern", parent, f2StairPos, 4, false, default, default, "Stairs_To_Floor1");

            GameObject f1Arrival = new GameObject("Landing_Floor1");
            f1Arrival.transform.SetParent(parent, false);
            f1Arrival.transform.position = new Vector3(f1ArrivalPos.x, f1ArrivalPos.y, 0f);

            GameObject f2Arrival = new GameObject("Landing_Floor2");
            f2Arrival.transform.SetParent(parent, false);
            f2Arrival.transform.position = new Vector3(f2ArrivalPos.x, f2ArrivalPos.y, 0f);

            ConfigureStairPortal(f1Stairs, f2Arrival.transform, f1DestLabel, "UP TO 2F", font, promptE, stairsClip);
            ConfigureStairPortal(f2Stairs, f1Arrival.transform, f2DestLabel, "DOWN TO 1F", font, promptE, stairsClip);
        }

        private static void ConfigureStairPortal(
            GameObject stairGo,
            Transform destLanding,
            string destLabel,
            string badgeText,
            TMP_FontAsset font,
            Sprite promptE,
            AudioClip stairsClip)
        {
            if (stairGo == null) return;

            GameObject promptGo = new GameObject("PromptE");
            promptGo.transform.SetParent(stairGo.transform, false);
            promptGo.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            promptGo.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
            SpriteRenderer psr = promptGo.AddComponent<SpriteRenderer>();
            psr.sprite = promptE;
            psr.sortingOrder = 20;
            promptGo.SetActive(false);

            Sprite whiteSp = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
            if (whiteSp != null)
            {
                GameObject pillGo = new GameObject("StairsLabelBg");
                pillGo.transform.SetParent(stairGo.transform, false);
                pillGo.transform.localPosition = new Vector3(0f, -2.25f, 0f);
                pillGo.transform.localScale = new Vector3(3.4f, 0.72f, 1f);
                SpriteRenderer pillSr = pillGo.AddComponent<SpriteRenderer>();
                pillSr.sprite = whiteSp;
                pillSr.color = new Color(0.08f, 0.10f, 0.16f, 0.88f);
                pillSr.sortingOrder = 13;
            }

            GameObject lblGo = new GameObject("StairsLabel");
            lblGo.transform.SetParent(stairGo.transform, false);
            lblGo.transform.localPosition = new Vector3(0f, -2.25f, 0f);
            TextMeshPro tmp = lblGo.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = badgeText;
            tmp.fontSize = 3.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.92f, 0.45f, 1f);
            tmp.sortingOrder = 14;
            lblGo.GetComponent<RectTransform>().sizeDelta = new Vector2(4.2f, 0.9f);

            StaircasePortal portal = stairGo.AddComponent<StaircasePortal>();
            SerializedObject so = new SerializedObject(portal);
            so.FindProperty("destinationLanding").objectReferenceValue = destLanding;
            so.FindProperty("destinationFloorLabel").stringValue = destLabel;
            so.FindProperty("teleportOnStep").boolValue = true;
            so.FindProperty("stepTriggerRadius").floatValue = 1.35f;
            so.FindProperty("interactRadius").floatValue = 2.6f;
            so.FindProperty("arrivalCooldown").floatValue = 0.85f;
            so.FindProperty("promptObject").objectReferenceValue = promptGo;
            if (stairsClip != null) so.FindProperty("stairsSfx").objectReferenceValue = stairsClip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // =========================================================================
        // 3. LEVEL 3: BENGGG'S HOUSE — EXACT USER BLUEPRINT LAYOUT (35 Trash)
        //    Top-Left: Parents Room | Center Spine: Hallway w/ 4 Doors + Dog in Middle
        //    Top-Right: Sky-Blue Brother Room w/ Gaming PC
        //    Mid-Left: Pink Girly Sister Room | Mid-Right: Toilet
        //    Bottom: Kitchen (Left) + Partial Half-Wall + Living Room (Right)
        // =========================================================================

        private static void BuildLevel3BlueprintHouse()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Dictionary<string, Sprite> props = LoadAllPropsFresh();
            Dictionary<string, Tile> customTiles = LoadCustomTilesFresh();
            ProvidedTilesetHouseLibrary.HouseCanvas hc = ProvidedTilesetHouseLibrary.CreateHouseCanvas(scene, props);

            Tile[] skyBlueFloor = SingleQuad(RequireTile(customTiles, "tile_floor_skyblue", hc.GrayDiamond[0]));
            ProvidedTilesetHouseLibrary.WallFacePalette skyBlueWall = SolidWall(RequireTile(customTiles, "tile_wall_skyblue", hc.WallPaulWhite.BodyA));
            Tile[] pinkFloor = SingleQuad(RequireTile(customTiles, "tile_floor_pink_girly", hc.RedCarpet[0]));
            ProvidedTilesetHouseLibrary.WallFacePalette pinkWall = SolidWall(RequireTile(customTiles, "tile_wall_pink_girly", hc.WallPink.BodyA));
            Tile[] oakFloor = SingleQuad(RequireTile(customTiles, "tile_floor_l2_oak", hc.WarmWood[0]));
            Tile[] walnutFloor = SingleQuad(RequireTile(customTiles, "tile_floor_l2_walnut", hc.DarkWood[0]));
            Tile[] marbleFloor = SingleQuad(RequireTile(customTiles, "tile_floor_l2_marble", hc.OffWhiteBath[0]));

            // Full Blueprint Footprint: X = -26..25 (52 wide), Y = -20..19 (40 tall) + 4-tile Front Facade
            ProvidedTilesetHouseLibrary.FillBaseHouseFloor(hc, -26, -20, 25, 19, oakFloor);

            // 1. Top-Left: Parents Room (X = -26..-8, Y = 7..19)
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -26, 7, -8, 19, walnutFloor, hc.WallCream, 3);
            // 2. Mid-Left: Sister Room — PINK GIRLY ROOM (X = -26..-8, Y = -5..6)
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -26, -5, -8, 6, pinkFloor, pinkWall, 3);
            // 3. Center Spine: Hallway (X = -7..7, Y = -5..19 — 15 tiles wide for Dog in middle!)
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -7, -5, 7, 19, hc.StoneBrick, hc.WallPaulWhite, 3);
            // 4. Top-Right: Brother Room — SKY BLUE + GAMING PC (X = 8..25, Y = 7..19)
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 8, 7, 25, 19, skyBlueFloor, skyBlueWall, 3);
            // 5. Mid-Right: Toilet / Bathroom (X = 8..25, Y = -5..6)
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 8, -5, 25, 6, marbleFloor, hc.WallMint, 3);
            // 6. Bottom-Left: Kitchen (X = -26..-9, Y = -20..-6)
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -26, -20, -9, -6, marbleFloor, hc.WallPaulWhite, 0);
            // 7. Bottom-Right: Living Room (X = -8..25, Y = -20..-6)
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -8, -20, 25, -6, oakFloor, hc.WallPaulWhite, 0);
            ProvidedTilesetHouseLibrary.FillFloor(hc.FloorMap, 15, -20, 20, -17, hc.CharcoalSlate); // Front entry mat

            ProvidedTilesetHouseLibrary.BuildOuterPerimeterAndFrontFacade(
                hc, -26, -20, 25, 19,
                17.5f,
                new float[] { -19.5f, -11.5f, 1.5f, 10.5f, 22.5f });

            // Blueprint Walls:
            // Parents <-> Sister horizontal divider (X = -26..-8, wallY = 7, solid wall)
            ProvidedTilesetHouseLibrary.AddHorizontalPartition(hc, "L3_ParentsSisterWall", -26, -8, 7, pinkWall, pinkFloor);
            // Brother <-> Toilet horizontal divider (X = 8..25, wallY = 7, solid wall)
            ProvidedTilesetHouseLibrary.AddHorizontalPartition(hc, "L3_BrotherToiletWall", 8, 25, 7, hc.WallMint, marbleFloor);
            // Bottom boundary of Sister / Hallway / Toilet separating Kitchen & Living Room (wallY = -5):
            //   Wide open hallway mouth at X = -4..4 connecting straight into Kitchen & Living Room!
            ProvidedTilesetHouseLibrary.AddHorizontalPartition(hc, "L3_MainFloorDivider", -26, 25, -5, hc.WallPaulWhite, oakFloor,
                new ProvidedTilesetHouseLibrary.DoorGap(-4, 4, false));

            // Left Hallway Vertical Wall (wallX = -7, Y = -5..19): <-- DOOR to Parents (10..13) & <-- DOOR to Sister (-1..2)
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L3_HallWallLeft", -7, -5, 19, hc.StoneBrick,
                new ProvidedTilesetHouseLibrary.DoorGap(-1, 2),
                new ProvidedTilesetHouseLibrary.DoorGap(10, 13));

            // Right Hallway Vertical Wall (wallX = 8, Y = -5..19): DOOR --> to Brother (10..13) & DOOR --> to Toilet (-1..2)
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L3_HallWallRight", 8, -5, 19, hc.StoneBrick,
                new ProvidedTilesetHouseLibrary.DoorGap(-1, 2),
                new ProvidedTilesetHouseLibrary.DoorGap(10, 13));

            // Exact Blueprint Partial Half-Wall between Bottom-Left Kitchen & Bottom-Right Living Room (wallX = -8, Y = -20..-12 ONLY!)
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L3_KitchenLivingHalfWall", -8, -20, -12, oakFloor);

            // Exact 35 Trash = 24 across 13 Storage Props + 11 Ground Sparkles
            List<TrashItemData> pool = TrashCatalogExpansionBuilder.BuildBalancedTrashPool(35, 2);
            List<List<TrashItemData>> stor = SplitItems(pool, 0, 24, 13);

            // --- 1. PARENTS ROOM (-26..-8, 7..19) ---
            Transform rParents = ProvidedTilesetHouseLibrary.CreateFolder("Room_ParentsRoom", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_oval_cream", rParents, new Vector2(-17.5f, 11.2f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "painting_sunset", rParents, new Vector2(-21.5f, 18.2f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bed_gold_double", rParents, new Vector2(-21.5f, 15.0f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "nightstand_dark", rParents, new Vector2(-24.2f, 15.6f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "nightstand_dark", rParents, new Vector2(-18.8f, 15.6f), 5, true);

            GameObject pWard = ProvidedTilesetHouseLibrary.PlaceProp(hc, "wardrobe_dark", rParents, new Vector2(-10.6f, 15.2f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(pWard, "Parents Double Wardrobe", stor[0], null, props);

            GameObject pDress = ProvidedTilesetHouseLibrary.PlaceProp(hc, "dresser_dark", rParents, new Vector2(-14.6f, 15.4f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(pDress, "Parents 6-Drawer Dresser", stor[1], "dresser_dark_open", props);

            ProvidedTilesetHouseLibrary.PlaceProp(hc, "vanity_dark", rParents, new Vector2(-23.8f, 9.2f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "plant_broadleaf", rParents, new Vector2(-11.0f, 8.8f), 5, true);

            // --- 2. SISTER ROOM — PINK GIRLY ROOM (-26..-8, -5..6) ---
            Transform rSister = ProvidedTilesetHouseLibrary.CreateFolder("Room_SisterPinkGirly", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "pink_plush_rug", rSister, new Vector2(-17.0f, -0.8f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "fairy_lights", rSister, new Vector2(-21.5f, 5.2f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "pink_girly_bed", rSister, new Vector2(-23.2f, 2.2f), 5, true);

            GameObject sVanity = ProvidedTilesetHouseLibrary.PlaceProp(hc, "pink_girly_vanity", rSister, new Vector2(-17.8f, 2.6f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(sVanity, "Sister's Pink Vanity", stor[2], null, props);

            GameObject sWard = ProvidedTilesetHouseLibrary.PlaceProp(hc, "pink_girly_wardrobe", rSister, new Vector2(-11.4f, 2.4f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(sWard, "Sister's Pink Wardrobe", stor[3], null, props);

            GameObject sDress = ProvidedTilesetHouseLibrary.PlaceProp(hc, "dresser_white", rSister, new Vector2(-23.2f, -3.2f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(sDress, "Sister's Drawer Chest", stor[4], "dresser_white_open", props);

            // --- 3. BROTHER ROOM — SKY BLUE + GAMING PC (8..25, 7..19) ---
            Transform rBrother = ProvidedTilesetHouseLibrary.CreateFolder("Room_BrotherSkyBlueGamer", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "skyblue_rug", rBrother, new Vector2(16.5f, 11.4f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "painting_city", rBrother, new Vector2(13.0f, 18.2f), 4, false);

            // Hero Custom RGB Gaming PC Desk + Racing Gaming Chair!
            GameObject bGamingPc = ProvidedTilesetHouseLibrary.PlaceProp(hc, "gaming_pc_setup", rBrother, new Vector2(13.8f, 15.2f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(bGamingPc, "Brother's Gaming PC Desk", stor[5], null, props, 2.8f);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "gaming_chair", rBrother, new Vector2(13.5f, 12.2f), 5, true);

            ProvidedTilesetHouseLibrary.PlaceProp(hc, "skyblue_gamer_bed", rBrother, new Vector2(22.8f, 15.0f), 5, true);

            GameObject bWard = ProvidedTilesetHouseLibrary.PlaceProp(hc, "wardrobe_white", rBrother, new Vector2(22.8f, 9.4f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(bWard, "Brother's Wardrobe", stor[6], null, props);

            GameObject bShelf = ProvidedTilesetHouseLibrary.PlaceProp(hc, "bookcase_white", rBrother, new Vector2(18.6f, 15.4f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(bShelf, "Brother's Game Shelf", stor[7], null, props);

            // --- 4. TOILET / BATHROOM (8..25, -5..6) ---
            Transform rToilet = ProvidedTilesetHouseLibrary.CreateFolder("Room_Toilet", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_mat_blue", rToilet, new Vector2(16.5f, -0.5f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bathtub_water", rToilet, new Vector2(22.2f, 2.8f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "toilet", rToilet, new Vector2(23.2f, -3.0f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_sink_light", rToilet, new Vector2(14.0f, 2.8f), 5, true);

            GameObject tBathCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_cab_low_white", rToilet, new Vector2(14.0f, -3.4f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(tBathCab, "Toilet Vanity Cabinet", stor[8], null, props);

            // --- 5. HALLWAY (-7..7, -5..19) — Dog right in the Middle of the Hallway! ---
            Transform rHall = ProvidedTilesetHouseLibrary.CreateFolder("Room_Hallway", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_runner_cream", rHall, new Vector2(0.0f, 11.5f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "plant_bamboo", rHall, new Vector2(-5.2f, 16.0f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "plant_bamboo", rHall, new Vector2(5.2f, 16.0f), 5, true);

            GameObject hCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "sideboard_white", rHall, new Vector2(0.0f, 15.6f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(hCab, "Hallway Linen Cabinet", stor[9], null, props);

            // --- 6. BOTTOM-LEFT KITCHEN (-26..-9, -20..-6) ---
            Transform rKitchen = ProvidedTilesetHouseLibrary.CreateFolder("Room_Kitchen", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "kitchen_wallcab_white", rKitchen, new Vector2(-19.0f, -7.2f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_round_gray", rKitchen, new Vector2(-18.5f, -14.2f), 1, false);

            GameObject kCounter = ProvidedTilesetHouseLibrary.PlaceProp(hc, "kitchen_u_white", rKitchen, new Vector2(-19.0f, -10.5f), 5, true, new Vector2(9.2f, 2.8f), new Vector2(0f, -0.5f));
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(kCounter, "Kitchen Cabinets", stor[10], null, props, 2.9f);

            GameObject kFridge = ProvidedTilesetHouseLibrary.PlaceProp(hc, "fridge_stainless", rKitchen, new Vector2(-11.2f, -10.5f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(kFridge, "Kitchen Refrigerator", stor[11], "fridge_stainless_open", props);

            ProvidedTilesetHouseLibrary.PlaceProp(hc, "dining_table_light", rKitchen, new Vector2(-21.5f, -18.0f), 5, true);

            // --- 7. BOTTOM-RIGHT LIVING ROOM (-7..25, -20..-6) ---
            Transform rLiving = ProvidedTilesetHouseLibrary.CreateFolder("Room_LivingRoom", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.AddMediaAccentWall(hc, rLiving, "L3_LivingTV", 7, 13, -11);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_red_stripe", rLiving, new Vector2(10.0f, -15.2f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "sofa_gray_up", rLiving, new Vector2(10.0f, -18.2f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "coffee_table_white", rLiving, new Vector2(10.0f, -14.8f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "sofa_gray_right", rLiving, new Vector2(4.2f, -15.2f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "plant_broadleaf", rLiving, new Vector2(23.8f, -10.0f), 5, true);

            GameObject livMedia = ProvidedTilesetHouseLibrary.PlaceProp(hc, "media_cab_brown", rLiving, new Vector2(21.5f, -10.2f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(livMedia, "Living Room Cabinet", stor[12], null, props);

            // --- GROUND SPARKLES (11), PLASTIC BLACK AUTO-LID TRASH BINS (3), GUARD DOG IN MIDDLE OF HALLWAY! ---
            Transform playable = ProvidedTilesetHouseLibrary.CreateFolder("PlayableTrashAndBins", null);
            SceneManager.MoveGameObjectToScene(playable.gameObject, scene);
            Transform sparkRoot = ProvidedTilesetHouseLibrary.CreateFolder("ScatteredGroundTrash", playable);
            Transform binRoot = ProvidedTilesetHouseLibrary.CreateFolder("TrashBins", playable);
            Transform dogRoot = ProvidedTilesetHouseLibrary.CreateFolder("GuardDogs", playable);

            Vector2[] l3Sparkles =
            {
                new Vector2(-17.5f, 11.2f),  // Parents Room
                new Vector2(-16.5f, -2.5f),  // Sister Pink Room
                new Vector2(18.0f, 10.2f),   // Brother Sky Blue Gaming Room
                new Vector2(17.5f, -0.5f),   // Toilet
                new Vector2(0.0f, 8.5f),     // Upper Hallway
                new Vector2(0.0f, 4.2f),     // Mid Hallway
                new Vector2(-15.5f, -17.5f), // Kitchen floor
                new Vector2(-12.0f, -14.8f), // Kitchen near half-wall
                new Vector2(0.5f, -12.5f),   // Living Room west
                new Vector2(15.5f, -13.5f),  // Living Room east
                new Vector2(22.5f, -15.5f)   // Near Living Room entry
            };
            SpawnSparkles(sparkRoot, "L3_Sparkle", pool, 24, l3Sparkles);

            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L3_Bin_Kitchen", new Vector2(-11.2f, -17.8f));
            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L3_Bin_LivingRoom", new Vector2(-2.2f, -17.8f));
            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L3_Bin_UpperHall", new Vector2(0.0f, 12.2f));

            // EXACT BLUEPRINT PLACEMENT: "Dog On This Text — Middle of the Hallway" (lower-center of the 15-tile hallway!)
            ProvidedTilesetHouseLibrary.SpawnGuardDog(dogRoot, "L3_GuardDog_MiddleHallway", new Vector2(0.0f, -1.5f), 3.3f, 3.8f);

            ProvidedTilesetHouseLibrary.SetupGameplayCore(
                scene,
                new Vector2(17.5f, -18.0f),
                11.5f,
                4,
                "Level 3 - Benggg's House",
                "Level 4 - Adrianne's House",
                60f);

            // Apply Room Lighting & Hidden Dark-Room Glints across all 7 Blueprint Rooms
            RoomZoneDef[] l3Rooms =
            {
                new RoomZoneDef("Parents Room",            new Rect(-26f,   7f, 19f, 13f)),
                new RoomZoneDef("Sister's Pink Room",      new Rect(-26f,  -5f, 19f, 12f)),
                new RoomZoneDef("Hallway",                 new Rect( -7f,  -5f, 15f, 25f)),
                new RoomZoneDef("Brother's Sky-Blue Room", new Rect(  8f,   7f, 18f, 13f)),
                new RoomZoneDef("Toilet",                  new Rect(  8f,  -5f, 18f, 12f)),
                new RoomZoneDef("Kitchen",                 new Rect(-26f, -20f, 18f, 15f)),
                new RoomZoneDef("Living Room",             new Rect( -8f, -20f, 34f, 15f)),
            };
            Rect[] l3Ext =
            {
                new Rect(-80f,  20f, 160f, 50f), // North outside
                new Rect(-80f, -70f, 160f, 50f), // South outside
                new Rect(-80f, -20f,  54f, 40f), // West outside
                new Rect( 26f, -20f,  54f, 40f), // East outside
            };
            InstallRoomLightingSystem(scene, "RoomLightingSystem", l3Rooms, l3Ext, null);

            VerifyLevelFloorsAndWalls("Level 3 - Benggg's House", hc, 2080, 580);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level3ScenePath);
        }

        // =========================================================================
        // 4. EXPERIMENTAL SCENE: Assets/Levels/TEST AREA.unity
        //    5 Rooms in a Box + Experimental Room Darkening/Lighting (ONLY HERE!)
        // =========================================================================

        private static void BuildExperimentalTestArea5Rooms()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Dictionary<string, Sprite> props = LoadAllPropsFresh();
            Dictionary<string, Tile> customTiles = LoadCustomTilesFresh();
            ProvidedTilesetHouseLibrary.HouseCanvas hc = ProvidedTilesetHouseLibrary.CreateHouseCanvas(scene, props);

            Tile[] oakFloor = SingleQuad(RequireTile(customTiles, "tile_floor_l2_oak", hc.WarmWood[0]));
            Tile[] marbleFloor = SingleQuad(RequireTile(customTiles, "tile_floor_l2_marble", hc.OffWhiteBath[0]));

            // 5 Rooms neatly partitioned inside 1 rectangular 36x28 Box (X = -18..17, Y = -14..13)
            //   Room 1: Center Hall     X = -6..5   (world -6..6),   Y = -14..13 (world -14..14)
            //   Room 2: NW Bedroom      X = -18..-7 (world -18..-6), Y = 0..13   (world 0..14)
            //   Room 3: NE Kitchen      X = 6..17   (world 6..18),   Y = 0..13   (world 0..14)
            //   Room 4: SW Living Room  X = -18..-7 (world -18..-6), Y = -14..-1 (world -14..0)
            //   Room 5: SE Study & Bath X = 6..17   (world 6..18),   Y = -14..-1 (world -14..0)
            ProvidedTilesetHouseLibrary.FillBaseHouseFloor(hc, -18, -14, 17, 13, hc.GrayDiamond);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -6, -14, 5, 13, hc.StoneBrick, hc.WallPaulWhite, 3);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -18, 0, -7, 13, hc.RedCarpet, hc.WallCream, 3);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 6, 0, 17, 13, marbleFloor, hc.WallPaulWhite, 3);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -18, -14, -7, -1, oakFloor, hc.WallPink, 0);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 6, -14, 17, -1, hc.OffWhiteBath, hc.WallMint, 0);

            ProvidedTilesetHouseLibrary.BuildOuterPerimeterAndFrontFacade(
                hc, -18, -14, 17, 13,
                0.0f,
                new float[] { -12.0f, 12.0f });

            // 5-Room Dividers with wide 4-tile doorways
            ProvidedTilesetHouseLibrary.AddHorizontalPartition(hc, "Test_LeftHoz", -18, -7, 0, hc.WallPaulWhite, oakFloor,
                new ProvidedTilesetHouseLibrary.DoorGap(-14, -11, false));
            ProvidedTilesetHouseLibrary.AddHorizontalPartition(hc, "Test_RightHoz", 6, 17, 0, hc.WallPaulWhite, marbleFloor,
                new ProvidedTilesetHouseLibrary.DoorGap(10, 13, true));
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "Test_VertLeft", -6, -14, 13, hc.StoneBrick,
                new ProvidedTilesetHouseLibrary.DoorGap(-9, -6),
                new ProvidedTilesetHouseLibrary.DoorGap(4, 7));
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "Test_VertRight", 6, -14, 13, hc.StoneBrick,
                new ProvidedTilesetHouseLibrary.DoorGap(-9, -6),
                new ProvidedTilesetHouseLibrary.DoorGap(4, 7));

            // Simple clean test furnishings across the 5 rooms
            Transform tProps = ProvidedTilesetHouseLibrary.CreateFolder("TestAreaFurniture", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bed_red_double", tProps, new Vector2(-15.2f, 9.8f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "kitchen_counter_brown", tProps, new Vector2(11.8f, 9.8f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "sofa_gray_up", tProps, new Vector2(-12.5f, -11.5f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "toilet", tProps, new Vector2(15.5f, -11.2f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bookcase_brown", tProps, new Vector2(0.0f, 9.8f), 5, true);

            List<TrashItemData> testPool = TrashCatalogExpansionBuilder.BuildBalancedTrashPool(6, 0);
            GameObject testCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "sideboard_white", tProps, new Vector2(15.2f, -4.2f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(testCab, "Test Cabinet", new List<TrashItemData> { testPool[0], testPool[1] }, null, props);

            Transform playable = ProvidedTilesetHouseLibrary.CreateFolder("PlayableTrashAndBins", null);
            SceneManager.MoveGameObjectToScene(playable.gameObject, scene);
            SpawnSparkles(playable, "TestSparkle", testPool, 2, new Vector2[]
            {
                new Vector2(-11.0f, 5.0f),
                new Vector2(11.0f, 4.5f),
                new Vector2(-12.5f, -6.5f),
                new Vector2(11.0f, -7.5f)
            });
            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(playable, "Test_BlackBin", new Vector2(0.0f, 4.0f));
            OffLeashBallDogBuilder.SpawnInTestArea(scene, playable);

            // ---- EXPERIMENTAL ROOM DARKENING & LIGHTING CONTROLLER (TEST AREA WITH DEBUG BANNER) ----
            Sprite whiteSp = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);

            // Clean bottom label showing which experimental room is currently lit (TEST AREA only)
            GameObject labelCanvasGo = new GameObject("ExperimentalRoomLabelCanvas");
            SceneManager.MoveGameObjectToScene(labelCanvasGo, scene);
            Canvas lc = labelCanvasGo.AddComponent<Canvas>();
            lc.renderMode = RenderMode.ScreenSpaceOverlay;
            lc.sortingOrder = 55;
            UnityEngine.UI.CanvasScaler sc = labelCanvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            sc.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920f, 1080f);

            GameObject lblBg = new GameObject("RoomStatusBanner");
            lblBg.transform.SetParent(labelCanvasGo.transform, false);
            RectTransform lrt = lblBg.AddComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.5f, 0f);
            lrt.anchorMax = new Vector2(0.5f, 0f);
            lrt.pivot = new Vector2(0.5f, 0f);
            lrt.anchoredPosition = new Vector2(0f, 24f);
            lrt.sizeDelta = new Vector2(820f, 58f);
            UnityEngine.UI.Image bgImg = lblBg.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = whiteSp;
            bgImg.color = new Color(0.06f, 0.08f, 0.12f, 0.88f);
            bgImg.raycastTarget = false;

            GameObject lblTxtGo = new GameObject("StatusText");
            lblTxtGo.transform.SetParent(lblBg.transform, false);
            RectTransform trt = lblTxtGo.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            TextMeshProUGUI statusTmp = lblTxtGo.AddComponent<TextMeshProUGUI>();
            if (font != null) statusTmp.font = font;
            statusTmp.text = "TEST AREA (EXPERIMENTAL LIGHTING)  •  Active Room: Center Hall";
            statusTmp.fontSize = 22f;
            statusTmp.fontStyle = FontStyles.Bold;
            statusTmp.alignment = TextAlignmentOptions.Center;
            statusTmp.color = new Color(0.98f, 0.84f, 0.34f, 1f);
            statusTmp.raycastTarget = false;

            RoomZoneDef[] testRooms =
            {
                new RoomZoneDef("Center Hall",     new Rect(-6f,  -14f, 12f, 28f)),
                new RoomZoneDef("NW Bedroom",      new Rect(-18f,   0f, 12f, 14f)),
                new RoomZoneDef("NE Kitchen",      new Rect( 6f,    0f, 12f, 14f)),
                new RoomZoneDef("SW Living Room",  new Rect(-18f, -14f, 12f, 14f)),
                new RoomZoneDef("SE Study & Bath", new Rect( 6f,  -14f, 12f, 14f))
            };
            Rect[] testExt =
            {
                new Rect(-65f,  14f, 130f, 42f), // North outside
                new Rect(-65f, -56f, 130f, 42f), // South outside
                new Rect(-65f, -14f,  47f, 28f), // West outside
                new Rect( 18f, -14f,  47f, 28f)  // East outside
            };
            InstallRoomLightingSystem(scene, "ExperimentalRoomLightingSystem", testRooms, testExt, statusTmp);

            ProvidedTilesetHouseLibrary.SetupGameplayCore(
                scene,
                new Vector2(0.0f, -1.5f),
                11.0f,
                0,
                "TEST AREA",
                "LevelSelect",
                60f);

            VerifyLevelFloorsAndWalls("TEST AREA", hc, 1008, 290);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, TestAreaScenePath);
        }

        // =========================================================================
        // 5. APPLY ROOM LIGHTING TO LEVEL 1 (WITHOUT MODIFYING MAP!) & LEVEL 4 (+ WALL SEALS!)
        // =========================================================================

        private static void UpgradeLevel1WithRoomLightingAndCamera()
        {
            if (!File.Exists(Level1ScenePath)) return;
            Scene scene = EditorSceneManager.OpenScene(Level1ScenePath, OpenSceneMode.Single);

            // NEVER modifies Level 1's existing tiles, walls, or furniture — only ensures feet collider, single locked CameraFollow, canonical timer flow, and Room Lighting overlays!
            ApplyCameraAndFeetColliderInOpenScene(false);
            ConfigureOpenSceneTimer(2, LevelProgressionManager.Level1Scene, LevelProgressionManager.Level2Scene);

            RoomZoneDef[] l1Rooms =
            {
                new RoomZoneDef("NW Bedroom",     new Rect(-16.5f,  5.0f, 10.0f,  9.0f)),
                new RoomZoneDef("Bathroom",       new Rect( -6.5f,  5.0f,  5.0f,  9.0f)),
                new RoomZoneDef("Kitchen",        new Rect( -1.5f,  2.0f,  9.0f, 12.0f)),
                new RoomZoneDef("SW Bedroom",     new Rect(-16.5f, -9.5f, 10.0f,  9.5f)),
                new RoomZoneDef("Living & Entry", new Rect( -6.5f, -9.5f, 14.0f,  9.5f),
                    new Rect(-9.5f, 0.0f, 8.0f, 5.0f),
                    new Rect(-1.5f, 0.0f, 9.0f, 2.0f))
            };
            Rect[] l1Ext =
            {
                new Rect(-60.0f,  14.0f, 120.0f, 45.0f), // North outside
                new Rect(-60.0f, -54.5f, 120.0f, 45.0f), // South outside
                new Rect(-60.0f,  -9.5f,  43.5f, 23.5f), // West outside
                new Rect(  7.5f,  -9.5f,  52.5f, 23.5f), // East outside
                new Rect(-16.5f,   0.0f,   7.0f,  5.0f)  // Non-walkable wall facade gap between NW & SW Bedrooms
            };
            InstallRoomLightingSystem(scene, "RoomLightingSystem", l1Rooms, l1Ext, null);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level1ScenePath);
        }

        private static void UpgradeLevel4WithWallSealsLightingAndCamera()
        {
            if (!File.Exists(Level4ScenePath)) return;
            Scene scene = EditorSceneManager.OpenScene(Level4ScenePath, OpenSceneMode.Single);

            ApplyCameraAndFeetColliderInOpenScene(true);
            ConfigureOpenSceneTimer(5, LevelProgressionManager.Level4Scene, LevelProgressionManager.LevelSelectScene);

            // Seal the 2 small vertical wall gaps above L4_SouthLeftDiv (x=-14, y=-7..-5) and L4_SE_GuestBathDiv (x=19, y=-8..-6)
            Tile vertLeft = ProvidedTilesetHouseLibrary.LoadTpWallTile(26);
            Tilemap[] tilemaps = UnityEngine.Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < tilemaps.Length; i++)
            {
                if (tilemaps[i] != null && tilemaps[i].name == "Vert" && vertLeft != null)
                {
                    for (int y = -7; y <= -5; y++) tilemaps[i].SetTile(new Vector3Int(-15, y, 0), vertLeft);
                    for (int y = -8; y <= -6; y++) tilemaps[i].SetTile(new Vector3Int(18, y, 0), vertLeft);
                    break;
                }
            }

            GameObject wallCols = GameObject.Find("WallColliders");
            if (wallCols != null)
            {
                string[] sealNames = { "L4_SouthLeftDiv_Seal", "L4_SE_GuestBathDiv_Seal" };
                for (int i = 0; i < sealNames.Length; i++)
                {
                    Transform existing = wallCols.transform.Find(sealNames[i]);
                    if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
                }
                ProvidedTilesetHouseLibrary.AddColliderBox(wallCols.transform, "L4_SouthLeftDiv_Seal", new Vector2(-14.05f, -6.0f), new Vector2(0.55f, 3.0f));
                ProvidedTilesetHouseLibrary.AddColliderBox(wallCols.transform, "L4_SE_GuestBathDiv_Seal", new Vector2(18.95f, -7.0f), new Vector2(0.55f, 3.0f));
            }

            // Apply Room Lighting & Hidden Dark-Room Glints across all 10 Mansion Rooms
            RoomZoneDef[] l4Rooms =
            {
                new RoomZoneDef("NW Master Suite",    new Rect(-29f,   6f, 15f, 14f)),
                new RoomZoneDef("Grand Library",      new Rect(-14f,   6f, 15f, 14f)),
                new RoomZoneDef("West Gallery",       new Rect(-29f,  -5f, 30f, 11f)),
                new RoomZoneDef("SW Entry & Cinema",  new Rect(-29f, -20f, 15f, 15f)),
                new RoomZoneDef("South Conservatory", new Rect(-14f, -20f, 15f, 15f)),
                new RoomZoneDef("Grand Spine Hall",   new Rect(  1f, -20f,  8f, 40f)),
                new RoomZoneDef("NE Chef's Kitchen",  new Rect(  9f,   8f, 20f, 12f)),
                new RoomZoneDef("East Banquet Hall",  new Rect(  9f,  -6f, 20f, 14f)),
                new RoomZoneDef("SE Guest Suite",     new Rect(  9f, -20f, 10f, 14f)),
                new RoomZoneDef("SE Spa Bath",        new Rect( 19f, -20f, 10f, 14f)),
            };
            Rect[] l4Ext =
            {
                new Rect(-85f,  20f, 170f, 50f), // North outside
                new Rect(-85f, -70f, 170f, 50f), // South outside
                new Rect(-85f, -20f,  56f, 40f), // West outside
                new Rect( 29f, -20f,  56f, 40f), // East outside
            };
            InstallRoomLightingSystem(scene, "RoomLightingSystem", l4Rooms, l4Ext, null);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level4ScenePath);
        }

        private static void ConfigureOpenSceneTimer(int levelIndex, string replayScene, string nextScene)
        {
            LevelCollectionTimer timer = UnityEngine.Object.FindAnyObjectByType<LevelCollectionTimer>();
            if (timer == null) return;
            SerializedObject tSo = new SerializedObject(timer);
            tSo.FindProperty("levelIndex").intValue = levelIndex;
            tSo.FindProperty("replaySceneNameOverride").stringValue = replayScene;
            tSo.FindProperty("nextLevelSceneName").stringValue = nextScene;
            tSo.FindProperty("sortingMinigameSceneName").stringValue = LevelProgressionManager.SortingMinigameScene;
            tSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ApplyCameraAndFeetColliderInOpenScene(bool alsoShrinkSparkles)
        {
            PlayerMovement player = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>();
            if (player != null)
            {
                BoxCollider2D bc = player.GetComponent<BoxCollider2D>();
                if (bc != null)
                {
                    bc.size = FeetColliderSize;
                    bc.offset = FeetColliderOffset;
                }
            }

            Camera cam = Camera.main;
            if (cam == null) cam = UnityEngine.Object.FindAnyObjectByType<Camera>();
            if (cam != null)
            {
                cam.tag = "MainCamera";
                cam.enabled = true;
                CameraFollow follow = cam.GetComponent<CameraFollow>();
                if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
                follow.lockToTarget = true;
                if (player != null) follow.target = player.transform;
                follow.smoothSpeed = 6f;
                follow.offset = new Vector3(0f, 0f, -10f);

                // Disable any duplicate untagged stationary Cameras/AudioListeners so Main Camera is the sole renderer & listener
                Camera[] allCams = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < allCams.Length; i++)
                {
                    if (allCams[i] != null && allCams[i] != cam)
                    {
                        allCams[i].enabled = false;
                        AudioListener extraAl = allCams[i].GetComponent<AudioListener>();
                        if (extraAl != null) extraAl.enabled = false;
                    }
                }
            }

            if (alsoShrinkSparkles)
            {
                SparkleTrashPickup[] sparkles = UnityEngine.Object.FindObjectsByType<SparkleTrashPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < sparkles.Length; i++)
                {
                    if (sparkles[i] != null && sparkles[i].transform.localScale.x > 1.05f)
                    {
                        sparkles[i].transform.localScale = new Vector3(0.92f, 0.92f, 1f);
                    }
                }
            }
        }

        private static void InstallRoomLightingSystem(
            Scene scene,
            string rootName,
            RoomZoneDef[] roomDefs,
            Rect[] extRects,
            TextMeshProUGUI optionalStatusText)
        {
            // Idempotent cleanup: remove any prior room lighting system so re-running never duplicates overlays
            RoomLightingFocusController[] existingCtrls = UnityEngine.Object.FindObjectsByType<RoomLightingFocusController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < existingCtrls.Length; i++)
            {
                if (existingCtrls[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(existingCtrls[i].gameObject);
                }
            }

            Sprite whiteSp = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
            GameObject root = new GameObject(rootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            RoomLightingFocusController lightingCtrl = root.AddComponent<RoomLightingFocusController>();

            SpriteRenderer[] mainOverlays = new SpriteRenderer[roomDefs.Length];
            List<SpriteRenderer>[] extraOverlayLists = new List<SpriteRenderer>[roomDefs.Length];

            for (int i = 0; i < roomDefs.Length; i++)
            {
                mainOverlays[i] = CreateDarknessQuad(
                    root.transform,
                    $"RoomDarkOverlay_{i + 1}_{roomDefs[i].Name}",
                    roomDefs[i].MainBounds,
                    whiteSp,
                    17,
                    0.94f);

                extraOverlayLists[i] = new List<SpriteRenderer>();
                if (roomDefs[i].ExtraBounds != null)
                {
                    for (int j = 0; j < roomDefs[i].ExtraBounds.Length; j++)
                    {
                        extraOverlayLists[i].Add(CreateDarknessQuad(
                            root.transform,
                            $"RoomDarkOverlay_{i + 1}_{roomDefs[i].Name}_Sub{j + 1}",
                            roomDefs[i].ExtraBounds[j],
                            whiteSp,
                            17,
                            0.94f));
                    }
                }
            }

            SpriteRenderer[] extOverlays = new SpriteRenderer[extRects.Length];
            for (int i = 0; i < extRects.Length; i++)
            {
                extOverlays[i] = CreateDarknessQuad(root.transform, $"ExteriorDarkOverlay_{i + 1}", extRects[i], whiteSp, 17, 0.96f);
            }

            SerializedObject lSo = new SerializedObject(lightingCtrl);
            SerializedProperty roomsProp = lSo.FindProperty("rooms");
            roomsProp.ClearArray();
            for (int i = 0; i < roomDefs.Length; i++)
            {
                roomsProp.InsertArrayElementAtIndex(i);
                SerializedProperty elem = roomsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("roomName").stringValue = roomDefs[i].Name;
                elem.FindPropertyRelative("worldBounds").rectValue = roomDefs[i].MainBounds;
                elem.FindPropertyRelative("darknessOverlay").objectReferenceValue = mainOverlays[i];

                SerializedProperty ebProp = elem.FindPropertyRelative("extraBounds");
                SerializedProperty eoProp = elem.FindPropertyRelative("extraOverlays");
                ebProp.ClearArray();
                eoProp.ClearArray();
                if (roomDefs[i].ExtraBounds != null)
                {
                    for (int j = 0; j < roomDefs[i].ExtraBounds.Length; j++)
                    {
                        ebProp.InsertArrayElementAtIndex(j);
                        ebProp.GetArrayElementAtIndex(j).rectValue = roomDefs[i].ExtraBounds[j];
                        eoProp.InsertArrayElementAtIndex(j);
                        eoProp.GetArrayElementAtIndex(j).objectReferenceValue = extraOverlayLists[i][j];
                    }
                }
            }

            SerializedProperty extProp = lSo.FindProperty("exteriorOverlays");
            extProp.ClearArray();
            for (int i = 0; i < extOverlays.Length; i++)
            {
                extProp.InsertArrayElementAtIndex(i);
                extProp.GetArrayElementAtIndex(i).objectReferenceValue = extOverlays[i];
            }

            lSo.FindProperty("activeRoomLabelText").objectReferenceValue = optionalStatusText;
            lSo.FindProperty("inactiveRoomDarkAlpha").floatValue = 0.94f;
            lSo.FindProperty("exteriorDarkAlpha").floatValue = 0.96f;
            lSo.FindProperty("fadeSpeed").floatValue = 5.4f;
            lSo.FindProperty("teleportSnapDistance").floatValue = 8.0f;
            lSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SpriteRenderer CreateDarknessQuad(Transform parent, string name, Rect bounds, Sprite whiteSp, int sortingOrder, float initialAlpha)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(bounds.center.x, bounds.center.y, 0f);
            go.transform.localScale = new Vector3(bounds.width, bounds.height, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = whiteSp;
            sr.color = new Color(0.02f, 0.03f, 0.06f, initialAlpha);
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        // =========================================================================
        // LEVEL SELECT & BUILD SETTINGS
        // =========================================================================

        private static void WireAllLevelsInLevelSelect()
        {
            if (!File.Exists(LevelSelectScenePath)) return;
            Scene scene = EditorSceneManager.OpenScene(LevelSelectScenePath, OpenSceneMode.Single);

            // 1. Align all 5 House Nodes with exact canonical stage numbers, labels, and scene names
            LevelNodeUI[] nodes = UnityEngine.Object.FindObjectsByType<LevelNodeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            List<LevelNodeUI> sortedNodes = new List<LevelNodeUI>();
            foreach (LevelNodeUI node in nodes)
            {
                if (node == null) continue;
                sortedNodes.Add(node);
                SerializedObject so = new SerializedObject(node);
                SerializedProperty lvlProp = so.FindProperty("levelIndex");
                if (lvlProp == null) continue;
                int stage = lvlProp.intValue;
                so.FindProperty("gameplaySceneName").stringValue = LevelProgressionManager.GetStageSceneName(stage);
                so.FindProperty("levelDisplayName").stringValue = LevelProgressionManager.GetStageDisplayName(stage);
                so.FindProperty("pinShortLabel").stringValue = stage == 1 ? "T" : (stage - 1).ToString();
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            sortedNodes.Sort((a, b) => a.LevelIndex.CompareTo(b.LevelIndex));

            // 2. Remove outdated "Perfect sorting" wording in BriefingModal placeholder text
            TextMeshProUGUI[] allTexts = UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allTexts.Length; i++)
            {
                TextMeshProUGUI tmp = allTexts[i];
                if (tmp == null || string.IsNullOrEmpty(tmp.text)) continue;
                if (tmp.text.IndexOf("Perfect sorting", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    tmp.text = "3. Sort all trash accurately — 100% SORTED OUT! (0 mistakes)";
                }
            }

            // 3. Ensure a clean "UPGRADABLES SHOP" button exists in the Neighborhood Map HeaderBar & wire LevelSelectController
            LevelSelectController ctrl = UnityEngine.Object.FindAnyObjectByType<LevelSelectController>();
            if (ctrl != null)
            {
                UnityEngine.UI.Button mapShopBtn = null;
                GameObject headerGo = GameObject.Find("HeaderBar");
                if (headerGo != null)
                {
                    Transform existingShop = headerGo.transform.Find("UpgradablesShopButton");
                    if (existingShop != null)
                    {
                        mapShopBtn = existingShop.GetComponent<UnityEngine.UI.Button>();
                    }
                    else
                    {
                        Sprite whiteSp = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
                        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);

                        GameObject btnGo = new GameObject("UpgradablesShopButton", typeof(RectTransform));
                        btnGo.transform.SetParent(headerGo.transform, false);
                        RectTransform rt = btnGo.GetComponent<RectTransform>();
                        rt.anchorMin = new Vector2(1f, 0.5f);
                        rt.anchorMax = new Vector2(1f, 0.5f);
                        rt.pivot = new Vector2(1f, 0.5f);
                        rt.anchoredPosition = new Vector2(-306f, 0f);
                        rt.sizeDelta = new Vector2(236f, 54f);

                        UnityEngine.UI.Image img = btnGo.AddComponent<UnityEngine.UI.Image>();
                        img.sprite = whiteSp;
                        img.color = new Color(0.84f, 0.54f, 0.14f, 1f);
                        img.raycastTarget = true;

                        UnityEngine.UI.Outline ol = btnGo.AddComponent<UnityEngine.UI.Outline>();
                        ol.effectColor = new Color(1f, 1f, 1f, 0.3f);
                        ol.effectDistance = new Vector2(2f, -2f);

                        mapShopBtn = btnGo.AddComponent<UnityEngine.UI.Button>();
                        mapShopBtn.targetGraphic = img;

                        GameObject lblGo = new GameObject("Label", typeof(RectTransform));
                        lblGo.transform.SetParent(btnGo.transform, false);
                        RectTransform lrt = lblGo.GetComponent<RectTransform>();
                        lrt.anchorMin = Vector2.zero;
                        lrt.anchorMax = Vector2.one;
                        lrt.offsetMin = new Vector2(8f, 0f);
                        lrt.offsetMax = new Vector2(-8f, 0f);

                        TextMeshProUGUI lbl = lblGo.AddComponent<TextMeshProUGUI>();
                        if (font != null) lbl.font = font;
                        lbl.text = "UPGRADABLES SHOP";
                        lbl.fontSize = 20f;
                        lbl.enableAutoSizing = true;
                        lbl.fontSizeMin = 15f;
                        lbl.fontSizeMax = 21f;
                        lbl.fontStyle = FontStyles.Bold;
                        lbl.color = Color.white;
                        lbl.alignment = TextAlignmentOptions.Center;
                        lbl.raycastTarget = false;
                    }
                }

                SerializedObject ctrlSo = new SerializedObject(ctrl);
                ctrlSo.FindProperty("mainMenuSceneName").stringValue = LevelProgressionManager.MainMenuScene;
                ctrlSo.FindProperty("shopSceneName").stringValue = LevelProgressionManager.ShopScene;
                if (mapShopBtn != null)
                {
                    ctrlSo.FindProperty("shopButton").objectReferenceValue = mapShopBtn;
                }
                SerializedProperty nodesProp = ctrlSo.FindProperty("levelNodes");
                nodesProp.ClearArray();
                for (int i = 0; i < sortedNodes.Count; i++)
                {
                    nodesProp.InsertArrayElementAtIndex(i);
                    nodesProp.GetArrayElementAtIndex(i).objectReferenceValue = sortedNodes[i];
                }
                ctrlSo.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, LevelSelectScenePath);
        }

        private static void EnsureAllBuildSettings()
        {
            BuildSettingsFlowGuard.EnsureCanonicalBuildSettings(true);
        }
    }
}
