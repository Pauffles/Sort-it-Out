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
    /// Builds Level 4: Adrianne's House (Assets/Levels/Level 4 - Adrianne's House.unity).
    /// Sized at 58 x 42 tiles (~2,436 sq tiles — slightly bigger than Level 3's 52x38)
    /// with a COMPLETELY UNIQUE Far-Left Entry 7-Wing Royal Plum Manor floorplan:
    /// - Top-Left: Gourmet Chef's Kitchen & Prep Island   - Top-Center: Grand Banquet Dining Hall
    /// - Top-Right: Grand Home Library & Art Studio
    /// - Bottom-Left: Grand Reception Foyer & Home Cinema Lounge (Manor Double Door on FAR LEFT!)
    /// - Bottom-Mid-Left: Emerald Guest Suite & Ebony Grand Piano Salon
    /// - Bottom-Mid-Right: Luxury Marble Spa Bathroom     - Bottom-Right: Adrianne's Royal Master Suite
    /// </summary>
    public static class Level4AdriannesHouseBuilder
    {
        public const string Level4ScenePath = "Assets/Levels/Level 4 - Adrianne's House.unity";

        private const string PrefabRoot = "Assets/PREFABS/Interaction";
        private const string HudPrefabPath = PrefabRoot + "/TrashHUD.prefab";
        private const string TimerPrefabPath = PrefabRoot + "/LevelCollectionTimer.prefab";
        private const string InventoryPrefabPath = PrefabRoot + "/TrashInventoryManager.prefab";
        private const string LevelPlayerPrefabPath = "Assets/PREFABS/Idle Variant.prefab";
        private const string FallbackPlayerPrefabPath = "Assets/PREFABS/Idle.prefab";

        [MenuItem("Tools/Sort It Out/Build Level 4 (Adrianne's House)")]
        public static void BuildLevel4Scene()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Levels"))
            {
                AssetDatabase.CreateFolder("Assets", "Levels");
            }

            Level4PixelArtFactory.GenerateAll(
                out Dictionary<string, Tile> tiles,
                out Dictionary<string, Sprite> props);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1f;
            globalLight.color = Color.white;

            // ---- TILEMAP GRID (58 x 42 tiles: X = -29..28, Y = -21..20) ----
            GameObject gridGo = new GameObject("Grid");
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            Tilemap floorMap = CreateTilemapLayer("Floors", gridGo.transform, 1, false);
            Tilemap wallFaceMap = CreateTilemapLayer("WallFaces", gridGo.transform, 3, false);
            Tilemap wallMap = CreateTilemapLayer("Walls", gridGo.transform, 8, true);

            Tile wallCap = tiles["wall_royal_plum_cap"];

            // ---- A. PAINT ALL 7 UNIQUE GRAND ROOM FLOORS & WALL FACES ----
            // 1. Top-Left: Gourmet Chef's Kitchen & Pantry (X=-28..-11, Y=5..19)
            FillFloorSet(floorMap, tiles, "floor_kitchen_checker", -28, 5, -11, 16);
            PaintWallBand(wallFaceMap, tiles, "wall_kitchen_subway", -28, -11, 17, 19);

            // 2. Top-Center: Grand Banquet Dining Hall (X=-9..9, Y=5..19)
            FillFloorSet(floorMap, tiles, "floor_banquet_marble", -9, 5, 9, 16);
            PaintWallBand(wallFaceMap, tiles, "wall_manor_ivory", -9, 9, 17, 19);

            // 3. Top-Right: Grand Home Library & Art Studio (X=11..27, Y=5..19)
            FillFloorSet(floorMap, tiles, "floor_mahogany_library", 11, 5, 27, 16);
            PaintWallBand(wallFaceMap, tiles, "wall_library_cream", 11, 27, 17, 19);

            // 4. Bottom-Left: Grand Reception Foyer & Home Cinema Lounge (X=-28..-13, Y=-15..3)
            FillFloorSet(floorMap, tiles, "floor_ivory_atrium", -28, -15, -13, 3);
            FillFloorSet(floorMap, tiles, "floor_royal_foyer", -25, -15, -16, -11); // Far-Left Royal Checkerboard Entry!
            // North wall faces below Kitchen (skipping 4-tile doorway X=-28..-25 -> 12-tile Cinema Feature Wall X=-24..-13!)
            PaintWallBand(wallFaceMap, tiles, "wall_manor_ivory", -24, -13, 1, 3);

            // 5. Bottom-Mid-Left: Emerald Guest Suite & Grand Piano Salon (X=-11..1, Y=-15..3)
            FillFloorSet(floorMap, tiles, "floor_honey_guest", -11, -15, 1, 3);
            // North wall faces below Banquet Hall (skipping 4-tile doorway X=-11..-8 -> 9-tile Guest Wall X=-7..1!)
            PaintWallBand(wallFaceMap, tiles, "wall_emerald_guest", -7, 1, 1, 3);

            // 6. Bottom-Mid-Right: Luxury Marble Spa Bathroom (X=3..11, Y=-15..3)
            FillFloorSet(floorMap, tiles, "floor_spa_pearl", 3, -15, 11, 3);
            // North wall faces below Banquet Hall (skipping 4-tile doorway X=3..6 -> 5-tile Spa Wall X=7..11!)
            PaintWallBand(wallFaceMap, tiles, "wall_spa_blush", 7, 11, 1, 3);

            // 7. Bottom-Right: Adrianne's Royal Master Suite & Fireplace Lounge (X=13..27, Y=-15..3)
            FillFloorSet(floorMap, tiles, "floor_walnut_herringbone", 13, -15, 27, 3);
            // North wall faces below Library (skipping 4-tile doorway X=24..27 -> 11-tile Master Wall X=13..23!)
            PaintWallBand(wallFaceMap, tiles, "wall_lavender", 13, 23, 1, 3);

            // Walkable floor bridges through all 4-5 tile wide doorways (zero dark seams!)
            FillFloorSet(floorMap, tiles, "floor_banquet_marble", -10, 8, -10, 12);     // Kitchen <-> Banquet (5 tall)
            FillFloorSet(floorMap, tiles, "floor_mahogany_library", 10, 8, 10, 11);     // Banquet <-> Library (4 tall)
            FillFloorSet(floorMap, tiles, "floor_ivory_atrium", -28, 4, -25, 4);        // Kitchen <-> Foyer/Cinema (4 wide)
            FillFloorSet(floorMap, tiles, "floor_honey_guest", -11, 4, -8, 4);          // Banquet <-> Guest/Piano (4 wide)
            FillFloorSet(floorMap, tiles, "floor_spa_pearl", 3, 4, 6, 4);               // Banquet <-> Spa Bath (4 wide)
            FillFloorSet(floorMap, tiles, "floor_walnut_herringbone", 24, 4, 27, 4);    // Library <-> Master Suite (4 wide)
            FillFloorSet(floorMap, tiles, "floor_ivory_atrium", -12, -10, -12, -7);     // Foyer <-> Guest/Piano (4 tall)
            FillFloorSet(floorMap, tiles, "floor_spa_pearl", 2, -10, 2, -7);            // Guest/Piano <-> Spa Bath (4 tall)
            FillFloorSet(floorMap, tiles, "floor_walnut_herringbone", 12, -10, 12, -7); // Spa Bath <-> Master Suite (4 tall)

            // 8. Front Royal Plum Manor Facade (Y=-21..-17, X=-29..28)
            PaintFacadeBand(wallFaceMap, tiles, -29, 28, -21, -17);

            // ---- B. SOLID ARCHITECTURAL WALLS (WITH COMPOSITE COLLIDER!) ----
            FillWallLine(wallMap, -29, 20, 28, 20, wallCap);   // North outer wall
            FillWallLine(wallMap, -29, -16, 28, -16, wallCap); // South interior/facade wall
            FillWallLine(wallMap, -29, -16, -29, 20, wallCap); // West outer wall
            FillWallLine(wallMap, 28, -16, 28, 20, wallCap);   // East outer wall

            // North Wing Vertical Dividers
            FillWallLine(wallMap, -10, 13, -10, 19, wallCap); // Kitchen <-> Banquet (Archway Y=8..12)
            FillWallLine(wallMap, -10, 5, -10, 7, wallCap);
            FillWallLine(wallMap, 10, 12, 10, 19, wallCap);   // Banquet <-> Library (Doorway Y=8..11)
            FillWallLine(wallMap, 10, 5, 10, 7, wallCap);

            // Horizontal Mid-Manor Partition (Y=4): Doorways at X=-28..-25, X=-11..-8, X=3..6, X=24..27
            FillWallLine(wallMap, -24, 4, -12, 4, wallCap);
            FillWallLine(wallMap, -7, 4, 2, 4, wallCap);
            FillWallLine(wallMap, 7, 4, 23, 4, wallCap);

            // South Wing Vertical Dividers (all with 4-tile doorways at Y=-10..-7!)
            FillWallLine(wallMap, -12, -6, -12, 3, wallCap);
            FillWallLine(wallMap, -12, -15, -12, -11, wallCap);
            FillWallLine(wallMap, 2, -6, 2, 3, wallCap);
            FillWallLine(wallMap, 2, -15, 2, -11, wallCap);
            FillWallLine(wallMap, 12, -6, 12, 3, wallCap);
            FillWallLine(wallMap, 12, -15, 12, -11, wallCap);

            // Exact tile-aligned baseboard colliders [center = (min + max + 1) * 0.5f]
            GameObject baseboardRoot = new GameObject("WallBaseboardColliders");
            AddColliderBox(baseboardRoot.transform, "Kitchen_NorthWall", new Vector2(-19.0f, 18.5f), new Vector2(18f, 3f));
            AddColliderBox(baseboardRoot.transform, "Banquet_NorthWall", new Vector2(0.5f, 18.5f), new Vector2(19f, 3f));
            AddColliderBox(baseboardRoot.transform, "Library_NorthWall", new Vector2(19.5f, 18.5f), new Vector2(17f, 3f));
            AddColliderBox(baseboardRoot.transform, "FoyerCinema_NorthWall", new Vector2(-18.0f, 2.5f), new Vector2(12f, 3f));
            AddColliderBox(baseboardRoot.transform, "GuestSuite_NorthWall", new Vector2(-2.5f, 2.5f), new Vector2(9f, 3f));
            AddColliderBox(baseboardRoot.transform, "SpaBath_NorthWall", new Vector2(9.5f, 2.5f), new Vector2(5f, 3f));
            AddColliderBox(baseboardRoot.transform, "MasterSuite_NorthWall", new Vector2(18.5f, 2.5f), new Vector2(11f, 3f));

            // ---- C. PROPER 2D MANSION FURNITURE ACROSS ALL 7 UNIQUE ROOMS ----
            GameObject propsRoot = new GameObject("HouseFurnitureAndProps");

            // 1. TOP-LEFT: GOURMET CHEF'S KITCHEN & PANTRY (X=-28..-11, Y=5..16)
            Transform kitchen = CreateFolder("Room_GourmetKitchen", propsRoot.transform);
            PlaceProp(props, "kitchen_marble_range", kitchen, new Vector2(-21.2f, 16.0f), 6, true, new Vector2(7.6f, 2.0f), new Vector2(0f, -0.3f), "GourmetKitchen_KitchenCabinets");
            PlaceProp(props, "kitchen_wall_glass_cabs", kitchen, new Vector2(-21.2f, 18.5f), 4, false);
            PlaceProp(props, "wall_clock_gold", kitchen, new Vector2(-16.2f, 18.6f), 4, false);
            PlaceProp(props, "fridge_smart_plum", kitchen, new Vector2(-13.4f, 16.2f), 6, true, new Vector2(2.0f, 2.3f), new Vector2(0f, -0.6f), "SmartDoubleDoor_Refrigerator");
            PlaceProp(props, "kitchen_marble_island", kitchen, new Vector2(-19.5f, 11.2f), 6, true, new Vector2(4.6f, 1.5f), new Vector2(0f, -0.1f), "KitchenPrepIsland_KitchenCabinets");
            PlaceProp(props, "barstool_velvet", kitchen, new Vector2(-21.3f, 9.5f), 6, true, new Vector2(0.75f, 0.75f), Vector2.zero);
            PlaceProp(props, "barstool_velvet", kitchen, new Vector2(-20.1f, 9.5f), 6, true, new Vector2(0.75f, 0.75f), Vector2.zero);
            PlaceProp(props, "barstool_velvet", kitchen, new Vector2(-18.9f, 9.5f), 6, true, new Vector2(0.75f, 0.75f), Vector2.zero);
            PlaceProp(props, "barstool_velvet", kitchen, new Vector2(-17.7f, 9.5f), 6, true, new Vector2(0.75f, 0.75f), Vector2.zero);
            PlaceProp(props, "pantry_tall_cupboard", kitchen, new Vector2(-26.8f, 14.5f), 6, true, new Vector2(2.0f, 2.0f), new Vector2(0f, -0.5f), "TallKitchenPantry_Cabinet");
            PlaceProp(props, "plant_royal_palm", kitchen, new Vector2(-12.2f, 6.4f), 6, true, new Vector2(1.0f, 1.0f), new Vector2(0f, -0.6f));

            // 2. TOP-CENTER: GRAND BANQUET DINING HALL (X=-9..9, Y=5..16)
            Transform dining = CreateFolder("Room_GrandBanquetDining", propsRoot.transform);
            PlaceProp(props, "buffet_sideboard_royal", dining, new Vector2(-4.2f, 16.2f), 6, true, new Vector2(3.2f, 1.7f), new Vector2(0f, -0.4f), "BanquetWestBuffet_Cabinet");
            PlaceProp(props, "buffet_sideboard_royal", dining, new Vector2(5.0f, 16.2f), 6, true, new Vector2(3.2f, 1.7f), new Vector2(0f, -0.4f), "BanquetEastBuffet_Cabinet");
            PlaceProp(props, "painting_garden_gold", dining, new Vector2(0.5f, 18.5f), 4, false);
            PlaceProp(props, "rug_banquet_royal", dining, new Vector2(0.5f, 10.6f), 2, false);
            PlaceProp(props, "banquet_table_royal", dining, new Vector2(0.5f, 10.6f), 6, true, new Vector2(4.9f, 2.0f), new Vector2(0f, -0.1f));
            PlaceProp(props, "chair_banquet_down", dining, new Vector2(-1.4f, 12.6f), 5, true, new Vector2(0.85f, 0.85f), new Vector2(0f, -0.2f));
            PlaceProp(props, "chair_banquet_down", dining, new Vector2(-0.15f, 12.6f), 5, true, new Vector2(0.85f, 0.85f), new Vector2(0f, -0.2f));
            PlaceProp(props, "chair_banquet_down", dining, new Vector2(1.15f, 12.6f), 5, true, new Vector2(0.85f, 0.85f), new Vector2(0f, -0.2f));
            PlaceProp(props, "chair_banquet_down", dining, new Vector2(2.4f, 12.6f), 5, true, new Vector2(0.85f, 0.85f), new Vector2(0f, -0.2f));
            PlaceProp(props, "chair_banquet_up", dining, new Vector2(-1.4f, 8.6f), 7, true, new Vector2(0.85f, 0.85f), new Vector2(0f, -0.2f));
            PlaceProp(props, "chair_banquet_up", dining, new Vector2(-0.15f, 8.6f), 7, true, new Vector2(0.85f, 0.85f), new Vector2(0f, -0.2f));
            PlaceProp(props, "chair_banquet_up", dining, new Vector2(1.15f, 8.6f), 7, true, new Vector2(0.85f, 0.85f), new Vector2(0f, -0.2f));
            PlaceProp(props, "chair_banquet_up", dining, new Vector2(2.4f, 8.6f), 7, true, new Vector2(0.85f, 0.85f), new Vector2(0f, -0.2f));
            PlaceProp(props, "plant_royal_palm", dining, new Vector2(-8.0f, 15.8f), 6, true, new Vector2(1.0f, 1.0f), new Vector2(0f, -0.6f));
            PlaceProp(props, "plant_royal_palm", dining, new Vector2(8.6f, 15.8f), 6, true, new Vector2(1.0f, 1.0f), new Vector2(0f, -0.6f));

            // 3. TOP-RIGHT: GRAND HOME LIBRARY & ART STUDIO (X=11..27, Y=5..16)
            Transform library = CreateFolder("Room_LibraryArtStudio", propsRoot.transform);
            PlaceProp(props, "rug_persian_library", library, new Vector2(19.5f, 11.4f), 2, false);
            PlaceProp(props, "bookcase_tall_mahogany", library, new Vector2(13.8f, 15.8f), 6, true, new Vector2(2.7f, 2.0f), new Vector2(0f, -0.6f), "LibraryWestBookcase_Cabinet");
            PlaceProp(props, "desk_executive_mahogany", library, new Vector2(18.8f, 15.6f), 6, true, new Vector2(3.6f, 1.6f), new Vector2(0f, -0.3f), "ExecutiveStudyDesk_Drawers");
            PlaceProp(props, "chair_velvet_study", library, new Vector2(18.8f, 13.4f), 6, true, new Vector2(1.0f, 1.0f), Vector2.zero);
            PlaceProp(props, "bookcase_tall_mahogany", library, new Vector2(23.8f, 15.8f), 6, true, new Vector2(2.7f, 2.0f), new Vector2(0f, -0.6f), "LibraryEastBookcase_Cabinet");
            PlaceProp(props, "easel_art_canvas", library, new Vector2(26.2f, 11.2f), 6, true, new Vector2(1.4f, 1.5f), new Vector2(0f, -0.4f));
            PlaceProp(props, "cabinet_art_supplies", library, new Vector2(13.2f, 6.8f), 6, true, new Vector2(2.0f, 1.6f), new Vector2(0f, -0.4f), "ArtSupply_Cabinet");
            PlaceProp(props, "plant_orchid_pot", library, new Vector2(16.8f, 6.6f), 6, true, new Vector2(0.9f, 0.9f), new Vector2(0f, -0.4f));

            // 4. BOTTOM-LEFT: GRAND RECEPTION FOYER & HOME CINEMA LOUNGE (X=-28..-13, Y=-15..3)
            Transform atrium = CreateFolder("Room_GrandReceptionCinema", propsRoot.transform);
            PlaceProp(props, "cinema_console_royal", atrium, new Vector2(-18.2f, 1.0f), 6, true, new Vector2(5.6f, 1.6f), new Vector2(0f, -0.6f), "HomeCinemaConsole_Cabinet");
            PlaceProp(props, "rug_cinema_royal", atrium, new Vector2(-18.2f, -3.4f), 2, false);
            PlaceProp(props, "coffee_table_marble_gold", atrium, new Vector2(-18.2f, -3.4f), 6, true, new Vector2(2.9f, 1.3f), Vector2.zero);
            PlaceProp(props, "sofa_velvet_plum_up", atrium, new Vector2(-18.2f, -6.2f), 6, true, new Vector2(4.4f, 1.7f), new Vector2(0f, -0.1f));
            PlaceProp(props, "sofa_velvet_plum_side", atrium, new Vector2(-23.2f, -3.4f), 6, true, new Vector2(1.7f, 2.9f), Vector2.zero);
            PlaceProp(props, "armchair_emerald", atrium, new Vector2(-13.8f, -3.4f), 6, true, new Vector2(1.7f, 1.6f), Vector2.zero);

            // Far-Left Royal Checkerboard Entry Vestibule (Front Door at X=-20.5!)
            PlaceProp(props, "welcome_mat_manor", atrium, new Vector2(-20.5f, -13.8f), 2, false);
            PlaceProp(props, "rug_runner_plum", atrium, new Vector2(-15.5f, -9.2f), 2, false);
            PlaceProp(props, "coat_shoe_cabinet", atrium, new Vector2(-26.4f, -13.8f), 6, true, new Vector2(2.4f, 1.3f), new Vector2(0f, -0.2f), "FoyerWestCoat_Cabinet");
            PlaceProp(props, "coat_shoe_cabinet", atrium, new Vector2(-14.6f, -13.8f), 6, true, new Vector2(2.4f, 1.3f), new Vector2(0f, -0.2f), "FoyerEastCoat_Cabinet");
            PlaceProp(props, "plant_orchid_pot", atrium, new Vector2(-26.8f, -9.2f), 6, true, new Vector2(0.9f, 0.9f), new Vector2(0f, -0.4f));
            PlaceProp(props, "floor_lamp_gold", atrium, new Vector2(-26.8f, -6.4f), 6, true, new Vector2(0.8f, 0.8f), new Vector2(0f, -0.8f));

            // 5. BOTTOM-MID-LEFT: EMERALD GUEST SUITE & GRAND PIANO SALON (X=-11..1, Y=-15..3)
            Transform guest = CreateFolder("Room_EmeraldGuestPiano", propsRoot.transform);
            PlaceProp(props, "rug_cream_oval", guest, new Vector2(-4.5f, -6.4f), 2, false);
            PlaceProp(props, "bed_emerald_double", guest, new Vector2(-2.6f, -1.6f), 6, true, new Vector2(3.5f, 3.3f), new Vector2(0f, -0.3f));
            PlaceProp(props, "nightstand_royal", guest, new Vector2(-5.8f, -0.6f), 6, true, new Vector2(1.1f, 1.3f), new Vector2(0f, -0.2f), "GuestLeftNightstand_Drawer");
            PlaceProp(props, "nightstand_royal", guest, new Vector2(0.6f, -0.6f), 6, true, new Vector2(1.1f, 1.3f), new Vector2(0f, -0.2f), "GuestRightNightstand_Drawer");
            PlaceProp(props, "lamp_gold_table", guest, new Vector2(0.6f, 0.5f), 7, false);
            PlaceProp(props, "painting_garden_gold", guest, new Vector2(-2.6f, 2.5f), 4, false);
            PlaceProp(props, "wardrobe_classic_mahogany", guest, new Vector2(-9.2f, -3.2f), 6, true, new Vector2(3.2f, 2.3f), new Vector2(0f, -0.6f), "GuestWardrobe_Cabinet");
            PlaceProp(props, "grand_piano_ebony", guest, new Vector2(-1.4f, -12.6f), 6, true, new Vector2(3.2f, 2.0f), new Vector2(0f, -0.3f));
            PlaceProp(props, "piano_bench_ebony", guest, new Vector2(-1.4f, -10.0f), 6, true, new Vector2(1.6f, 0.8f), Vector2.zero);
            PlaceProp(props, "dresser_royal_wide", guest, new Vector2(-8.6f, -13.6f), 6, true, new Vector2(2.9f, 1.6f), new Vector2(0f, -0.4f), "GuestDresser_Drawers");
            PlaceProp(props, "desk_writing_cream", guest, new Vector2(-4.8f, -13.6f), 6, true, new Vector2(2.6f, 1.4f), new Vector2(0f, -0.2f), "GuestWritingDesk_Drawers");

            // 6. BOTTOM-MID-RIGHT: LUXURY MARBLE SPA BATHROOM (X=3..11, Y=-15..3)
            Transform spa = CreateFolder("Room_MarbleSpaBathroom", propsRoot.transform);
            PlaceProp(props, "rug_spa_plush", spa, new Vector2(7.5f, -6.2f), 2, false);
            PlaceProp(props, "vanity_double_marble", spa, new Vector2(9.2f, 0.8f), 6, true, new Vector2(3.1f, 1.3f), new Vector2(0f, -0.6f), "SpaDoubleSink_Cabinet");
            PlaceProp(props, "jacuzzi_marble_spa", spa, new Vector2(6.0f, -13.4f), 6, true, new Vector2(3.6f, 1.8f), new Vector2(0f, -0.2f));
            PlaceProp(props, "toilet_luxury", spa, new Vector2(10.3f, -13.2f), 6, true, new Vector2(1.2f, 1.7f), new Vector2(0f, -0.3f));
            PlaceProp(props, "cabinet_spa_linen", spa, new Vector2(4.2f, -3.2f), 6, true, new Vector2(1.5f, 1.7f), new Vector2(0f, -0.5f), "SpaLinenTower_Cabinet");
            PlaceProp(props, "towel_warmer_gold", spa, new Vector2(10.4f, -4.4f), 6, true, new Vector2(1.2f, 1.2f), new Vector2(0f, -0.2f));

            // 7. BOTTOM-RIGHT: ADRIANNE'S ROYAL MASTER SUITE & HEARTH LOUNGE (X=13..27, Y=-15..3)
            Transform master = CreateFolder("Room_RoyalMasterSuite", propsRoot.transform);
            PlaceProp(props, "rug_lavender_plush", master, new Vector2(18.6f, -6.4f), 2, false);
            PlaceProp(props, "bed_royal_fourposter", master, new Vector2(18.6f, -1.6f), 6, true, new Vector2(3.5f, 3.3f), new Vector2(0f, -0.3f));
            PlaceProp(props, "nightstand_royal", master, new Vector2(15.2f, -0.6f), 6, true, new Vector2(1.1f, 1.3f), new Vector2(0f, -0.2f), "MasterLeftNightstand_Drawer");
            PlaceProp(props, "nightstand_royal", master, new Vector2(22.0f, -0.6f), 6, true, new Vector2(1.1f, 1.3f), new Vector2(0f, -0.2f), "MasterRightNightstand_Drawer");
            PlaceProp(props, "lamp_gold_table", master, new Vector2(15.2f, 0.5f), 7, false);
            PlaceProp(props, "lamp_gold_table", master, new Vector2(22.0f, 0.5f), 7, false);
            PlaceProp(props, "portrait_royal_frame", master, new Vector2(18.6f, 2.5f), 4, false);
            PlaceProp(props, "wardrobe_royal_plum", master, new Vector2(15.2f, -13.2f), 6, true, new Vector2(3.2f, 2.3f), new Vector2(0f, -0.6f), "MasterWardrobe_Cabinet");
            PlaceProp(props, "dresser_royal_wide", master, new Vector2(20.6f, -13.4f), 6, true, new Vector2(2.9f, 1.6f), new Vector2(0f, -0.4f), "MasterDresser_Drawers");
            PlaceProp(props, "vanity_royal_mirror", master, new Vector2(25.4f, -12.8f), 6, true, new Vector2(2.2f, 1.5f), new Vector2(0f, -0.6f), "MasterVanity_Drawer");
            PlaceProp(props, "fireplace_marble_gold", master, new Vector2(25.6f, -4.2f), 6, true, new Vector2(2.4f, 1.8f), new Vector2(0f, -0.5f));
            PlaceProp(props, "curio_display_cabinet", master, new Vector2(25.8f, -8.4f), 6, true, new Vector2(1.9f, 1.9f), new Vector2(0f, -0.5f), "MasterCurio_Cabinet");
            PlaceProp(props, "plant_orchid_pot", master, new Vector2(13.8f, -4.4f), 6, true, new Vector2(0.9f, 0.9f), new Vector2(0f, -0.4f));
            PlaceProp(props, "floor_lamp_gold", master, new Vector2(23.4f, -9.8f), 6, true, new Vector2(0.8f, 0.8f), new Vector2(0f, -0.8f));

            // 8. FRONT ROYAL PLUM MANOR FACADE (Grand Arched Manor Doors on FAR BOTTOM-LEFT!)
            Transform facade = CreateFolder("ExteriorManorFacade", propsRoot.transform);
            PlaceProp(props, "door_manor_double_arched", facade, new Vector2(-20.5f, -18.8f), 5, false);
            PlaceProp(props, "manor_column_pillar", facade, new Vector2(-23.4f, -18.8f), 5, false);
            PlaceProp(props, "manor_column_pillar", facade, new Vector2(-17.6f, -18.8f), 5, false);
            PlaceProp(props, "manor_lantern_gold", facade, new Vector2(-24.9f, -18.1f), 5, false);
            PlaceProp(props, "manor_lantern_gold", facade, new Vector2(-16.1f, -18.1f), 5, false);
            PlaceProp(props, "window_manor_arched", facade, new Vector2(-11.0f, -18.6f), 5, false);
            PlaceProp(props, "window_manor_arched", facade, new Vector2(-4.0f, -18.6f), 5, false);
            PlaceProp(props, "window_manor_arched", facade, new Vector2(3.5f, -18.6f), 5, false);
            PlaceProp(props, "window_manor_arched", facade, new Vector2(11.0f, -18.6f), 5, false);
            PlaceProp(props, "window_manor_arched", facade, new Vector2(18.0f, -18.6f), 5, false);
            PlaceProp(props, "window_manor_arched", facade, new Vector2(24.5f, -18.6f), 5, false);

            // ---- PLAYER (Spawns in Far-Left Grand Reception Foyer!) ----
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LevelPlayerPrefabPath);
            if (playerPrefab == null) playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FallbackPlayerPrefabPath);
            GameObject playerInst = null;
            if (playerPrefab != null)
            {
                playerInst = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
                playerInst.transform.position = new Vector3(-20.5f, -9.8f, 0f);
            }

            // ---- MAIN CAMERA WITH CAMERAFOLLOW ----
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 11.5f;
            cam.backgroundColor = new Color(0.12f, 0.10f, 0.16f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.transform.position = new Vector3(-20.5f, -8.0f, -10f);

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
                    tSo.FindProperty("levelIndex").intValue = 5; // 5 = Level 4: Adrianne's House
                    tSo.FindProperty("replaySceneNameOverride").stringValue = "Level 4 - Adrianne's House";
                    tSo.FindProperty("nextLevelSceneName").stringValue = "LevelSelect";
                    tSo.FindProperty("sortingMinigameSceneName").stringValue = "SortingMinigame";
                    tSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Level4ScenePath);
            Debug.Log("[Level4AdriannesHouseBuilder] Redesigned Level 4: Adrianne's House (unique Far-Left Entry 7-Wing Royal Plum Manor) at " + Level4ScenePath);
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
            Tile top = tiles.ContainsKey("facade_manor_top") ? tiles["facade_manor_top"] : null;
            Tile mid = tiles.ContainsKey("facade_manor_mid") ? tiles["facade_manor_mid"] : null;
            Tile bot = tiles.ContainsKey("facade_manor_base") ? tiles["facade_manor_base"] : null;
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
            Vector2 colliderOffset = default,
            string customObjectName = null)
        {
            if (!props.TryGetValue(spriteName, out Sprite sp) || sp == null) return;

            GameObject go = new GameObject(string.IsNullOrEmpty(customObjectName) ? spriteName : customObjectName);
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
