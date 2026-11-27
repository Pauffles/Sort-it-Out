using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// 100% Original procedural pixel-art generator for Level 3: Benggg's House.
    /// Does NOT reference or crop any file from Assets/Imported tile maps/.
    /// Generates custom 16x16 Tile assets (floors, walls, wainscoting, terracotta wall caps)
    /// and detailed top-down pixel-art furniture & decor sprites into Assets/Map/Level3_BengggsHouse/.
    /// </summary>
    public static class Level3PixelArtFactory
    {
        public const string ArtRoot = "Assets/Map/Level3_BengggsHouse";
        public const string TilesFolder = ArtRoot + "/Tiles";
        public const string PropsFolder = ArtRoot + "/Props";

        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        private static readonly Color32 Ink = new Color32(42, 31, 28, 255);
        private static readonly Color32 Shadow = new Color32(28, 22, 20, 72);

        public static void GenerateAll(out Dictionary<string, Tile> tiles, out Dictionary<string, Sprite> props)
        {
            Directory.CreateDirectory(TilesFolder);
            Directory.CreateDirectory(PropsFolder);

            List<string> tilePngPaths = new List<string>();
            List<string> propPngPaths = new List<string>();

            // ---------------- 1. CUSTOM 16x16 TILES ----------------
            SaveTilePng("wall_terracotta_cap", MakeTerracottaWallCap(), tilePngPaths);

            // Floors (4-tile seamless pattern sets: _0, _1, _2, _3)
            SaveFloorSet("floor_bamboo", MakeBambooFloor, tilePngPaths);
            SaveFloorSet("floor_slate_studio", MakeSlateStudioFloor, tilePngPaths);
            SaveFloorSet("floor_aqua_mosaic", MakeAquaMosaicFloor, tilePngPaths);
            SaveFloorSet("floor_kitchen_diamond", MakeKitchenDiamondFloor, tilePngPaths);
            SaveFloorSet("floor_oak_strip", MakeOakStripFloor, tilePngPaths);
            SaveFloorSet("floor_terracotta_clay", MakeTerracottaClayFloor, tilePngPaths);
            SaveFloorSet("floor_cream_marble", MakeCreamMarbleFloor, tilePngPaths);
            SaveFloorSet("floor_foyer_mosaic", MakeFoyerMosaicFloor, tilePngPaths);

            // Wall Faces (top molding + mid plaster + bottom baseboard)
            SaveWallTriplet("wall_sage", new Color32(174, 194, 166, 255), new Color32(150, 172, 142, 255), new Color32(118, 92, 68, 255), tilePngPaths);
            SaveWallTriplet("wall_teal_studio", new Color32(146, 178, 192, 255), new Color32(124, 156, 172, 255), new Color32(72, 82, 96, 255), tilePngPaths);
            SaveWallTriplet("wall_aqua_tile", new Color32(172, 224, 222, 255), new Color32(148, 206, 204, 255), new Color32(112, 172, 174, 255), tilePngPaths, true);
            SaveWallTriplet("wall_butter_kitchen", new Color32(246, 234, 194, 255), new Color32(232, 214, 166, 255), new Color32(184, 140, 102, 255), tilePngPaths, true);
            SaveWallTriplet("wall_skyblue", new Color32(178, 208, 232, 255), new Color32(154, 188, 216, 255), new Color32(226, 222, 212, 255), tilePngPaths);
            SaveWallTriplet("wall_stucco_cream", new Color32(242, 234, 218, 255), new Color32(226, 214, 194, 255), new Color32(156, 114, 84, 255), tilePngPaths);

            // Front Exterior Villa Facade (top cornice, mid cream stucco, bottom stone plinth)
            SaveTilePng("facade_top", MakeVillaFacadeTop(), tilePngPaths);
            SaveTilePng("facade_mid", MakeVillaFacadeMid(), tilePngPaths);
            SaveTilePng("facade_base", MakeVillaFacadeBase(), tilePngPaths);

            // ---------------- 2. CUSTOM PIXEL-ART FURNITURE & PROPS ----------------
            // Master Bedroom
            SavePropPng("bed_king_terracotta", MakeKingBed(new Color32(198, 94, 68, 255), new Color32(158, 66, 46, 255)), propPngPaths);
            SavePropPng("nightstand_bamboo", MakeNightstand(new Color32(194, 148, 94, 255), new Color32(154, 110, 64, 255)), propPngPaths);
            SavePropPng("lamp_warm_table", MakeTableLamp(new Color32(252, 236, 174, 255)), propPngPaths);
            SavePropPng("wardrobe_sliding_oak", MakeSlidingWardrobe(), propPngPaths);
            SavePropPng("vanity_mirror_oak", MakeVanityMirror(), propPngPaths);
            SavePropPng("dresser_bamboo", MakeWideDresser(new Color32(190, 142, 88, 255), new Color32(148, 104, 60, 255)), propPngPaths);
            SavePropPng("rug_abaca_woven", MakeWovenRug(80, 56, new Color32(218, 194, 146, 255), new Color32(192, 162, 112, 255), new Color32(168, 86, 62, 255)), propPngPaths);
            SavePropPng("painting_beach_sunset", MakeSunsetBeachPainting(), propPngPaths);

            // Benggg's Gaming & Study Studio
            SavePropPng("desk_gaming_dual_monitor", MakeGamingDesk(), propPngPaths);
            SavePropPng("chair_gaming_swivel", MakeGamingChair(), propPngPaths);
            SavePropPng("bookshelf_full", MakeBookshelf(), propPngPaths);
            SavePropPng("arcade_cabinet_retro", MakeArcadeCabinet(), propPngPaths);
            SavePropPng("beanbag_coral", MakeBeanbag(new Color32(214, 96, 82, 255), new Color32(172, 68, 56, 255)), propPngPaths);
            SavePropPng("rug_geo_teal", MakeWovenRug(68, 44, new Color32(62, 118, 132, 255), new Color32(48, 96, 110, 255), new Color32(232, 194, 88, 255)), propPngPaths);
            SavePropPng("poster_pixel_game", MakeWallPoster(new Color32(58, 48, 96, 255), new Color32(82, 224, 238, 255)), propPngPaths);

            // Luxury Bathroom & Laundry
            SavePropPng("bathtub_clawfoot_bubbles", MakeClawfootBathtub(), propPngPaths);
            SavePropPng("toilet_ceramic", MakeCeramicToilet(), propPngPaths);
            SavePropPng("sink_vanity_mirror", MakeBathVanitySink(), propPngPaths);
            SavePropPng("washing_machine_front", MakeWashingMachine(), propPngPaths);
            SavePropPng("towel_rack_wood", MakeTowelRack(), propPngPaths);
            SavePropPng("rug_bath_oval", MakeOvalRug(44, 28, new Color32(138, 206, 202, 255), new Color32(232, 246, 244, 255)), propPngPaths);

            // Chef's Kitchen & Breakfast Island
            SavePropPng("kitchen_counter_sink_stove", MakeChefKitchenCounter(), propPngPaths);
            SavePropPng("kitchen_island_bar", MakeKitchenIsland(), propPngPaths);
            SavePropPng("barstool_wood", MakeBarstool(), propPngPaths);
            SavePropPng("fridge_mint_retro", MakeRetroMintFridge(), propPngPaths);
            SavePropPng("pantry_cabinet", MakePantryCabinet(), propPngPaths);
            SavePropPng("wall_clock_round", MakeWallClock(), propPngPaths);
            SavePropPng("spice_rack_wall", MakeSpiceRack(), propPngPaths);

            // Formal Dining Conservatory
            SavePropPng("dining_table_mahogany", MakeMahoganyDiningTable(), propPngPaths);
            SavePropPng("chair_mahogany_down", MakeDiningChair(true), propPngPaths);
            SavePropPng("chair_mahogany_up", MakeDiningChair(false), propPngPaths);
            SavePropPng("buffet_hutch", MakeChinaBuffet(), propPngPaths);
            SavePropPng("rug_dining_terracotta", MakeWovenRug(96, 64, new Color32(182, 92, 68, 255), new Color32(150, 70, 50, 255), new Color32(238, 214, 168, 255)), propPngPaths);

            // Sibling Twin Bedroom
            SavePropPng("bed_twin_coral", MakeTwinBed(new Color32(226, 118, 102, 255), new Color32(188, 86, 72, 255)), propPngPaths);
            SavePropPng("bed_twin_teal", MakeTwinBed(new Color32(82, 168, 178, 255), new Color32(56, 132, 144, 255)), propPngPaths);
            SavePropPng("study_desk_small", MakeSmallStudyDesk(), propPngPaths);
            SavePropPng("toy_chest_wood", MakeToyChest(), propPngPaths);
            SavePropPng("rug_stars_oval", MakeOvalRug(64, 44, new Color32(94, 134, 178, 255), new Color32(246, 216, 106, 255)), propPngPaths);
            SavePropPng("poster_rocket", MakeWallPoster(new Color32(34, 52, 88, 255), new Color32(246, 152, 74, 255)), propPngPaths);

            // Grand Living Lounge & Entry Foyer
            SavePropPng("tv_console_wide", MakeWideTvConsole(), propPngPaths);
            SavePropPng("sofa_sectional_teal", MakeSectionalSofaUp(), propPngPaths);
            SavePropPng("sofa_side_teal", MakeSideSofaRight(), propPngPaths);
            SavePropPng("coffee_table_mahogany", MakeCoffeeTable(), propPngPaths);
            SavePropPng("rug_lounge_terracotta", MakeWovenRug(96, 60, new Color32(174, 82, 64, 255), new Color32(138, 62, 48, 255), new Color32(234, 198, 126, 255)), propPngPaths);
            SavePropPng("piano_upright_wood", MakeUprightPiano(), propPngPaths);
            SavePropPng("piano_bench", MakePianoBench(), propPngPaths);
            SavePropPng("armchair_mustard", MakeMustardArmchair(), propPngPaths);
            SavePropPng("fireplace_brick_hearth", MakeBrickFireplace(), propPngPaths);
            SavePropPng("rug_runner_vert", MakeWovenRug(28, 64, new Color32(222, 206, 176, 255), new Color32(198, 178, 146, 255), new Color32(168, 86, 62, 255)), propPngPaths);
            SavePropPng("rug_runner_horiz", MakeWovenRug(64, 28, new Color32(222, 206, 176, 255), new Color32(198, 178, 146, 255), new Color32(168, 86, 62, 255)), propPngPaths);
            SavePropPng("shoe_bench_foyer", MakeShoeBench(), propPngPaths);
            SavePropPng("welcome_mat", MakeWelcomeMat(), propPngPaths);
            SavePropPng("plant_monstera", MakePottedMonstera(), propPngPaths);
            SavePropPng("plant_palm", MakePottedPalm(), propPngPaths);
            SavePropPng("floor_lamp_brass", MakeBrassFloorLamp(), propPngPaths);

            // Front Villa Facade Doors & Windows
            SavePropPng("door_villa_double", MakeVillaDoubleDoor(), propPngPaths);
            SavePropPng("window_villa_flowerbox", MakeVillaFlowerWindow(), propPngPaths);
            SavePropPng("porch_lantern", MakePorchLantern(), propPngPaths);

            // Import all generated PNGs cleanly at 16 PPU, Point filter, Uncompressed
            AssetDatabase.Refresh();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string p in tilePngPaths) ConfigureSprite(p, 16f);
                foreach (string p in propPngPaths) ConfigureSprite(p, 16f);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();

            // Create/Update Tile ScriptableObjects for every generated tile PNG
            tiles = new Dictionary<string, Tile>();
            foreach (string pngPath in tilePngPaths)
            {
                string key = Path.GetFileNameWithoutExtension(pngPath);
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
                string tileAssetPath = TilesFolder + "/" + key + ".asset";
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tileAssetPath);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(tile, tileAssetPath);
                }
                tile.sprite = sp;
                tile.colliderType = key == "wall_terracotta_cap" ? Tile.ColliderType.Grid : Tile.ColliderType.None;
                EditorUtility.SetDirty(tile);
                tiles[key] = tile;
            }

            props = new Dictionary<string, Sprite>();
            foreach (string pngPath in propPngPaths)
            {
                string key = Path.GetFileNameWithoutExtension(pngPath);
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
                if (sp != null) props[key] = sp;
            }
        }

        // =========================================================================
        // TILE GENERATORS (16x16 SEAMLESS CUSTOM ARCHITECTURAL TILES)
        // =========================================================================

        private delegate Texture2D FloorVariantFn(int variant);

        private static void SaveFloorSet(string prefix, FloorVariantFn fn, List<string> paths)
        {
            for (int v = 0; v < 4; v++)
            {
                SaveTilePng($"{prefix}_{v}", fn(v), paths);
            }
        }

        private static void SaveWallTriplet(string prefix, Color32 mainCol, Color32 shadeCol, Color32 trimCol, List<string> paths, bool tiled = false)
        {
            SaveTilePng(prefix + "_top", MakeWallTile(mainCol, shadeCol, trimCol, 0, tiled), paths);
            SaveTilePng(prefix + "_mid", MakeWallTile(mainCol, shadeCol, trimCol, 1, tiled), paths);
            SaveTilePng(prefix + "_bot", MakeWallTile(mainCol, shadeCol, trimCol, 2, tiled), paths);
        }

        private static Texture2D MakeTerracottaWallCap()
        {
            Texture2D t = NewTex(16, 16, new Color32(154, 78, 56, 255));
            Color32 edge = new Color32(82, 40, 30, 255);
            Color32 hi = new Color32(188, 108, 78, 255);
            Color32 mid = new Color32(154, 78, 56, 255);
            Color32 seam = new Color32(118, 56, 40, 255);

            Rect(t, 0, 0, 16, 16, mid);
            Outline(t, 0, 0, 16, 16, edge);
            Rect(t, 1, 13, 14, 2, hi);
            Rect(t, 1, 1, 14, 1, seam);
            Rect(t, 7, 2, 1, 11, seam);
            t.Apply();
            return t;
        }

        private static Texture2D MakeBambooFloor(int variant)
        {
            Color32 a = new Color32(214, 174, 114, 255);
            Color32 b = new Color32(202, 160, 102, 255);
            Color32 seam = new Color32(166, 126, 76, 255);
            Color32 hi = new Color32(226, 190, 132, 255);
            Texture2D t = NewTex(16, 16, a);
            for (int row = 0; row < 4; row++)
            {
                int y = row * 4;
                Color32 baseC = ((row + variant) % 2 == 0) ? a : b;
                Rect(t, 0, y, 16, 4, baseC);
                Rect(t, 0, y + 3, 16, 1, hi);
                Rect(t, 0, y, 16, 1, seam);
                int jointX = ((row * 7 + variant * 5) % 14) + 1;
                Rect(t, jointX, y, 1, 4, seam);
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeSlateStudioFloor(int variant)
        {
            Color32 c1 = new Color32(94, 102, 116, 255);
            Color32 c2 = new Color32(84, 92, 106, 255);
            Color32 grout = new Color32(66, 72, 84, 255);
            Color32 sheen = new Color32(108, 118, 132, 255);
            Texture2D t = NewTex(16, 16, (variant % 2 == 0) ? c1 : c2);
            Rect(t, 0, 0, 16, 1, grout);
            Rect(t, 0, 0, 1, 16, grout);
            Rect(t, 1, 14, 14, 1, sheen);
            if (variant == 1 || variant == 2)
            {
                Rect(t, 2, 8, 5, 1, sheen);
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeAquaMosaicFloor(int variant)
        {
            Color32 cream = new Color32(238, 244, 240, 255);
            Color32 sea = new Color32(194, 228, 224, 255);
            Color32 grout = new Color32(162, 194, 192, 255);
            Texture2D t = NewTex(16, 16, grout);
            for (int gy = 0; gy < 2; gy++)
            {
                for (int gx = 0; gx < 2; gx++)
                {
                    bool isSea = ((gx + gy + variant) % 2 == 0);
                    Rect(t, gx * 8 + 1, gy * 8 + 1, 7, 7, isSea ? sea : cream);
                }
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeKitchenDiamondFloor(int variant)
        {
            Color32 cream = new Color32(236, 226, 206, 255);
            Color32 creamShade = new Color32(224, 212, 190, 255);
            Color32 grout = new Color32(196, 182, 158, 255);
            Color32 accent = new Color32(198, 116, 86, 255);
            Texture2D t = NewTex(16, 16, (variant % 2 == 0) ? cream : creamShade);
            Rect(t, 0, 0, 16, 1, grout);
            Rect(t, 0, 0, 1, 16, grout);
            // Tiny terracotta corner diamond inlay
            Rect(t, 0, 0, 2, 2, accent);
            Rect(t, 15, 0, 1, 2, accent);
            Rect(t, 0, 15, 2, 1, accent);
            t.Apply();
            return t;
        }

        private static Texture2D MakeOakStripFloor(int variant)
        {
            Color32 o1 = new Color32(174, 122, 76, 255);
            Color32 o2 = new Color32(162, 112, 68, 255);
            Color32 line = new Color32(130, 86, 50, 255);
            Color32 hi = new Color32(188, 138, 90, 255);
            Texture2D t = NewTex(16, 16, o1);
            for (int r = 0; r < 4; r++)
            {
                int y = r * 4;
                Rect(t, 0, y, 16, 4, ((r + variant) % 2 == 0) ? o1 : o2);
                Rect(t, 0, y, 16, 1, line);
                Rect(t, 0, y + 3, 16, 1, hi);
                int jx = ((r * 5 + variant * 6 + 3) % 13) + 2;
                Rect(t, jx, y, 1, 4, line);
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeTerracottaClayFloor(int variant)
        {
            Color32 c1 = new Color32(204, 132, 96, 255);
            Color32 c2 = new Color32(194, 122, 88, 255);
            Color32 grout = new Color32(158, 96, 70, 255);
            Color32 hi = new Color32(218, 150, 112, 255);
            Texture2D t = NewTex(16, 16, (variant % 2 == 0) ? c1 : c2);
            Rect(t, 0, 0, 16, 1, grout);
            Rect(t, 0, 0, 1, 16, grout);
            Rect(t, 1, 14, 14, 1, hi);
            Rect(t, 1, 1, 1, 14, hi);
            t.Apply();
            return t;
        }

        private static Texture2D MakeCreamMarbleFloor(int variant)
        {
            Color32 m1 = new Color32(236, 230, 218, 255);
            Color32 m2 = new Color32(228, 222, 210, 255);
            Color32 vein = new Color32(214, 206, 194, 255);
            Color32 grout = new Color32(198, 190, 178, 255);
            Texture2D t = NewTex(16, 16, (variant % 2 == 0) ? m1 : m2);
            Rect(t, 0, 0, 16, 1, grout);
            Rect(t, 0, 0, 1, 16, grout);
            // Subtle marble diagonal vein
            for (int i = 3; i < 12; i++)
            {
                int vx = (i + variant * 3) % 14 + 1;
                int vy = (i + 2) % 14 + 1;
                Px(t, vx, vy, vein);
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeFoyerMosaicFloor(int variant)
        {
            Color32 dark = new Color32(78, 76, 82, 255);
            Color32 mid = new Color32(94, 90, 96, 255);
            Color32 terra = new Color32(182, 98, 70, 255);
            Color32 grout = new Color32(58, 56, 62, 255);
            Texture2D t = NewTex(16, 16, (variant % 2 == 0) ? dark : mid);
            Rect(t, 0, 0, 16, 1, grout);
            Rect(t, 0, 0, 1, 16, grout);
            Rect(t, 6, 6, 4, 4, terra);
            t.Apply();
            return t;
        }

        private static Texture2D MakeWallTile(Color32 mainCol, Color32 shadeCol, Color32 trimCol, int band, bool tiled)
        {
            Texture2D t = NewTex(16, 16, mainCol);
            if (tiled)
            {
                for (int y = 0; y < 16; y += 8) Rect(t, 0, y, 16, 1, shadeCol);
                Rect(t, 0, 0, 1, 8, shadeCol);
                Rect(t, 8, 8, 1, 8, shadeCol);
            }

            if (band == 0) // Top wall row: ceiling shadow & crown molding
            {
                Rect(t, 0, 13, 16, 3, shadeCol);
                Rect(t, 0, 12, 16, 1, trimCol);
            }
            else if (band == 2) // Bottom wall row: wooden wainscoting / baseboard
            {
                Rect(t, 0, 0, 16, 4, trimCol);
                Rect(t, 0, 4, 16, 1, shadeCol);
                Rect(t, 0, 0, 16, 1, Ink);
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeVillaFacadeTop()
        {
            Texture2D t = NewTex(16, 16, new Color32(242, 232, 212, 255));
            Rect(t, 0, 12, 16, 4, new Color32(186, 94, 64, 255));
            Rect(t, 0, 11, 16, 1, new Color32(138, 64, 42, 255));
            Rect(t, 0, 10, 16, 1, new Color32(214, 200, 178, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeVillaFacadeMid()
        {
            Texture2D t = NewTex(16, 16, new Color32(242, 232, 212, 255));
            Rect(t, 3, 5, 2, 1, new Color32(232, 222, 200, 255));
            Rect(t, 10, 11, 3, 1, new Color32(232, 222, 200, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeVillaFacadeBase()
        {
            Texture2D t = NewTex(16, 16, new Color32(242, 232, 212, 255));
            Rect(t, 0, 0, 16, 6, new Color32(168, 156, 140, 255));
            Rect(t, 0, 6, 16, 1, new Color32(126, 114, 100, 255));
            Rect(t, 7, 0, 1, 6, new Color32(136, 124, 110, 255));
            Rect(t, 0, 0, 16, 1, Ink);
            t.Apply();
            return t;
        }

        // =========================================================================
        // CUSTOM PIXEL-ART FURNITURE & PROP GENERATORS (ZERO IMPORTED ASSETS!)
        // =========================================================================

        private static Texture2D MakeKingBed(Color32 quilt, Color32 quiltDark)
        {
            Texture2D t = NewTex(64, 64, Clear);
            Color32 wood = new Color32(142, 92, 54, 255);
            Color32 woodHi = new Color32(178, 124, 78, 255);
            Color32 sheet = new Color32(244, 240, 232, 255);
            Color32 pillow = new Color32(252, 250, 246, 255);
            Color32 pillowShade = new Color32(214, 210, 204, 255);

            Rect(t, 4, 2, 56, 56, Shadow);
            // Wooden bed frame & headboard
            Box(t, 5, 4, 54, 56, wood, Ink);
            Rect(t, 7, 52, 50, 6, woodHi);
            // Corner posts
            Box(t, 4, 54, 6, 8, woodHi, Ink);
            Box(t, 54, 54, 6, 8, woodHi, Ink);
            Box(t, 4, 3, 6, 7, wood, Ink);
            Box(t, 54, 3, 6, 7, wood, Ink);
            // White mattress sheet
            Box(t, 8, 10, 48, 42, sheet, Ink);
            // Two plump pillows
            Box(t, 11, 39, 19, 11, pillow, Ink);
            Rect(t, 12, 40, 17, 2, pillowShade);
            Box(t, 34, 39, 19, 11, pillow, Ink);
            Rect(t, 35, 40, 17, 2, pillowShade);
            // Folded quilt blanket + accent stripe
            Box(t, 8, 9, 48, 28, quilt, Ink);
            Rect(t, 9, 32, 46, 4, sheet);
            Rect(t, 9, 10, 46, 6, quiltDark);
            Rect(t, 9, 20, 46, 2, new Color32(242, 206, 116, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeTwinBed(Color32 quilt, Color32 quiltDark)
        {
            Texture2D t = NewTex(36, 56, Clear);
            Color32 wood = new Color32(166, 118, 74, 255);
            Color32 sheet = new Color32(246, 244, 238, 255);

            Rect(t, 3, 2, 30, 50, Shadow);
            Box(t, 4, 4, 28, 48, wood, Ink);
            Box(t, 6, 8, 24, 38, sheet, Ink);
            Box(t, 9, 35, 18, 9, Color.white, Ink);
            Box(t, 6, 8, 24, 24, quilt, Ink);
            Rect(t, 7, 28, 22, 3, sheet);
            Rect(t, 7, 9, 22, 5, quiltDark);
            t.Apply();
            return t;
        }

        private static Texture2D MakeNightstand(Color32 wood, Color32 shade)
        {
            Texture2D t = NewTex(20, 26, Clear);
            Rect(t, 2, 1, 16, 22, Shadow);
            Box(t, 2, 3, 16, 21, wood, Ink);
            Rect(t, 3, 18, 14, 5, shade);
            Box(t, 4, 11, 12, 6, shade, Ink);
            Box(t, 4, 5, 12, 6, shade, Ink);
            Rect(t, 9, 13, 2, 2, Ink);
            Rect(t, 9, 7, 2, 2, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeTableLamp(Color32 shadeCol)
        {
            Texture2D t = NewTex(16, 22, Clear);
            Box(t, 5, 2, 6, 4, new Color32(138, 94, 54, 255), Ink);
            Box(t, 7, 5, 2, 6, new Color32(198, 164, 78, 255), Ink);
            Box(t, 3, 10, 10, 9, shadeCol, Ink);
            Rect(t, 4, 11, 8, 2, new Color32(236, 204, 126, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeSlidingWardrobe()
        {
            Texture2D t = NewTex(52, 56, Clear);
            Color32 wood = new Color32(166, 118, 72, 255);
            Color32 top = new Color32(196, 152, 104, 255);
            Color32 panel = new Color32(146, 98, 58, 255);

            Rect(t, 3, 2, 46, 50, Shadow);
            Box(t, 3, 4, 46, 50, wood, Ink);
            Rect(t, 4, 46, 44, 7, top);
            Rect(t, 4, 45, 44, 1, Ink);
            Box(t, 6, 14, 19, 29, panel, Ink);
            Box(t, 27, 14, 19, 29, panel, Ink);
            // Brass handles
            Rect(t, 22, 24, 2, 8, new Color32(232, 196, 96, 255));
            Rect(t, 28, 24, 2, 8, new Color32(232, 196, 96, 255));
            // Lower drawers
            Box(t, 6, 6, 40, 7, panel, Ink);
            Rect(t, 24, 9, 4, 2, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeVanityMirror()
        {
            Texture2D t = NewTex(36, 46, Clear);
            Color32 wood = new Color32(182, 134, 86, 255);
            Color32 glass = new Color32(196, 232, 244, 255);
            Color32 glassHi = new Color32(234, 250, 255, 255);

            // Oval mirror on top
            Box(t, 9, 22, 18, 22, wood, Ink);
            Box(t, 11, 24, 14, 18, glass, Ink);
            Rect(t, 13, 34, 4, 6, glassHi);
            // Vanity desk
            Box(t, 3, 11, 30, 12, wood, Ink);
            Rect(t, 4, 4, 4, 8, wood); Outline(t, 4, 4, 4, 8, Ink);
            Rect(t, 28, 4, 4, 8, wood); Outline(t, 28, 4, 4, 8, Ink);
            Box(t, 12, 13, 12, 5, new Color32(154, 108, 66, 255), Ink);
            Rect(t, 17, 15, 2, 1, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeWideDresser(Color32 wood, Color32 panel)
        {
            Texture2D t = NewTex(48, 38, Clear);
            Rect(t, 3, 2, 42, 32, Shadow);
            Box(t, 3, 4, 42, 32, wood, Ink);
            Rect(t, 4, 29, 40, 6, new Color32(212, 168, 114, 255));
            Rect(t, 4, 28, 40, 1, Ink);
            for (int i = 0; i < 3; i++)
            {
                int y = 6 + i * 7;
                Box(t, 6, y, 36, 6, panel, Ink);
                Rect(t, 22, y + 2, 4, 2, Ink);
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeGamingDesk()
        {
            Texture2D t = NewTex(64, 42, Clear);
            Color32 desk = new Color32(52, 58, 70, 255);
            Color32 deskTop = new Color32(72, 80, 96, 255);
            Color32 cyan = new Color32(66, 224, 242, 255);
            Color32 magenta = new Color32(214, 88, 226, 255);

            Rect(t, 3, 2, 58, 30, Shadow);
            // Desk frame & legs
            Box(t, 3, 14, 58, 18, desk, Ink);
            Rect(t, 4, 16, 56, 15, deskTop);
            Box(t, 4, 4, 5, 11, desk, Ink);
            Box(t, 55, 4, 5, 11, desk, Ink);
            // Dual glowing monitors
            Box(t, 9, 24, 20, 15, new Color32(34, 38, 46, 255), Ink);
            Rect(t, 11, 26, 16, 11, new Color32(28, 66, 98, 255));
            Rect(t, 12, 32, 10, 2, cyan);
            Rect(t, 12, 28, 13, 2, magenta);
            Box(t, 31, 24, 20, 15, new Color32(34, 38, 46, 255), Ink);
            Rect(t, 33, 26, 16, 11, new Color32(42, 34, 78, 255));
            Rect(t, 35, 31, 11, 3, cyan);
            // RGB Keyboard & mouse
            Box(t, 16, 17, 18, 5, new Color32(36, 40, 48, 255), Ink);
            Rect(t, 18, 19, 14, 1, cyan);
            Box(t, 37, 17, 4, 5, new Color32(226, 232, 242, 255), Ink);
            // Gaming PC tower on right with RGB strip
            Box(t, 52, 16, 8, 18, new Color32(32, 36, 44, 255), Ink);
            Rect(t, 54, 19, 2, 12, magenta);
            t.Apply();
            return t;
        }

        private static Texture2D MakeGamingChair()
        {
            Texture2D t = NewTex(22, 28, Clear);
            Box(t, 5, 3, 12, 4, new Color32(48, 52, 62, 255), Ink);
            Box(t, 4, 7, 14, 18, new Color32(42, 46, 56, 255), Ink);
            Rect(t, 6, 9, 10, 14, new Color32(68, 194, 214, 255));
            Rect(t, 8, 11, 6, 10, new Color32(46, 52, 64, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeBookshelf()
        {
            Texture2D t = NewTex(44, 52, Clear);
            Color32 wood = new Color32(138, 88, 52, 255);
            Color32 dark = new Color32(76, 48, 30, 255);
            Color32[] bookCols =
            {
                new Color32(204, 74, 68, 255),
                new Color32(68, 146, 198, 255),
                new Color32(232, 188, 68, 255),
                new Color32(82, 168, 98, 255),
                new Color32(166, 94, 182, 255)
            };

            Rect(t, 3, 2, 38, 46, Shadow);
            Box(t, 3, 4, 38, 46, wood, Ink);
            for (int shelf = 0; shelf < 3; shelf++)
            {
                int sy = 10 + shelf * 12;
                Rect(t, 6, sy, 32, 9, dark);
                int x = 7;
                int bIdx = shelf * 3;
                while (x < 35)
                {
                    int bw = 3 + ((bIdx * 2) % 3);
                    int bh = 6 + (bIdx % 3);
                    if (x + bw > 37) break;
                    Rect(t, x, sy, bw, bh, bookCols[bIdx % bookCols.Length]);
                    Rect(t, x + bw, sy, 1, bh, Ink);
                    x += bw + 1;
                    bIdx++;
                }
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeArcadeCabinet()
        {
            Texture2D t = NewTex(28, 48, Clear);
            Box(t, 3, 4, 22, 42, new Color32(46, 56, 114, 255), Ink);
            // Glowing marquee
            Box(t, 5, 38, 18, 6, new Color32(246, 198, 62, 255), Ink);
            Rect(t, 7, 40, 14, 2, new Color32(220, 68, 72, 255));
            // Screen
            Box(t, 6, 23, 16, 13, new Color32(24, 32, 44, 255), Ink);
            Rect(t, 8, 25, 12, 9, new Color32(46, 188, 172, 255));
            Rect(t, 11, 29, 4, 3, new Color32(250, 228, 88, 255));
            // Control deck & joystick
            Box(t, 4, 17, 20, 6, new Color32(72, 82, 142, 255), Ink);
            Rect(t, 8, 19, 3, 3, new Color32(232, 68, 68, 255));
            Rect(t, 15, 19, 2, 2, new Color32(82, 222, 114, 255));
            Rect(t, 19, 19, 2, 2, new Color32(244, 210, 74, 255));
            // Coin slot
            Box(t, 10, 8, 8, 6, new Color32(32, 36, 48, 255), Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeBeanbag(Color32 main, Color32 shade)
        {
            Texture2D t = NewTex(26, 24, Clear);
            Circle(t, 13, 11, 10, Ink);
            Circle(t, 13, 12, 9, main);
            Circle(t, 13, 10, 6, shade);
            Circle(t, 11, 14, 3, new Color32(236, 138, 122, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeClawfootBathtub()
        {
            Texture2D t = NewTex(60, 34, Clear);
            Color32 porcelain = new Color32(246, 248, 250, 255);
            Color32 shade = new Color32(204, 212, 220, 255);
            Color32 water = new Color32(106, 194, 236, 255);
            Color32 foam = new Color32(236, 250, 255, 255);

            Rect(t, 4, 2, 52, 26, Shadow);
            Box(t, 4, 5, 52, 25, porcelain, Ink);
            Rect(t, 5, 6, 50, 7, shade);
            Box(t, 8, 13, 44, 14, water, Ink);
            // Sparkling soap bubbles
            Circle(t, 16, 20, 4, foam);
            Circle(t, 26, 19, 3, foam);
            Circle(t, 40, 21, 4, foam);
            // Brass faucet & feet
            Box(t, 5, 20, 5, 4, new Color32(218, 184, 92, 255), Ink);
            Box(t, 8, 2, 5, 4, new Color32(198, 162, 76, 255), Ink);
            Box(t, 47, 2, 5, 4, new Color32(198, 162, 76, 255), Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeCeramicToilet()
        {
            Texture2D t = NewTex(24, 38, Clear);
            Color32 white = new Color32(246, 248, 250, 255);
            Color32 shade = new Color32(208, 214, 222, 255);

            Box(t, 4, 25, 16, 11, white, Ink);
            Rect(t, 10, 31, 4, 2, shade);
            Box(t, 5, 8, 14, 17, white, Ink);
            Box(t, 7, 11, 10, 11, new Color32(118, 194, 238, 255), Ink);
            Box(t, 7, 3, 10, 6, shade, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeBathVanitySink()
        {
            Texture2D t = NewTex(36, 44, Clear);
            // Wall mirror
            Box(t, 8, 26, 20, 16, new Color32(182, 222, 236, 255), Ink);
            Rect(t, 11, 34, 5, 6, new Color32(232, 248, 254, 255));
            // Cabinet & basin
            Box(t, 4, 5, 28, 19, new Color32(236, 238, 242, 255), Ink);
            Box(t, 9, 13, 18, 9, new Color32(168, 212, 232, 255), Ink);
            Rect(t, 17, 19, 2, 4, new Color32(138, 146, 158, 255));
            Rect(t, 18, 6, 1, 7, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeWashingMachine()
        {
            Texture2D t = NewTex(28, 36, Clear);
            Box(t, 3, 4, 22, 30, new Color32(236, 240, 244, 255), Ink);
            Rect(t, 4, 27, 20, 6, new Color32(206, 214, 222, 255));
            Rect(t, 6, 29, 6, 2, new Color32(72, 184, 196, 255));
            Circle(t, 14, 15, 7, Ink);
            Circle(t, 14, 15, 6, new Color32(112, 178, 214, 255));
            Circle(t, 12, 17, 2, new Color32(226, 246, 254, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeTowelRack()
        {
            Texture2D t = NewTex(24, 28, Clear);
            Box(t, 4, 3, 3, 22, new Color32(164, 116, 72, 255), Ink);
            Box(t, 17, 3, 3, 22, new Color32(164, 116, 72, 255), Ink);
            Box(t, 6, 17, 12, 7, new Color32(246, 238, 218, 255), Ink);
            Box(t, 6, 8, 12, 7, new Color32(126, 196, 192, 255), Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeChefKitchenCounter()
        {
            Texture2D t = NewTex(112, 44, Clear);
            Color32 wood = new Color32(182, 134, 86, 255);
            Color32 woodPanel = new Color32(154, 108, 66, 255);
            Color32 granite = new Color32(222, 218, 210, 255);
            Color32 graniteShade = new Color32(188, 184, 176, 255);

            Rect(t, 3, 2, 106, 36, Shadow);
            Box(t, 3, 4, 106, 36, wood, Ink);
            // Granite countertop
            Box(t, 3, 22, 106, 18, granite, Ink);
            Rect(t, 4, 23, 104, 3, graniteShade);
            // Cabinet doors along front
            for (int i = 0; i < 4; i++)
            {
                int cx = 6 + i * 25;
                Box(t, cx, 6, 22, 14, woodPanel, Ink);
                Rect(t, cx + 9, 12, 4, 2, Ink);
            }
            // Stainless double sink (left-center)
            Box(t, 26, 25, 24, 13, new Color32(154, 164, 174, 255), Ink);
            Box(t, 28, 27, 9, 9, new Color32(126, 142, 156, 255), Ink);
            Box(t, 39, 27, 9, 9, new Color32(126, 142, 156, 255), Ink);
            Rect(t, 37, 34, 2, 7, new Color32(216, 224, 232, 255));
            // 4-burner gas range & oven (right-center)
            Box(t, 64, 5, 28, 35, new Color32(62, 58, 64, 255), Ink);
            Box(t, 68, 8, 20, 12, new Color32(38, 34, 38, 255), Ink);
            Rect(t, 70, 18, 16, 2, new Color32(214, 218, 224, 255));
            Circle(t, 72, 34, 3, new Color32(34, 34, 38, 255));
            Circle(t, 84, 34, 3, new Color32(34, 34, 38, 255));
            Circle(t, 72, 26, 3, new Color32(34, 34, 38, 255));
            Circle(t, 84, 26, 3, new Color32(226, 112, 48, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeKitchenIsland()
        {
            Texture2D t = NewTex(64, 30, Clear);
            Rect(t, 3, 2, 58, 24, Shadow);
            Box(t, 3, 4, 58, 24, new Color32(174, 126, 80, 255), Ink);
            Box(t, 2, 13, 60, 15, new Color32(236, 232, 222, 255), Ink);
            // Cutting board + fruit bowl on island
            Box(t, 10, 16, 14, 9, new Color32(198, 146, 88, 255), Ink);
            Circle(t, 44, 20, 5, new Color32(198, 92, 68, 255));
            Circle(t, 43, 21, 2, new Color32(246, 206, 68, 255));
            Circle(t, 46, 20, 2, new Color32(114, 188, 76, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeBarstool()
        {
            Texture2D t = NewTex(16, 20, Clear);
            Box(t, 4, 2, 2, 8, new Color32(124, 82, 48, 255), Ink);
            Box(t, 10, 2, 2, 8, new Color32(124, 82, 48, 255), Ink);
            Circle(t, 8, 12, 6, Ink);
            Circle(t, 8, 12, 5, new Color32(204, 154, 96, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeRetroMintFridge()
        {
            Texture2D t = NewTex(32, 56, Clear);
            Color32 mint = new Color32(138, 208, 194, 255);
            Color32 mintHi = new Color32(178, 232, 222, 255);
            Color32 chrome = new Color32(226, 232, 238, 255);

            Rect(t, 3, 2, 26, 50, Shadow);
            Box(t, 3, 4, 26, 50, mint, Ink);
            Rect(t, 5, 46, 22, 6, mintHi);
            Rect(t, 4, 22, 24, 1, Ink); // Freezer / fridge split
            // Chrome handles
            Box(t, 23, 26, 3, 10, chrome, Ink);
            Box(t, 23, 9, 3, 8, chrome, Ink);
            // Cute colorful fridge notes
            Rect(t, 8, 34, 5, 6, new Color32(250, 232, 124, 255));
            Rect(t, 15, 31, 4, 5, new Color32(236, 118, 108, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakePantryCabinet()
        {
            Texture2D t = NewTex(32, 50, Clear);
            Box(t, 3, 4, 26, 44, new Color32(174, 126, 78, 255), Ink);
            Box(t, 6, 24, 20, 20, new Color32(196, 226, 234, 255), Ink);
            Rect(t, 7, 34, 18, 2, new Color32(142, 98, 58, 255));
            Box(t, 6, 7, 20, 14, new Color32(146, 100, 60, 255), Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeMahoganyDiningTable()
        {
            Texture2D t = NewTex(68, 38, Clear);
            Color32 wood = new Color32(126, 68, 44, 255);
            Color32 woodHi = new Color32(154, 88, 56, 255);

            Rect(t, 4, 2, 60, 28, Shadow);
            Box(t, 5, 4, 5, 11, wood, Ink);
            Box(t, 58, 4, 5, 11, wood, Ink);
            Box(t, 3, 12, 62, 24, wood, Ink);
            Rect(t, 5, 14, 58, 20, woodHi);
            // Cream table runner & fruit bowl centerpiece
            Rect(t, 26, 13, 16, 22, new Color32(244, 234, 210, 255));
            Rect(t, 28, 13, 12, 22, new Color32(194, 92, 68, 255));
            Circle(t, 34, 24, 5, new Color32(246, 238, 222, 255));
            Circle(t, 33, 25, 2, new Color32(236, 86, 68, 255));
            Circle(t, 36, 24, 2, new Color32(248, 204, 62, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeDiningChair(bool facingDown)
        {
            Texture2D t = NewTex(18, 26, Clear);
            Color32 wood = new Color32(126, 68, 44, 255);
            Color32 cushion = new Color32(238, 224, 194, 255);
            if (facingDown)
            {
                Box(t, 3, 13, 12, 11, wood, Ink);
                Box(t, 3, 6, 12, 8, cushion, Ink);
                Box(t, 4, 2, 2, 5, wood, Ink);
                Box(t, 12, 2, 2, 5, wood, Ink);
            }
            else
            {
                Box(t, 3, 6, 12, 14, wood, Ink);
                Rect(t, 5, 10, 8, 8, cushion);
                Box(t, 4, 2, 2, 5, wood, Ink);
                Box(t, 12, 2, 2, 5, wood, Ink);
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeChinaBuffet()
        {
            Texture2D t = NewTex(52, 44, Clear);
            Color32 wood = new Color32(132, 76, 48, 255);
            Box(t, 3, 4, 46, 38, wood, Ink);
            Box(t, 6, 22, 40, 17, new Color32(194, 224, 232, 255), Ink);
            // Porcelain plates displayed inside glass
            Circle(t, 14, 30, 4, Color.white);
            Circle(t, 26, 30, 4, Color.white);
            Circle(t, 38, 30, 4, Color.white);
            Box(t, 6, 7, 19, 12, new Color32(106, 58, 36, 255), Ink);
            Box(t, 27, 7, 19, 12, new Color32(106, 58, 36, 255), Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeSmallStudyDesk()
        {
            Texture2D t = NewTex(40, 32, Clear);
            Box(t, 4, 4, 4, 10, new Color32(154, 108, 66, 255), Ink);
            Box(t, 32, 4, 4, 10, new Color32(154, 108, 66, 255), Ink);
            Box(t, 3, 12, 34, 18, new Color32(194, 148, 96, 255), Ink);
            // Open notebook & pencil
            Box(t, 12, 16, 14, 10, new Color32(248, 246, 238, 255), Ink);
            Rect(t, 19, 16, 1, 10, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeToyChest()
        {
            Texture2D t = NewTex(34, 24, Clear);
            Box(t, 3, 4, 28, 18, new Color32(192, 134, 72, 255), Ink);
            Rect(t, 4, 15, 26, 5, new Color32(218, 164, 96, 255));
            Rect(t, 4, 14, 26, 1, Ink);
            Box(t, 14, 11, 6, 5, new Color32(236, 196, 78, 255), Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeWideTvConsole()
        {
            Texture2D t = NewTex(80, 44, Clear);
            Color32 wood = new Color32(118, 72, 46, 255);
            // Media console cabinet
            Box(t, 14, 4, 52, 14, wood, Ink);
            Box(t, 18, 7, 14, 8, new Color32(84, 50, 32, 255), Ink);
            Box(t, 48, 7, 14, 8, new Color32(84, 50, 32, 255), Ink);
            Box(t, 34, 9, 12, 5, new Color32(36, 42, 52, 255), Ink); // Game console
            // Wide flat-screen TV mounted above
            Box(t, 16, 20, 48, 22, new Color32(28, 32, 38, 255), Ink);
            Rect(t, 19, 23, 42, 16, new Color32(52, 146, 198, 255));
            Rect(t, 19, 23, 42, 6, new Color32(72, 168, 92, 255));
            Circle(t, 52, 34, 3, new Color32(252, 232, 118, 255));
            // Twin standing tower speakers left & right
            Box(t, 3, 4, 9, 32, new Color32(42, 44, 52, 255), Ink);
            Circle(t, 7, 26, 3, new Color32(78, 82, 92, 255));
            Circle(t, 7, 14, 3, new Color32(78, 82, 92, 255));
            Box(t, 68, 4, 9, 32, new Color32(42, 44, 52, 255), Ink);
            Circle(t, 72, 26, 3, new Color32(78, 82, 92, 255));
            Circle(t, 72, 14, 3, new Color32(78, 82, 92, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeSectionalSofaUp()
        {
            Texture2D t = NewTex(72, 34, Clear);
            Color32 teal = new Color32(68, 134, 144, 255);
            Color32 tealLight = new Color32(94, 162, 172, 255);
            Color32 tealDark = new Color32(48, 102, 112, 255);

            Rect(t, 4, 2, 64, 26, Shadow);
            // Seat cushions
            Box(t, 6, 10, 60, 20, tealLight, Ink);
            Rect(t, 26, 12, 1, 16, tealDark);
            Rect(t, 46, 12, 1, 16, tealDark);
            // High backrest along bottom (facing North toward TV!)
            Box(t, 4, 4, 64, 13, teal, Ink);
            Rect(t, 6, 5, 60, 4, tealDark);
            // Armrests left & right
            Box(t, 2, 5, 8, 24, teal, Ink);
            Box(t, 62, 5, 8, 24, teal, Ink);
            // Accent throw pillows
            Box(t, 11, 17, 9, 8, new Color32(236, 184, 78, 255), Ink);
            Box(t, 52, 17, 9, 8, new Color32(216, 106, 82, 255), Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeSideSofaRight()
        {
            Texture2D t = NewTex(32, 52, Clear);
            Color32 teal = new Color32(68, 134, 144, 255);
            Color32 tealLight = new Color32(94, 162, 172, 255);

            Rect(t, 3, 2, 26, 46, Shadow);
            Box(t, 9, 5, 20, 42, tealLight, Ink);
            Box(t, 3, 4, 10, 44, teal, Ink);
            Box(t, 4, 41, 24, 8, teal, Ink);
            Box(t, 4, 3, 24, 8, teal, Ink);
            Box(t, 13, 20, 8, 10, new Color32(242, 214, 134, 255), Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeCoffeeTable()
        {
            Texture2D t = NewTex(48, 26, Clear);
            Rect(t, 4, 2, 40, 18, Shadow);
            Box(t, 6, 3, 4, 7, new Color32(102, 54, 34, 255), Ink);
            Box(t, 38, 3, 4, 7, new Color32(102, 54, 34, 255), Ink);
            Box(t, 3, 8, 42, 16, new Color32(138, 76, 48, 255), Ink);
            Rect(t, 5, 10, 38, 12, new Color32(162, 94, 60, 255));
            // Magazines & coffee mug on table
            Box(t, 10, 12, 11, 8, new Color32(246, 242, 232, 255), Ink);
            Rect(t, 12, 16, 7, 2, new Color32(68, 152, 208, 255));
            Circle(t, 33, 16, 3, Color.white);
            t.Apply();
            return t;
        }

        private static Texture2D MakeUprightPiano()
        {
            Texture2D t = NewTex(52, 42, Clear);
            Color32 wood = new Color32(84, 44, 32, 255);
            Color32 woodHi = new Color32(114, 62, 44, 255);

            Rect(t, 3, 2, 46, 36, Shadow);
            Box(t, 3, 4, 46, 36, wood, Ink);
            Rect(t, 5, 28, 42, 10, woodHi);
            // Sheet music on stand
            Box(t, 19, 29, 14, 9, new Color32(250, 248, 240, 255), Ink);
            // Crisp white & black piano keys
            Box(t, 6, 17, 40, 9, Color.white, Ink);
            for (int kx = 8; kx < 44; kx += 4)
            {
                if ((kx / 4) % 4 != 0) Rect(t, kx, 20, 2, 6, Ink);
            }
            // Gold pedals
            Rect(t, 22, 6, 2, 3, new Color32(236, 198, 76, 255));
            Rect(t, 28, 6, 2, 3, new Color32(236, 198, 76, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakePianoBench()
        {
            Texture2D t = NewTex(28, 16, Clear);
            Box(t, 3, 5, 22, 9, new Color32(84, 44, 32, 255), Ink);
            Rect(t, 5, 7, 18, 5, new Color32(124, 68, 48, 255));
            Box(t, 4, 2, 3, 4, new Color32(84, 44, 32, 255), Ink);
            Box(t, 21, 2, 3, 4, new Color32(84, 44, 32, 255), Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeMustardArmchair()
        {
            Texture2D t = NewTex(30, 30, Clear);
            Color32 gold = new Color32(218, 164, 58, 255);
            Color32 goldHi = new Color32(238, 190, 86, 255);
            Rect(t, 3, 2, 24, 24, Shadow);
            Box(t, 4, 6, 22, 20, goldHi, Ink);
            Box(t, 4, 18, 22, 9, gold, Ink);
            Box(t, 2, 5, 6, 20, gold, Ink);
            Box(t, 22, 5, 6, 20, gold, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeBrickFireplace()
        {
            Texture2D t = NewTex(42, 46, Clear);
            Color32 brick = new Color32(174, 84, 62, 255);
            Color32 mortar = new Color32(134, 60, 44, 255);
            Color32 mantel = new Color32(118, 74, 46, 255);

            // Chimney
            Box(t, 12, 26, 18, 19, brick, Ink);
            // Main hearth body
            Box(t, 3, 4, 36, 24, brick, Ink);
            for (int y = 8; y < 26; y += 5) Rect(t, 4, y, 34, 1, mortar);
            // Wooden mantel shelf
            Box(t, 1, 25, 40, 5, mantel, Ink);
            // Firebox with glowing flames!
            Box(t, 10, 5, 22, 16, new Color32(36, 28, 28, 255), Ink);
            Circle(t, 21, 11, 6, new Color32(238, 116, 36, 255));
            Circle(t, 21, 10, 4, new Color32(252, 214, 68, 255));
            Rect(t, 14, 6, 14, 3, new Color32(96, 56, 34, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeShoeBench()
        {
            Texture2D t = NewTex(40, 22, Clear);
            Box(t, 3, 4, 34, 16, new Color32(168, 118, 72, 255), Ink);
            Box(t, 4, 13, 32, 7, new Color32(226, 214, 188, 255), Ink);
            Rect(t, 8, 6, 8, 5, new Color32(62, 92, 134, 255));
            Rect(t, 22, 6, 8, 5, new Color32(182, 72, 62, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeWelcomeMat()
        {
            Texture2D t = NewTex(44, 24, Clear);
            Box(t, 2, 2, 40, 20, new Color32(194, 146, 86, 255), Ink);
            Outline(t, 5, 5, 34, 14, new Color32(138, 86, 46, 255));
            Rect(t, 12, 11, 20, 2, new Color32(102, 62, 34, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakePottedMonstera()
        {
            Texture2D t = NewTex(24, 34, Clear);
            // Terracotta pot
            Box(t, 6, 2, 12, 11, new Color32(188, 96, 66, 255), Ink);
            Box(t, 5, 11, 14, 3, new Color32(212, 118, 84, 255), Ink);
            // Lush broadleaf leaves
            Circle(t, 8, 20, 6, new Color32(42, 118, 64, 255));
            Circle(t, 16, 21, 6, new Color32(54, 142, 76, 255));
            Circle(t, 12, 26, 6, new Color32(72, 168, 92, 255));
            Circle(t, 12, 18, 4, new Color32(36, 102, 54, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakePottedPalm()
        {
            Texture2D t = NewTex(28, 42, Clear);
            Box(t, 8, 2, 12, 12, new Color32(228, 220, 202, 255), Ink);
            Rect(t, 13, 14, 2, 14, new Color32(94, 126, 62, 255));
            Circle(t, 7, 28, 6, new Color32(58, 138, 68, 255));
            Circle(t, 21, 28, 6, new Color32(58, 138, 68, 255));
            Circle(t, 14, 34, 7, new Color32(78, 168, 86, 255));
            Circle(t, 14, 24, 5, new Color32(48, 122, 58, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeBrassFloorLamp()
        {
            Texture2D t = NewTex(18, 44, Clear);
            Box(t, 5, 2, 8, 4, new Color32(184, 146, 64, 255), Ink);
            Box(t, 8, 5, 2, 26, new Color32(204, 166, 76, 255), Ink);
            Box(t, 3, 29, 12, 12, new Color32(252, 240, 188, 255), Ink);
            Rect(t, 4, 30, 10, 2, new Color32(236, 208, 132, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeSunsetBeachPainting()
        {
            Texture2D t = NewTex(44, 28, Clear);
            Box(t, 1, 1, 42, 26, new Color32(138, 86, 48, 255), Ink);
            Rect(t, 4, 13, 36, 11, new Color32(246, 162, 92, 255));
            Rect(t, 4, 18, 36, 6, new Color32(238, 118, 88, 255));
            Circle(t, 22, 14, 5, new Color32(254, 232, 126, 255));
            Rect(t, 4, 4, 36, 9, new Color32(62, 138, 188, 255));
            Rect(t, 4, 4, 36, 3, new Color32(232, 204, 142, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeWallPoster(Color32 bg, Color32 accent)
        {
            Texture2D t = NewTex(24, 28, Clear);
            Box(t, 1, 1, 22, 26, Color.white, Ink);
            Rect(t, 3, 3, 18, 22, bg);
            Circle(t, 12, 16, 5, accent);
            Rect(t, 6, 6, 12, 3, Color.white);
            t.Apply();
            return t;
        }

        private static Texture2D MakeWallClock()
        {
            Texture2D t = NewTex(18, 18, Clear);
            Circle(t, 9, 9, 8, Ink);
            Circle(t, 9, 9, 7, new Color32(168, 112, 66, 255));
            Circle(t, 9, 9, 5, new Color32(252, 250, 242, 255));
            Rect(t, 9, 9, 1, 4, Ink);
            Rect(t, 9, 9, 3, 1, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeSpiceRack()
        {
            Texture2D t = NewTex(36, 20, Clear);
            Box(t, 2, 3, 32, 4, new Color32(158, 108, 66, 255), Ink);
            Color32[] jars =
            {
                new Color32(218, 78, 62, 255),
                new Color32(238, 192, 68, 255),
                new Color32(84, 162, 76, 255),
                new Color32(198, 124, 62, 255)
            };
            for (int i = 0; i < 4; i++)
            {
                Box(t, 5 + i * 7, 7, 5, 9, jars[i], Ink);
                Rect(t, 6 + i * 7, 15, 3, 2, new Color32(226, 220, 204, 255));
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeWovenRug(int w, int h, Color32 main, Color32 stripe, Color32 border)
        {
            Texture2D t = NewTex(w, h, Clear);
            Box(t, 3, 2, w - 6, h - 4, main, Ink);
            Outline(t, 6, 5, w - 12, h - 10, border);
            Outline(t, 7, 6, w - 14, h - 12, border);
            for (int y = 9; y < h - 9; y += 4)
            {
                Rect(t, 9, y, w - 18, 2, stripe);
            }
            // Tassel fringe on left & right edges
            for (int y = 4; y < h - 4; y += 3)
            {
                Rect(t, 0, y, 3, 1, new Color32(236, 226, 204, 255));
                Rect(t, w - 3, y, 3, 1, new Color32(236, 226, 204, 255));
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeOvalRug(int w, int h, Color32 main, Color32 ring)
        {
            Texture2D t = NewTex(w, h, Clear);
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            float rx = w * 0.46f;
            float ry = h * 0.44f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - cx) / rx;
                    float dy = (y - cy) / ry;
                    float d = dx * dx + dy * dy;
                    if (d <= 1.0f)
                    {
                        if (d > 0.90f) Px(t, x, y, Ink);
                        else if (d > 0.72f && d < 0.82f) Px(t, x, y, ring);
                        else Px(t, x, y, main);
                    }
                }
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeVillaDoubleDoor()
        {
            Texture2D t = NewTex(48, 54, Clear);
            Color32 frame = new Color32(104, 58, 36, 255);
            Color32 door = new Color32(152, 92, 52, 255);
            Color32 panel = new Color32(126, 72, 40, 255);
            Color32 brass = new Color32(244, 206, 88, 255);

            Box(t, 2, 1, 44, 51, frame, Ink);
            // Glass transom window on top
            Box(t, 6, 40, 36, 9, new Color32(168, 218, 240, 255), Ink);
            Rect(t, 18, 40, 2, 9, frame);
            Rect(t, 28, 40, 2, 9, frame);
            // Left & right double carved doors
            Box(t, 6, 2, 17, 37, door, Ink);
            Box(t, 25, 2, 17, 37, door, Ink);
            Box(t, 9, 21, 11, 14, panel, Ink);
            Box(t, 9, 5, 11, 12, panel, Ink);
            Box(t, 28, 21, 11, 14, panel, Ink);
            Box(t, 28, 5, 11, 12, panel, Ink);
            // Brass handles
            Rect(t, 20, 17, 2, 4, brass);
            Rect(t, 26, 17, 2, 4, brass);
            t.Apply();
            return t;
        }

        private static Texture2D MakeVillaFlowerWindow()
        {
            Texture2D t = NewTex(46, 40, Clear);
            Color32 frame = new Color32(128, 76, 46, 255);
            Color32 sky = new Color32(168, 220, 244, 255);
            Color32 hi = new Color32(224, 246, 255, 255);

            // Double lattice window
            Box(t, 4, 11, 38, 27, frame, Ink);
            Box(t, 7, 14, 15, 21, sky, Ink);
            Box(t, 24, 14, 15, 21, sky, Ink);
            Rect(t, 9, 27, 5, 5, hi);
            Rect(t, 26, 27, 5, 5, hi);
            Rect(t, 7, 24, 32, 2, frame);
            // Terracotta flower planter box underneath
            Box(t, 2, 2, 42, 10, new Color32(186, 92, 62, 255), Ink);
            // Greenery & red/yellow blossoms
            for (int x = 6; x <= 38; x += 6)
            {
                Circle(t, x, 13, 3, new Color32(62, 148, 72, 255));
                Circle(t, x, 15, 2, (x % 12 == 0) ? new Color32(246, 212, 72, 255) : new Color32(232, 74, 72, 255));
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakePorchLantern()
        {
            Texture2D t = NewTex(14, 22, Clear);
            Box(t, 4, 16, 6, 4, new Color32(56, 52, 54, 255), Ink);
            Box(t, 3, 5, 8, 12, new Color32(252, 228, 134, 255), Ink);
            Box(t, 5, 2, 4, 4, new Color32(56, 52, 54, 255), Ink);
            t.Apply();
            return t;
        }

        // =========================================================================
        // PIXEL DRAWING & IMPORTER HELPERS
        // =========================================================================

        private static void SaveTilePng(string name, Texture2D tex, List<string> paths)
        {
            string path = TilesFolder + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            paths.Add(path);
        }

        private static void SavePropPng(string name, Texture2D tex, List<string> paths)
        {
            string path = PropsFolder + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            paths.Add(path);
        }

        private static void ConfigureSprite(string path, float ppu)
        {
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.spritePixelsPerUnit = ppu;
            ti.wrapMode = TextureWrapMode.Clamp;

            TextureImporterSettings st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(st);
            ti.SaveAndReimport();
        }

        private static Texture2D NewTex(int w, int h, Color32 fill)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] arr = new Color32[w * h];
            for (int i = 0; i < arr.Length; i++) arr[i] = fill;
            t.SetPixels32(arr);
            return t;
        }

        private static void Px(Texture2D t, int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= t.width || y >= t.height) return;
            if (c.a < 255)
            {
                Color dst = t.GetPixel(x, y);
                float a = c.a / 255f;
                Color src = c;
                t.SetPixel(x, y, new Color(
                    src.r * a + dst.r * (1f - a),
                    src.g * a + dst.g * (1f - a),
                    src.b * a + dst.b * (1f - a),
                    Mathf.Clamp01(a + dst.a * (1f - a))));
            }
            else
            {
                t.SetPixel(x, y, c);
            }
        }

        private static void Rect(Texture2D t, int x0, int y0, int w, int h, Color32 c)
        {
            for (int y = y0; y < y0 + h; y++)
            {
                for (int x = x0; x < x0 + w; x++) Px(t, x, y, c);
            }
        }

        private static void Outline(Texture2D t, int x0, int y0, int w, int h, Color32 c)
        {
            Rect(t, x0, y0, w, 1, c);
            Rect(t, x0, y0 + h - 1, w, 1, c);
            Rect(t, x0, y0, 1, h, c);
            Rect(t, x0 + w - 1, y0, 1, h, c);
        }

        private static void Box(Texture2D t, int x0, int y0, int w, int h, Color32 fill, Color32 border)
        {
            Rect(t, x0, y0, w, h, fill);
            Outline(t, x0, y0, w, h, border);
        }

        private static void Circle(Texture2D t, int cx, int cy, int r, Color32 c)
        {
            int r2 = r * r;
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy <= r2) Px(t, cx + dx, cy + dy, c);
                }
            }
        }
    }
}
