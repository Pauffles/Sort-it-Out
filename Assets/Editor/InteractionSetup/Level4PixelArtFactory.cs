using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// Generates proper, richly shaded 2D pixel-art tiles and mansion furniture sprites
    /// for Level 4: Adrianne's House (Royal Plum & Cream Grand Estate) into
    /// Assets/Map/Level4_AdriannesHouse/{Tiles,Props}/.
    /// </summary>
    public static class Level4PixelArtFactory
    {
        public const string ArtRoot = "Assets/Map/Level4_AdriannesHouse";
        public const string TilesFolder = ArtRoot + "/Tiles";
        public const string PropsFolder = ArtRoot + "/Props";

        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        private static readonly Color32 Ink = new Color32(38, 28, 34, 255);
        private static readonly Color32 Shadow = new Color32(24, 18, 24, 78);
        private static readonly Color32 Gold = new Color32(236, 198, 92, 255);
        private static readonly Color32 GoldShade = new Color32(188, 146, 56, 255);

        public static void GenerateAll(out Dictionary<string, Tile> tiles, out Dictionary<string, Sprite> props)
        {
            Directory.CreateDirectory(TilesFolder);
            Directory.CreateDirectory(PropsFolder);

            List<string> tilePngs = new List<string>();
            List<string> propPngs = new List<string>();

            // ---------------- 1. CUSTOM ARCHITECTURAL TILES ----------------
            SaveTilePng("wall_royal_plum_cap", MakeRoyalPlumWallCap(), tilePngs);

            SaveFloorSet("floor_walnut_herringbone", MakeWalnutFloor, tilePngs);
            SaveFloorSet("floor_mahogany_library", MakeMahoganyFloor, tilePngs);
            SaveFloorSet("floor_spa_pearl", MakeSpaPearlFloor, tilePngs);
            SaveFloorSet("floor_kitchen_checker", MakeKitchenCheckerFloor, tilePngs);
            SaveFloorSet("floor_honey_guest", MakeHoneyGuestFloor, tilePngs);
            SaveFloorSet("floor_banquet_marble", MakeBanquetMarbleFloor, tilePngs);
            SaveFloorSet("floor_ivory_atrium", MakeIvoryAtriumFloor, tilePngs);
            SaveFloorSet("floor_royal_foyer", MakeRoyalFoyerCheckerFloor, tilePngs);

            SaveWallTriplet("wall_lavender", new Color32(214, 196, 224, 255), new Color32(186, 166, 200, 255), new Color32(114, 74, 128, 255), tilePngs);
            SaveWallTriplet("wall_library_cream", new Color32(238, 224, 196, 255), new Color32(214, 196, 164, 255), new Color32(116, 68, 44, 255), tilePngs);
            SaveWallTriplet("wall_spa_blush", new Color32(238, 224, 228, 255), new Color32(216, 198, 206, 255), new Color32(178, 152, 168, 255), tilePngs, true);
            SaveWallTriplet("wall_kitchen_subway", new Color32(246, 244, 238, 255), new Color32(224, 220, 212, 255), new Color32(126, 86, 134, 255), tilePngs, true);
            SaveWallTriplet("wall_emerald_guest", new Color32(186, 216, 200, 255), new Color32(158, 194, 176, 255), new Color32(138, 96, 62, 255), tilePngs);
            SaveWallTriplet("wall_manor_ivory", new Color32(244, 238, 226, 255), new Color32(224, 214, 198, 255), new Color32(114, 74, 122, 255), tilePngs);

            SaveTilePng("facade_manor_top", MakeManorFacadeTop(), tilePngs);
            SaveTilePng("facade_manor_mid", MakeManorFacadeMid(), tilePngs);
            SaveTilePng("facade_manor_base", MakeManorFacadeBase(), tilePngs);

            // ---------------- 2. PROPER 2D MANSION FURNITURE SPRITES ----------------
            // Master Suite & Guest Suite
            SavePropPng("bed_royal_fourposter", MakeRoyalFourPosterBed(new Color32(132, 68, 154, 255), new Color32(98, 46, 118, 255)), propPngs);
            SavePropPng("bed_emerald_double", MakeRoyalFourPosterBed(new Color32(48, 136, 102, 255), new Color32(34, 102, 76, 255)), propPngs);
            SavePropPng("nightstand_royal", MakeRoyalNightstand(), propPngs);
            SavePropPng("lamp_gold_table", MakeGoldLamp(), propPngs);
            SavePropPng("wardrobe_royal_plum", MakeRoyalWardrobe(new Color32(118, 72, 126, 255), new Color32(92, 54, 102, 255)), propPngs);
            SavePropPng("wardrobe_classic_mahogany", MakeRoyalWardrobe(new Color32(126, 72, 48, 255), new Color32(98, 54, 34, 255)), propPngs);
            SavePropPng("dresser_royal_wide", MakeRoyalDresser(), propPngs);
            SavePropPng("vanity_royal_mirror", MakeRoyalVanity(), propPngs);
            SavePropPng("desk_writing_cream", MakeCreamWritingDesk(), propPngs);

            // Home Library & Art Studio
            SavePropPng("bookcase_tall_mahogany", MakeTallBookcase(), propPngs);
            SavePropPng("desk_executive_mahogany", MakeExecutiveDesk(), propPngs);
            SavePropPng("chair_velvet_study", MakeVelvetChair(new Color32(138, 66, 156, 255)), propPngs);
            SavePropPng("easel_art_canvas", MakeArtEasel(), propPngs);
            SavePropPng("cabinet_art_supplies", MakeArtSupplyCabinet(), propPngs);

            // Luxury Marble Spa Bathroom
            SavePropPng("jacuzzi_marble_spa", MakeMarbleJacuzzi(), propPngs);
            SavePropPng("vanity_double_marble", MakeDoubleMarbleVanity(), propPngs);
            SavePropPng("cabinet_spa_linen", MakeSpaLinenCabinet(), propPngs);
            SavePropPng("toilet_luxury", MakeLuxuryToilet(), propPngs);
            SavePropPng("towel_warmer_gold", MakeGoldTowelWarmer(), propPngs);

            // Gourmet Chef's Kitchen & Pantry
            SavePropPng("kitchen_marble_range", MakeGourmetMarbleCounter(), propPngs);
            SavePropPng("kitchen_wall_glass_cabs", MakeWallGlassCabinets(), propPngs);
            SavePropPng("kitchen_marble_island", MakeMarblePrepIsland(), propPngs);
            SavePropPng("barstool_velvet", MakeVelvetBarstool(), propPngs);
            SavePropPng("fridge_smart_plum", MakeSmartPlumFridge(), propPngs);
            SavePropPng("pantry_tall_cupboard", MakeTallPantry(), propPngs);

            // Grand Banquet Dining Hall
            SavePropPng("banquet_table_royal", MakeBanquetDiningTable(), propPngs);
            SavePropPng("chair_banquet_down", MakeBanquetChair(true), propPngs);
            SavePropPng("chair_banquet_up", MakeBanquetChair(false), propPngs);
            SavePropPng("buffet_sideboard_royal", MakeRoyalBuffet(), propPngs);

            // Grand Atrium, Cinema Lounge, Music & Foyer
            SavePropPng("cinema_console_royal", MakeCinemaMediaConsole(), propPngs);
            SavePropPng("sofa_velvet_plum_up", MakeVelvetSofaUp(), propPngs);
            SavePropPng("sofa_velvet_plum_side", MakeVelvetSofaSide(), propPngs);
            SavePropPng("coffee_table_marble_gold", MakeMarbleCoffeeTable(), propPngs);
            SavePropPng("grand_piano_ebony", MakeGrandPiano(), propPngs);
            SavePropPng("piano_bench_ebony", MakeEbonyBench(), propPngs);
            SavePropPng("fireplace_marble_gold", MakeMarbleFireplace(), propPngs);
            SavePropPng("armchair_emerald", MakeEmeraldArmchair(), propPngs);
            SavePropPng("curio_display_cabinet", MakeCurioCabinet(), propPngs);
            SavePropPng("coat_shoe_cabinet", MakeCoatShoeCabinet(), propPngs);

            // Rugs, Decor & Greenery
            SavePropPng("rug_lavender_plush", MakeOrnateRug(88, 60, new Color32(168, 132, 188, 255), new Color32(136, 98, 158, 255), Gold), propPngs);
            SavePropPng("rug_persian_library", MakeOrnateRug(76, 48, new Color32(158, 54, 62, 255), new Color32(124, 38, 46, 255), Gold), propPngs);
            SavePropPng("rug_spa_plush", MakeOvalRug(48, 30, new Color32(236, 214, 224, 255), Gold), propPngs);
            SavePropPng("rug_cream_oval", MakeOvalRug(68, 46, new Color32(236, 226, 206, 255), new Color32(76, 148, 114, 255)), propPngs);
            SavePropPng("rug_banquet_royal", MakeOrnateRug(108, 68, new Color32(118, 58, 134, 255), new Color32(92, 42, 106, 255), Gold), propPngs);
            SavePropPng("rug_cinema_royal", MakeOrnateRug(104, 64, new Color32(112, 54, 128, 255), new Color32(84, 38, 98, 255), Gold), propPngs);
            SavePropPng("rug_runner_plum", MakeOrnateRug(68, 28, new Color32(132, 66, 148, 255), new Color32(104, 48, 118, 255), Gold), propPngs);
            SavePropPng("welcome_mat_manor", MakeManorWelcomeMat(), propPngs);
            SavePropPng("plant_orchid_pot", MakePottedOrchid(), propPngs);
            SavePropPng("plant_royal_palm", MakeRoyalPalm(), propPngs);
            SavePropPng("floor_lamp_gold", MakeGoldFloorLamp(), propPngs);
            SavePropPng("portrait_royal_frame", MakeRoyalPortrait(), propPngs);
            SavePropPng("painting_garden_gold", MakeGardenPainting(), propPngs);
            SavePropPng("wall_clock_gold", MakeGoldClock(), propPngs);

            // Front Royal Manor Facade
            SavePropPng("door_manor_double_arched", MakeManorDoubleDoor(), propPngs);
            SavePropPng("window_manor_arched", MakeManorArchedWindow(), propPngs);
            SavePropPng("manor_column_pillar", MakeStonePillar(), propPngs);
            SavePropPng("manor_lantern_gold", MakeManorLantern(), propPngs);

            AssetDatabase.Refresh();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string p in tilePngs) ConfigureSprite(p, 16f);
                foreach (string p in propPngs) ConfigureSprite(p, 16f);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();

            tiles = new Dictionary<string, Tile>();
            foreach (string p in tilePngs)
            {
                string key = Path.GetFileNameWithoutExtension(p);
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                string tilePath = TilesFolder + "/" + key + ".asset";
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(tile, tilePath);
                }
                tile.sprite = sp;
                tile.colliderType = key == "wall_royal_plum_cap" ? Tile.ColliderType.Grid : Tile.ColliderType.None;
                EditorUtility.SetDirty(tile);
                tiles[key] = tile;
            }

            props = new Dictionary<string, Sprite>();
            foreach (string p in propPngs)
            {
                string key = Path.GetFileNameWithoutExtension(p);
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                if (sp != null) props[key] = sp;
            }
        }

        // =========================================================================
        // ARCHITECTURAL TILES (16x16)
        // =========================================================================

        private delegate Texture2D FloorFn(int variant);

        private static void SaveFloorSet(string prefix, FloorFn fn, List<string> paths)
        {
            for (int v = 0; v < 4; v++) SaveTilePng($"{prefix}_{v}", fn(v), paths);
        }

        private static void SaveWallTriplet(string prefix, Color32 main, Color32 shade, Color32 trim, List<string> paths, bool tiled = false)
        {
            SaveTilePng(prefix + "_top", MakeWallTile(main, shade, trim, 0, tiled), paths);
            SaveTilePng(prefix + "_mid", MakeWallTile(main, shade, trim, 1, tiled), paths);
            SaveTilePng(prefix + "_bot", MakeWallTile(main, shade, trim, 2, tiled), paths);
        }

        private static Texture2D MakeRoyalPlumWallCap()
        {
            Texture2D t = NewTex(16, 16, new Color32(106, 66, 122, 255));
            Outline(t, 0, 0, 16, 16, new Color32(54, 30, 64, 255));
            Rect(t, 1, 13, 14, 2, new Color32(142, 96, 162, 255));
            Rect(t, 1, 1, 14, 1, new Color32(78, 44, 92, 255));
            Rect(t, 7, 2, 1, 11, new Color32(78, 44, 92, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeWalnutFloor(int v)
        {
            Color32 a = new Color32(146, 102, 72, 255);
            Color32 b = new Color32(134, 92, 64, 255);
            Color32 line = new Color32(102, 68, 46, 255);
            Color32 hi = new Color32(164, 118, 86, 255);
            Texture2D t = NewTex(16, 16, a);
            for (int r = 0; r < 4; r++)
            {
                int y = r * 4;
                Rect(t, 0, y, 16, 4, ((r + v) % 2 == 0) ? a : b);
                Rect(t, 0, y + 3, 16, 1, hi);
                Rect(t, 0, y, 16, 1, line);
                Rect(t, ((r * 6 + v * 5) % 13) + 2, y, 1, 4, line);
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeMahoganyFloor(int v)
        {
            Color32 a = new Color32(124, 74, 52, 255);
            Color32 b = new Color32(112, 66, 46, 255);
            Color32 seam = new Color32(84, 48, 34, 255);
            Texture2D t = NewTex(16, 16, a);
            for (int r = 0; r < 4; r++)
            {
                int y = r * 4;
                Rect(t, 0, y, 16, 4, ((r + v) % 2 == 0) ? a : b);
                Rect(t, 0, y, 16, 1, seam);
                Rect(t, ((r * 5 + v * 4) % 14) + 1, y, 1, 4, seam);
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeSpaPearlFloor(int v)
        {
            Color32 p1 = new Color32(244, 236, 240, 255);
            Color32 p2 = new Color32(232, 220, 228, 255);
            Color32 grout = new Color32(204, 190, 200, 255);
            Texture2D t = NewTex(16, 16, (v % 2 == 0) ? p1 : p2);
            Rect(t, 0, 0, 16, 1, grout);
            Rect(t, 0, 0, 1, 16, grout);
            Rect(t, 0, 0, 2, 2, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeKitchenCheckerFloor(int v)
        {
            Color32 cream = new Color32(242, 238, 230, 255);
            Color32 plum = new Color32(182, 166, 192, 255);
            Color32 grout = new Color32(158, 146, 166, 255);
            Texture2D t = NewTex(16, 16, (v == 0 || v == 3) ? cream : plum);
            Rect(t, 0, 0, 16, 1, grout);
            Rect(t, 0, 0, 1, 16, grout);
            t.Apply();
            return t;
        }

        private static Texture2D MakeHoneyGuestFloor(int v)
        {
            Color32 a = new Color32(196, 152, 102, 255);
            Color32 b = new Color32(184, 140, 92, 255);
            Color32 line = new Color32(148, 108, 68, 255);
            Texture2D t = NewTex(16, 16, a);
            for (int r = 0; r < 4; r++)
            {
                int y = r * 4;
                Rect(t, 0, y, 16, 4, ((r + v) % 2 == 0) ? a : b);
                Rect(t, 0, y, 16, 1, line);
                Rect(t, ((r * 7 + v * 3) % 13) + 1, y, 1, 4, line);
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeBanquetMarbleFloor(int v)
        {
            Color32 m1 = new Color32(228, 208, 196, 255);
            Color32 m2 = new Color32(218, 196, 184, 255);
            Color32 grout = new Color32(184, 162, 152, 255);
            Texture2D t = NewTex(16, 16, (v % 2 == 0) ? m1 : m2);
            Rect(t, 0, 0, 16, 1, grout);
            Rect(t, 0, 0, 1, 16, grout);
            Rect(t, 1, 14, 14, 1, new Color32(242, 224, 214, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeIvoryAtriumFloor(int v)
        {
            Color32 m1 = new Color32(242, 238, 230, 255);
            Color32 m2 = new Color32(234, 228, 220, 255);
            Color32 vein = new Color32(214, 206, 216, 255);
            Color32 grout = new Color32(204, 198, 192, 255);
            Texture2D t = NewTex(16, 16, (v % 2 == 0) ? m1 : m2);
            Rect(t, 0, 0, 16, 1, grout);
            Rect(t, 0, 0, 1, 16, grout);
            for (int i = 2; i < 12; i++) Px(t, (i + v * 3) % 14 + 1, (i + 3) % 14 + 1, vein);
            t.Apply();
            return t;
        }

        private static Texture2D MakeRoyalFoyerCheckerFloor(int v)
        {
            Color32 darkPlum = new Color32(82, 54, 96, 255);
            Color32 cream = new Color32(238, 232, 222, 255);
            Color32 grout = new Color32(62, 42, 74, 255);
            Texture2D t = NewTex(16, 16, (v == 0 || v == 3) ? darkPlum : cream);
            Rect(t, 0, 0, 16, 1, grout);
            Rect(t, 0, 0, 1, 16, grout);
            if (v == 0 || v == 3) Rect(t, 6, 6, 4, 4, GoldShade);
            t.Apply();
            return t;
        }

        private static Texture2D MakeWallTile(Color32 main, Color32 shade, Color32 trim, int band, bool tiled)
        {
            Texture2D t = NewTex(16, 16, main);
            if (tiled)
            {
                for (int y = 0; y < 16; y += 8) Rect(t, 0, y, 16, 1, shade);
                Rect(t, 0, 0, 1, 8, shade);
                Rect(t, 8, 8, 1, 8, shade);
            }
            if (band == 0)
            {
                Rect(t, 0, 13, 16, 3, shade);
                Rect(t, 0, 12, 16, 1, trim);
            }
            else if (band == 2)
            {
                Rect(t, 0, 0, 16, 4, trim);
                Rect(t, 0, 4, 16, 1, GoldShade);
                Rect(t, 0, 0, 16, 1, Ink);
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeManorFacadeTop()
        {
            Texture2D t = NewTex(16, 16, new Color32(244, 238, 226, 255));
            Rect(t, 0, 12, 16, 4, new Color32(118, 72, 138, 255));
            Rect(t, 0, 11, 16, 1, GoldShade);
            Rect(t, 0, 10, 16, 1, new Color32(218, 208, 194, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeManorFacadeMid()
        {
            Texture2D t = NewTex(16, 16, new Color32(244, 238, 226, 255));
            Rect(t, 0, 0, 16, 1, new Color32(232, 224, 210, 255));
            Rect(t, 8, 0, 1, 16, new Color32(236, 228, 214, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeManorFacadeBase()
        {
            Texture2D t = NewTex(16, 16, new Color32(244, 238, 226, 255));
            Rect(t, 0, 0, 16, 6, new Color32(158, 148, 162, 255));
            Rect(t, 0, 6, 16, 1, new Color32(114, 102, 120, 255));
            Rect(t, 7, 0, 1, 6, new Color32(126, 116, 132, 255));
            Rect(t, 0, 0, 16, 1, Ink);
            t.Apply();
            return t;
        }

        // =========================================================================
        // PROPER 2D MANSION FURNITURE SPRITES
        // =========================================================================

        private static Texture2D MakeRoyalFourPosterBed(Color32 velvet, Color32 velvetDark)
        {
            Texture2D t = NewTex(64, 68, Clear);
            Color32 wood = new Color32(94, 54, 42, 255);
            Color32 sheet = new Color32(250, 246, 240, 255);

            Rect(t, 4, 2, 56, 60, Shadow);
            Box(t, 5, 4, 54, 58, wood, Ink);
            // Ornate gold-trimmed headboard
            Box(t, 8, 52, 48, 10, velvetDark, Ink);
            Rect(t, 10, 59, 44, 2, Gold);
            // 4 tall poster corner finials
            Box(t, 3, 56, 7, 10, wood, Ink); Rect(t, 5, 63, 3, 2, Gold);
            Box(t, 54, 56, 7, 10, wood, Ink); Rect(t, 56, 63, 3, 2, Gold);
            Box(t, 3, 3, 7, 8, wood, Ink); Rect(t, 5, 8, 3, 2, Gold);
            Box(t, 54, 3, 7, 8, wood, Ink); Rect(t, 56, 8, 3, 2, Gold);
            // Mattress + 2 pillows + velvet duvet + gold trim
            Box(t, 8, 10, 48, 42, sheet, Ink);
            Box(t, 11, 39, 19, 11, Color.white, Ink);
            Box(t, 34, 39, 19, 11, Color.white, Ink);
            Box(t, 8, 9, 48, 28, velvet, Ink);
            Rect(t, 9, 32, 46, 4, sheet);
            Rect(t, 9, 10, 46, 6, velvetDark);
            Rect(t, 9, 17, 46, 2, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeRoyalNightstand()
        {
            Texture2D t = NewTex(22, 28, Clear);
            Color32 wood = new Color32(112, 66, 52, 255);
            Color32 panel = new Color32(88, 50, 38, 255);
            Rect(t, 2, 1, 18, 24, Shadow);
            Box(t, 2, 3, 18, 22, wood, Ink);
            Rect(t, 3, 20, 16, 4, new Color32(238, 232, 224, 255)); // Marble top
            Box(t, 4, 12, 14, 6, panel, Ink); Rect(t, 9, 14, 4, 2, Gold);
            Box(t, 4, 5, 14, 6, panel, Ink); Rect(t, 9, 7, 4, 2, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeGoldLamp()
        {
            Texture2D t = NewTex(16, 22, Clear);
            Box(t, 5, 2, 6, 4, GoldShade, Ink);
            Box(t, 7, 5, 2, 6, Gold, Ink);
            Box(t, 3, 10, 10, 9, new Color32(252, 242, 194, 255), Ink);
            Rect(t, 4, 11, 8, 1, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeRoyalWardrobe(Color32 main, Color32 panel)
        {
            Texture2D t = NewTex(56, 58, Clear);
            Rect(t, 3, 2, 50, 52, Shadow);
            Box(t, 3, 4, 50, 52, main, Ink);
            Rect(t, 4, 48, 48, 7, new Color32(236, 228, 218, 255));
            Rect(t, 4, 47, 48, 1, Gold);
            Box(t, 6, 15, 21, 30, panel, Ink);
            Box(t, 29, 15, 21, 30, panel, Ink);
            Rect(t, 23, 25, 2, 8, Gold);
            Rect(t, 31, 25, 2, 8, Gold);
            Box(t, 6, 6, 44, 7, panel, Ink);
            Rect(t, 25, 9, 6, 2, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeRoyalDresser()
        {
            Texture2D t = NewTex(50, 40, Clear);
            Color32 wood = new Color32(118, 70, 54, 255);
            Color32 panel = new Color32(92, 52, 38, 255);
            Rect(t, 3, 2, 44, 34, Shadow);
            Box(t, 3, 4, 44, 34, wood, Ink);
            Rect(t, 4, 31, 42, 6, new Color32(242, 238, 230, 255));
            for (int i = 0; i < 3; i++)
            {
                int y = 6 + i * 8;
                Box(t, 6, y, 38, 6, panel, Ink);
                Rect(t, 22, y + 2, 6, 2, Gold);
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeRoyalVanity()
        {
            Texture2D t = NewTex(40, 48, Clear);
            Color32 cream = new Color32(238, 232, 224, 255);
            Box(t, 10, 24, 20, 22, GoldShade, Ink);
            Box(t, 12, 26, 16, 18, new Color32(204, 236, 248, 255), Ink);
            Rect(t, 14, 36, 4, 6, Color.white);
            Box(t, 3, 12, 34, 13, cream, Ink);
            Box(t, 4, 4, 4, 9, cream, Ink);
            Box(t, 32, 4, 4, 9, cream, Ink);
            Box(t, 12, 14, 16, 6, new Color32(214, 204, 218, 255), Ink);
            Rect(t, 18, 16, 4, 2, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeCreamWritingDesk()
        {
            Texture2D t = NewTex(46, 34, Clear);
            Color32 cream = new Color32(236, 228, 214, 255);
            Box(t, 4, 4, 10, 14, cream, Ink); Rect(t, 7, 10, 4, 2, Gold);
            Box(t, 32, 4, 10, 14, cream, Ink); Rect(t, 35, 10, 4, 2, Gold);
            Box(t, 3, 14, 40, 18, new Color32(246, 242, 234, 255), Ink);
            Box(t, 16, 18, 14, 10, new Color32(182, 138, 198, 255), Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeTallBookcase()
        {
            Texture2D t = NewTex(48, 56, Clear);
            Color32 wood = new Color32(108, 60, 38, 255);
            Color32 back = new Color32(58, 34, 24, 255);
            Color32[] books =
            {
                new Color32(148, 66, 168, 255),
                new Color32(52, 138, 104, 255),
                new Color32(212, 74, 68, 255),
                new Color32(232, 186, 68, 255),
                new Color32(66, 128, 194, 255)
            };
            Rect(t, 3, 2, 42, 50, Shadow);
            Box(t, 3, 4, 42, 50, wood, Ink);
            for (int s = 0; s < 3; s++)
            {
                int sy = 16 + s * 12;
                Rect(t, 6, sy, 36, 9, back);
                int x = 7, idx = s * 4;
                while (x < 39)
                {
                    int bw = 3 + (idx % 3);
                    int bh = 6 + ((idx + 1) % 3);
                    if (x + bw > 41) break;
                    Rect(t, x, sy, bw, bh, books[idx % books.Length]);
                    Rect(t, x + bw, sy, 1, bh, Ink);
                    x += bw + 1;
                    idx++;
                }
            }
            // Lower cabinet doors
            Box(t, 6, 6, 17, 8, new Color32(84, 46, 28, 255), Ink);
            Box(t, 25, 6, 17, 8, new Color32(84, 46, 28, 255), Ink);
            Rect(t, 20, 9, 2, 2, Gold); Rect(t, 26, 9, 2, 2, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeExecutiveDesk()
        {
            Texture2D t = NewTex(64, 40, Clear);
            Color32 wood = new Color32(104, 58, 38, 255);
            Color32 pad = new Color32(46, 106, 82, 255);
            Rect(t, 3, 2, 58, 32, Shadow);
            Box(t, 4, 4, 15, 16, wood, Ink); Rect(t, 9, 11, 5, 2, Gold);
            Box(t, 45, 4, 15, 16, wood, Ink); Rect(t, 50, 11, 5, 2, Gold);
            Box(t, 3, 16, 58, 21, new Color32(132, 76, 48, 255), Ink);
            Box(t, 18, 19, 28, 14, pad, Ink); // Leather blotter
            Box(t, 24, 24, 16, 11, new Color32(216, 224, 232, 255), Ink); // Laptop
            Rect(t, 26, 26, 12, 7, new Color32(72, 152, 208, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeVelvetChair(Color32 col)
        {
            Texture2D t = NewTex(22, 26, Clear);
            Box(t, 4, 6, 14, 16, col, Ink);
            Box(t, 6, 2, 10, 5, GoldShade, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeArtEasel()
        {
            Texture2D t = NewTex(30, 44, Clear);
            Color32 wood = new Color32(166, 118, 72, 255);
            Rect(t, 14, 4, 3, 38, wood);
            Rect(t, 6, 4, 3, 24, wood);
            Rect(t, 21, 4, 3, 24, wood);
            Box(t, 4, 16, 22, 22, Color.white, Ink);
            Rect(t, 6, 26, 18, 10, new Color32(168, 122, 204, 255));
            Rect(t, 6, 18, 18, 8, new Color32(72, 164, 106, 255));
            Circle(t, 18, 31, 3, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeArtSupplyCabinet()
        {
            Texture2D t = NewTex(36, 42, Clear);
            Box(t, 3, 4, 30, 36, new Color32(168, 124, 82, 255), Ink);
            for (int i = 0; i < 4; i++)
            {
                int y = 6 + i * 8;
                Box(t, 6, y, 24, 6, new Color32(142, 100, 64, 255), Ink);
                Rect(t, 16, y + 2, 4, 2, Gold);
            }
            // Paint jars on top
            Rect(t, 8, 36, 4, 4, new Color32(226, 74, 74, 255));
            Rect(t, 15, 36, 4, 4, new Color32(72, 158, 224, 255));
            Rect(t, 22, 36, 4, 4, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeMarbleJacuzzi()
        {
            Texture2D t = NewTex(64, 38, Clear);
            Color32 marble = new Color32(244, 240, 244, 255);
            Color32 water = new Color32(94, 198, 232, 255);
            Color32 foam = new Color32(234, 250, 255, 255);
            Rect(t, 3, 2, 58, 32, Shadow);
            Box(t, 3, 4, 58, 32, marble, Ink);
            Outline(t, 5, 6, 54, 28, Gold);
            Box(t, 8, 10, 48, 20, water, Ink);
            Circle(t, 18, 20, 4, foam);
            Circle(t, 32, 22, 5, foam);
            Circle(t, 46, 18, 4, foam);
            Box(t, 52, 20, 6, 5, Gold, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeDoubleMarbleVanity()
        {
            Texture2D t = NewTex(56, 44, Clear);
            // Wide gold-framed mirror
            Box(t, 6, 26, 44, 16, GoldShade, Ink);
            Box(t, 8, 28, 40, 12, new Color32(194, 232, 246, 255), Ink);
            Rect(t, 12, 34, 6, 4, Color.white);
            Rect(t, 36, 34, 6, 4, Color.white);
            // Marble cabinet + dual basins
            Box(t, 4, 4, 48, 20, new Color32(236, 228, 236, 255), Ink);
            Box(t, 8, 13, 16, 9, new Color32(168, 214, 234, 255), Ink);
            Box(t, 32, 13, 16, 9, new Color32(168, 214, 234, 255), Ink);
            Rect(t, 15, 20, 2, 4, Gold); Rect(t, 39, 20, 2, 4, Gold);
            Box(t, 8, 6, 16, 6, new Color32(198, 184, 206, 255), Ink);
            Box(t, 32, 6, 16, 6, new Color32(198, 184, 206, 255), Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeSpaLinenCabinet()
        {
            Texture2D t = NewTex(28, 46, Clear);
            Box(t, 3, 4, 22, 40, new Color32(238, 232, 236, 255), Ink);
            Box(t, 6, 24, 16, 16, new Color32(196, 174, 212, 255), Ink);
            Rect(t, 8, 32, 12, 5, Color.white); // folded towels
            Rect(t, 8, 26, 12, 4, new Color32(238, 198, 216, 255));
            Box(t, 6, 7, 16, 14, new Color32(214, 202, 218, 255), Ink);
            Rect(t, 13, 13, 2, 3, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeLuxuryToilet()
        {
            Texture2D t = NewTex(24, 38, Clear);
            Box(t, 4, 25, 16, 11, Color.white, Ink);
            Rect(t, 10, 31, 4, 2, Gold);
            Box(t, 5, 8, 14, 17, Color.white, Ink);
            Box(t, 7, 11, 10, 11, new Color32(118, 198, 238, 255), Ink);
            Box(t, 7, 3, 10, 6, new Color32(214, 214, 222, 255), Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeGoldTowelWarmer()
        {
            Texture2D t = NewTex(24, 28, Clear);
            Box(t, 4, 3, 3, 22, GoldShade, Ink);
            Box(t, 17, 3, 3, 22, GoldShade, Ink);
            Box(t, 6, 17, 12, 7, new Color32(248, 242, 246, 255), Ink);
            Box(t, 6, 8, 12, 7, new Color32(194, 152, 214, 255), Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeGourmetMarbleCounter()
        {
            Texture2D t = NewTex(128, 44, Clear);
            Color32 cab = new Color32(116, 76, 128, 255);
            Color32 cabPanel = new Color32(94, 58, 106, 255);
            Color32 marble = new Color32(244, 242, 238, 255);

            Rect(t, 3, 2, 122, 36, Shadow);
            Box(t, 3, 4, 122, 36, cab, Ink);
            Box(t, 3, 22, 122, 18, marble, Ink);
            for (int i = 0; i < 4; i++)
            {
                int cx = 6 + i * 29;
                Box(t, cx, 6, 25, 14, cabPanel, Ink);
                Rect(t, cx + 10, 12, 5, 2, Gold);
            }
            // Stainless double sink
            Box(t, 24, 25, 26, 13, new Color32(158, 168, 178, 255), Ink);
            Box(t, 26, 27, 10, 9, new Color32(126, 142, 156, 255), Ink);
            Box(t, 38, 27, 10, 9, new Color32(126, 142, 156, 255), Ink);
            Rect(t, 36, 34, 2, 7, Gold);
            // 6-burner gourmet range
            Box(t, 72, 5, 36, 35, new Color32(52, 52, 60, 255), Ink);
            Box(t, 76, 8, 28, 12, new Color32(34, 34, 38, 255), Ink);
            Rect(t, 78, 18, 24, 2, Gold);
            Circle(t, 80, 34, 3, Ink); Circle(t, 90, 34, 3, Ink); Circle(t, 100, 34, 3, Ink);
            Circle(t, 80, 26, 3, Ink); Circle(t, 90, 26, 3, new Color32(236, 112, 46, 255)); Circle(t, 100, 26, 3, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeWallGlassCabinets()
        {
            Texture2D t = NewTex(112, 24, Clear);
            Box(t, 2, 2, 108, 20, new Color32(118, 76, 130, 255), Ink);
            for (int i = 0; i < 4; i++)
            {
                Box(t, 6 + i * 26, 5, 22, 14, new Color32(188, 220, 234, 255), Ink);
                Rect(t, 8 + i * 26, 11, 18, 2, new Color32(238, 236, 228, 255));
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeMarblePrepIsland()
        {
            Texture2D t = NewTex(80, 32, Clear);
            Rect(t, 3, 2, 74, 26, Shadow);
            Box(t, 3, 4, 74, 26, new Color32(114, 74, 126, 255), Ink);
            Box(t, 2, 14, 76, 16, new Color32(246, 244, 240, 255), Ink);
            Box(t, 12, 17, 16, 9, new Color32(198, 148, 92, 255), Ink);
            Circle(t, 56, 22, 6, new Color32(244, 234, 214, 255));
            Circle(t, 54, 23, 2, new Color32(226, 72, 86, 255));
            Circle(t, 58, 21, 2, new Color32(126, 192, 78, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeVelvetBarstool()
        {
            Texture2D t = NewTex(16, 20, Clear);
            Box(t, 4, 2, 2, 8, GoldShade, Ink);
            Box(t, 10, 2, 2, 8, GoldShade, Ink);
            Circle(t, 8, 12, 6, Ink);
            Circle(t, 8, 12, 5, new Color32(146, 76, 164, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeSmartPlumFridge()
        {
            Texture2D t = NewTex(36, 58, Clear);
            Color32 steel = new Color32(164, 170, 184, 255);
            Color32 hi = new Color32(204, 210, 222, 255);
            Rect(t, 3, 2, 30, 52, Shadow);
            Box(t, 3, 4, 30, 52, steel, Ink);
            Rect(t, 5, 48, 26, 6, hi);
            Rect(t, 18, 22, 1, 32, Ink); // French double doors
            Rect(t, 4, 21, 28, 1, Ink);  // Bottom freezer drawer
            Box(t, 21, 31, 9, 12, new Color32(42, 48, 62, 255), Ink); // Smart touch screen
            Rect(t, 23, 34, 5, 6, new Color32(94, 206, 238, 255));
            Rect(t, 15, 28, 2, 12, Gold); Rect(t, 19, 28, 2, 12, Gold);
            Rect(t, 12, 13, 12, 2, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeTallPantry()
        {
            Texture2D t = NewTex(36, 54, Clear);
            Box(t, 3, 4, 30, 48, new Color32(118, 76, 130, 255), Ink);
            Box(t, 6, 26, 24, 22, new Color32(204, 232, 242, 255), Ink);
            Rect(t, 8, 36, 20, 2, new Color32(154, 108, 68, 255));
            Rect(t, 8, 29, 20, 2, new Color32(154, 108, 68, 255));
            Box(t, 6, 7, 24, 16, new Color32(94, 58, 106, 255), Ink);
            Rect(t, 16, 14, 4, 2, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeBanquetDiningTable()
        {
            Texture2D t = NewTex(84, 42, Clear);
            Color32 wood = new Color32(98, 52, 38, 255);
            Color32 woodHi = new Color32(128, 70, 50, 255);
            Rect(t, 4, 2, 76, 30, Shadow);
            Box(t, 6, 4, 5, 11, wood, Ink);
            Box(t, 73, 4, 5, 11, wood, Ink);
            Box(t, 3, 12, 78, 28, wood, Ink);
            Rect(t, 5, 14, 74, 24, woodHi);
            // Royal plum runner + gold candelabra
            Rect(t, 32, 13, 20, 26, new Color32(126, 62, 144, 255));
            Rect(t, 34, 13, 2, 26, Gold);
            Rect(t, 48, 13, 2, 26, Gold);
            Box(t, 37, 22, 10, 6, Gold, Ink);
            Circle(t, 39, 28, 2, new Color32(254, 236, 128, 255));
            Circle(t, 42, 29, 2, new Color32(254, 236, 128, 255));
            Circle(t, 45, 28, 2, new Color32(254, 236, 128, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeBanquetChair(bool down)
        {
            Texture2D t = NewTex(18, 26, Clear);
            Color32 wood = new Color32(98, 52, 38, 255);
            Color32 plum = new Color32(142, 72, 160, 255);
            if (down)
            {
                Box(t, 3, 13, 12, 11, wood, Ink);
                Rect(t, 5, 15, 8, 7, plum);
                Box(t, 3, 6, 12, 8, plum, Ink);
                Box(t, 4, 2, 2, 5, wood, Ink); Box(t, 12, 2, 2, 5, wood, Ink);
            }
            else
            {
                Box(t, 3, 6, 12, 14, wood, Ink);
                Rect(t, 5, 10, 8, 8, plum);
                Box(t, 4, 2, 2, 5, wood, Ink); Box(t, 12, 2, 2, 5, wood, Ink);
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeRoyalBuffet()
        {
            Texture2D t = NewTex(56, 42, Clear);
            Box(t, 3, 4, 50, 36, new Color32(106, 58, 42, 255), Ink);
            Rect(t, 4, 33, 48, 6, new Color32(242, 236, 228, 255));
            Box(t, 6, 20, 44, 12, new Color32(198, 228, 238, 255), Ink);
            Circle(t, 16, 26, 4, Gold); Circle(t, 28, 26, 4, Color.white); Circle(t, 40, 26, 4, Gold);
            Box(t, 6, 6, 21, 12, new Color32(84, 44, 32, 255), Ink);
            Box(t, 29, 6, 21, 12, new Color32(84, 44, 32, 255), Ink);
            Rect(t, 23, 11, 2, 3, Gold); Rect(t, 31, 11, 2, 3, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeCinemaMediaConsole()
        {
            Texture2D t = NewTex(96, 46, Clear);
            Box(t, 16, 4, 64, 15, new Color32(94, 54, 42, 255), Ink);
            Box(t, 20, 7, 17, 9, new Color32(72, 40, 32, 255), Ink); Rect(t, 27, 11, 3, 2, Gold);
            Box(t, 59, 7, 17, 9, new Color32(72, 40, 32, 255), Ink); Rect(t, 66, 11, 3, 2, Gold);
            Box(t, 40, 9, 16, 6, new Color32(34, 38, 46, 255), Ink);
            // Wide 85" Cinema screen
            Box(t, 18, 21, 60, 23, new Color32(26, 28, 36, 255), Ink);
            Rect(t, 21, 24, 54, 17, new Color32(68, 46, 118, 255));
            Rect(t, 21, 24, 54, 7, new Color32(198, 102, 134, 255));
            Circle(t, 48, 33, 4, Gold);
            // Tower speakers
            Box(t, 3, 4, 10, 34, new Color32(42, 40, 48, 255), Ink);
            Circle(t, 8, 28, 3, GoldShade); Circle(t, 8, 15, 3, GoldShade);
            Box(t, 83, 4, 10, 34, new Color32(42, 40, 48, 255), Ink);
            Circle(t, 88, 28, 3, GoldShade); Circle(t, 88, 15, 3, GoldShade);
            t.Apply();
            return t;
        }

        private static Texture2D MakeVelvetSofaUp()
        {
            Texture2D t = NewTex(76, 36, Clear);
            Color32 plum = new Color32(126, 64, 146, 255);
            Color32 plumHi = new Color32(154, 88, 174, 255);
            Color32 plumDark = new Color32(94, 44, 112, 255);
            Rect(t, 4, 2, 68, 28, Shadow);
            Box(t, 6, 10, 64, 22, plumHi, Ink);
            Rect(t, 27, 12, 1, 18, plumDark); Rect(t, 48, 12, 1, 18, plumDark);
            Box(t, 4, 4, 68, 14, plum, Ink);
            Box(t, 2, 5, 8, 26, plum, Ink);
            Box(t, 66, 5, 8, 26, plum, Ink);
            Box(t, 11, 18, 9, 8, Gold, Ink);
            Box(t, 56, 18, 9, 8, new Color32(236, 226, 206, 255), Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeVelvetSofaSide()
        {
            Texture2D t = NewTex(34, 54, Clear);
            Color32 plum = new Color32(126, 64, 146, 255);
            Color32 plumHi = new Color32(154, 88, 174, 255);
            Rect(t, 3, 2, 28, 48, Shadow);
            Box(t, 9, 5, 22, 44, plumHi, Ink);
            Box(t, 3, 4, 10, 46, plum, Ink);
            Box(t, 4, 42, 26, 8, plum, Ink);
            Box(t, 4, 3, 26, 8, plum, Ink);
            Box(t, 14, 22, 8, 10, Gold, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeMarbleCoffeeTable()
        {
            Texture2D t = NewTex(52, 28, Clear);
            Rect(t, 4, 2, 44, 20, Shadow);
            Box(t, 6, 3, 4, 7, GoldShade, Ink);
            Box(t, 42, 3, 4, 7, GoldShade, Ink);
            Box(t, 3, 8, 46, 18, Gold, Ink);
            Box(t, 5, 10, 42, 14, new Color32(246, 244, 240, 255), Ink);
            Box(t, 12, 13, 12, 8, new Color32(148, 86, 168, 255), Ink);
            Circle(t, 36, 17, 4, new Color32(72, 168, 98, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeGrandPiano()
        {
            Texture2D t = NewTex(58, 50, Clear);
            Color32 ebony = new Color32(42, 38, 46, 255);
            Color32 ebonyHi = new Color32(66, 60, 74, 255);
            Rect(t, 4, 2, 50, 42, Shadow);
            Box(t, 4, 12, 50, 34, ebony, Ink);
            Rect(t, 8, 26, 42, 16, ebonyHi);
            Box(t, 22, 28, 14, 9, new Color32(252, 248, 240, 255), Ink);
            Box(t, 6, 14, 46, 9, Color.white, Ink);
            for (int kx = 8; kx < 50; kx += 4)
                if ((kx / 4) % 4 != 0) Rect(t, kx, 17, 2, 6, Ink);
            Box(t, 8, 4, 4, 9, ebony, Ink);
            Box(t, 46, 4, 4, 9, ebony, Ink);
            Rect(t, 26, 6, 2, 4, Gold); Rect(t, 30, 6, 2, 4, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeEbonyBench()
        {
            Texture2D t = NewTex(30, 16, Clear);
            Box(t, 3, 5, 24, 9, new Color32(42, 38, 46, 255), Ink);
            Rect(t, 5, 7, 20, 5, new Color32(126, 64, 146, 255));
            Box(t, 4, 2, 3, 4, new Color32(42, 38, 46, 255), Ink);
            Box(t, 23, 2, 3, 4, new Color32(42, 38, 46, 255), Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeMarbleFireplace()
        {
            Texture2D t = NewTex(46, 48, Clear);
            Color32 marble = new Color32(238, 234, 236, 255);
            Box(t, 12, 28, 22, 18, marble, Ink);
            Box(t, 3, 4, 40, 26, marble, Ink);
            Box(t, 1, 26, 44, 5, Gold, Ink);
            Box(t, 11, 5, 24, 17, new Color32(34, 28, 32, 255), Ink);
            Circle(t, 23, 12, 6, new Color32(238, 118, 38, 255));
            Circle(t, 23, 10, 4, new Color32(254, 222, 82, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeEmeraldArmchair()
        {
            Texture2D t = NewTex(32, 32, Clear);
            Color32 em = new Color32(48, 134, 102, 255);
            Color32 emHi = new Color32(72, 162, 126, 255);
            Rect(t, 3, 2, 26, 26, Shadow);
            Box(t, 4, 6, 24, 22, emHi, Ink);
            Box(t, 4, 19, 24, 9, em, Ink);
            Box(t, 2, 5, 6, 22, em, Ink);
            Box(t, 24, 5, 6, 22, em, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeCurioCabinet()
        {
            Texture2D t = NewTex(34, 48, Clear);
            Box(t, 3, 4, 28, 42, new Color32(106, 58, 42, 255), Ink);
            Box(t, 6, 18, 22, 25, new Color32(198, 232, 244, 255), Ink);
            Rect(t, 8, 34, 18, 2, Gold); Circle(t, 14, 38, 3, Gold);
            Rect(t, 8, 25, 18, 2, Gold); Circle(t, 21, 29, 3, new Color32(148, 76, 168, 255));
            Box(t, 6, 6, 22, 10, new Color32(84, 44, 32, 255), Ink);
            Rect(t, 15, 10, 4, 2, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeCoatShoeCabinet()
        {
            Texture2D t = NewTex(44, 30, Clear);
            Box(t, 3, 4, 38, 24, new Color32(118, 74, 128, 255), Ink);
            Rect(t, 4, 22, 36, 5, new Color32(242, 238, 232, 255));
            Box(t, 6, 6, 15, 14, new Color32(94, 58, 106, 255), Ink);
            Box(t, 23, 6, 15, 14, new Color32(94, 58, 106, 255), Ink);
            Rect(t, 18, 12, 2, 3, Gold); Rect(t, 24, 12, 2, 3, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeOrnateRug(int w, int h, Color32 main, Color32 inner, Color32 border)
        {
            Texture2D t = NewTex(w, h, Clear);
            Box(t, 3, 2, w - 6, h - 4, main, Ink);
            Outline(t, 6, 5, w - 12, h - 10, border);
            Outline(t, 7, 6, w - 14, h - 12, border);
            Rect(t, 10, 9, w - 20, h - 18, inner);
            Outline(t, 13, 12, w - 26, h - 24, border);
            for (int y = 4; y < h - 4; y += 3)
            {
                Rect(t, 0, y, 3, 1, Gold);
                Rect(t, w - 3, y, 3, 1, Gold);
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeOvalRug(int w, int h, Color32 main, Color32 ring)
        {
            Texture2D t = NewTex(w, h, Clear);
            float cx = (w - 1) * 0.5f, cy = (h - 1) * 0.5f, rx = w * 0.46f, ry = h * 0.44f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    float d = dx * dx + dy * dy;
                    if (d <= 1f)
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

        private static Texture2D MakeManorWelcomeMat()
        {
            Texture2D t = NewTex(48, 24, Clear);
            Box(t, 2, 2, 44, 20, new Color32(114, 62, 130, 255), Ink);
            Outline(t, 5, 5, 38, 14, Gold);
            Rect(t, 14, 11, 20, 2, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakePottedOrchid()
        {
            Texture2D t = NewTex(24, 36, Clear);
            Box(t, 6, 2, 12, 11, new Color32(236, 232, 238, 255), Ink);
            Rect(t, 7, 10, 10, 2, Gold);
            Circle(t, 8, 17, 5, new Color32(48, 134, 72, 255));
            Circle(t, 16, 17, 5, new Color32(48, 134, 72, 255));
            Rect(t, 11, 16, 2, 14, new Color32(58, 142, 74, 255));
            Circle(t, 12, 29, 4, new Color32(226, 134, 232, 255));
            Circle(t, 8, 24, 3, new Color32(246, 186, 242, 255));
            Circle(t, 16, 24, 3, new Color32(246, 186, 242, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeRoyalPalm()
        {
            Texture2D t = NewTex(28, 44, Clear);
            Box(t, 8, 2, 12, 13, new Color32(118, 72, 134, 255), Ink);
            Rect(t, 8, 12, 12, 2, Gold);
            Rect(t, 13, 15, 2, 14, new Color32(84, 126, 62, 255));
            Circle(t, 7, 30, 6, new Color32(46, 132, 68, 255));
            Circle(t, 21, 30, 6, new Color32(46, 132, 68, 255));
            Circle(t, 14, 36, 7, new Color32(66, 162, 86, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeGoldFloorLamp()
        {
            Texture2D t = NewTex(18, 44, Clear);
            Box(t, 5, 2, 8, 4, GoldShade, Ink);
            Box(t, 8, 5, 2, 26, Gold, Ink);
            Box(t, 3, 29, 12, 12, new Color32(252, 244, 206, 255), Ink);
            Rect(t, 4, 30, 10, 1, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeRoyalPortrait()
        {
            Texture2D t = NewTex(36, 30, Clear);
            Box(t, 1, 1, 34, 28, Gold, Ink);
            Rect(t, 4, 4, 28, 22, new Color32(84, 52, 106, 255));
            Circle(t, 18, 17, 5, new Color32(246, 214, 178, 255));
            Rect(t, 12, 6, 12, 7, new Color32(186, 118, 204, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeGardenPainting()
        {
            Texture2D t = NewTex(46, 28, Clear);
            Box(t, 1, 1, 44, 26, Gold, Ink);
            Rect(t, 4, 14, 38, 10, new Color32(168, 214, 244, 255));
            Rect(t, 4, 4, 38, 10, new Color32(72, 156, 86, 255));
            Circle(t, 14, 10, 3, new Color32(226, 98, 152, 255));
            Circle(t, 30, 11, 3, new Color32(248, 214, 82, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeGoldClock()
        {
            Texture2D t = NewTex(18, 18, Clear);
            Circle(t, 9, 9, 8, Ink);
            Circle(t, 9, 9, 7, Gold);
            Circle(t, 9, 9, 5, Color.white);
            Rect(t, 9, 9, 1, 4, Ink); Rect(t, 9, 9, 3, 1, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeManorDoubleDoor()
        {
            Texture2D t = NewTex(54, 58, Clear);
            Color32 frame = new Color32(86, 48, 98, 255);
            Color32 door = new Color32(118, 66, 134, 255);
            Color32 panel = new Color32(94, 50, 108, 255);
            Box(t, 2, 1, 50, 55, frame, Ink);
            Box(t, 6, 42, 42, 10, new Color32(178, 224, 246, 255), Ink);
            Rect(t, 20, 42, 2, 10, Gold); Rect(t, 32, 42, 2, 10, Gold);
            Box(t, 6, 2, 20, 39, door, Ink);
            Box(t, 28, 2, 20, 39, door, Ink);
            Box(t, 9, 22, 14, 15, panel, Ink);
            Box(t, 9, 5, 14, 13, panel, Ink);
            Box(t, 31, 22, 14, 15, panel, Ink);
            Box(t, 31, 5, 14, 13, panel, Ink);
            Rect(t, 23, 18, 2, 5, Gold); Rect(t, 29, 18, 2, 5, Gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeManorArchedWindow()
        {
            Texture2D t = NewTex(44, 44, Clear);
            Color32 frame = new Color32(106, 62, 122, 255);
            Color32 glass = new Color32(176, 224, 248, 255);
            Box(t, 4, 11, 36, 30, frame, Ink);
            Box(t, 7, 14, 14, 24, glass, Ink);
            Box(t, 23, 14, 14, 24, glass, Ink);
            Rect(t, 9, 30, 4, 6, Color.white); Rect(t, 25, 30, 4, 6, Color.white);
            Rect(t, 7, 25, 30, 2, frame);
            Box(t, 2, 2, 40, 10, new Color32(158, 146, 166, 255), Ink);
            for (int x = 6; x <= 36; x += 6)
            {
                Circle(t, x, 13, 3, new Color32(58, 142, 76, 255));
                Circle(t, x, 15, 2, (x % 12 == 0) ? new Color32(226, 134, 234, 255) : new Color32(246, 118, 156, 255));
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeStonePillar()
        {
            Texture2D t = NewTex(16, 62, Clear);
            Box(t, 1, 54, 14, 7, new Color32(236, 230, 224, 255), Ink);
            Box(t, 3, 8, 10, 47, new Color32(228, 222, 214, 255), Ink);
            Rect(t, 6, 10, 1, 43, new Color32(198, 190, 182, 255));
            Rect(t, 9, 10, 1, 43, new Color32(198, 190, 182, 255));
            Box(t, 1, 2, 14, 7, new Color32(214, 206, 198, 255), Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeManorLantern()
        {
            Texture2D t = NewTex(14, 22, Clear);
            Box(t, 4, 16, 6, 4, GoldShade, Ink);
            Box(t, 3, 5, 8, 12, new Color32(254, 234, 146, 255), Ink);
            Box(t, 5, 2, 4, 4, GoldShade, Ink);
            t.Apply();
            return t;
        }

        // --- Pixel & Import Helpers ---
        private static void SaveTilePng(string name, Texture2D tex, List<string> paths)
        {
            string p = TilesFolder + "/" + name + ".png";
            File.WriteAllBytes(p, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            paths.Add(p);
        }

        private static void SavePropPng(string name, Texture2D tex, List<string> paths)
        {
            string p = PropsFolder + "/" + name + ".png";
            File.WriteAllBytes(p, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            paths.Add(p);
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
            else t.SetPixel(x, y, c);
        }

        private static void Rect(Texture2D t, int x0, int y0, int w, int h, Color32 c)
        {
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++) Px(t, x, y, c);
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
                for (int dx = -r; dx <= r; dx++)
                    if (dx * dx + dy * dy <= r2) Px(t, cx + dx, cy + dy, c);
        }
    }
}
