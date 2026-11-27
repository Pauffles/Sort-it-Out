using System;
using System.Collections.Generic;
using System.IO;
using SortItOut.Interaction;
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
    /// Builds Level 3: Benggg's House (Assets/Levels/Level 3 - Benggg's House.unity)
    /// 100% WITHOUT using any Assets/Imported tile maps/ files!
    /// Uses exclusively original custom-generated pixel-art tiles and furniture sprites from
    /// Level3PixelArtFactory (Assets/Map/Level3_BengggsHouse/).
    ///
    /// UNIQUE FLOORPLAN (Right-Entry Courtyard Loop Villa — 52 x 38 tiles):
    /// - Top-Left: Luxury Bathroom & Laundry          - Top-Center: Master Bedroom Suite
    /// - Top-Right: Sibling Twin Bedroom
    /// - Bottom-Left: Benggg's Gaming & Arcade Den    - Bottom-Center: Open Chef's Kitchen + Living/Piano Lounge
    /// - Bottom-Right: Formal Dining Conservatory + Grand Villa Entry Foyer (Front Door on FAR RIGHT!)
    /// </summary>
    public static class Level3BengggsHouseBuilder
    {
        public const string Level3ScenePath = "Assets/Levels/Level 3 - Benggg's House.unity";

        private const string PrefabRoot = "Assets/PREFABS/Interaction";
        private const string HudPrefabPath = PrefabRoot + "/TrashHUD.prefab";
        private const string TimerPrefabPath = PrefabRoot + "/LevelCollectionTimer.prefab";
        private const string InventoryPrefabPath = PrefabRoot + "/TrashInventoryManager.prefab";
        private const string LevelPlayerPrefabPath = "Assets/PREFABS/Idle Variant.prefab";
        private const string FallbackPlayerPrefabPath = "Assets/PREFABS/Idle.prefab";

        [MenuItem("Tools/Sort It Out/Build Level 3 (Benggg's House - Custom Art)")]
        public static void BuildAll()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Levels"))
            {
                AssetDatabase.CreateFolder("Assets", "Levels");
            }

            Level3PixelArtFactory.GenerateAll(
                out Dictionary<string, Tile> tiles,
                out Dictionary<string, Sprite> props);

            BuildLevel3Scene(tiles, props);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void BuildLevel3Scene(Dictionary<string, Tile> tiles, Dictionary<string, Sprite> props)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1f;
            globalLight.color = Color.white;

            // ---- TILEMAP GRID (52 x 38 tiles: X = -26..25, Y = -19..18) ----
            GameObject gridGo = new GameObject("Grid");
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            Tilemap floorMap = CreateTilemapLayer("Floors", gridGo.transform, 1, false);
            Tilemap wallFaceMap = CreateTilemapLayer("WallFaces", gridGo.transform, 3, false);
            Tilemap wallMap = CreateTilemapLayer("Walls", gridGo.transform, 8, true);

            Tile wallCap = tiles["wall_terracotta_cap"];

            // ---- A. PAINT CUSTOM ROOM FLOORS & WAINSCOTING WALL FACES ----
            // 1. Top-Left: Luxury Bathroom & Laundry (X=-25..-14, Y=6..17)
            FillFloorSet(floorMap, tiles, "floor_aqua_mosaic", -25, 6, -14, 14);
            PaintWallBand(wallFaceMap, tiles, "wall_aqua_tile", -25, -14, 15, 17);

            // 2. Top-Center: Master Bedroom Suite (X=-12..6, Y=6..17)
            FillFloorSet(floorMap, tiles, "floor_bamboo", -12, 6, 6, 14);
            PaintWallBand(wallFaceMap, tiles, "wall_sage", -12, 6, 15, 17);

            // 3. Top-Right: Sibling Twin Bedroom (X=8..24, Y=6..17)
            FillFloorSet(floorMap, tiles, "floor_oak_strip", 8, 6, 24, 14);
            PaintWallBand(wallFaceMap, tiles, "wall_skyblue", 8, 24, 15, 17);

            // 4. Bottom-Left: Benggg's Gaming & Arcade Studio (X=-25..-11, Y=-13..4)
            FillFloorSet(floorMap, tiles, "floor_slate_studio", -25, -13, -11, 4);
            // North wall faces below Bathroom (skipping 4-tile doorway X=-21..-18!)
            PaintWallBand(wallFaceMap, tiles, "wall_teal_studio", -25, -22, 2, 4);
            PaintWallBand(wallFaceMap, tiles, "wall_teal_studio", -17, -11, 2, 4);

            // 5. Bottom-Center: Open Chef's Kitchen (North) & Grand Living/Piano Lounge (South) (X=-9..6, Y=-13..4)
            FillFloorSet(floorMap, tiles, "floor_kitchen_diamond", -9, -4, 6, 4);
            FillFloorSet(floorMap, tiles, "floor_cream_marble", -9, -13, 6, -5);
            // North wall faces below Master Bed (skipping 4-tile doorway X=-9..-6 -> 11-tile Kitchen wall X=-4..6!)
            PaintWallBand(wallFaceMap, tiles, "wall_butter_kitchen", -4, 6, 2, 4);

            // 6. Bottom-Right: Formal Dining Conservatory + Grand Villa Entry Foyer (X=8..24, Y=-13..4)
            FillFloorSet(floorMap, tiles, "floor_terracotta_clay", 8, -8, 24, 4);
            FillFloorSet(floorMap, tiles, "floor_cream_marble", 8, -13, 24, -9);
            FillFloorSet(floorMap, tiles, "floor_foyer_mosaic", 12, -13, 20, -9); // Right-Side Villa Entry Vestibule!
            // North wall faces below Sibling Bed (skipping 4-tile doorway X=9..12 -> 12-tile Dining/TV wall X=13..24!)
            PaintWallBand(wallFaceMap, tiles, "wall_stucco_cream", 13, 24, 2, 4);

            // Walkable floor bridges through all wide 4-tile doorways (zero seams!)
            FillFloorSet(floorMap, tiles, "floor_aqua_mosaic", -13, 8, -13, 11);    // Bath <-> Master Bed (4 tall)
            FillFloorSet(floorMap, tiles, "floor_slate_studio", -21, 5, -18, 5);    // Bath <-> Gaming Studio (4 wide)
            FillFloorSet(floorMap, tiles, "floor_kitchen_diamond", -9, 5, -6, 5);   // Master Bed <-> Kitchen/Living (4 wide)
            FillFloorSet(floorMap, tiles, "floor_terracotta_clay", 9, 5, 12, 5);    // Sibling Bed <-> Dining/Foyer (4 wide)
            FillFloorSet(floorMap, tiles, "floor_slate_studio", -10, -9, -10, -6);  // Gaming Studio <-> Living (4 tall)
            FillFloorSet(floorMap, tiles, "floor_terracotta_clay", 7, -9, 7, -6);   // Living <-> Foyer/Dining (4 tall)
            FillFloorSet(floorMap, tiles, "floor_kitchen_diamond", 7, -3, 7, 0);    // Kitchen <-> Dining Archway (4 tall)

            // 7. Front Terracotta Villa Facade (Y=-19..-15, X=-26..25)
            PaintFacadeBand(wallFaceMap, tiles, -26, 25, -19, -15);

            // ---- B. SOLID ARCHITECTURAL WALLS (WITH COMPOSITE COLLIDER!) ----
            FillWallLine(wallMap, -26, 18, 25, 18, wallCap);   // North outer wall
            FillWallLine(wallMap, -26, -14, 25, -14, wallCap); // South interior/facade divider
            FillWallLine(wallMap, -26, -14, -26, 18, wallCap); // West outer wall
            FillWallLine(wallMap, 25, -14, 25, 18, wallCap);   // East outer wall

            // North Wing Vertical Dividers
            FillWallLine(wallMap, -13, 12, -13, 17, wallCap); // Bath <-> Master Bed (Doorway Y=8..11)
            FillWallLine(wallMap, -13, 6, -13, 7, wallCap);
            FillWallLine(wallMap, 7, 6, 7, 17, wallCap);      // Solid between Master Bed & Sibling Bed

            // Horizontal Mid-House Partition (Y=5): Doorways at X=-21..-18, X=-9..-6, X=9..12
            FillWallLine(wallMap, -25, 5, -22, 5, wallCap);
            FillWallLine(wallMap, -17, 5, -10, 5, wallCap);
            FillWallLine(wallMap, -5, 5, 8, 5, wallCap);
            FillWallLine(wallMap, 13, 5, 24, 5, wallCap);

            // South Wing Vertical Dividers
            FillWallLine(wallMap, -10, -5, -10, 4, wallCap);  // Gaming Studio <-> Center (Doorway Y=-9..-6)
            FillWallLine(wallMap, -10, -13, -10, -10, wallCap);
            FillWallLine(wallMap, 7, 1, 7, 4, wallCap);       // Center <-> Right Dining/Foyer (Archways Y=-3..0 & Y=-9..-6!)
            FillWallLine(wallMap, 7, -5, 7, -4, wallCap);
            FillWallLine(wallMap, 7, -13, 7, -10, wallCap);

            // Exact tile-aligned baseboard colliders [center = (min + max + 1) * 0.5f]
            GameObject baseboardRoot = new GameObject("WallBaseboardColliders");
            AddColliderBox(baseboardRoot.transform, "Bath_NorthWall", new Vector2(-19.0f, 16.5f), new Vector2(12f, 3f));
            AddColliderBox(baseboardRoot.transform, "MasterBed_NorthWall", new Vector2(-2.5f, 16.5f), new Vector2(19f, 3f));
            AddColliderBox(baseboardRoot.transform, "SiblingBed_NorthWall", new Vector2(16.5f, 16.5f), new Vector2(17f, 3f));
            AddColliderBox(baseboardRoot.transform, "Studio_NorthStubLeft", new Vector2(-23.0f, 3.5f), new Vector2(4f, 3f));
            AddColliderBox(baseboardRoot.transform, "Studio_NorthStubRight", new Vector2(-13.5f, 3.5f), new Vector2(7f, 3f));
            AddColliderBox(baseboardRoot.transform, "Kitchen_NorthWall", new Vector2(1.5f, 3.5f), new Vector2(11f, 3f));
            AddColliderBox(baseboardRoot.transform, "Dining_NorthWall", new Vector2(19.0f, 3.5f), new Vector2(12f, 3f));

            // ---- C. FURNISH ALL 6 UNIQUE ROOMS + RIGHT-ENTRY VILLA FACADE ----
            GameObject propsRoot = new GameObject("HouseFurnitureAndProps");

            // -- 1. TOP-LEFT: LUXURY BATHROOM & LAUNDRY (X=-25..-14, Y=6..14) --
            Transform bathRoom = CreateFolder("Room_BathroomLaundry", propsRoot.transform);
            PlaceProp(props, "rug_bath_oval", bathRoom, new Vector2(-19.0f, 10.2f), 2, false);
            PlaceProp(props, "bathtub_clawfoot_bubbles", bathRoom, new Vector2(-22.2f, 14.1f), 6, true, new Vector2(3.4f, 1.6f), new Vector2(0f, -0.2f));
            PlaceProp(props, "sink_vanity_mirror", bathRoom, new Vector2(-18.2f, 14.8f), 6, true, new Vector2(1.9f, 1.3f), new Vector2(0f, -0.6f));
            PlaceProp(props, "toilet_ceramic", bathRoom, new Vector2(-15.0f, 14.1f), 6, true, new Vector2(1.2f, 1.7f), new Vector2(0f, -0.3f));
            PlaceProp(props, "washing_machine_front", bathRoom, new Vector2(-23.8f, 8.2f), 6, true, new Vector2(1.5f, 1.6f), new Vector2(0f, -0.3f));
            PlaceProp(props, "towel_rack_wood", bathRoom, new Vector2(-23.8f, 11.2f), 6, true, new Vector2(1.2f, 1.2f), new Vector2(0f, -0.2f));

            // -- 2. TOP-CENTER: MASTER BEDROOM SUITE (X=-12..6, Y=6..14) --
            Transform masterRoom = CreateFolder("Room_MasterBedroom", propsRoot.transform);
            PlaceProp(props, "rug_abaca_woven", masterRoom, new Vector2(-2.5f, 9.6f), 2, false);
            PlaceProp(props, "bed_king_terracotta", masterRoom, new Vector2(-2.5f, 13.0f), 6, true, new Vector2(3.4f, 3.2f), new Vector2(0f, -0.3f));
            PlaceProp(props, "nightstand_bamboo", masterRoom, new Vector2(-5.5f, 14.0f), 6, true, new Vector2(1.0f, 1.2f), new Vector2(0f, -0.2f));
            PlaceProp(props, "nightstand_bamboo", masterRoom, new Vector2(0.5f, 14.0f), 6, true, new Vector2(1.0f, 1.2f), new Vector2(0f, -0.2f));
            PlaceProp(props, "lamp_warm_table", masterRoom, new Vector2(-5.5f, 15.1f), 7, false);
            PlaceProp(props, "lamp_warm_table", masterRoom, new Vector2(0.5f, 15.1f), 7, false);
            PlaceProp(props, "painting_beach_sunset", masterRoom, new Vector2(-2.5f, 16.5f), 4, false);
            PlaceProp(props, "wardrobe_sliding_oak", masterRoom, new Vector2(4.4f, 13.8f), 6, true, new Vector2(2.9f, 2.2f), new Vector2(0f, -0.6f));
            PlaceProp(props, "dresser_bamboo", masterRoom, new Vector2(-9.2f, 13.8f), 6, true, new Vector2(2.7f, 1.5f), new Vector2(0f, -0.4f));
            PlaceProp(props, "vanity_mirror_oak", masterRoom, new Vector2(4.6f, 8.2f), 6, true, new Vector2(2.0f, 1.4f), new Vector2(0f, -0.6f));
            PlaceProp(props, "plant_monstera", masterRoom, new Vector2(1.8f, 7.6f), 6, true, new Vector2(0.9f, 0.9f), new Vector2(0f, -0.4f));
            PlaceProp(props, "floor_lamp_brass", masterRoom, new Vector2(5.6f, 10.8f), 6, true, new Vector2(0.8f, 0.8f), new Vector2(0f, -0.8f));

            // -- 3. TOP-RIGHT: SIBLING TWIN BEDROOM (X=8..24, Y=6..14) --
            Transform siblingRoom = CreateFolder("Room_SiblingTwinBedroom", propsRoot.transform);
            PlaceProp(props, "rug_stars_oval", siblingRoom, new Vector2(16.5f, 9.6f), 2, false);
            PlaceProp(props, "bed_twin_coral", siblingRoom, new Vector2(15.2f, 13.0f), 6, true, new Vector2(1.9f, 2.8f), new Vector2(0f, -0.3f));
            PlaceProp(props, "nightstand_bamboo", siblingRoom, new Vector2(18.0f, 13.6f), 6, true, new Vector2(1.0f, 1.2f), new Vector2(0f, -0.2f));
            PlaceProp(props, "lamp_warm_table", siblingRoom, new Vector2(18.0f, 14.7f), 7, false);
            PlaceProp(props, "bed_twin_teal", siblingRoom, new Vector2(20.8f, 13.0f), 6, true, new Vector2(1.9f, 2.8f), new Vector2(0f, -0.3f));
            PlaceProp(props, "poster_rocket", siblingRoom, new Vector2(15.2f, 16.5f), 4, false);
            PlaceProp(props, "poster_pixel_game", siblingRoom, new Vector2(20.8f, 16.5f), 4, false);
            PlaceProp(props, "wardrobe_sliding_oak", siblingRoom, new Vector2(10.6f, 13.8f), 6, true, new Vector2(2.9f, 2.2f), new Vector2(0f, -0.6f));
            PlaceProp(props, "study_desk_small", siblingRoom, new Vector2(22.6f, 7.8f), 6, true, new Vector2(2.2f, 1.3f), new Vector2(0f, -0.2f));
            PlaceProp(props, "toy_chest_wood", siblingRoom, new Vector2(16.8f, 7.2f), 6, true, new Vector2(1.9f, 1.1f), Vector2.zero);
            PlaceProp(props, "plant_monstera", siblingRoom, new Vector2(23.8f, 11.4f), 6, true, new Vector2(0.9f, 0.9f), new Vector2(0f, -0.4f));

            // -- 4. BOTTOM-LEFT: BENGGG'S GAMING & ARCADE DEN (X=-25..-11, Y=-13..4) --
            Transform studioRoom = CreateFolder("Room_BengggsGamingStudio", propsRoot.transform);
            PlaceProp(props, "rug_geo_teal", studioRoom, new Vector2(-17.8f, -3.5f), 2, false);
            PlaceProp(props, "desk_gaming_dual_monitor", studioRoom, new Vector2(-14.6f, 1.2f), 6, true, new Vector2(3.6f, 1.6f), new Vector2(0f, -0.3f));
            PlaceProp(props, "chair_gaming_swivel", studioRoom, new Vector2(-14.6f, -1.0f), 6, true, new Vector2(1.0f, 1.0f), Vector2.zero);
            PlaceProp(props, "poster_pixel_game", studioRoom, new Vector2(-14.6f, 3.6f), 4, false);
            PlaceProp(props, "bookshelf_full", studioRoom, new Vector2(-23.2f, 1.3f), 6, true, new Vector2(2.4f, 1.8f), new Vector2(0f, -0.6f));
            PlaceProp(props, "arcade_cabinet_retro", studioRoom, new Vector2(-23.6f, -4.6f), 6, true, new Vector2(1.5f, 1.8f), new Vector2(0f, -0.5f));
            PlaceProp(props, "beanbag_coral", studioRoom, new Vector2(-22.8f, -10.8f), 6, true, new Vector2(1.3f, 1.2f), Vector2.zero);
            PlaceProp(props, "sofa_side_teal", studioRoom, new Vector2(-23.5f, -7.8f), 6, true, new Vector2(1.6f, 2.8f), Vector2.zero);
            PlaceProp(props, "plant_monstera", studioRoom, new Vector2(-12.2f, -11.8f), 6, true, new Vector2(0.9f, 0.9f), new Vector2(0f, -0.4f));
            PlaceProp(props, "floor_lamp_brass", studioRoom, new Vector2(-12.2f, -1.8f), 6, true, new Vector2(0.8f, 0.8f), new Vector2(0f, -0.8f));

            // -- 5. BOTTOM-CENTER: OPEN CHEF'S KITCHEN + LIVING & PIANO GREAT ROOM (X=-9..6, Y=-13..4) --
            Transform greatRoom = CreateFolder("Room_CentralKitchenLiving", propsRoot.transform);
            // North Half: Chef's Kitchen & Breakfast Island (against 11-tile Kitchen wall X=-4..6!)
            PlaceProp(props, "kitchen_counter_sink_stove", greatRoom, new Vector2(-0.2f, 1.2f), 6, true, new Vector2(6.6f, 2.0f), new Vector2(0f, -0.3f));
            PlaceProp(props, "spice_rack_wall", greatRoom, new Vector2(-2.0f, 3.6f), 4, false);
            PlaceProp(props, "wall_clock_round", greatRoom, new Vector2(2.8f, 3.6f), 4, false);
            PlaceProp(props, "fridge_mint_retro", greatRoom, new Vector2(5.2f, 1.5f), 6, true, new Vector2(1.8f, 2.2f), new Vector2(0f, -0.6f));
            PlaceProp(props, "kitchen_island_bar", greatRoom, new Vector2(0.2f, -2.8f), 6, true, new Vector2(3.7f, 1.4f), new Vector2(0f, -0.1f));
            PlaceProp(props, "barstool_wood", greatRoom, new Vector2(-1.0f, -4.4f), 6, true, new Vector2(0.75f, 0.75f), Vector2.zero);
            PlaceProp(props, "barstool_wood", greatRoom, new Vector2(0.2f, -4.4f), 6, true, new Vector2(0.75f, 0.75f), Vector2.zero);
            PlaceProp(props, "barstool_wood", greatRoom, new Vector2(1.4f, -4.4f), 6, true, new Vector2(0.75f, 0.75f), Vector2.zero);
            PlaceProp(props, "pantry_cabinet", greatRoom, new Vector2(-8.2f, -1.2f), 6, true, new Vector2(1.7f, 1.9f), new Vector2(0f, -0.5f));

            // South Half: Cozy Lounge, Piano & Hearth
            PlaceProp(props, "rug_lounge_terracotta", greatRoom, new Vector2(0.4f, -9.2f), 2, false);
            PlaceProp(props, "coffee_table_mahogany", greatRoom, new Vector2(0.4f, -9.2f), 6, true, new Vector2(2.7f, 1.2f), Vector2.zero);
            PlaceProp(props, "sofa_sectional_teal", greatRoom, new Vector2(0.4f, -11.8f), 6, true, new Vector2(4.2f, 1.6f), new Vector2(0f, -0.1f));
            PlaceProp(props, "armchair_mustard", greatRoom, new Vector2(4.8f, -9.2f), 6, true, new Vector2(1.6f, 1.5f), Vector2.zero);
            PlaceProp(props, "piano_upright_wood", greatRoom, new Vector2(-6.5f, -11.4f), 6, true, new Vector2(2.9f, 1.6f), new Vector2(0f, -0.4f));
            PlaceProp(props, "piano_bench", greatRoom, new Vector2(-6.5f, -9.4f), 6, true, new Vector2(1.5f, 0.8f), Vector2.zero);
            PlaceProp(props, "fireplace_brick_hearth", greatRoom, new Vector2(5.2f, -4.4f), 6, true, new Vector2(2.2f, 1.7f), new Vector2(0f, -0.5f));
            PlaceProp(props, "plant_palm", greatRoom, new Vector2(5.4f, -11.8f), 6, true, new Vector2(1.0f, 1.0f), new Vector2(0f, -0.6f));

            // -- 6. BOTTOM-RIGHT: FORMAL DINING CONSERVATORY + RIGHT-SIDE VILLA ENTRY FOYER (X=8..24, Y=-13..4) --
            Transform diningFoyer = CreateFolder("Room_FormalDiningEntry", propsRoot.transform);
            PlaceProp(props, "tv_console_wide", diningFoyer, new Vector2(16.8f, 1.6f), 6, true, new Vector2(4.6f, 1.5f), new Vector2(0f, -0.6f));
            PlaceProp(props, "buffet_hutch", diningFoyer, new Vector2(22.6f, 1.4f), 6, true, new Vector2(3.0f, 1.7f), new Vector2(0f, -0.5f));
            PlaceProp(props, "rug_dining_terracotta", diningFoyer, new Vector2(17.5f, -3.4f), 2, false);
            PlaceProp(props, "dining_table_mahogany", diningFoyer, new Vector2(17.5f, -3.4f), 6, true, new Vector2(3.9f, 1.8f), new Vector2(0f, -0.1f));
            PlaceProp(props, "chair_mahogany_down", diningFoyer, new Vector2(16.2f, -1.6f), 5, true, new Vector2(0.85f, 0.85f), new Vector2(0f, -0.2f));
            PlaceProp(props, "chair_mahogany_down", diningFoyer, new Vector2(17.5f, -1.6f), 5, true, new Vector2(0.85f, 0.85f), new Vector2(0f, -0.2f));
            PlaceProp(props, "chair_mahogany_down", diningFoyer, new Vector2(18.8f, -1.6f), 5, true, new Vector2(0.85f, 0.85f), new Vector2(0f, -0.2f));
            PlaceProp(props, "chair_mahogany_up", diningFoyer, new Vector2(16.2f, -5.2f), 7, true, new Vector2(0.85f, 0.85f), new Vector2(0f, -0.2f));
            PlaceProp(props, "chair_mahogany_up", diningFoyer, new Vector2(17.5f, -5.2f), 7, true, new Vector2(0.85f, 0.85f), new Vector2(0f, -0.2f));
            PlaceProp(props, "chair_mahogany_up", diningFoyer, new Vector2(18.8f, -5.2f), 7, true, new Vector2(0.85f, 0.85f), new Vector2(0f, -0.2f));

            // Right-Side Villa Entry Foyer Vestibule (Front Door at X=16.5!)
            PlaceProp(props, "welcome_mat", diningFoyer, new Vector2(16.5f, -12.0f), 2, false);
            PlaceProp(props, "rug_runner_horiz", diningFoyer, new Vector2(10.5f, -7.5f), 2, false);
            PlaceProp(props, "shoe_bench_foyer", diningFoyer, new Vector2(9.8f, -11.9f), 6, true, new Vector2(2.2f, 1.0f), Vector2.zero);
            PlaceProp(props, "shoe_bench_foyer", diningFoyer, new Vector2(22.6f, -11.9f), 6, true, new Vector2(2.2f, 1.0f), Vector2.zero);
            PlaceProp(props, "plant_palm", diningFoyer, new Vector2(23.8f, -4.4f), 6, true, new Vector2(1.0f, 1.0f), new Vector2(0f, -0.6f));
            PlaceProp(props, "plant_monstera", diningFoyer, new Vector2(12.2f, -12.0f), 6, true, new Vector2(0.9f, 0.9f), new Vector2(0f, -0.4f));
            PlaceProp(props, "plant_monstera", diningFoyer, new Vector2(20.4f, -12.0f), 6, true, new Vector2(0.9f, 0.9f), new Vector2(0f, -0.4f));

            // -- 7. FRONT TERRACOTTA VILLA FACADE (Grand Front Door on FAR RIGHT!) --
            Transform facade = CreateFolder("ExteriorVillaFacade", propsRoot.transform);
            PlaceProp(props, "door_villa_double", facade, new Vector2(16.5f, -16.8f), 5, false);
            PlaceProp(props, "porch_lantern", facade, new Vector2(14.2f, -16.2f), 5, false);
            PlaceProp(props, "porch_lantern", facade, new Vector2(18.8f, -16.2f), 5, false);
            PlaceProp(props, "window_villa_flowerbox", facade, new Vector2(-20.5f, -16.6f), 5, false);
            PlaceProp(props, "window_villa_flowerbox", facade, new Vector2(-11.5f, -16.6f), 5, false);
            PlaceProp(props, "window_villa_flowerbox", facade, new Vector2(-2.5f, -16.6f), 5, false);
            PlaceProp(props, "window_villa_flowerbox", facade, new Vector2(6.5f, -16.6f), 5, false);

            // ---- PLAYER (Spawns in Right-Side Villa Entry Foyer!) ----
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LevelPlayerPrefabPath);
            if (playerPrefab == null) playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FallbackPlayerPrefabPath);
            GameObject playerInst = null;
            if (playerPrefab != null)
            {
                playerInst = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
                playerInst.transform.position = new Vector3(16.5f, -8.5f, 0f);
            }

            // ---- MAIN CAMERA WITH CAMERAFOLLOW ----
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 11.5f;
            cam.backgroundColor = new Color(0.14f, 0.16f, 0.18f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.transform.position = new Vector3(16.5f, -6.5f, -10f);

            CameraFollow camFollow = camGo.AddComponent<CameraFollow>();
            if (playerInst != null)
            {
                camFollow.target = playerInst.transform;
                camFollow.smoothSpeed = 6f;
                camFollow.offset = new Vector3(0f, 0f, -10f);
            }

            // ---- EVENT SYSTEM + UNIFIED HUD + INVENTORY + TIMER ----
            EnsureEventSystem(scene);

            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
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
                    tSo.FindProperty("levelIndex").intValue = 4; // 4 = Level 3: Benggg's House
                    tSo.FindProperty("replaySceneNameOverride").stringValue = "Level 3 - Benggg's House";
                    tSo.FindProperty("nextLevelSceneName").stringValue = "LevelSelect";
                    tSo.FindProperty("sortingMinigameSceneName").stringValue = "SortingMinigame";
                    tSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level3ScenePath);
            Debug.Log("[Level3BengggsHouseBuilder] Redesigned Level 3: Benggg's House (unique Right-Entry Courtyard Loop, 0 imported tilemaps!) at " + Level3ScenePath);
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

        private static void FillFloorSet(Tilemap map, Dictionary<string, Tile> tiles, string prefix, int xMin, int yMin, int xMax, int yMax)
        {
            Tile[] set =
            {
                tiles.ContainsKey(prefix + "_0") ? tiles[prefix + "_0"] : null,
                tiles.ContainsKey(prefix + "_1") ? tiles[prefix + "_1"] : null,
                tiles.ContainsKey(prefix + "_2") ? tiles[prefix + "_2"] : null,
                tiles.ContainsKey(prefix + "_3") ? tiles[prefix + "_3"] : null
            };
            for (int y = yMin; y <= yMax; y++)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    int idx = ((Mathf.Abs(y) % 2) * 2 + (Mathf.Abs(x) % 2)) % 4;
                    Tile chosen = set[idx] != null ? set[idx] : set[0];
                    if (chosen != null) map.SetTile(new Vector3Int(x, y, 0), chosen);
                }
            }
        }

        private static void PaintWallBand(Tilemap map, Dictionary<string, Tile> tiles, string prefix, int xMin, int xMax, int yMin, int yMax)
        {
            Tile top = tiles.ContainsKey(prefix + "_top") ? tiles[prefix + "_top"] : null;
            Tile mid = tiles.ContainsKey(prefix + "_mid") ? tiles[prefix + "_mid"] : null;
            Tile bot = tiles.ContainsKey(prefix + "_bot") ? tiles[prefix + "_bot"] : null;
            for (int y = yMin; y <= yMax; y++)
            {
                Tile chosen = (y == yMax) ? top : (y == yMin ? bot : mid);
                if (chosen == null) continue;
                for (int x = xMin; x <= xMax; x++) map.SetTile(new Vector3Int(x, y, 0), chosen);
            }
        }

        private static void PaintFacadeBand(Tilemap map, Dictionary<string, Tile> tiles, int xMin, int xMax, int yMin, int yMax)
        {
            Tile top = tiles.ContainsKey("facade_top") ? tiles["facade_top"] : null;
            Tile mid = tiles.ContainsKey("facade_mid") ? tiles["facade_mid"] : null;
            Tile bot = tiles.ContainsKey("facade_base") ? tiles["facade_base"] : null;
            for (int y = yMin; y <= yMax; y++)
            {
                Tile chosen = (y == yMax) ? top : (y == yMin ? bot : mid);
                if (chosen == null) continue;
                for (int x = xMin; x <= xMax; x++) map.SetTile(new Vector3Int(x, y, 0), chosen);
            }
        }

        private static void FillWallLine(Tilemap map, int x0, int y0, int x1, int y1, Tile wallTile)
        {
            if (wallTile == null) return;
            int minX = Mathf.Min(x0, x1), maxX = Mathf.Max(x0, x1);
            int minY = Mathf.Min(y0, y1), maxY = Mathf.Max(y0, y1);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    map.SetTile(new Vector3Int(x, y, 0), wallTile);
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

        private static void EnsureEventSystem(Scene scene)
        {
            EventSystem es = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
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
    }
}
