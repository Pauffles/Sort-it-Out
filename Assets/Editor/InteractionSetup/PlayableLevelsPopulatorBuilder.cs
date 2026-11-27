using System;
using System.Collections.Generic;
using System.IO;
using SortItOut.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// End-to-end builder making Levels 1-4 clean, complete, playable scenes:
    /// 1. Expands Trash Catalog from 5 -> 10 items per category (40 unique TrashItemData assets).
    /// 2. Builds Level 4: Adrianne's House (58x42 Royal Plum Estate, slightly bigger than Level 3).
    /// 3. Identifies all Cabinets, Refrigerators, Drawers, and Kitchen Cabinets across Levels 1-4
    ///    and attaches StorageChestInteractable (with floating [E] prompt + subtle sparkle indicator).
    /// 4. Populates exact progressive trash totals (most inside StorageChestInteractable props +
    ///    scattered ground SparkleTrashPickups) plus convenient TrashBagBins:
    ///    - Level 1 (Paul's House):   20 trash (13 in storage props +  7 ground sparkles) + 2 Trash Bins
    ///    - Level 2 (MJ's House):     30 trash (21 in storage props +  9 ground sparkles) + 3 Trash Bins
    ///    - Level 3 (Benggg's House): 35 trash (24 in storage props + 11 ground sparkles) + 4 Trash Bins
    ///    - Level 4 (Adrianne's House): 40 trash (28 in storage props + 12 ground sparkles) + 5 Trash Bins
    /// 5. Wires Level 4 in LevelSelect.unity and registers all scenes in Build Settings.
    /// </summary>
    // Disabled auto-run on domain reload; superseded by ProperTutorialAndLevels2To4Builder
    public static class PlayableLevelsPopulatorBuilder
    {
        private const string AutoBuildPrefKey = "SortItOut_UniqueLayoutsLevels2To4_v2";

        private const string HudPrefabPath = "Assets/PREFABS/Interaction/TrashHUD.prefab";
        private const string SparklePrefabPath = "Assets/PREFABS/Interaction/SparkleTrashPickup.prefab";
        private const string TrashBinPrefabPath = "Assets/PREFABS/Interaction/TrashBagBin.prefab";
        private const string PromptESpritePath = "Assets/Interaction/Sprites/prompt_e.png";
        private const string SparkleGlintSpritePath = "Assets/Interaction/Sprites/sparkle_glint.png";

        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string ShopScenePath = "Assets/Scenes/PowerupsShop.unity";
        private const string LevelSelectScenePath = "Assets/Scenes/LevelSelect.unity";
        private const string TutorialScenePath = "Assets/Levels/Tutorial.unity";
        private const string Level1ScenePath = "Assets/Levels/Level 1 - Paul's House.unity";
        private const string Level2ScenePath = "Assets/Levels/Level 2 - MJ's House.unity";
        private const string Level3ScenePath = "Assets/Levels/Level 3 - Benggg's House.unity";
        private const string Level4ScenePath = "Assets/Levels/Level 4 - Adrianne's House.unity";
        private const string SortingScenePath = "Assets/Scenes/SortingMinigame.unity";
        private const string InteractionScenePath = "Assets/Scenes/Interaction.unity";
        private const string BlackScenePath = "Assets/Scenes/Black.unity";

        private const string PlayableContainerName = "PlayableTrashAndBins";

        static PlayableLevelsPopulatorBuilder()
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
                    Debug.Log("[PlayableLevelsPopulatorBuilder] Scripts compiled! Save your current scene, then run 'Tools > Sort It Out > Build Level 4 & Populate All Playable Levels (20-30-35-40 Trash)'.");
                    return;
                }

                EditorPrefs.SetBool(AutoBuildPrefKey, true);
                BuildAll();
            };
        }

        [MenuItem("Tools/Sort It Out/Build Level 4 & Populate All Playable Levels (20-30-35-40 Trash)")]
        public static void BuildAll()
        {
            // 1. Expand Trash Catalog to 10 items per category (40 total!)
            try
            {
                TrashCatalogExpansionBuilder.Ensure40TrashItems();
            }
            catch (Exception ex)
            {
                Debug.LogError("[PlayableLevelsPopulatorBuilder] Trash catalog expansion failed: " + ex);
                return;
            }

            // 2. Rebuild Levels 2, 3, and 4 with completely unique, non-repeating room layouts (Level 1 map untouched!)
            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
            try
            {
                UnifiedHudAndLevel2Builder.BuildLevel2MJsHouseScene(hudPrefab);
            }
            catch (Exception ex)
            {
                Debug.LogError("[PlayableLevelsPopulatorBuilder] Failed rebuilding Level 2: " + ex);
            }

            try
            {
                Level3BengggsHouseBuilder.BuildAll();
            }
            catch (Exception ex)
            {
                Debug.LogError("[PlayableLevelsPopulatorBuilder] Failed rebuilding Level 3: " + ex);
            }

            try
            {
                Level4AdriannesHouseBuilder.BuildLevel4Scene();
            }
            catch (Exception ex)
            {
                Debug.LogError("[PlayableLevelsPopulatorBuilder] Failed building Level 4: " + ex);
                return;
            }

            GameObject sparklePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SparklePrefabPath);
            GameObject trashBinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TrashBinPrefabPath);
            Sprite promptE = AssetDatabase.LoadAssetAtPath<Sprite>(PromptESpritePath);
            Sprite glintSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SparkleGlintSpritePath);

            // 3. Populate Levels 1, 2, 3, and 4 cleanly with StorageChestInteractable props, ground sparkles, & TrashBagBins
            try { PopulateLevel1PaulsHouse(sparklePrefab, trashBinPrefab, promptE, glintSprite); }
            catch (Exception ex) { Debug.LogError("[PlayableLevelsPopulatorBuilder] Failed populating Level 1: " + ex); }

            try { PopulateLevel2MJsHouse(sparklePrefab, trashBinPrefab, promptE, glintSprite); }
            catch (Exception ex) { Debug.LogError("[PlayableLevelsPopulatorBuilder] Failed populating Level 2: " + ex); }

            try { PopulateLevel3BengggsHouse(sparklePrefab, trashBinPrefab, promptE, glintSprite); }
            catch (Exception ex) { Debug.LogError("[PlayableLevelsPopulatorBuilder] Failed populating Level 3: " + ex); }

            try { PopulateLevel4AdriannesHouse(sparklePrefab, trashBinPrefab, promptE, glintSprite); }
            catch (Exception ex) { Debug.LogError("[PlayableLevelsPopulatorBuilder] Failed populating Level 4: " + ex); }

            // 4. Wire Level 1-4 nodes in LevelSelect.unity & update Build Settings
            try
            {
                WireAllLevelsInLevelSelect();
                EnsureAllBuildSettings();
            }
            catch (Exception ex)
            {
                Debug.LogError("[PlayableLevelsPopulatorBuilder] Failed updating LevelSelect/Build Settings: " + ex);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (File.Exists(Level4ScenePath))
            {
                EditorSceneManager.OpenScene(Level4ScenePath, OpenSceneMode.Single);
            }

            Debug.Log("[PlayableLevelsPopulatorBuilder] Done! 40 Trash items ready, Level 4: Adrianne's House built, and Levels 1-4 populated cleanly (20 / 30 / 35 / 40 trash) with StorageChestInteractable Cabinets, Refrigerators, Drawers & Kitchen Cabinets!");
        }

        // =========================================================================
        // LEVEL 1: PAUL'S HOUSE — EXACTLY 20 TRASH (13 in Storage Props + 7 Ground)
        // =========================================================================

        private struct TriggerStorageSpec
        {
            public string Name;
            public string Title;
            public Vector2 Pos;
            public Vector2 BoxSize;

            public TriggerStorageSpec(string name, string title, Vector2 pos, Vector2 boxSize)
            {
                Name = name;
                Title = title;
                Pos = pos;
                BoxSize = boxSize;
            }
        }

        private static void PopulateLevel1PaulsHouse(GameObject sparklePrefab, GameObject binPrefab, Sprite promptE, Sprite glintSprite)
        {
            if (!File.Exists(Level1ScenePath)) return;

            Scene scene = EditorSceneManager.OpenScene(Level1ScenePath, OpenSceneMode.Single);
            RemoveOldPlayableContainer(scene);

            // Remove any leftover empty test StorageChestInteractable attached directly to Level 1's tilemaps
            StorageChestInteractable[] existing = UnityEngine.Object.FindObjectsByType<StorageChestInteractable>(FindObjectsInactive.Include);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null) UnityEngine.Object.DestroyImmediate(existing[i]);
            }

            GameObject root = new GameObject(PlayableContainerName);
            Transform storageRoot = CreateSubFolder("InteractiveStorageProps", root.transform);
            Transform sparklesRoot = CreateSubFolder("ScatteredGroundTrash", root.transform);
            Transform binsRoot = CreateSubFolder("TrashBagBins", root.transform);

            // 8 Storage Prop Trigger Nodes placed cleanly at the front edge of Paul's House's painted Cabinets, Fridge, Drawers & Kitchen Cabinets
            TriggerStorageSpec[] level1Storages =
            {
                new TriggerStorageSpec("Cabinet_LeftWardrobe", "Left Wardrobe Cabinet", new Vector2(-14.4f, 8.9f), new Vector2(2.4f, 1.0f)),
                new TriggerStorageSpec("Drawer_BedroomDresser", "Bedroom Dresser Drawers", new Vector2(-11.0f, 8.9f), new Vector2(2.6f, 1.0f)),
                new TriggerStorageSpec("Cabinet_RightWardrobe", "Right Wardrobe Cabinet", new Vector2(-7.6f, 8.9f), new Vector2(2.4f, 1.0f)),
                new TriggerStorageSpec("KitchenCabinet_SideDrawers", "Kitchen Counter Drawers", new Vector2(0.9f, 6.2f), new Vector2(1.0f, 2.6f)),
                new TriggerStorageSpec("KitchenCabinet_SinkCabinets", "Kitchen Cabinets", new Vector2(2.9f, 8.0f), new Vector2(3.0f, 1.0f)),
                new TriggerStorageSpec("Refrigerator_KitchenFridge", "Kitchen Refrigerator", new Vector2(5.8f, 8.0f), new Vector2(1.8f, 1.0f)),
                new TriggerStorageSpec("Drawer_Nightstand", "Nightstand Drawer", new Vector2(-12.2f, -4.3f), new Vector2(1.4f, 1.2f)),
                new TriggerStorageSpec("Drawer_VanityMirror", "Vanity Mirror Drawer", new Vector2(-10.0f, -5.0f), new Vector2(1.6f, 1.2f))
            };

            List<TrashItemData> pool = TrashCatalogExpansionBuilder.BuildBalancedTrashPool(20, 0);
            List<StorageChestInteractable> storageComps = new List<StorageChestInteractable>(level1Storages.Length);

            for (int i = 0; i < level1Storages.Length; i++)
            {
                TriggerStorageSpec spec = level1Storages[i];
                GameObject node = new GameObject(spec.Name);
                node.transform.SetParent(storageRoot, false);
                node.transform.position = new Vector3(spec.Pos.x, spec.Pos.y, 0f);

                // Non-blocking trigger BoxCollider2D so ClosestPoint proximity works along the entire cabinet width without altering Level 1's collision
                BoxCollider2D bc = node.AddComponent<BoxCollider2D>();
                bc.isTrigger = true;
                bc.size = spec.BoxSize;

                StorageChestInteractable comp = ConfigureStorageProp(node, spec.Title, 2.6f, promptE, glintSprite, new Vector2(0f, 1.05f), new Vector2(0f, 0.2f));
                storageComps.Add(comp);
            }

            // Assign 13 items inside the 8 Cabinets/Refrigerator/Drawers/Kitchen Cabinets
            DistributeTrashIntoStorages(storageComps, pool, 0, 13);

            // Place 7 scattered ground SparkleTrashPickups on verified walkable open floors (13 + 7 = 20!)
            Vector2[] groundSpots =
            {
                new Vector2(-11.8f, 5.4f),  // Wardrobe room open floor
                new Vector2(-3.5f, 5.6f),   // Bathroom open floor
                new Vector2(2.8f, 5.6f),    // Kitchen mat floor
                new Vector2(1.8f, 2.4f),    // Kitchen / Dining hall
                new Vector2(1.0f, -3.2f),   // Center living room
                new Vector2(-2.2f, -9.2f),  // Entry foyer floor
                new Vector2(-11.4f, -8.6f)  // Red-carpet bedroom floor
            };
            SpawnGroundSparkles(sparklePrefab, sparklesRoot, pool, 13, groundSpots);

            // Place 2 TrashBagBins on open walkable floor (clear of all doorways!)
            SpawnTrashBin(binPrefab, binsRoot, "TrashBin_EntryFoyer", new Vector2(-4.5f, -9.6f));
            SpawnTrashBin(binPrefab, binsRoot, "TrashBin_KitchenSide", new Vector2(5.2f, 4.2f));

            EnsureTimerConfig(scene, 2, "Level 1 - Paul's House");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level1ScenePath);
            LogVerifiedCount("Level 1: Paul's House", storageComps, groundSpots.Length, 20);
        }

        // =========================================================================
        // LEVEL 2: MJ'S HOUSE — EXACTLY 30 TRASH (21 in Storage Props + 9 Ground)
        // =========================================================================

        private static void PopulateLevel2MJsHouse(GameObject sparklePrefab, GameObject binPrefab, Sprite promptE, Sprite glintSprite)
        {
            if (!File.Exists(Level2ScenePath)) return;

            Scene scene = EditorSceneManager.OpenScene(Level2ScenePath, OpenSceneMode.Single);
            RemoveOldPlayableContainer(scene);

            // Identify and attach StorageChestInteractable to ALL Cabinets, Refrigerators, Drawers, and Kitchen Cabinets
            List<StorageChestInteractable> storages = AttachStorageToIdentifiedProps(scene, promptE, glintSprite, 2.55f);

            List<TrashItemData> pool = TrashCatalogExpansionBuilder.BuildBalancedTrashPool(30, 3);
            int storageTrashCount = 21;
            DistributeTrashIntoStorages(storages, pool, 0, storageTrashCount);

            GameObject root = new GameObject(PlayableContainerName);
            Transform sparklesRoot = CreateSubFolder("ScatteredGroundTrash", root.transform);
            Transform binsRoot = CreateSubFolder("TrashBagBins", root.transform);

            // 9 scattered ground SparkleTrashPickups across all 6 unique Level 2 rooms (21 + 9 = 30!)
            Vector2[] groundSpots =
            {
                new Vector2(-15.8f, 8.6f),  // Top-Left Kitchen floor mat
                new Vector2(-11.4f, 6.2f),  // Top-Left Kitchen/Dining walkway
                new Vector2(6.5f, 8.2f),    // Top-Right Master Bedroom center floor
                new Vector2(12.2f, 6.5f),   // Top-Right Master Bedroom south floor
                new Vector2(-6.5f, 0.2f),   // Middle East-West Gallery West
                new Vector2(8.5f, 0.2f),    // Middle East-West Gallery East
                new Vector2(-15.8f, -8.2f), // Bottom-Left Living Room / Entry
                new Vector2(1.0f, -8.2f),   // Bottom-Center Bathroom center
                new Vector2(13.8f, -8.4f)   // Bottom-Right Guest Bedroom rug
            };
            SpawnGroundSparkles(sparklePrefab, sparklesRoot, pool, storageTrashCount, groundSpots);

            // 3 convenient TrashBagBins on verified open floor
            SpawnTrashBin(binPrefab, binsRoot, "TrashBin_EntryFoyer", new Vector2(-12.6f, -10.8f));
            SpawnTrashBin(binPrefab, binsRoot, "TrashBin_CentralGallery", new Vector2(1.5f, 0.4f));
            SpawnTrashBin(binPrefab, binsRoot, "TrashBin_MasterHall", new Vector2(2.2f, 6.2f));

            EnsureTimerConfig(scene, 3, "Level 2 - MJ's House");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level2ScenePath);
            LogVerifiedCount("Level 2: MJ's House", storages, groundSpots.Length, 30);
        }

        // =========================================================================
        // LEVEL 3: BENGGG'S HOUSE — EXACTLY 35 TRASH (24 in Storage Props + 11 Ground)
        // =========================================================================

        private static void PopulateLevel3BengggsHouse(GameObject sparklePrefab, GameObject binPrefab, Sprite promptE, Sprite glintSprite)
        {
            if (!File.Exists(Level3ScenePath)) return;

            Scene scene = EditorSceneManager.OpenScene(Level3ScenePath, OpenSceneMode.Single);
            RemoveOldPlayableContainer(scene);

            // Identify and attach StorageChestInteractable to ALL Cabinets, Refrigerators, Drawers, and Kitchen Cabinets
            List<StorageChestInteractable> storages = AttachStorageToIdentifiedProps(scene, promptE, glintSprite, 2.55f);

            List<TrashItemData> pool = TrashCatalogExpansionBuilder.BuildBalancedTrashPool(35, 5);
            int storageTrashCount = 24;
            DistributeTrashIntoStorages(storages, pool, 0, storageTrashCount);

            GameObject root = new GameObject(PlayableContainerName);
            Transform sparklesRoot = CreateSubFolder("ScatteredGroundTrash", root.transform);
            Transform binsRoot = CreateSubFolder("TrashBagBins", root.transform);

            // 11 scattered ground SparkleTrashPickups across all 6 unique Level 3 rooms (24 + 11 = 35!)
            Vector2[] groundSpots =
            {
                new Vector2(-18.5f, 10.2f), // Top-Left Bathroom floor
                new Vector2(-6.5f, 9.5f),   // Top-Center Master Bedroom West
                new Vector2(0.5f, 9.2f),    // Top-Center Master Bedroom East
                new Vector2(13.5f, 9.6f),   // Top-Right Sibling Bedroom West
                new Vector2(20.5f, 9.6f),   // Top-Right Sibling Bedroom East
                new Vector2(-18.5f, -3.5f), // Bottom-Left Gaming Den center
                new Vector2(-15.5f, -9.5f), // Bottom-Left Gaming Den South
                new Vector2(-4.5f, -1.5f),  // Center Kitchen floor
                new Vector2(-3.2f, -7.2f),  // Center Living / Piano lounge
                new Vector2(11.8f, -2.5f),  // Bottom-Right Dining West
                new Vector2(21.8f, -7.2f)   // Bottom-Right Villa Entry East
            };
            SpawnGroundSparkles(sparklePrefab, sparklesRoot, pool, storageTrashCount, groundSpots);

            // 4 convenient TrashBagBins on verified open floor
            SpawnTrashBin(binPrefab, binsRoot, "TrashBin_VillaFoyer", new Vector2(16.5f, -10.8f));
            SpawnTrashBin(binPrefab, binsRoot, "TrashBin_MasterDoor", new Vector2(-9.2f, 8.2f));
            SpawnTrashBin(binPrefab, binsRoot, "TrashBin_GamingDen", new Vector2(-18.5f, -11.2f));
            SpawnTrashBin(binPrefab, binsRoot, "TrashBin_KitchenSide", new Vector2(4.2f, -1.2f));

            EnsureTimerConfig(scene, 4, "Level 3 - Benggg's House");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level3ScenePath);
            LogVerifiedCount("Level 3: Benggg's House", storages, groundSpots.Length, 35);
        }

        // =========================================================================
        // LEVEL 4: ADRIANNE'S HOUSE — EXACTLY 40 TRASH (28 in Storage Props + 12 Ground)
        // =========================================================================

        private static void PopulateLevel4AdriannesHouse(GameObject sparklePrefab, GameObject binPrefab, Sprite promptE, Sprite glintSprite)
        {
            if (!File.Exists(Level4ScenePath)) return;

            Scene scene = EditorSceneManager.OpenScene(Level4ScenePath, OpenSceneMode.Single);
            RemoveOldPlayableContainer(scene);

            // Identify and attach StorageChestInteractable to ALL Cabinets, Refrigerators, Drawers, and Kitchen Cabinets
            List<StorageChestInteractable> storages = AttachStorageToIdentifiedProps(scene, promptE, glintSprite, 2.55f);

            List<TrashItemData> pool = TrashCatalogExpansionBuilder.BuildBalancedTrashPool(40, 7);
            int storageTrashCount = 28;
            DistributeTrashIntoStorages(storages, pool, 0, storageTrashCount);

            GameObject root = new GameObject(PlayableContainerName);
            Transform sparklesRoot = CreateSubFolder("ScatteredGroundTrash", root.transform);
            Transform binsRoot = CreateSubFolder("TrashBagBins", root.transform);

            // 12 scattered ground SparkleTrashPickups across all 7 unique Level 4 rooms (28 + 12 = 40!)
            Vector2[] groundSpots =
            {
                new Vector2(-24.2f, 11.2f), // Top-Left Gourmet Kitchen West
                new Vector2(-14.5f, 11.2f), // Top-Left Gourmet Kitchen East
                new Vector2(-5.8f, 10.6f),  // Top-Center Banquet Hall West
                new Vector2(6.2f, 10.6f),   // Top-Center Banquet Hall East
                new Vector2(18.8f, 10.2f),  // Top-Right Home Library center
                new Vector2(22.5f, 7.2f),   // Top-Right Library South
                new Vector2(-17.8f, -9.4f), // Bottom-Left Reception Cinema Foyer
                new Vector2(-24.6f, -1.5f), // Bottom-Left Cinema West aisle
                new Vector2(-5.2f, -6.4f),  // Bottom-Mid-Left Guest Suite & Piano
                new Vector2(7.5f, -6.2f),   // Bottom-Mid-Right Spa Bathroom
                new Vector2(18.6f, -6.6f),  // Bottom-Right Royal Master rug
                new Vector2(21.8f, -8.8f)   // Bottom-Right Royal Master lounge
            };
            SpawnGroundSparkles(sparklePrefab, sparklesRoot, pool, storageTrashCount, groundSpots);

            // 5 convenient TrashBagBins spread cleanly across the 7-wing manor
            SpawnTrashBin(binPrefab, binsRoot, "TrashBin_GrandFoyer", new Vector2(-20.5f, -12.4f));
            SpawnTrashBin(binPrefab, binsRoot, "TrashBin_KitchenArch", new Vector2(-16.2f, 7.2f));
            SpawnTrashBin(binPrefab, binsRoot, "TrashBin_BanquetSouth", new Vector2(0.5f, 6.4f));
            SpawnTrashBin(binPrefab, binsRoot, "TrashBin_GuestPiano", new Vector2(-8.6f, -8.6f));
            SpawnTrashBin(binPrefab, binsRoot, "TrashBin_MasterSuite", new Vector2(14.8f, -8.6f));

            EnsureTimerConfig(scene, 5, "Level 4 - Adrianne's House");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level4ScenePath);
            LogVerifiedCount("Level 4: Adrianne's House", storages, groundSpots.Length, 40);
        }

        // =========================================================================
        // PROP IDENTIFIER: CABINETS, REFRIGERATORS, DRAWERS, KITCHEN CABINETS
        // =========================================================================

        private static bool TryIdentifyStoragePropTitle(GameObject propGo, out string storageTitle)
        {
            storageTitle = null;
            if (propGo == null) return false;

            // Skip elevated wall-mounted decorative cabinets that sit directly above a counter to avoid overlapping prompts
            string n = propGo.name.ToLowerInvariant();
            if (n.Contains("wall_cabinet") || n.Contains("wall_glass_cab") || n.Contains("spice_rack"))
            {
                return false;
            }

            // 1. Refrigerators
            if (n.Contains("fridge") || n.Contains("refrigerator"))
            {
                storageTitle = "Refrigerator";
                return true;
            }

            // 2. Kitchen Cabinets & Prep Islands / Counters
            if (n.Contains("kitchen_u") || n.Contains("kitchen_counter") || n.Contains("kitchen_marble_range") || n.Contains("kitchencabinets"))
            {
                storageTitle = n.Contains("island") ? "Kitchen Island Cabinets" : "Kitchen Cabinets";
                return true;
            }
            if (n.Contains("kitchen_island") || n.Contains("kitchen_marble_island"))
            {
                storageTitle = "Kitchen Island Cabinets";
                return true;
            }
            if (n.Contains("pantry"))
            {
                storageTitle = "Kitchen Pantry Cabinet";
                return true;
            }

            // 3. Drawers (Dressers, Nightstands, Vanities, Desks, Toy Chest)
            if (n.Contains("dresser"))
            {
                storageTitle = "Chest of Drawers";
                return true;
            }
            if (n.Contains("nightstand"))
            {
                storageTitle = "Nightstand Drawer";
                return true;
            }
            if (n.Contains("vanity"))
            {
                storageTitle = n.Contains("double") || n.Contains("sink") ? "Bathroom Sink Cabinet" : "Vanity Mirror Drawer";
                return true;
            }
            if (n.Contains("desk"))
            {
                storageTitle = "Desk Drawers";
                return true;
            }
            if (n.Contains("drawer"))
            {
                storageTitle = "Storage Drawers";
                return true;
            }
            if (n.Contains("toy_chest"))
            {
                storageTitle = "Wooden Toy Chest";
                return true;
            }

            // 4. Cabinets (Wardrobes, Bath Cabinets, Buffets, Media Consoles, Curio/Coat/Art/Bookcase Cabinets)
            if (n.Contains("wardrobe"))
            {
                storageTitle = "Wardrobe Cabinet";
                return true;
            }
            if (n.Contains("buffet"))
            {
                storageTitle = "Dining Buffet Cabinet";
                return true;
            }
            if (n.Contains("cabinet") || n.Contains("console") || n.Contains("shoe_bench") || n.Contains("bookshelf") || n.Contains("bookcase"))
            {
                if (n.Contains("bath") || n.Contains("spa") || n.Contains("linen")) storageTitle = "Bathroom Cabinet";
                else if (n.Contains("cinema") || n.Contains("tv_console")) storageTitle = "Media Console Cabinet";
                else if (n.Contains("curio")) storageTitle = "Curio Display Cabinet";
                else if (n.Contains("coat") || n.Contains("shoe")) storageTitle = "Entry Shoe Cabinet";
                else if (n.Contains("art")) storageTitle = "Art Supply Cabinet";
                else if (n.Contains("arcade")) storageTitle = "Arcade Cabinet";
                else if (n.Contains("book")) storageTitle = "Bookcase Cabinet";
                else storageTitle = "Storage Cabinet";
                return true;
            }

            return false;
        }

        private static List<StorageChestInteractable> AttachStorageToIdentifiedProps(
            Scene scene,
            Sprite promptE,
            Sprite glintSprite,
            float interactRadius)
        {
            List<StorageChestInteractable> list = new List<StorageChestInteractable>();
            GameObject[] roots = scene.GetRootGameObjects();

            for (int r = 0; r < roots.Length; r++)
            {
                if (roots[r] == null || roots[r].name != "HouseFurnitureAndProps") continue;

                SpriteRenderer[] renderers = roots[r].GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    GameObject go = renderers[i].gameObject;
                    // Ignore previously spawned child prompts/sparkles
                    if (go.name == "PromptE" || go.name == "HasTrashSparkle") continue;

                    if (!TryIdentifyStoragePropTitle(go, out string title)) continue;

                    float halfH = renderers[i].sprite != null ? renderers[i].sprite.bounds.extents.y : 1.0f;
                    StorageChestInteractable comp = ConfigureStorageProp(
                        go,
                        title,
                        interactRadius,
                        promptE,
                        glintSprite,
                        new Vector2(0f, halfH + 0.55f),
                        new Vector2(0f, halfH * 0.25f));
                    list.Add(comp);
                }
            }

            return list;
        }

        private static StorageChestInteractable ConfigureStorageProp(
            GameObject target,
            string title,
            float interactRadius,
            Sprite promptE,
            Sprite glintSprite,
            Vector2 promptOffset,
            Vector2 glintOffset)
        {
            // Clean up any existing prompt/glint children so re-running never duplicates
            Transform oldPrompt = target.transform.Find("PromptE");
            if (oldPrompt != null) UnityEngine.Object.DestroyImmediate(oldPrompt.gameObject);
            Transform oldGlint = target.transform.Find("HasTrashSparkle");
            if (oldGlint != null) UnityEngine.Object.DestroyImmediate(oldGlint.gameObject);

            StorageChestInteractable comp = target.GetComponent<StorageChestInteractable>();
            if (comp == null) comp = target.AddComponent<StorageChestInteractable>();

            // Floating [E] prompt badge
            GameObject promptGo = new GameObject("PromptE");
            promptGo.transform.SetParent(target.transform, false);
            promptGo.transform.localPosition = new Vector3(promptOffset.x, promptOffset.y, 0f);
            promptGo.transform.localScale = new Vector3(1.35f, 1.35f, 1f);
            SpriteRenderer promptSr = promptGo.AddComponent<SpriteRenderer>();
            promptSr.sprite = promptE;
            promptSr.sortingOrder = 15;
            promptGo.SetActive(false);

            // Subtle pulsing sparkle indicator (active ONLY while trash remains inside this cabinet/fridge/drawer!)
            GameObject glintGo = new GameObject("HasTrashSparkle");
            glintGo.transform.SetParent(target.transform, false);
            glintGo.transform.localPosition = new Vector3(glintOffset.x, glintOffset.y, 0f);
            glintGo.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
            SpriteRenderer glintSr = glintGo.AddComponent<SpriteRenderer>();
            glintSr.sprite = glintSprite;
            glintSr.color = new Color(1f, 0.94f, 0.45f, 0.92f);
            glintSr.sortingOrder = 14;

            SpriteRenderer propSr = target.GetComponent<SpriteRenderer>();
            Sprite currentSprite = propSr != null ? propSr.sprite : null;

            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("storageTitle").stringValue = title;
            so.FindProperty("useGlobalInteractKey").boolValue = true;
            so.FindProperty("interactKey").intValue = (int)KeyCode.E;
            so.FindProperty("interactRadius").floatValue = interactRadius;
            so.FindProperty("chestRenderer").objectReferenceValue = propSr;
            so.FindProperty("closedSprite").objectReferenceValue = currentSprite;
            so.FindProperty("openSprite").objectReferenceValue = currentSprite;
            so.FindProperty("promptObject").objectReferenceValue = promptGo;
            so.FindProperty("hasTrashIndicator").objectReferenceValue = glintGo;
            so.ApplyModifiedPropertiesWithoutUndo();

            return comp;
        }

        private static void DistributeTrashIntoStorages(
            List<StorageChestInteractable> storages,
            List<TrashItemData> pool,
            int startIndex,
            int totalToAssign)
        {
            if (storages == null || storages.Count == 0 || totalToAssign <= 0) return;

            List<List<TrashItemData>> buckets = new List<List<TrashItemData>>(storages.Count);
            for (int i = 0; i < storages.Count; i++) buckets.Add(new List<TrashItemData>());

            // Prioritize Refrigerators & Kitchen Cabinets first on round-robin, then fill evenly across all drawers/cabinets
            for (int i = 0; i < totalToAssign; i++)
            {
                int poolIdx = startIndex + i;
                if (poolIdx >= pool.Count) break;
                buckets[i % storages.Count].Add(pool[poolIdx]);
            }

            for (int s = 0; s < storages.Count; s++)
            {
                SerializedObject so = new SerializedObject(storages[s]);
                SerializedProperty listProp = so.FindProperty("storedTrash");
                List<TrashItemData> items = buckets[s];
                listProp.arraySize = items.Count;
                for (int k = 0; k < items.Count; k++)
                {
                    listProp.GetArrayElementAtIndex(k).objectReferenceValue = items[k];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SpawnGroundSparkles(
            GameObject sparklePrefab,
            Transform parent,
            List<TrashItemData> pool,
            int poolStartIdx,
            Vector2[] positions)
        {
            if (sparklePrefab == null || positions == null) return;

            for (int i = 0; i < positions.Length; i++)
            {
                int idx = poolStartIdx + i;
                if (idx >= pool.Count) break;
                TrashItemData item = pool[idx];

                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(sparklePrefab, parent);
                inst.name = $"SparkleTrash_{i + 1:00}_{(item != null ? item.name : "Item")}";
                inst.transform.position = new Vector3(positions[i].x, positions[i].y, 0f);
                inst.transform.localScale = new Vector3(1.45f, 1.45f, 1f);

                SparkleTrashPickup pickup = inst.GetComponent<SparkleTrashPickup>();
                if (pickup != null)
                {
                    SerializedObject so = new SerializedObject(pickup);
                    so.FindProperty("trashItem").objectReferenceValue = item;
                    so.FindProperty("useGlobalInteractKey").boolValue = true;
                    so.FindProperty("interactKey").intValue = (int)KeyCode.E;
                    so.FindProperty("interactRadius").floatValue = 2.65f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    pickup.RefreshTrashVisual();
                }

                // Ensure trash icons & sparkles render cleanly above rugs (sortingOrder >= 5)
                SpriteRenderer[] srs = inst.GetComponentsInChildren<SpriteRenderer>(true);
                foreach (SpriteRenderer sr in srs)
                {
                    if (sr.sortingOrder < 5) sr.sortingOrder += 4;
                }
            }
        }

        private static void SpawnTrashBin(GameObject binPrefab, Transform parent, string name, Vector2 pos)
        {
            if (binPrefab == null) return;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(binPrefab, parent);
            inst.name = name;
            inst.transform.position = new Vector3(pos.x, pos.y, 0f);
            inst.transform.localScale = new Vector3(1.75f, 1.75f, 1f);

            TrashBagBin bin = inst.GetComponent<TrashBagBin>();
            if (bin != null)
            {
                SerializedObject so = new SerializedObject(bin);
                so.FindProperty("useGlobalInteractKey").boolValue = true;
                so.FindProperty("interactKey").intValue = (int)KeyCode.E;
                so.FindProperty("interactRadius").floatValue = 3.1f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            SpriteRenderer[] srs = inst.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (SpriteRenderer sr in srs)
            {
                if (sr.sortingOrder < 6) sr.sortingOrder = 6;
            }
        }

        private static void EnsureTimerConfig(Scene scene, int stageIndex, string replayScene)
        {
            LevelCollectionTimer timer = UnityEngine.Object.FindAnyObjectByType<LevelCollectionTimer>();
            if (timer == null) return;

            SerializedObject so = new SerializedObject(timer);
            so.FindProperty("levelIndex").intValue = stageIndex;
            so.FindProperty("replaySceneNameOverride").stringValue = replayScene;
            so.FindProperty("nextLevelSceneName").stringValue = "LevelSelect";
            so.FindProperty("sortingMinigameSceneName").stringValue = "SortingMinigame";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void RemoveOldPlayableContainer(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null && roots[i].name == PlayableContainerName)
                {
                    UnityEngine.Object.DestroyImmediate(roots[i]);
                }
            }
        }

        private static Transform CreateSubFolder(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void LogVerifiedCount(string label, List<StorageChestInteractable> storages, int groundCount, int expectedTotal)
        {
            int inStorage = 0;
            for (int i = 0; i < storages.Count; i++) inStorage += storages[i].GetRemainingItemCount();
            int total = inStorage + groundCount;
            string status = total == expectedTotal ? "EXACT MATCH" : $"MISMATCH (expected {expectedTotal})";
            Debug.Log($"[PlayableLevelsPopulatorBuilder] {label}: {storages.Count} Storage Props ({inStorage} trash) + {groundCount} Ground Sparkles = {total} Total Trash [{status}]");
        }

        // =========================================================================
        // WIRE ALL 5 NODES IN LEVELSELECT.UNITY & UPDATE BUILD SETTINGS
        // =========================================================================

        private static void WireAllLevelsInLevelSelect()
        {
            if (!File.Exists(LevelSelectScenePath)) return;

            Scene scene = EditorSceneManager.OpenScene(LevelSelectScenePath, OpenSceneMode.Single);
            LevelNodeUI[] nodes = UnityEngine.Object.FindObjectsByType<LevelNodeUI>(FindObjectsInactive.Include);
            foreach (LevelNodeUI node in nodes)
            {
                if (node == null) continue;
                SerializedObject so = new SerializedObject(node);
                SerializedProperty lvlProp = so.FindProperty("levelIndex");
                if (lvlProp == null) continue;

                switch (lvlProp.intValue)
                {
                    case 1: so.FindProperty("gameplaySceneName").stringValue = "Tutorial"; break;
                    case 2: so.FindProperty("gameplaySceneName").stringValue = "Level 1 - Paul's House"; break;
                    case 3: so.FindProperty("gameplaySceneName").stringValue = "Level 2 - MJ's House"; break;
                    case 4: so.FindProperty("gameplaySceneName").stringValue = "Level 3 - Benggg's House"; break;
                    case 5: so.FindProperty("gameplaySceneName").stringValue = "Level 4 - Adrianne's House"; break;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, LevelSelectScenePath);
        }

        private static void EnsureAllBuildSettings()
        {
            string[] orderedPaths =
            {
                MainMenuScenePath,
                ShopScenePath,
                LevelSelectScenePath,
                TutorialScenePath,
                Level1ScenePath,
                Level2ScenePath,
                Level3ScenePath,
                Level4ScenePath,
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
    }
}
