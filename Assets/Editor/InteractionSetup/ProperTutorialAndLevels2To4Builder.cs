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
    /// Master Builder (Paul's-House Concept Design V2):
    /// 1. Keeps Level 1: Paul's House 100% untouched.
    /// 2. Updates TrashBagBin.prefab to Plastic Black Auto-Lid Trash Bin (6 closed/open sprites + auto-lid SFX).
    /// 3. Builds Assets/PREFABS/GuardDogObstacle.prefab (and updates LeashedDog.prefab) with live Bark SFX + WOOF! popup.
    /// 4. Designs a proper Paul's-House-style Tutorial Cottage (with 4-tile Front Facade, real carpets, framed doorways,
    ///    and interactive bottom-center TutorialObjectiveGuideUI — zero floor-cluttering UI boxes).
    /// 5. Redoes Levels 2, 3, and 4 following Level 1: Paul's House's exact concept design using ONLY Provided Tilesets
    ///    (seamless floors with zero gaps, 3-tile crisp walls, framed open doorways, 4-tile Front Exterior Facade with Front Door & Windows,
    ///    red/cream carpets, TV media accent walls, and unique non-repeating house layouts).
    /// </summary>
    // Superseded auto-run by CustomLayoutsAndExperimentalBuilder
    public static class ProperTutorialAndLevels2To4Builder
    {
        private const string AutoBuildPrefKey = "SortItOut_PaulConceptBlackBinBark_v2";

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

        static ProperTutorialAndLevels2To4Builder()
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
                    Debug.Log("[ProperTutorialAndLevels2To4Builder] Scripts compiled! Save active scene and run Tools > Sort It Out > Rebuild Tutorial, Levels 2-4 (Provided Tilesets), Audio, Bin & Guard Dog.");
                    return;
                }

                EditorPrefs.SetBool(AutoBuildPrefKey, true);
                BuildAll();
            };
        }

        [MenuItem("Tools/Sort It Out/Rebuild Tutorial, Levels 2-4 (Provided Tilesets), Audio, Bin & Guard Dog")]
        public static void BuildAll()
        {
            // Prevent older superseded builders from re-running automatically
            EditorPrefs.SetBool("SortItOut_UniqueLayoutsLevels2To4_v2", true);
            EditorPrefs.SetBool("SortItOut_UnifiedHudAndLevel2_v1", true);
            EditorPrefs.SetBool("SortItOut_TrashBinAndFixes_v3", true);
            EditorPrefs.SetBool("SortItOut_HouseToHouseLevelsBuilt_v1", true);
            EditorPrefs.SetBool("SortItOut_PaulConceptAudioDogTutorial_v1", true);
            EditorPrefs.SetBool(AutoBuildPrefKey, true);

            // 1. Ensure 40 TrashItemData assets exist
            TrashCatalogExpansionBuilder.Ensure40TrashItems();

            // 2. Extract Provided Tileset props + build Plastic Black Auto-Lid Bin & Guard Dog prefabs + wire audio
            Dictionary<string, Sprite> props = ProvidedTilesetHouseLibrary.EnsureProvidedPropSprites();
            TraditionalBinAndDogPrefabBuilder.RebuildTraditionalTrashBinPrefab();
            TraditionalBinAndDogPrefabBuilder.BuildGuardDogObstaclePrefab();
            TraditionalBinAndDogPrefabBuilder.WirePrefabAndSharedSceneAudio();

            // 3. Build Proper Tutorial & Redo Levels 2, 3, 4 (Level 1 map is NEVER modified!)
            BuildTutorialScene(props);
            BuildLevel2MJsHouse(props);
            BuildLevel3BengggsHouse(props);
            BuildLevel4AdriannesHouse(props);

            // 4. Wire LevelSelect nodes & Build Settings cleanly
            WireAllLevelsInLevelSelect();
            EnsureAllBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (File.Exists(TutorialScenePath))
            {
                EditorSceneManager.OpenScene(TutorialScenePath, OpenSceneMode.Single);
            }

            Debug.Log("[ProperTutorialAndLevels2To4Builder] V2 Complete! Built Paul's-House-style Tutorial (8 trash), Level 2 (30 trash), Level 3 (35 trash), Level 4 (40 trash) using ONLY Provided Tilesets, Plastic Black Auto-Lid Trash Bin, and Barking Guard Dog!");
        }

        private static List<TrashItemData> BuildPool(int count, int categoryOffset)
        {
            return TrashCatalogExpansionBuilder.BuildBalancedTrashPool(count, categoryOffset);
        }

        private static List<List<TrashItemData>> SplitItemsForStorages(List<TrashItemData> pool, int startIdx, int totalStorageTrash, int numStorages)
        {
            List<List<TrashItemData>> buckets = new List<List<TrashItemData>>(numStorages);
            for (int i = 0; i < numStorages; i++) buckets.Add(new List<TrashItemData>());
            for (int i = 0; i < totalStorageTrash; i++)
            {
                int target = i % numStorages;
                if (startIdx + i < pool.Count)
                {
                    buckets[target].Add(pool[startIdx + i]);
                }
            }
            return buckets;
        }

        private static void SpawnSparklesFromPool(Transform root, string prefix, List<TrashItemData> pool, int startIdx, Vector2[] positions)
        {
            for (int i = 0; i < positions.Length; i++)
            {
                TrashItemData item = pool[(startIdx + i) % pool.Count];
                ProvidedTilesetHouseLibrary.SpawnGroundSparkle(root, $"{prefix}_{i + 1:00}_{item.name}", positions[i], item);
            }
        }

        // =========================================================================
        // 1. PROPER TUTORIAL LEVEL (32x22 Paul's-House Starter Cottage + 4-Tile Facade — 8 Trash)
        // =========================================================================

        private static void BuildTutorialScene(Dictionary<string, Sprite> props)
        {
            Directory.CreateDirectory("Assets/Levels");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ProvidedTilesetHouseLibrary.HouseCanvas hc = ProvidedTilesetHouseLibrary.CreateHouseCanvas(scene, props);

            // Seamless interior footprint: X = -16..15 (32 wide), Y = -10..11 (22 tall) + 4-tile Front Facade below Y=-10!
            ProvidedTilesetHouseLibrary.FillBaseHouseFloor(hc, -16, -10, 15, 11, hc.GrayDiamond);

            // Top Row (Y = 2..11): NW Cozy Red-Carpet Bedroom | N-Center Mint Bathroom | NE Paul's-Style Kitchen
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -16, 2, -6, 11, hc.RedCarpet, hc.WallPaulWhite, 3);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -5, 2, 1, 11, hc.OffWhiteBath, hc.WallMint, 3);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 2, 2, 15, 11, hc.GrayDiamond, hc.WallPaulWhite, 3);

            // Bottom Row (Y = -10..1): Open Main Living Entry Studio (X=-16..4) + Guarded Cream-Carpet Sunroom (X=5..15)
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -16, -10, 4, 1, hc.GrayDiamond, hc.WallPaulWhite, 0);
            ProvidedTilesetHouseLibrary.FillFloor(hc.FloorMap, -7, -10, -2, -7, hc.CharcoalSlate); // Entry vestibule mat!
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 5, -10, 15, 1, hc.CreamCarpet, hc.WallPaulWhite, 0);

            // Iconic 4-Tile Front Exterior Facade with Brown Front Door + 3 White Double Windows!
            ProvidedTilesetHouseLibrary.BuildOuterPerimeterAndFrontFacade(
                hc, -16, -10, 15, 11,
                -4.5f,
                new float[] { -12.0f, 3.0f, 11.0f });

            // Crisp 3-Tile Interior Horizontal Wall (wallY = 2) separating North Rooms from Studio & Sunroom
            ProvidedTilesetHouseLibrary.AddHorizontalPartition(hc, "Tut_MidHoz", -16, 15, 2, hc.WallPaulWhite, hc.GrayDiamond,
                new ProvidedTilesetHouseLibrary.DoorGap(-10, -7, false),  // Wood framed doorway to Bedroom
                new ProvidedTilesetHouseLibrary.DoorGap(-3, 0, true),     // Gray framed doorway to Bathroom
                new ProvidedTilesetHouseLibrary.DoorGap(7, 10, false));   // Open passage into Kitchen

            // Crisp Thin Vertical Room Dividers (ZERO floor gaps!)
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "Tut_TopDiv1", -5, 2, 11, hc.RedCarpet);
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "Tut_TopDiv2", 2, 2, 11, hc.GrayDiamond);
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "Tut_BotDiv", 5, -10, -2, hc.GrayDiamond,
                new ProvidedTilesetHouseLibrary.DoorGap(-6, -3)); // Wide doorway into Guarded Sunroom

            // Exact 8 trash items (4 in Storage Props + 4 Ground Sparkles; 2 per waste category!)
            List<TrashItemData> pool = BuildPool(8, 0);
            List<List<TrashItemData>> stor = SplitItemsForStorages(pool, 0, 4, 4);

            // --- NW Cozy Bedroom (-16..-6, 2..11) ---
            Transform rBed = ProvidedTilesetHouseLibrary.CreateFolder("Room_Bedroom", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "painting_city", rBed, new Vector2(-13.8f, 10.6f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "wall_clock", rBed, new Vector2(-10.5f, 10.4f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bed_red_double", rBed, new Vector2(-13.8f, 7.6f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "nightstand_dark", rBed, new Vector2(-11.4f, 8.2f), 5, true);

            GameObject tutDresser = ProvidedTilesetHouseLibrary.PlaceProp(hc, "dresser_dark", rBed, new Vector2(-8.2f, 8.4f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(tutDresser, "Bedroom Dresser", stor[0], "dresser_dark_open", props);

            ProvidedTilesetHouseLibrary.PlaceProp(hc, "vanity_white", rBed, new Vector2(-14.0f, 3.8f), 5, true);

            // --- N-Center Mint Bathroom (-5..1, 2..11) ---
            Transform rBath = ProvidedTilesetHouseLibrary.CreateFolder("Room_Bathroom", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "toilet", rBath, new Vector2(0.4f, 8.2f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_sink_light", rBath, new Vector2(-3.2f, 8.6f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_mat_mint", rBath, new Vector2(-2.0f, 4.8f), 1, false);

            // --- NE Paul's-Style Kitchen (2..15, 2..11) ---
            Transform rKit = ProvidedTilesetHouseLibrary.CreateFolder("Room_Kitchen", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "kitchen_wallcab_brown", rKit, new Vector2(7.0f, 10.5f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_round_gray", rKit, new Vector2(8.0f, 4.6f), 1, false);

            GameObject tutCounter = ProvidedTilesetHouseLibrary.PlaceProp(hc, "kitchen_counter_brown", rKit, new Vector2(7.6f, 7.8f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(tutCounter, "Kitchen Cabinets", stor[1], null, props, 2.8f);

            GameObject tutFridge = ProvidedTilesetHouseLibrary.PlaceProp(hc, "fridge_white", rKit, new Vector2(14.0f, 7.6f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(tutFridge, "Kitchen Refrigerator", stor[2], "fridge_white_open", props);

            // --- South Main Living Studio (-16..4, -10..-1) ---
            Transform rLiving = ProvidedTilesetHouseLibrary.CreateFolder("Room_LivingStudio", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.AddMediaAccentWall(hc, rLiving, "Tut_TVWall", -15, -9, -5);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_cream_dots", rLiving, new Vector2(-12.0f, -7.8f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "sofa_gray_up", rLiving, new Vector2(-12.0f, -8.8f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "dining_table_wood", rLiving, new Vector2(1.5f, -7.8f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "chair_white_down", rLiving, new Vector2(1.5f, -5.8f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "plant_broadleaf", rLiving, new Vector2(-15.0f, -8.5f), 5, true);

            // --- Guarded Sunroom & Storage Corner (5..15, -10..-1) ---
            Transform rGuard = ProvidedTilesetHouseLibrary.CreateFolder("Room_GuardedSunroom", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "plant_bushy", rGuard, new Vector2(14.8f, -8.8f), 5, true);

            GameObject tutSideboard = ProvidedTilesetHouseLibrary.PlaceProp(hc, "sideboard_brown", rGuard, new Vector2(13.8f, -2.5f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(tutSideboard, "Sunroom Cabinet", stor[3], null, props);

            // --- Ground Sparkles (4), Plastic Black Auto-Lid Trash Bin (1), Barking Guard Dog (1) ---
            Transform playable = ProvidedTilesetHouseLibrary.CreateFolder("PlayableTrashAndBins", null);
            SceneManager.MoveGameObjectToScene(playable.gameObject, scene);
            Transform sparkRoot = ProvidedTilesetHouseLibrary.CreateFolder("ScatteredGroundTrash", playable);
            Transform binRoot = ProvidedTilesetHouseLibrary.CreateFolder("TrashBins", playable);
            Transform dogRoot = ProvidedTilesetHouseLibrary.CreateFolder("GuardDogs", playable);

            Vector2[] tutSparkles =
            {
                new Vector2(-4.5f, -5.0f),   // Right in front of entry vestibule
                new Vector2(-1.5f, -2.5f),   // Center living floor
                new Vector2(-6.5f, -2.2f),   // Near hallway leading to bedroom/kitchen
                new Vector2(13.8f, -5.8f)    // Past the Guard Dog on the east side!
            };
            SpawnSparklesFromPool(sparkRoot, "TutSparkle", pool, 4, tutSparkles);

            // Black Plastic Auto-Lid Bin placed right at the central hub so player sees the lid open automatically!
            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "BlackPlasticBin_Main", new Vector2(2.6f, -2.0f));
            ProvidedTilesetHouseLibrary.SpawnGuardDog(dogRoot, "GuardDog_Tutorial", new Vector2(9.2f, -6.5f), 3.1f, 3.4f);

            ProvidedTilesetHouseLibrary.SetupGameplayCore(
                scene,
                new Vector2(-4.5f, -8.4f),
                11.0f,
                1,
                "Tutorial",
                "Level 1 - Paul's House",
                60f);
            ProvidedTilesetHouseLibrary.AddTutorialObjectiveHUD(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, TutorialScenePath);
        }

        // =========================================================================
        // 2. LEVEL 2: MJ'S HOUSE (44x32 East-West Split-Wing Ranch + 4-Tile Facade — 30 Trash)
        // =========================================================================

        private static void BuildLevel2MJsHouse(Dictionary<string, Sprite> props)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ProvidedTilesetHouseLibrary.HouseCanvas hc = ProvidedTilesetHouseLibrary.CreateHouseCanvas(scene, props);

            // Seamless interior footprint: X = -22..21 (44 wide), Y = -16..15 (32 tall) + 4-tile Front Facade below Y=-16!
            ProvidedTilesetHouseLibrary.FillBaseHouseFloor(hc, -22, -16, 21, 15, hc.GrayDiamond);

            // North Wing (Y = 3..15): Master Bedroom (RedCarpet) | Study (CreamCarpet) | Bath (OffWhite+Mint) | Kitchen (GrayDiamond)
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -22, 3, -10, 15, hc.RedCarpet, hc.WallPaulWhite, 3);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -9, 3, 0, 15, hc.CreamCarpet, hc.WallCream, 3);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 1, 3, 9, 15, hc.OffWhiteBath, hc.WallMint, 3);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 10, 3, 21, 15, hc.GrayDiamond, hc.WallPaulWhite, 3);

            // Central East-West Hallway Spine (Y = -3..2) — continuous GrayDiamond floor!
            ProvidedTilesetHouseLibrary.FillFloor(hc.FloorMap, -22, -3, 21, 2, hc.GrayDiamond);

            // South Wing (Y = -16..-4): Entry Foyer (Charcoal) | Living Lounge (GrayDiamond) | Formal Dining (WarmWood) | Utility (OffWhite)
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -22, -16, -13, -4, hc.GrayDiamond, hc.WallPaulWhite, 0);
            ProvidedTilesetHouseLibrary.FillFloor(hc.FloorMap, -20, -16, -15, -13, hc.CharcoalSlate);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -12, -16, 1, -4, hc.GrayDiamond, hc.WallPaulWhite, 0);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 2, -16, 12, -4, hc.WarmWood, hc.WallCream, 0);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 13, -16, 21, -4, hc.OffWhiteBath, hc.WallPaulWhite, 0);

            // Iconic 4-Tile Front Exterior Facade with Front Door at SW Entry + 4 White Windows!
            ProvidedTilesetHouseLibrary.BuildOuterPerimeterAndFrontFacade(
                hc, -22, -16, 21, 15,
                -17.5f,
                new float[] { -11.5f, -3.5f, 6.5f, 16.5f });

            // North Wing Vertical Dividers (ZERO gaps!)
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L2_NorthSep_1", -9, 3, 15, hc.RedCarpet);
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L2_NorthSep_2", 1, 3, 15, hc.CreamCarpet);
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L2_NorthSep_3", 10, 3, 15, hc.GrayDiamond);

            // Corridor North 3-Tile Wall (wallY = 3) with framed Paul's-House Doorways
            ProvidedTilesetHouseLibrary.AddHorizontalPartition(hc, "L2_HallNorth", -22, 21, 3, hc.WallPaulWhite, hc.GrayDiamond,
                new ProvidedTilesetHouseLibrary.DoorGap(-18, -15, false),
                new ProvidedTilesetHouseLibrary.DoorGap(-6, -3, false),
                new ProvidedTilesetHouseLibrary.DoorGap(4, 7, true),
                new ProvidedTilesetHouseLibrary.DoorGap(14, 17, false));

            // Corridor South 3-Tile Wall (wallY = -3) with framed Paul's-House Doorways
            ProvidedTilesetHouseLibrary.AddHorizontalPartition(hc, "L2_HallSouth", -22, 21, -3, hc.WallPaulWhite, hc.GrayDiamond,
                new ProvidedTilesetHouseLibrary.DoorGap(-19, -16, false),
                new ProvidedTilesetHouseLibrary.DoorGap(-7, -4, false),
                new ProvidedTilesetHouseLibrary.DoorGap(6, 9, false),
                new ProvidedTilesetHouseLibrary.DoorGap(16, 19, true));

            // South Wing Vertical Dividers (ZERO gaps!)
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L2_SouthSep_1", -12, -16, -6, hc.GrayDiamond);
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L2_SouthSep_2", 2, -16, -6, hc.WarmWood);
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L2_SouthSep_3", 13, -16, -6, hc.OffWhiteBath);

            // Exact 30 Trash = 21 in 11 Storage Props + 9 Ground Sparkles
            List<TrashItemData> pool = BuildPool(30, 1);
            List<List<TrashItemData>> stor = SplitItemsForStorages(pool, 0, 21, 11);

            // --- NW Master Suite (-22..-10, 3..15) ---
            Transform rMaster = ProvidedTilesetHouseLibrary.CreateFolder("Room_MasterSuite", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "painting_city", rMaster, new Vector2(-19.5f, 14.5f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "wall_clock", rMaster, new Vector2(-15.5f, 14.3f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bed_red_double", rMaster, new Vector2(-19.5f, 11.8f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "nightstand_dark", rMaster, new Vector2(-17.0f, 12.2f), 5, true);

            GameObject l2Wardrobe = ProvidedTilesetHouseLibrary.PlaceProp(hc, "wardrobe_dark", rMaster, new Vector2(-11.8f, 12.0f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l2Wardrobe, "Master Wardrobe", stor[0], null, props);

            GameObject l2Dresser = ProvidedTilesetHouseLibrary.PlaceProp(hc, "dresser_dark", rMaster, new Vector2(-11.8f, 5.4f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l2Dresser, "Master Dresser", stor[1], "dresser_dark_open", props);

            ProvidedTilesetHouseLibrary.PlaceProp(hc, "vanity_white", rMaster, new Vector2(-20.0f, 5.4f), 5, true);

            // --- N-Center Study (-9..0, 3..15) ---
            Transform rStudy = ProvidedTilesetHouseLibrary.CreateFolder("Room_Study", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "painting_hills", rStudy, new Vector2(-4.5f, 14.5f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bed_white_single", rStudy, new Vector2(-1.4f, 11.8f), 5, true);

            GameObject l2Bookcase = ProvidedTilesetHouseLibrary.PlaceProp(hc, "bookcase_brown", rStudy, new Vector2(-6.8f, 12.0f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l2Bookcase, "Study Bookcase", stor[2], null, props);

            GameObject l2Desk = ProvidedTilesetHouseLibrary.PlaceProp(hc, "drawer_desk_brown", rStudy, new Vector2(-6.8f, 6.8f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l2Desk, "Study Desk Drawers", stor[3], null, props);

            ProvidedTilesetHouseLibrary.PlaceProp(hc, "floor_lamp_wood", rStudy, new Vector2(-1.0f, 6.0f), 5, true);

            // --- NE Mint Bathroom (1..9, 3..15) ---
            Transform rBath = ProvidedTilesetHouseLibrary.CreateFolder("Room_Bathroom", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_mat_blue", rBath, new Vector2(5.2f, 8.6f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bathtub_water", rBath, new Vector2(3.8f, 12.6f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "toilet", rBath, new Vector2(8.0f, 12.2f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_sink_light", rBath, new Vector2(3.0f, 6.0f), 5, true);

            GameObject l2BathCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_cab_low_white", rBath, new Vector2(8.0f, 6.0f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l2BathCab, "Bathroom Cabinet", stor[4], null, props);

            // --- Far-NE Kitchen (10..21, 3..15) ---
            Transform rKitchen = ProvidedTilesetHouseLibrary.CreateFolder("Room_Kitchen", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "kitchen_wallcab_brown", rKitchen, new Vector2(15.5f, 14.5f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_round_gray", rKitchen, new Vector2(15.5f, 7.6f), 1, false);

            GameObject l2KitchenU = ProvidedTilesetHouseLibrary.PlaceProp(hc, "kitchen_u_brown", rKitchen, new Vector2(15.5f, 11.4f), 5, true, new Vector2(9.2f, 2.8f), new Vector2(0f, -0.5f));
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l2KitchenU, "Kitchen Cabinets", stor[5], null, props, 2.9f);

            GameObject l2Fridge = ProvidedTilesetHouseLibrary.PlaceProp(hc, "fridge_white", rKitchen, new Vector2(20.6f, 6.8f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l2Fridge, "Kitchen Refrigerator", stor[6], "fridge_white_open", props);

            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bistro_table_light", rKitchen, new Vector2(12.2f, 6.0f), 5, true);

            // --- SW Entry Foyer (-22..-13, -16..-6) ---
            Transform rFoyer = ProvidedTilesetHouseLibrary.CreateFolder("Room_EntryFoyer", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_round_cream", rFoyer, new Vector2(-17.5f, -10.5f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "plant_bamboo", rFoyer, new Vector2(-21.0f, -8.0f), 5, true);

            GameObject l2FoyerCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "sideboard_white", rFoyer, new Vector2(-14.4f, -8.4f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l2FoyerCab, "Foyer Sideboard", stor[7], null, props);

            // --- S-Center Living Lounge (-12..1, -16..-6) with Paul's-House TV Media Wall! ---
            Transform rLiving = ProvidedTilesetHouseLibrary.CreateFolder("Room_LivingLounge", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.AddMediaAccentWall(hc, rLiving, "L2_TVWall", -4, 0, -9);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_red_stripe", rLiving, new Vector2(-5.5f, -12.0f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "fireplace_stone", rLiving, new Vector2(-10.2f, -8.2f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "sofa_gray_up", rLiving, new Vector2(-5.5f, -14.6f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "coffee_table_white", rLiving, new Vector2(-5.5f, -11.6f), 5, true);

            GameObject l2MediaCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "media_cab_white", rLiving, new Vector2(-10.0f, -14.2f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l2MediaCab, "Living Media Cabinet", stor[8], null, props);

            // --- SE Formal Dining (2..12, -16..-6) ---
            Transform rDining = ProvidedTilesetHouseLibrary.CreateFolder("Room_FormalDining", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "dining_table_wood", rDining, new Vector2(7.2f, -11.4f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "chair_white_down", rDining, new Vector2(7.2f, -9.2f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "chair_white_up", rDining, new Vector2(7.2f, -13.6f), 5, true);

            GameObject l2Credenza = ProvidedTilesetHouseLibrary.PlaceProp(hc, "credenza_brown", rDining, new Vector2(10.8f, -14.0f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l2Credenza, "Dining Credenza", stor[9], null, props);

            // --- Far-SE Utility Room (13..21, -16..-6) ---
            Transform rUtil = ProvidedTilesetHouseLibrary.CreateFolder("Room_Utility", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "wardrobe_white", rUtil, new Vector2(19.8f, -9.0f), 5, true);

            GameObject l2LowCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "lowcab_white", rUtil, new Vector2(16.0f, -14.4f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l2LowCab, "Utility Drawer Cabinet", stor[10], null, props);

            // --- Ground Sparkles (9), Plastic Black Auto-Lid Trash Bins (3), Barking Guard Dog (1) ---
            Transform playable = ProvidedTilesetHouseLibrary.CreateFolder("PlayableTrashAndBins", null);
            SceneManager.MoveGameObjectToScene(playable.gameObject, scene);
            Transform sparkRoot = ProvidedTilesetHouseLibrary.CreateFolder("ScatteredGroundTrash", playable);
            Transform binRoot = ProvidedTilesetHouseLibrary.CreateFolder("TrashBins", playable);
            Transform dogRoot = ProvidedTilesetHouseLibrary.CreateFolder("GuardDogs", playable);

            Vector2[] l2Sparkles =
            {
                new Vector2(-16.5f, 8.2f),
                new Vector2(-4.0f, 9.8f),
                new Vector2(5.2f, 8.8f),
                new Vector2(15.5f, 7.6f),
                new Vector2(-15.5f, -0.5f),
                new Vector2(8.0f, -0.5f),
                new Vector2(-17.5f, -11.0f),
                new Vector2(4.2f, -14.0f),
                new Vector2(19.5f, -13.0f)
            };
            SpawnSparklesFromPool(sparkRoot, "L2_Sparkle", pool, 21, l2Sparkles);

            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L2_Bin_WestHall", new Vector2(-11.2f, -0.5f));
            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L2_Bin_CenterHall", new Vector2(1.2f, -0.5f));
            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L2_Bin_EastHall", new Vector2(12.2f, -0.5f));

            ProvidedTilesetHouseLibrary.SpawnGuardDog(dogRoot, "L2_GuardDog_Living", new Vector2(-1.2f, -12.8f), 3.3f, 3.8f);

            ProvidedTilesetHouseLibrary.SetupGameplayCore(
                scene,
                new Vector2(-17.5f, -14.0f),
                11.5f,
                3,
                "Level 2 - MJ's House",
                "Level 3 - Benggg's House",
                60f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level2ScenePath);
        }

        // =========================================================================
        // 3. LEVEL 3: BENGGG'S HOUSE (52x36 Right-Entry Courtyard Loop + 4-Tile Facade — 35 Trash)
        // =========================================================================

        private static void BuildLevel3BengggsHouse(Dictionary<string, Sprite> props)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ProvidedTilesetHouseLibrary.HouseCanvas hc = ProvidedTilesetHouseLibrary.CreateHouseCanvas(scene, props);

            // Seamless interior footprint: X = -26..25 (52 wide), Y = -18..17 (36 tall) + 4-tile Front Facade below Y=-18!
            ProvidedTilesetHouseLibrary.FillBaseHouseFloor(hc, -26, -18, 25, 17, hc.GrayDiamond);

            // Top Row (Y = 7..17): NW Master (RedCarpet) | N Dining (WarmWood) | NE Kitchen (GrayDiamond)
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -26, 7, -11, 17, hc.RedCarpet, hc.WallPaulWhite, 3);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -10, 7, 11, 17, hc.WarmWood, hc.WallCream, 3);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 12, 7, 25, 17, hc.GrayDiamond, hc.WallPaulWhite, 3);

            // Middle Row (Y = -5..6): West Study (DarkWood) | Center Atrium Loop (StoneBrick) | East Bath (OffWhite+Mint)
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -26, -5, -11, 6, hc.DarkWood, hc.WainscotDark, 0);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -10, -5, 11, 6, hc.StoneBrick, hc.WallPaulWhite, 0);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 12, -5, 25, 6, hc.OffWhiteBath, hc.WallMint, 0);

            // Bottom Row (Y = -18..-6): SW Twin Guest (CreamCarpet) | S Family Lounge (GrayDiamond) | SE Front Entry Veranda (Charcoal+Gray)
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -26, -18, -11, -6, hc.CreamCarpet, hc.WallPaulWhite, 0);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -10, -18, 11, -6, hc.GrayDiamond, hc.WallPaulWhite, 0);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 12, -18, 25, -6, hc.GrayDiamond, hc.WallPaulWhite, 0);
            ProvidedTilesetHouseLibrary.FillFloor(hc.FloorMap, 16, -18, 22, -14, hc.CharcoalSlate);

            // Iconic 4-Tile Front Exterior Facade with Front Door on the BOTTOM-RIGHT (x = 19.0) + 5 White Windows!
            ProvidedTilesetHouseLibrary.BuildOuterPerimeterAndFrontFacade(
                hc, -26, -18, 25, 17,
                19.0f,
                new float[] { -21.0f, -13.0f, -3.0f, 5.5f, 13.0f });

            // Crisp 3-Tile Interior Horizontal Walls (wallY = 7 & wallY = -6) with Framed Open Doorways!
            ProvidedTilesetHouseLibrary.AddHorizontalPartition(hc, "L3_HozTop", -26, 25, 7, hc.WallPaulWhite, hc.StoneBrick,
                new ProvidedTilesetHouseLibrary.DoorGap(-20, -17, false),
                new ProvidedTilesetHouseLibrary.DoorGap(-1, 2, false),
                new ProvidedTilesetHouseLibrary.DoorGap(17, 20, true));

            ProvidedTilesetHouseLibrary.AddHorizontalPartition(hc, "L3_HozBot", -26, 25, -6, hc.WallPaulWhite, hc.GrayDiamond,
                new ProvidedTilesetHouseLibrary.DoorGap(-20, -17, false),
                new ProvidedTilesetHouseLibrary.DoorGap(-1, 2, false),
                new ProvidedTilesetHouseLibrary.DoorGap(17, 20, false));

            // Crisp Thin Vertical Dividers (wallX = -10 & wallX = 12) — ZERO floor gaps!
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L3_VertLeft", -10, -18, 17, hc.StoneBrick,
                new ProvidedTilesetHouseLibrary.DoorGap(-15, -12),
                new ProvidedTilesetHouseLibrary.DoorGap(-2, 1),
                new ProvidedTilesetHouseLibrary.DoorGap(10, 13));

            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L3_VertRight", 12, -18, 17, hc.GrayDiamond,
                new ProvidedTilesetHouseLibrary.DoorGap(-15, -12),
                new ProvidedTilesetHouseLibrary.DoorGap(-2, 1),
                new ProvidedTilesetHouseLibrary.DoorGap(10, 13));

            // Exact 35 Trash = 24 in 13 Storage Props + 11 Ground Sparkles
            List<TrashItemData> pool = BuildPool(35, 2);
            List<List<TrashItemData>> stor = SplitItemsForStorages(pool, 0, 24, 13);

            // --- SE Right-Side Entry Hall (12..25, -18..-9) [Spawn Point!] ---
            Transform rEntry = ProvidedTilesetHouseLibrary.CreateFolder("Room_RightEntry", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_round_cream", rEntry, new Vector2(19.0f, -12.0f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bench_white", rEntry, new Vector2(23.2f, -16.4f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "plant_bamboo", rEntry, new Vector2(13.2f, -16.4f), 5, true);

            GameObject l3EntryCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "sideboard_med", rEntry, new Vector2(15.2f, -10.6f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l3EntryCab, "Entry Hall Sideboard", stor[0], null, props);

            // --- Central Atrium Loop (-10..11, -5..3) ---
            Transform rAtrium = ProvidedTilesetHouseLibrary.CreateFolder("Room_CentralAtrium", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_oval_cream", rAtrium, new Vector2(1.0f, -1.0f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bistro_table_dark", rAtrium, new Vector2(1.0f, -1.0f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "plant_broadleaf", rAtrium, new Vector2(-7.2f, 2.4f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "plant_bushy", rAtrium, new Vector2(10.0f, -4.0f), 5, true);

            // --- NE Chef's Kitchen (12..25, 7..17) ---
            Transform rKitchen = ProvidedTilesetHouseLibrary.CreateFolder("Room_ChefKitchen", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "kitchen_wallcab_tan", rKitchen, new Vector2(18.5f, 16.5f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_round_gray", rKitchen, new Vector2(18.5f, 9.6f), 1, false);

            GameObject l3KitchenU = ProvidedTilesetHouseLibrary.PlaceProp(hc, "kitchen_u_tan", rKitchen, new Vector2(18.5f, 13.4f), 5, true, new Vector2(9.2f, 2.8f), new Vector2(0f, -0.5f));
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l3KitchenU, "Kitchen Counter Cabinets", stor[1], null, props, 2.9f);

            GameObject l3FridgeSteel = ProvidedTilesetHouseLibrary.PlaceProp(hc, "fridge_stainless", rKitchen, new Vector2(24.6f, 9.2f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l3FridgeSteel, "Steel Double Fridge", stor[2], "fridge_stainless_open", props);

            GameObject l3PantryCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "lowcab_med", rKitchen, new Vector2(14.5f, 8.8f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l3PantryCab, "Pantry Cabinet", stor[3], null, props);

            // --- North Formal Dining (-10..11, 7..17) ---
            Transform rDining = ProvidedTilesetHouseLibrary.CreateFolder("Room_NorthDining", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "fireplace_brick", rDining, new Vector2(1.0f, 14.0f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "painting_sunset", rDining, new Vector2(-4.5f, 16.2f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "dining_table_wood", rDining, new Vector2(-4.5f, 11.2f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "chair_white_down", rDining, new Vector2(-4.5f, 13.2f), 5, true);

            GameObject l3Credenza = ProvidedTilesetHouseLibrary.PlaceProp(hc, "credenza_brown", rDining, new Vector2(-6.8f, 14.4f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l3Credenza, "Dining Credenza", stor[4], null, props);

            GameObject l3DiningCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "sideboard_brown", rDining, new Vector2(8.2f, 14.4f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l3DiningCab, "Banquet Sideboard", stor[5], null, props);

            // --- NW Master Suite (-26..-11, 7..17) ---
            Transform rMaster = ProvidedTilesetHouseLibrary.CreateFolder("Room_MasterSuite", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "painting_city", rMaster, new Vector2(-23.4f, 16.4f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bed_red_double", rMaster, new Vector2(-23.4f, 13.6f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "nightstand_dark", rMaster, new Vector2(-20.8f, 14.2f), 5, true);

            GameObject l3Dresser = ProvidedTilesetHouseLibrary.PlaceProp(hc, "dresser_dark", rMaster, new Vector2(-17.8f, 14.0f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l3Dresser, "Master Dresser", stor[6], "dresser_dark_open", props);

            GameObject l3Wardrobe = ProvidedTilesetHouseLibrary.PlaceProp(hc, "wardrobe_dark", rMaster, new Vector2(-13.8f, 13.8f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l3Wardrobe, "Master Wardrobe", stor[7], null, props);

            ProvidedTilesetHouseLibrary.PlaceProp(hc, "vanity_dark", rMaster, new Vector2(-24.0f, 8.8f), 5, true);

            // --- West Study & Library (-26..-11, -5..3) ---
            Transform rLib = ProvidedTilesetHouseLibrary.CreateFolder("Room_WestLibrary", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_red_dots", rLib, new Vector2(-18.0f, -1.0f), 1, false);

            GameObject l3Book1 = ProvidedTilesetHouseLibrary.PlaceProp(hc, "bookcase_brown", rLib, new Vector2(-24.0f, 1.8f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l3Book1, "West Library Bookcase", stor[8], null, props);

            GameObject l3Desk = ProvidedTilesetHouseLibrary.PlaceProp(hc, "desk_brown", rLib, new Vector2(-18.5f, 2.0f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l3Desk, "Author's Study Desk", stor[9], null, props);

            ProvidedTilesetHouseLibrary.PlaceProp(hc, "armchair_beige", rLib, new Vector2(-13.5f, -3.8f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "floor_lamp_tripod", rLib, new Vector2(-24.8f, -3.6f), 5, true);

            // --- SW Twin Guest Room (-26..-11, -18..-9) ---
            Transform rGuest = ProvidedTilesetHouseLibrary.CreateFolder("Room_GuestTwin", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bed_blue_single", rGuest, new Vector2(-24.2f, -11.2f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bed_blue_single", rGuest, new Vector2(-13.0f, -11.2f), 5, true);

            GameObject l3GuestDresser = ProvidedTilesetHouseLibrary.PlaceProp(hc, "dresser_tan", rGuest, new Vector2(-23.5f, -16.2f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l3GuestDresser, "Guest Room Dresser", stor[10], "dresser_tan_open", props);

            // --- South Family Lounge (-10..11, -18..-9) with Paul's-House TV Media Wall! ---
            Transform rLounge = ProvidedTilesetHouseLibrary.CreateFolder("Room_SouthLounge", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.AddMediaAccentWall(hc, rLounge, "L3_TVWall", 4, 9, -11);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_red_stripe", rLounge, new Vector2(6.8f, -14.2f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "sofa_beige_up", rLounge, new Vector2(6.8f, -16.4f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "coffee_table_brown", rLounge, new Vector2(6.8f, -13.6f), 5, true);

            GameObject l3Media = ProvidedTilesetHouseLibrary.PlaceProp(hc, "media_cab_brown", rLounge, new Vector2(-7.2f, -11.0f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l3Media, "Media Center Cabinet", stor[11], null, props);

            // --- East Spa Bathroom (12..25, -5..3) ---
            Transform rBath = ProvidedTilesetHouseLibrary.CreateFolder("Room_SpaBath", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_mat_sage", rBath, new Vector2(18.5f, -1.0f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bathtub_water", rBath, new Vector2(22.5f, 2.2f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "toilet", rBath, new Vector2(24.0f, -3.4f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_sink_dark", rBath, new Vector2(14.5f, -3.8f), 5, true);

            GameObject l3BathCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_cab_low_wood", rBath, new Vector2(14.5f, 2.0f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l3BathCab, "Spa Vanity Cabinet", stor[12], null, props);

            // --- Ground Sparkles (11), Plastic Black Auto-Lid Trash Bins (4), Barking Guard Dogs (2) ---
            Transform playable = ProvidedTilesetHouseLibrary.CreateFolder("PlayableTrashAndBins", null);
            SceneManager.MoveGameObjectToScene(playable.gameObject, scene);
            Transform sparkRoot = ProvidedTilesetHouseLibrary.CreateFolder("ScatteredGroundTrash", playable);
            Transform binRoot = ProvidedTilesetHouseLibrary.CreateFolder("TrashBins", playable);
            Transform dogRoot = ProvidedTilesetHouseLibrary.CreateFolder("GuardDogs", playable);

            Vector2[] l3Sparkles =
            {
                new Vector2(22.0f, -11.5f),
                new Vector2(21.5f, 10.5f),
                new Vector2(1.0f, 10.5f),
                new Vector2(-18.5f, 10.0f),
                new Vector2(-17.5f, -2.5f),
                new Vector2(-18.5f, -14.5f),
                new Vector2(-1.5f, -12.5f),
                new Vector2(19.0f, -1.5f),
                new Vector2(-4.0f, 1.5f),
                new Vector2(6.0f, -3.0f),
                new Vector2(9.5f, 9.0f)
            };
            SpawnSparklesFromPool(sparkRoot, "L3_Sparkle", pool, 24, l3Sparkles);

            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L3_Bin_Entry", new Vector2(16.0f, -15.5f));
            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L3_Bin_AtriumNorth", new Vector2(-5.2f, 2.2f));
            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L3_Bin_WestLibrary", new Vector2(-13.5f, 1.8f));
            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L3_Bin_AtriumSouth", new Vector2(6.5f, -3.5f));

            ProvidedTilesetHouseLibrary.SpawnGuardDog(dogRoot, "L3_GuardDog_NorthDining", new Vector2(6.0f, 11.2f), 3.2f, 3.9f);
            ProvidedTilesetHouseLibrary.SpawnGuardDog(dogRoot, "L3_GuardDog_SouthLounge", new Vector2(-4.2f, -15.2f), 3.3f, 3.9f);

            ProvidedTilesetHouseLibrary.SetupGameplayCore(
                scene,
                new Vector2(19.0f, -15.8f),
                11.5f,
                4,
                "Level 3 - Benggg's House",
                "Level 4 - Adrianne's House",
                60f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level3ScenePath);
        }

        // =========================================================================
        // 4. LEVEL 4: ADRIANNE'S HOUSE (58x40 Far-Left T-Gallery Estate + 4-Tile Facade — 40 Trash)
        // =========================================================================

        private static void BuildLevel4AdriannesHouse(Dictionary<string, Sprite> props)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ProvidedTilesetHouseLibrary.HouseCanvas hc = ProvidedTilesetHouseLibrary.CreateHouseCanvas(scene, props);

            // Seamless interior footprint: X = -29..28 (58 wide), Y = -20..19 (40 tall) + 4-tile Front Facade below Y=-20!
            ProvidedTilesetHouseLibrary.FillBaseHouseFloor(hc, -29, -20, 28, 19, hc.GrayDiamond);

            // West North Rooms (Y = 6..19): NW Master Suite (RedCarpet) | N-Center Library (DarkWood)
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -29, 6, -15, 19, hc.RedCarpet, hc.WallPaulWhite, 3);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -14, 6, 0, 19, hc.DarkWood, hc.WainscotDark, 3);

            // Central T-Gallery (West Horizontal Y=-4..5 + East Vertical Spine X=1..8)
            ProvidedTilesetHouseLibrary.FillFloor(hc.FloorMap, -29, -4, 8, 5, hc.StoneBrick);
            ProvidedTilesetHouseLibrary.FillFloor(hc.FloorMap, 1, -20, 8, 19, hc.StoneBrick);

            // West South Rooms (Y = -20..-5): SW Front Entry & Cinema (GrayDiamond + Charcoal entry!) | S Conservatory (WarmWood)
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -29, -20, -15, -5, hc.GrayDiamond, hc.WallPaulWhite, 0);
            ProvidedTilesetHouseLibrary.FillFloor(hc.FloorMap, -26, -20, -21, -17, hc.CharcoalSlate);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, -14, -20, 0, -5, hc.WarmWood, hc.WallSage, 0);

            // East Grand Wings (X = 9..28): NE Chef Kitchen | East Banquet Hall | SE Guest Suite (CreamCarpet) | Far-SE Spa Bath (OffWhite+Mint)
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 9, 8, 28, 19, hc.GrayDiamond, hc.WallPaulWhite, 3);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 9, -5, 28, 7, hc.WarmWood, hc.WallCream, 0);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 9, -20, 18, -6, hc.CreamCarpet, hc.WallPaulWhite, 0);
            ProvidedTilesetHouseLibrary.PaintRoom(hc, 19, -20, 28, -6, hc.OffWhiteBath, hc.WallMint, 0);

            // Iconic 4-Tile Front Exterior Facade with Front Door on the FAR-LEFT (x = -23.5) + 6 White Windows!
            ProvidedTilesetHouseLibrary.BuildOuterPerimeterAndFrontFacade(
                hc, -29, -20, 28, 19,
                -23.5f,
                new float[] { -17.5f, -9.5f, -2.5f, 12.5f, 19.5f, 25.0f });

            // West Gallery 3-Tile Horizontal Walls (wallY = 6 & wallY = -5) with framed doorways
            ProvidedTilesetHouseLibrary.AddHorizontalPartition(hc, "L4_WestGalleryNorth", -29, 0, 6, hc.WallPaulWhite, hc.StoneBrick,
                new ProvidedTilesetHouseLibrary.DoorGap(-24, -21, false),
                new ProvidedTilesetHouseLibrary.DoorGap(-9, -6, false));

            ProvidedTilesetHouseLibrary.AddHorizontalPartition(hc, "L4_WestGallerySouth", -29, 0, -5, hc.WallPaulWhite, hc.StoneBrick,
                new ProvidedTilesetHouseLibrary.DoorGap(-24, -21, false),
                new ProvidedTilesetHouseLibrary.DoorGap(-9, -6, false));

            // West Vertical Dividers (ZERO floor gaps!)
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L4_NorthLeftDiv", -14, 6, 19, hc.DarkWood,
                new ProvidedTilesetHouseLibrary.DoorGap(11, 14));
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L4_SouthLeftDiv", -14, -20, -8, hc.GrayDiamond,
                new ProvidedTilesetHouseLibrary.DoorGap(-15, -12));

            // Spine Vertical Walls (wallX = 1 & wallX = 9)
            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L4_SpineWest", 1, -20, 19, hc.StoneBrick,
                new ProvidedTilesetHouseLibrary.DoorGap(-15, -12),
                new ProvidedTilesetHouseLibrary.DoorGap(-2, 1),
                new ProvidedTilesetHouseLibrary.DoorGap(11, 14));

            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L4_SpineEast", 9, -20, 19, hc.StoneBrick,
                new ProvidedTilesetHouseLibrary.DoorGap(-15, -12),
                new ProvidedTilesetHouseLibrary.DoorGap(-2, 1),
                new ProvidedTilesetHouseLibrary.DoorGap(11, 14));

            // East Wings 3-Tile Horizontal Walls (wallY = 8 & wallY = -6)
            ProvidedTilesetHouseLibrary.AddHorizontalPartition(hc, "L4_EastHozTop", 9, 28, 8, hc.WallPaulWhite, hc.WarmWood,
                new ProvidedTilesetHouseLibrary.DoorGap(16, 19, false));

            ProvidedTilesetHouseLibrary.AddHorizontalPartition(hc, "L4_EastHozBot", 9, 28, -6, hc.WallPaulWhite, hc.WarmWood,
                new ProvidedTilesetHouseLibrary.DoorGap(22, 25, true));

            ProvidedTilesetHouseLibrary.AddVerticalPartition(hc, "L4_SE_GuestBathDiv", 19, -20, -9, hc.OffWhiteBath,
                new ProvidedTilesetHouseLibrary.DoorGap(-16, -13));

            // Exact 40 Trash = 28 in 15 Storage Props + 12 Ground Sparkles
            List<TrashItemData> pool = BuildPool(40, 3);
            List<List<TrashItemData>> stor = SplitItemsForStorages(pool, 0, 28, 15);

            // --- West Gallery (-29..0, -4..2) ---
            Transform rWestHall = ProvidedTilesetHouseLibrary.CreateFolder("Room_WestGallery", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_runner_cream", rWestHall, new Vector2(-21.0f, -1.0f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_runner_cream", rWestHall, new Vector2(-9.0f, -1.0f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "plant_bamboo", rWestHall, new Vector2(-15.5f, 1.4f), 5, true);

            GameObject l4HallCredenza = ProvidedTilesetHouseLibrary.PlaceProp(hc, "credenza_white", rWestHall, new Vector2(-2.2f, 1.2f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l4HallCredenza, "Gallery Credenza", stor[0], null, props);

            // --- NW Master Suite (-29..-15, 6..19) ---
            Transform rMaster = ProvidedTilesetHouseLibrary.CreateFolder("Room_NW_MasterSuite", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "painting_city", rMaster, new Vector2(-26.2f, 18.4f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bed_white_double", rMaster, new Vector2(-26.2f, 15.6f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "nightstand_white", rMaster, new Vector2(-23.5f, 16.2f), 5, true);

            GameObject l4MastWard = ProvidedTilesetHouseLibrary.PlaceProp(hc, "wardrobe_white", rMaster, new Vector2(-16.8f, 15.6f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l4MastWard, "Master White Wardrobe", stor[1], null, props);

            GameObject l4MastDress = ProvidedTilesetHouseLibrary.PlaceProp(hc, "dresser_white", rMaster, new Vector2(-20.4f, 16.0f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l4MastDress, "Master White Dresser", stor[2], "dresser_white_open", props);

            ProvidedTilesetHouseLibrary.PlaceProp(hc, "vanity_white", rMaster, new Vector2(-27.0f, 8.8f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "tall_mirror", rMaster, new Vector2(-16.2f, 8.2f), 5, true);

            // --- N-Center Grand Library (-14..0, 6..19) ---
            Transform rLib = ProvidedTilesetHouseLibrary.CreateFolder("Room_NorthLibrary", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_red_dots", rLib, new Vector2(-6.5f, 11.5f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "fireplace_brick", rLib, new Vector2(-6.5f, 16.0f), 5, true);

            GameObject l4BookDark = ProvidedTilesetHouseLibrary.PlaceProp(hc, "bookcase_brown", rLib, new Vector2(-11.0f, 16.0f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l4BookDark, "Library Archive Bookcase", stor[3], null, props);

            GameObject l4BookMed = ProvidedTilesetHouseLibrary.PlaceProp(hc, "bookcase_med", rLib, new Vector2(-2.2f, 16.0f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l4BookMed, "Study Reference Shelf", stor[4], null, props);

            GameObject l4LibDesk = ProvidedTilesetHouseLibrary.PlaceProp(hc, "drawer_desk_med", rLib, new Vector2(-11.2f, 8.4f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l4LibDesk, "Executive Desk", stor[5], null, props);

            // --- SW Entry & Cinema Lounge (-29..-15, -20..-8) with Paul's-House TV Media Wall! ---
            Transform rCinema = ProvidedTilesetHouseLibrary.CreateFolder("Room_SW_CinemaEntry", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.AddMediaAccentWall(hc, rCinema, "L4_CinemaTV", -20, -16, -11);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_red_stripe", rCinema, new Vector2(-18.2f, -14.2f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "sofa_gray_up", rCinema, new Vector2(-18.2f, -18.2f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "coffee_table_white", rCinema, new Vector2(-18.2f, -14.0f), 5, true);

            GameObject l4CineMedia = ProvidedTilesetHouseLibrary.PlaceProp(hc, "media_cab_white", rCinema, new Vector2(-26.8f, -10.8f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l4CineMedia, "Cinema Media Cabinet", stor[6], null, props);

            // --- S-Center Conservatory (-14..0, -20..-8) ---
            Transform rCons = ProvidedTilesetHouseLibrary.CreateFolder("Room_SouthConservatory", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_cream_dots", rCons, new Vector2(-6.5f, -13.5f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "sofa_beige_down", rCons, new Vector2(-11.0f, -10.2f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bistro_table_light", rCons, new Vector2(-2.2f, -18.0f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "plant_broadleaf", rCons, new Vector2(-1.8f, -9.8f), 5, true);

            GameObject l4ConsCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "sideboard_brown", rCons, new Vector2(-11.0f, -17.6f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l4ConsCab, "Conservatory Sideboard", stor[7], null, props);

            // --- East Grand Spine (1..8, -20..19) ---
            Transform rSpine = ProvidedTilesetHouseLibrary.CreateFolder("Room_GrandSpine", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "stairs_wood", rSpine, new Vector2(5.0f, 16.5f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "plant_bushy", rSpine, new Vector2(2.6f, -18.6f), 5, true);

            GameObject l4SpineLow = ProvidedTilesetHouseLibrary.PlaceProp(hc, "low_bookcase_white", rSpine, new Vector2(5.6f, -18.6f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l4SpineLow, "Hallway Bookcase", stor[8], null, props);

            // --- NE Chef's Kitchen & Pantry (9..28, 8..19) ---
            Transform rKitchen = ProvidedTilesetHouseLibrary.CreateFolder("Room_NE_GrandKitchen", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "kitchen_wallcab_white", rKitchen, new Vector2(16.0f, 18.5f), 4, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "rug_round_gray", rKitchen, new Vector2(16.0f, 11.4f), 1, false);

            GameObject l4KitU = ProvidedTilesetHouseLibrary.PlaceProp(hc, "kitchen_u_white", rKitchen, new Vector2(16.0f, 15.4f), 5, true, new Vector2(9.2f, 2.8f), new Vector2(0f, -0.5f));
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l4KitU, "Main Kitchen Cabinets", stor[9], null, props, 2.9f);

            GameObject l4FridgeS = ProvidedTilesetHouseLibrary.PlaceProp(hc, "fridge_stainless", rKitchen, new Vector2(24.0f, 15.6f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l4FridgeS, "Chef's Double Fridge", stor[10], "fridge_stainless_open", props);

            GameObject l4PantryLow = ProvidedTilesetHouseLibrary.PlaceProp(hc, "lowcab_white", rKitchen, new Vector2(26.5f, 10.6f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l4PantryLow, "Walk-In Pantry Cabinet", stor[11], null, props);

            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bistro_table_dark", rKitchen, new Vector2(11.5f, 10.5f), 5, true);

            // --- East Banquet Hall (9..28, -5..4) ---
            Transform rBanq = ProvidedTilesetHouseLibrary.CreateFolder("Room_EastBanquet", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "fireplace_stone", rBanq, new Vector2(27.0f, 2.8f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "dining_table_wood", rBanq, new Vector2(14.5f, -0.5f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "dining_table_wood", rBanq, new Vector2(21.5f, -0.5f), 5, true);

            GameObject l4BanqCred = ProvidedTilesetHouseLibrary.PlaceProp(hc, "credenza_med", rBanq, new Vector2(12.2f, 2.8f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l4BanqCred, "Banquet Silverware Credenza", stor[12], null, props);

            // --- SE Guest Suite (9..18, -20..-9) ---
            Transform rGuest = ProvidedTilesetHouseLibrary.CreateFolder("Room_SE_GuestSuite", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bed_dark_double", rGuest, new Vector2(12.2f, -10.2f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "nightstand_dark", rGuest, new Vector2(14.4f, -10.2f), 5, true);

            GameObject l4GuestWard = ProvidedTilesetHouseLibrary.PlaceProp(hc, "wardrobe_dark", rGuest, new Vector2(16.6f, -10.0f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l4GuestWard, "Guest Wardrobe", stor[13], null, props);

            // --- Far-SE Spa Bath (19..28, -20..-9) ---
            Transform rSpa = ProvidedTilesetHouseLibrary.CreateFolder("Room_SE_SpaBath", hc.PropsRoot);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_mat_mint", rSpa, new Vector2(24.0f, -14.2f), 1, false);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bathtub_water", rSpa, new Vector2(25.8f, -18.2f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_sink_dark", rSpa, new Vector2(26.2f, -10.6f), 5, true);
            ProvidedTilesetHouseLibrary.PlaceProp(hc, "toilet", rSpa, new Vector2(21.0f, -18.2f), 5, true);

            GameObject l4SpaCab = ProvidedTilesetHouseLibrary.PlaceProp(hc, "bath_cab_tall_white", rSpa, new Vector2(21.4f, -10.4f), 5, true);
            ProvidedTilesetHouseLibrary.MakeStorageInteractable(l4SpaCab, "Spa Supply Cabinet", stor[14], null, props);

            // --- Ground Sparkles (12), Plastic Black Auto-Lid Trash Bins (5), Barking Guard Dogs (2) ---
            Transform playable = ProvidedTilesetHouseLibrary.CreateFolder("PlayableTrashAndBins", null);
            SceneManager.MoveGameObjectToScene(playable.gameObject, scene);
            Transform sparkRoot = ProvidedTilesetHouseLibrary.CreateFolder("ScatteredGroundTrash", playable);
            Transform binRoot = ProvidedTilesetHouseLibrary.CreateFolder("TrashBins", playable);
            Transform dogRoot = ProvidedTilesetHouseLibrary.CreateFolder("GuardDogs", playable);

            Vector2[] l4Sparkles =
            {
                new Vector2(-18.0f, -1.5f),
                new Vector2(-21.5f, 12.8f),
                new Vector2(-6.5f, 12.2f),
                new Vector2(-26.2f, -15.0f),
                new Vector2(-6.5f, -14.5f),
                new Vector2(5.0f, 9.0f),
                new Vector2(5.0f, -9.0f),
                new Vector2(18.5f, 11.4f),
                new Vector2(25.5f, 14.5f),
                new Vector2(11.5f, -3.5f),
                new Vector2(14.5f, -17.6f),
                new Vector2(24.0f, -12.6f)
            };
            SpawnSparklesFromPool(sparkRoot, "L4_Sparkle", pool, 28, l4Sparkles);

            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L4_Bin_WestGallery", new Vector2(-12.5f, 0.5f));
            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L4_Bin_T_Junction", new Vector2(5.0f, -0.5f));
            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L4_Bin_SouthHall", new Vector2(-6.5f, -10.5f));
            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L4_Bin_NE_Kitchen", new Vector2(14.0f, 11.4f));
            ProvidedTilesetHouseLibrary.SpawnTraditionalTrashBin(binRoot, "L4_Bin_SE_Hall", new Vector2(14.0f, -15.0f));

            ProvidedTilesetHouseLibrary.SpawnGuardDog(dogRoot, "L4_GuardDog_Conservatory", new Vector2(-3.2f, -13.5f), 3.2f, 4.0f);
            ProvidedTilesetHouseLibrary.SpawnGuardDog(dogRoot, "L4_GuardDog_Banquet", new Vector2(25.2f, -3.2f), 3.4f, 4.0f);

            ProvidedTilesetHouseLibrary.SetupGameplayCore(
                scene,
                new Vector2(-23.5f, -18.2f),
                11.5f,
                5,
                "Level 4 - Adrianne's House",
                "LevelSelect",
                60f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level4ScenePath);
        }

        // =========================================================================
        // LEVEL SELECT WIRING & BUILD SETTINGS
        // =========================================================================

        private static void WireAllLevelsInLevelSelect()
        {
            if (!File.Exists(LevelSelectScenePath)) return;

            Scene scene = EditorSceneManager.OpenScene(LevelSelectScenePath, OpenSceneMode.Single);
            LevelNodeUI[] nodes = UnityEngine.Object.FindObjectsByType<LevelNodeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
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
