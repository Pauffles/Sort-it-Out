using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GenSanPlazaEditor
{
    public sealed class ArtSet
    {
        public readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

        public Sprite Get(string key)
        {
            Sprite s;
            if (!Sprites.TryGetValue(key, out s) || s == null)
                throw new System.Exception("[GenSanPlaza] Missing sprite: " + key);
            return s;
        }
    }

    public sealed class BuildingSpec
    {
        public string Key;
        public string Label;
        public int Tw;
        public int Stories;
        public int RoofTiles;
        public int WallCol, WallRow;   // top-left tile of a 4x2 wall block in floorswalls_LRK
        public int WainCol;            // left column of a 4-wide wainscot block (row 3/4)
        public int RoofKind;           // 0 wood, 1 dark wood, 2 brick, 3 cyan, 4 cream
        public bool GrayFrames;
        public bool HasAwning;
        public Color32 AwningA, AwningB;
        public string Kind = "plain";  // plain, cityhall, church, clinic

        public int FacadeTiles { get { return 4 + 3 * (Stories - 1); } }
        public int Th { get { return FacadeTiles + RoofTiles; } }
    }

    /// <summary>
    /// Builds all pixel art for the General Santos Plaza map in the visual style of the Level 1 tilesets:
    /// 16x16 tiles at 16 PPU, point filtered, soft pastel palette, dark brown outlines.
    /// Floors, wall colours, doors and windows are cut directly from the Level 1 tile sheets.
    /// </summary>
    public static class GenSanPlazaArt
    {
        public const string Root = "Assets/Map/GenSanPlaza";
        public const string ArtFolder = Root + "/Art";
        private const string OldArtFolder = Root + "/Sprites";
        private const string FloorSheetPath = "Assets/Imported tile maps/floors/floorswalls_LRK.png";
        private const string DoorSheetPath = "Assets/Imported tile maps/doorswindowsstairs_LRK.png";

        // ---- Palette sampled from the Level 1 tilesets ----
        private static readonly Color32 Ink = new Color32(63, 41, 24, 255);
        private static readonly Color32 BrownD = new Color32(96, 64, 40, 255);
        private static readonly Color32 BrownM = new Color32(140, 96, 58, 255);
        private static readonly Color32 Wood = new Color32(184, 136, 75, 255);
        private static readonly Color32 Orange = new Color32(217, 162, 91, 255);
        private static readonly Color32 Cream = new Color32(242, 229, 175, 255);
        private static readonly Color32 White = new Color32(242, 242, 242, 255);
        private static readonly Color32 GrayXL = new Color32(230, 228, 227, 255);
        private static readonly Color32 GrayL = new Color32(217, 215, 210, 255);
        private static readonly Color32 GrayM = new Color32(180, 176, 169, 255);
        private static readonly Color32 GrayD = new Color32(92, 90, 88, 255);
        private static readonly Color32 Cyan = new Color32(179, 230, 226, 255);
        private static readonly Color32 CyanD = new Color32(120, 184, 190, 255);
        private static readonly Color32 Gold = new Color32(214, 170, 70, 255);
        private static readonly Color32 LeafD = new Color32(74, 118, 66, 255);
        private static readonly Color32 LeafM = new Color32(104, 150, 84, 255);
        private static readonly Color32 LeafL = new Color32(146, 190, 108, 255);
        private static readonly Color32 GrassBase = new Color32(150, 190, 112, 255);
        private static readonly Color32 GrassDark = new Color32(126, 168, 92, 255);
        private static readonly Color32 GrassLight = new Color32(172, 208, 132, 255);
        private static readonly Color32 RoadYellow = new Color32(240, 206, 110, 255);
        private static readonly Color32 RoadWhite = new Color32(226, 224, 218, 255);
        private static readonly Color32 Red = new Color32(206, 60, 66, 255);
        private static readonly Color32 Blue = new Color32(70, 110, 176, 255);
        private static readonly Color32 BlueL = new Color32(128, 170, 226, 255);
        private static readonly Color32 Bronze = new Color32(122, 90, 56, 255);
        private static readonly Color32 BronzeL = new Color32(170, 130, 82, 255);
        private static readonly Color32 BronzeD = new Color32(84, 60, 38, 255);

        public static readonly List<BuildingSpec> Buildings = new List<BuildingSpec>
        {
            new BuildingSpec { Key = "bldg_city_hall", Label = "GENERAL SANTOS CITY HALL", Tw = 21, Stories = 3, RoofTiles = 3, WallCol = 9, WallRow = 1, WainCol = 1, RoofKind = 3, GrayFrames = true, Kind = "cityhall" },
            new BuildingSpec { Key = "bldg_annex_w", Label = "SANGGUNIANG PANLUNGSOD", Tw = 8, Stories = 2, RoofTiles = 3, WallCol = 1, WallRow = 1, WainCol = 5, RoofKind = 0, GrayFrames = false },
            new BuildingSpec { Key = "bldg_annex_e", Label = "CITY TOURISM & LIBRARY", Tw = 8, Stories = 2, RoofTiles = 3, WallCol = 5, WallRow = 1, WainCol = 1, RoofKind = 0, GrayFrames = true },
            new BuildingSpec { Key = "bldg_sydney_hotel", Label = "SYDNEY HOTEL", Tw = 16, Stories = 3, RoofTiles = 3, WallCol = 1, WallRow = 10, WainCol = 9, RoofKind = 1, HasAwning = true, AwningA = new Color32(206, 96, 96, 255), AwningB = new Color32(242, 242, 242, 255) },
            new BuildingSpec { Key = "bldg_osmena_commercial", Label = "OSMENA COMMERCIAL BUILDING", Tw = 16, Stories = 2, RoofTiles = 4, WallCol = 1, WallRow = 1, WainCol = 5, RoofKind = 2, HasAwning = true, AwningA = new Color32(120, 170, 130, 255), AwningB = new Color32(242, 242, 242, 255) },
            new BuildingSpec { Key = "bldg_arcade", Label = "GENSAN COMMERCIAL ARCADE", Tw = 16, Stories = 2, RoofTiles = 4, WallCol = 5, WallRow = 10, WainCol = 1, RoofKind = 0, HasAwning = true, AwningA = new Color32(96, 168, 176, 255), AwningB = new Color32(242, 242, 242, 255) },
            new BuildingSpec { Key = "bldg_diner", Label = "PASTILAN & LOCAL DINERS", Tw = 16, Stories = 3, RoofTiles = 3, WallCol = 9, WallRow = 10, WainCol = 5, RoofKind = 1, HasAwning = true, AwningA = new Color32(224, 148, 78, 255), AwningB = new Color32(242, 242, 242, 255) },
            new BuildingSpec { Key = "bldg_bookstore", Label = "DADIANGAS BOOKSTORE & PHARMACY", Tw = 16, Stories = 2, RoofTiles = 4, WallCol = 5, WallRow = 1, WainCol = 1, RoofKind = 2, HasAwning = true, AwningA = new Color32(96, 134, 196, 255), AwningB = new Color32(242, 242, 242, 255) },
            new BuildingSpec { Key = "bldg_rhu", Label = "WEST RURAL HEALTH UNIT", Tw = 16, Stories = 3, RoofTiles = 3, WallCol = 9, WallRow = 1, WainCol = 1, RoofKind = 3, GrayFrames = true, Kind = "clinic" },
            new BuildingSpec { Key = "bldg_uccp", Label = "UCCP CHURCH", Tw = 16, Stories = 2, RoofTiles = 4, WallCol = 9, WallRow = 1, WainCol = 1, RoofKind = 1, GrayFrames = true, Kind = "church" },
            new BuildingSpec { Key = "bldg_cafe", Label = "PIONEER CAFE & MARKET", Tw = 12, Stories = 2, RoofTiles = 3, WallCol = 1, WallRow = 1, WainCol = 5, RoofKind = 2, HasAwning = true, AwningA = new Color32(120, 170, 130, 255), AwningB = new Color32(242, 242, 242, 255) },
            new BuildingSpec { Key = "bldg_rmmc", Label = "RAMON MAGSAYSAY MEMORIAL COLLEGES", Tw = 16, Stories = 3, RoofTiles = 3, WallCol = 5, WallRow = 1, WainCol = 1, RoofKind = 1, GrayFrames = true },
            new BuildingSpec { Key = "bldg_mall", Label = "PIONEER COMMERCIAL CENTER", Tw = 16, Stories = 3, RoofTiles = 2, WallCol = 1, WallRow = 10, WainCol = 9, RoofKind = 0, HasAwning = true, AwningA = new Color32(206, 96, 96, 255), AwningB = new Color32(242, 242, 242, 255) },
        };

        private static Dictionary<string, PixelCanvas> art;

        public static ArtSet Generate()
        {
            // Remove the old (v1) smooth-art folder so only the new Level-1-style art remains.
            if (AssetDatabase.IsValidFolder(OldArtFolder)) AssetDatabase.DeleteAsset(OldArtFolder);

            Directory.CreateDirectory(ArtFolder);
            art = new Dictionary<string, PixelCanvas>();

            PixelCanvas floors = PixelCanvas.Load(FloorSheetPath);
            PixelCanvas doors = PixelCanvas.Load(DoorSheetPath);

            BuildTiles(floors);
            BuildProps();
            foreach (BuildingSpec spec in Buildings)
                art[spec.Key] = MakeBuilding(spec, floors, doors);

            // Write PNGs
            List<string> paths = new List<string>();
            foreach (KeyValuePair<string, PixelCanvas> kv in art)
            {
                string path = ArtFolder + "/" + kv.Key + ".png";
                Texture2D tex = kv.Value.ToTexture();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                paths.Add(path);
            }

            AssetDatabase.Refresh();

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string p in paths) ConfigureImport(p);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();

            ArtSet set = new ArtSet();
            foreach (string p in paths)
            {
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                if (sp != null) set.Sprites[Path.GetFileNameWithoutExtension(p)] = sp;
            }
            return set;
        }

        private static void ConfigureImport(string assetPath)
        {
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 16;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            TextureImporterSettings st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(st);
            ti.SaveAndReimport();
        }

        private static void AddSplit(string key, PixelCanvas c, int splitY)
        {
            art[key + "_base"] = c.Rows(0, splitY);
            art[key + "_top"] = c.Rows(splitY, c.H);
        }

        // ------------------------------------------------------------------ TILES

        private static void BuildTiles(PixelCanvas floors)
        {
            // Straight from the Level 1 floor sheet (interior tiles of each 4x3 block)
            art["t_floor_light"] = floors.CropTL(2, 13);
            art["t_floor_mid"] = floors.CropTL(6, 13);
            art["t_floor_dark"] = floors.CropTL(10, 13);
            art["t_brick"] = floors.CropTL(6, 6);
            art["t_wood"] = floors.CropTL(2, 6);
            art["t_darkwood"] = floors.CropTL(10, 6);

            art["t_grass_a"] = MakeGrass(11, 0);
            art["t_grass_b"] = MakeGrass(23, 0);
            art["t_grass_c"] = MakeGrass(37, 3);

            PixelCanvas dark = floors.CropTL(10, 13);

            PixelCanvas dashH = dark.Clone();
            dashH.FillRect(2, 7, 12, 2, RoadYellow);
            art["t_dash_h"] = dashH;

            PixelCanvas dashV = dark.Clone();
            dashV.FillRect(7, 2, 2, 12, RoadYellow);
            art["t_dash_v"] = dashV;

            PixelCanvas zebraH = dark.Clone();
            for (int y = 0; y < 16; y++)
                if (y % 4 < 2) zebraH.FillRect(1, y, 14, 1, RoadWhite);
            art["t_zebra_h"] = zebraH;

            PixelCanvas zebraV = dark.Clone();
            for (int x = 0; x < 16; x++)
                if (x % 4 < 2) zebraV.FillRect(x, 1, 1, 14, RoadWhite);
            art["t_zebra_v"] = zebraV;

            art["t_hedge"] = MakeHedge();
            art["t_flowers"] = MakeFlowerBed();

            PixelCanvas white = new PixelCanvas(16, 16);
            white.FillRect(0, 0, 16, 16, new Color32(255, 255, 255, 255));
            art["ui_white"] = white;
        }

        private static PixelCanvas MakeGrass(int seed, int flowers)
        {
            PixelCanvas c = new PixelCanvas(16, 16);
            c.FillRect(0, 0, 16, 16, GrassBase);
            System.Random rng = new System.Random(seed);
            for (int i = 0; i < 9; i++)
            {
                int x = rng.Next(1, 14);
                int y = rng.Next(0, 13);
                c.Set(x, y, GrassDark);
                c.Set(x + 1, y + 1, GrassDark);
                c.Set(x, y + 1, GrassLight);
            }
            for (int i = 0; i < flowers; i++)
            {
                int x = rng.Next(2, 14);
                int y = rng.Next(2, 14);
                c.Set(x, y, (i % 2 == 0) ? Cream : new Color32(230, 203, 213, 255));
            }
            return c;
        }

        private static PixelCanvas MakeHedge()
        {
            PixelCanvas c = new PixelCanvas(16, 16);
            c.FillRect(0, 0, 16, 16, LeafM);
            System.Random rng = new System.Random(5);
            for (int i = 0; i < 26; i++)
                c.Set(rng.Next(0, 16), rng.Next(3, 16), (i % 3 == 0) ? LeafL : LeafD);
            c.FillRect(0, 0, 16, 3, LeafD);
            c.FillRect(0, 15, 16, 1, LeafL);
            return c;
        }

        private static PixelCanvas MakeFlowerBed()
        {
            PixelCanvas c = new PixelCanvas(16, 16);
            c.FillRect(0, 0, 16, 16, new Color32(120, 160, 90, 255));
            Color32[] bloom =
            {
                new Color32(214, 92, 98, 255), Cream, new Color32(230, 203, 213, 255), new Color32(224, 148, 78, 255)
            };
            System.Random rng = new System.Random(77);
            for (int i = 0; i < 12; i++)
            {
                int x = rng.Next(1, 14);
                int y = rng.Next(1, 14);
                Color32 b = bloom[rng.Next(bloom.Length)];
                c.Set(x, y, b);
                c.Set(x + 1, y, b);
                c.Set(x, y + 1, new Color32(86, 126, 70, 255));
            }
            return c;
        }

        // ------------------------------------------------------------------ PROPS

        private static void BuildProps()
        {
            AddSplit("tree", MakeTree(), 22);
            art["bush"] = MakeBush();
            PixelCanvas bench = MakeBench();
            art["bench_h"] = bench;
            art["bench_v"] = bench.Rotate90();
            AddSplit("lamp", MakeLamp(), 12);
            AddSplit("monument", MakeMonument(), 56);
            art["gensan_sign"] = MakeSign();
            art["fountain"] = MakeFountain();
            AddSplit("flagpole", MakeFlagpole(), 10);
            AddSplit("shed", MakeShed(), 22);
            art["multicab"] = MakeMulticab();
            art["tricycle"] = MakeTricycle();
            AddSplit("clock_tower", MakeClockTower(), 30);
            AddSplit("bantayog", MakeBantayog(), 10);
            art["rocks"] = MakeRocks();
        }

        private static PixelCanvas MakeTree()
        {
            PixelCanvas c = new PixelCanvas(48, 64);
            // trunk + roots
            c.FillRect(20, 0, 8, 28, BrownD);
            c.FillRect(22, 0, 2, 28, BrownM);
            c.FillRect(17, 0, 14, 4, BrownD);
            c.FillRect(18, 2, 4, 2, BrownM);
            // canopy
            c.Ellipse(24, 42, 22, 19, LeafD);
            c.Ellipse(24, 45, 19, 16, LeafM);
            c.Ellipse(17, 50, 10, 8, LeafL);
            c.Ellipse(31, 38, 11, 7, LeafD);
            System.Random rng = new System.Random(9);
            for (int i = 0; i < 60; i++)
            {
                int x = rng.Next(4, 44);
                int y = rng.Next(26, 60);
                if (c.Get(x, y).a == 0) continue;
                c.Set(x, y, (i % 2 == 0) ? LeafL : LeafD);
                c.Set(x + 1, y, (i % 2 == 0) ? LeafL : LeafD);
            }
            c.Outline(Ink);
            return c;
        }

        private static PixelCanvas MakeBush()
        {
            PixelCanvas c = new PixelCanvas(24, 18);
            c.Ellipse(12, 8, 10, 6, LeafD);
            c.Ellipse(12, 9, 8, 5, LeafM);
            c.Ellipse(9, 11, 4, 3, LeafL);
            c.Set(15, 8, LeafL); c.Set(16, 9, LeafL); c.Set(7, 6, LeafD); c.Set(14, 5, LeafD);
            c.Outline(Ink);
            return c;
        }

        private static PixelCanvas MakeBench()
        {
            PixelCanvas c = new PixelCanvas(32, 16);
            c.FillRect(4, 1, 3, 5, GrayD);
            c.FillRect(25, 1, 3, 5, GrayD);
            c.FillRect(2, 5, 28, 5, Wood);
            c.FillRect(2, 7, 28, 1, BrownM);
            c.FillRect(2, 5, 28, 1, Orange);
            c.FillRect(2, 10, 28, 4, BrownM);
            c.FillRect(2, 12, 28, 1, Wood);
            c.Outline(Ink);
            return c;
        }

        private static PixelCanvas MakeLamp()
        {
            PixelCanvas c = new PixelCanvas(16, 48);
            c.FillRect(5, 1, 6, 4, GrayD);
            c.FillRect(6, 3, 4, 2, GrayM);
            c.FillRect(7, 5, 2, 30, GrayM);
            c.FillRect(7, 5, 1, 30, GrayL);
            c.FillRect(4, 33, 8, 5, GrayD);
            c.FillRect(6, 33, 4, 2, Cream);
            c.FillRect(2, 38, 12, 4, Blue);
            c.FillRect(2, 40, 12, 2, BlueL);
            c.Outline(Ink);
            return c;
        }

        private static PixelCanvas MakeMonument()
        {
            PixelCanvas c = new PixelCanvas(80, 112);
            // stepped marble base
            c.FillRect(2, 1, 76, 8, GrayM); c.FillRect(2, 9, 76, 4, GrayL);
            c.FillRect(10, 13, 60, 6, GrayM); c.FillRect(10, 19, 60, 4, GrayL);
            c.FillRect(20, 23, 40, 6, GrayM); c.FillRect(20, 29, 40, 3, GrayL);
            // pedestal
            c.FillRect(30, 32, 20, 24, GrayL);
            c.FillRect(44, 32, 6, 24, GrayM);
            c.FillRect(28, 54, 24, 3, GrayXL);
            // plaque
            c.FillRect(34, 38, 10, 8, Gold);
            c.DrawFrame(34, 38, 10, 8, BrownD);
            // bronze statue of General Paulino Santos (right arm outstretched)
            c.FillRect(34, 57, 5, 12, BronzeD);
            c.FillRect(41, 57, 5, 12, Bronze);
            c.FillRect(33, 69, 14, 18, Bronze);
            c.FillRect(35, 71, 4, 14, BronzeL);
            c.FillRect(47, 78, 17, 4, Bronze);
            c.FillRect(47, 80, 17, 2, BronzeL);
            c.FillRect(63, 77, 3, 6, BronzeL);
            c.FillRect(29, 70, 4, 14, BronzeD);
            c.Disc(40, 92, 5, Bronze);
            c.Disc(38, 93, 2, BronzeL);
            c.FillRect(34, 96, 12, 4, BronzeD);
            c.FillRect(35, 100, 10, 2, Bronze);
            c.Outline(Ink);
            return c;
        }

        private static readonly Dictionary<char, string[]> Font = new Dictionary<char, string[]>
        {
            { 'G', new[] { ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".###." } },
            { 'E', new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" } },
            { 'N', new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" } },
            { 'S', new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." } },
            { 'A', new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" } },
        };

        private static void DrawGlyph(PixelCanvas c, char ch, int x, int y, int scale, Color32 col)
        {
            string[] g = Font[ch];
            for (int r = 0; r < g.Length; r++)
                for (int k = 0; k < g[r].Length; k++)
                    if (g[r][k] == '#')
                        c.FillRect(x + k * scale, y + (g.Length - 1 - r) * scale, scale, scale, col);
        }

        private static PixelCanvas MakeSign()
        {
            PixelCanvas c = new PixelCanvas(96, 32);
            c.FillRect(2, 1, 92, 9, GrayM);
            c.FillRect(2, 8, 92, 2, GrayL);
            c.FillRect(2, 1, 92, 2, GrayD);
            Color32[] cols =
            {
                new Color32(60, 176, 186, 255), new Color32(244, 196, 60, 255), new Color32(236, 120, 60, 255),
                new Color32(70, 120, 206, 255), new Color32(220, 70, 84, 255), new Color32(84, 176, 92, 255)
            };
            string word = "GENSAN";
            for (int i = 0; i < word.Length; i++)
                DrawGlyph(c, word[i], 8 + i * 14, 12, 2, cols[i]);
            c.Outline(Ink);
            return c;
        }

        private static PixelCanvas MakeFountain()
        {
            PixelCanvas c = new PixelCanvas(64, 64);
            c.Disc(32, 32, 30, GrayD);
            c.Disc(32, 32, 28, GrayM);
            c.Disc(32, 32, 25, GrayL);
            c.Disc(32, 32, 21, new Color32(110, 184, 216, 255));
            c.Disc(32, 32, 18, new Color32(146, 208, 232, 255));
            c.Disc(32, 32, 13, new Color32(120, 192, 222, 255));
            c.Disc(32, 32, 10, new Color32(162, 220, 238, 255));
            c.Disc(32, 32, 7, GrayM);
            c.Disc(32, 32, 5, GrayL);
            c.Disc(32, 32, 2, White);
            c.Set(22, 40, White); c.Set(23, 40, White); c.Set(40, 24, White); c.Set(41, 24, White);
            c.Outline(Ink);
            return c;
        }

        private static PixelCanvas MakeFlagpole()
        {
            PixelCanvas c = new PixelCanvas(24, 56);
            c.FillRect(8, 1, 8, 4, GrayM);
            c.FillRect(8, 1, 8, 1, GrayD);
            c.FillRect(11, 5, 2, 44, GrayL);
            c.FillRect(12, 5, 1, 44, GrayM);
            c.FillRect(13, 38, 10, 5, new Color32(40, 80, 168, 255));
            c.FillRect(13, 33, 10, 5, Red);
            c.Tri(13, 33, 13, 42, 18, 37, White);
            c.Set(14, 37, Cream);
            c.Disc(12, 51, 2, Gold);
            c.Outline(Ink);
            return c;
        }

        private static PixelCanvas MakeShed()
        {
            PixelCanvas c = new PixelCanvas(64, 40);
            c.FillRect(4, 1, 3, 24, BrownD);
            c.FillRect(57, 1, 3, 24, BrownD);
            c.FillRect(8, 7, 48, 16, CyanD);
            c.FillRect(8, 7, 48, 2, GrayD);
            c.FillRect(10, 4, 44, 4, Wood);
            c.FillRect(10, 4, 44, 1, Orange);
            c.FillRect(10, 8, 44, 2, BrownM);
            // roof
            c.FillRect(1, 24, 62, 13, Cyan);
            c.FillRect(1, 24, 62, 3, CyanD);
            c.FillRect(1, 34, 62, 3, White);
            for (int x = 8; x < 60; x += 8) c.FillRect(x, 27, 1, 7, CyanD);
            c.Outline(Ink);
            return c;
        }

        private static PixelCanvas MakeMulticab()
        {
            Color32 body = new Color32(226, 134, 50, 255);
            Color32 bodyD = new Color32(166, 92, 34, 255);
            Color32 bodyL = new Color32(246, 176, 88, 255);
            PixelCanvas c = new PixelCanvas(48, 24);
            c.FillRect(6, 1, 9, 4, GrayD);
            c.FillRect(34, 1, 9, 4, GrayD);
            c.FillRect(2, 3, 44, 11, body);
            c.FillRect(2, 3, 44, 2, bodyD);
            c.FillRect(2, 8, 44, 2, White);
            c.FillRect(7, 14, 33, 7, bodyL);
            c.FillRect(7, 14, 33, 1, body);
            c.FillRect(36, 14, 8, 5, Cyan);
            c.FillRect(10, 15, 8, 4, Cyan);
            c.FillRect(20, 15, 8, 4, Cyan);
            c.FillRect(44, 6, 3, 3, Cream);
            c.Outline(Ink);
            return c;
        }

        private static PixelCanvas MakeTricycle()
        {
            PixelCanvas c = new PixelCanvas(32, 24);
            c.FillRect(4, 1, 5, 4, GrayD);
            c.FillRect(25, 1, 4, 6, GrayD);
            c.FillRect(2, 4, 15, 11, Blue);
            c.FillRect(2, 4, 15, 2, new Color32(52, 82, 136, 255));
            c.FillRect(2, 15, 15, 5, BlueL);
            c.FillRect(17, 5, 10, 9, Red);
            c.FillRect(17, 5, 10, 2, new Color32(150, 40, 46, 255));
            c.FillRect(22, 14, 4, 6, Cyan);
            c.FillRect(27, 8, 2, 3, Cream);
            c.Outline(Ink);
            return c;
        }

        private static PixelCanvas MakeClockTower()
        {
            PixelCanvas c = new PixelCanvas(48, 112);
            c.FillRect(6, 1, 36, 8, GrayM);
            c.FillRect(6, 9, 36, 4, GrayL);
            c.FillRect(12, 13, 24, 64, Cream);
            c.FillRect(30, 13, 6, 64, new Color32(222, 208, 154, 255));
            c.FillRect(12, 13, 24, 2, GrayM);
            c.FillRect(19, 24, 10, 14, CyanD);
            c.FillRect(20, 25, 8, 12, Cyan);
            c.Disc(24, 58, 10, BrownD);
            c.Disc(24, 58, 8, White);
            c.Line(24, 58, 24, 64, Ink);
            c.Line(24, 58, 28, 58, Ink);
            c.FillRect(10, 77, 28, 4, GrayM);
            c.Tri(8, 81, 40, 81, 24, 106, CyanD);
            c.Tri(8, 81, 24, 81, 24, 106, Cyan);
            c.Outline(Ink);
            return c;
        }

        private static PixelCanvas MakeBantayog()
        {
            PixelCanvas c = new PixelCanvas(32, 64);
            c.FillRect(2, 1, 28, 5, GrayM);
            c.FillRect(2, 6, 28, 3, GrayL);
            c.FillRect(8, 9, 16, 38, Orange);
            c.FillRect(20, 9, 4, 38, Wood);
            for (int i = 0; i < 4; i++) c.FillRect(10, 15 + i * 8, 10, 2, BrownD);
            c.FillRect(6, 47, 20, 4, GrayL);
            c.Tri(8, 51, 24, 51, 16, 60, GrayM);
            c.Outline(Ink);
            return c;
        }

        private static PixelCanvas MakeRocks()
        {
            PixelCanvas c = new PixelCanvas(48, 24);
            c.Ellipse(13, 8, 11, 7, GrayD);
            c.Ellipse(12, 10, 8, 5, GrayM);
            c.Ellipse(10, 12, 3, 2, GrayL);
            c.Ellipse(32, 7, 10, 6, GrayD);
            c.Ellipse(31, 9, 7, 4, GrayM);
            c.Ellipse(29, 11, 3, 2, GrayL);
            c.Ellipse(23, 15, 7, 5, GrayD);
            c.Ellipse(22, 17, 5, 3, GrayM);
            c.Outline(Ink);
            return c;
        }

        // ------------------------------------------------------------------ BUILDINGS

        private static PixelCanvas RoofTile(int kind, PixelCanvas floors)
        {
            switch (kind)
            {
                case 0: return floors.CropTL(2, 6);   // wood planks
                case 1: return floors.CropTL(10, 6);  // dark wood planks
                case 2: return floors.CropTL(6, 6);   // pale brick
                case 3: return floors.CropTL(6, 2);   // cyan flat
                default: return floors.CropTL(2, 2);  // cream flat
            }
        }

        private static PixelCanvas MakeBuilding(BuildingSpec s, PixelCanvas floors, PixelCanvas doors)
        {
            int W = s.Tw * 16;
            int H = s.Th * 16;
            int FH = s.FacadeTiles * 16;
            int RH = H - FH;
            int cx = W / 2;
            PixelCanvas c = new PixelCanvas(W, H);

            // ---- Facade (wall colour block + wainscot baseboard from the Level 1 sheet) ----
            PixelCanvas wallTile = floors.CropTL(s.WallCol + 1, s.WallRow + 1);
            c.FillTiled(wallTile, 0, 0, W, FH);
            c.FillTiled(floors.CropTL(s.WainCol + 1, 4), 0, 0, W, 16);
            for (int k = 0; k < s.Stories - 1; k++)
            {
                int y = 64 + 48 * k;
                c.Shade(0, y - 2, W, 2, 0.82f);
                c.Shade(0, y, W, 1, 1.06f);
            }
            c.Shade(0, FH - 2, W, 2, 0.82f);

            PixelCanvas win = doors.CropPx(208, s.GrayFrames ? 177 : 17, 48, 30);
            PixelCanvas door = doors.CropPx(113, s.GrayFrames ? 176 : 16, 30, 48);

            // Ground floor windows either side of the entrance
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; ; i++)
                {
                    int wx = cx + side * (56 + 64 * i) - 24;
                    if (wx < 8 || wx + 48 > W - 8) break;
                    c.Stamp(win, 0, 0, 48, 30, wx, 18);
                }
            }
            // Upper storeys
            for (int k = 0; k < s.Stories - 1; k++)
            {
                int y = 64 + 48 * k + 9;
                for (int j = -20; j <= 20; j++)
                {
                    int wx = cx + 64 * j - 24;
                    if (wx < 8 || wx + 48 > W - 8) continue;
                    c.Stamp(win, 0, 0, 48, 30, wx, y);
                }
            }

            c.Stamp(door, 0, 0, 30, 48, cx - 15, 0);

            // ---- Shop awning ----
            if (s.HasAwning)
            {
                for (int x = 6; x < W - 6; x += 8)
                {
                    Color32 col = (((x - 6) / 8) % 2 == 0) ? s.AwningA : s.AwningB;
                    int w = Mathf.Min(8, W - 6 - x);
                    c.FillRect(x, 48, w, 14, col);
                    c.FillRect(x + 1, 46, Mathf.Max(0, w - 2), 2, col);
                }
                c.Shade(6, 46, W - 12, 4, 0.8f);
                c.FillRect(6, 62, W - 12, 1, Ink);
                c.FillRect(5, 46, 1, 17, Ink);
                c.FillRect(W - 6, 46, 1, 17, Ink);
            }

            // ---- Roof ----
            c.FillTiled(RoofTile(s.RoofKind, floors), 0, FH, W, RH);
            c.Shade(0, FH, W, 4, 0.7f);
            c.Shade(0, H - 4, W, 3, 1.1f);
            for (int x = 24; x < W - 8; x += 48) c.Shade(x, FH + 4, 1, RH - 8, 0.82f);
            c.FillRect(0, FH, W, 1, Ink);

            if (s.Kind == "cityhall") DecorateCityHall(c, doors, W, FH, RH, cx);
            else if (s.Kind == "church") DecorateChurch(c, W, FH, RH, cx);
            else if (s.Kind == "clinic") DecorateClinic(c, FH, RH, cx);

            // ---- Silhouette frame ----
            c.FillRect(0, 0, W, 1, Ink);
            c.FillRect(0, H - 1, W, 1, Ink);
            c.FillRect(0, 0, 1, H, Ink);
            c.FillRect(W - 1, 0, 1, H, Ink);
            return c;
        }

        private static void DecorateCityHall(PixelCanvas c, PixelCanvas doors, int W, int FH, int RH, int cx)
        {
            // Shaded recess behind the columns
            c.FillRect(cx - 80, 0, 160, FH, new Color32(240, 238, 232, 255));
            c.FillRect(cx - 74, 0, 148, FH - 16, GrayM);
            c.Shade(cx - 74, FH - 22, 148, 6, 0.85f);
            PixelCanvas door = doors.CropPx(113, 176, 30, 48);
            c.Stamp(door, 0, 0, 30, 48, cx - 36, 0);
            c.Stamp(door, 0, 0, 30, 48, cx + 6, 0);
            // Columns
            for (int i = 0; i < 6; i++)
            {
                int x = cx - 76 + i * 29;
                c.FillRect(x, 0, 9, FH - 16, GrayXL);
                c.FillRect(x + 6, 0, 3, FH - 16, GrayM);
                c.FillRect(x - 1, FH - 22, 11, 6, White);
                c.FillRect(x - 1, 0, 11, 3, White);
                c.DrawFrame(x - 1, 0, 11, FH - 16, Ink);
            }
            // Entablature
            c.FillRect(cx - 86, FH - 16, 172, 16, White);
            c.FillRect(cx - 86, FH - 16, 172, 1, Ink);
            c.FillRect(cx - 86, FH - 16, 172, 3, GrayL);
            // Pediment in the roof
            int ph = Mathf.Min(RH - 4, 44);
            c.Tri(cx - 90, FH + 1, cx + 90, FH + 1, cx, FH + ph, Ink);
            c.Tri(cx - 87, FH + 2, cx + 87, FH + 2, cx, FH + ph - 2, White);
            c.Tri(cx - 77, FH + 4, cx + 77, FH + 4, cx, FH + ph - 8, GrayL);
            c.Disc(cx, FH + 14, 8, Ink);
            c.Disc(cx, FH + 14, 7, Gold);
            c.Disc(cx, FH + 14, 3, Cream);
        }

        private static void DecorateChurch(PixelCanvas c, int W, int FH, int RH, int cx)
        {
            // rose window on the upper storey
            c.Disc(cx, 64 + 24, 11, Ink);
            c.Disc(cx, 64 + 24, 9, BrownD);
            c.Disc(cx, 64 + 24, 7, Cyan);
            c.FillRect(cx - 1, 64 + 17, 2, 14, BrownD);
            c.FillRect(cx - 7, 64 + 23, 14, 2, BrownD);
            // cross on the roof
            c.FillRect(cx - 3, FH + 4, 6, 24, Ink);
            c.FillRect(cx - 9, FH + 16, 18, 6, Ink);
            c.FillRect(cx - 2, FH + 5, 4, 22, White);
            c.FillRect(cx - 8, FH + 17, 16, 4, White);
        }

        private static void DecorateClinic(PixelCanvas c, int FH, int RH, int cx)
        {
            int y = FH + Mathf.Max(4, (RH - 22) / 2);
            c.FillRect(cx - 11, y, 22, 22, Ink);
            c.FillRect(cx - 10, y + 1, 20, 20, White);
            c.FillRect(cx - 2, y + 4, 4, 14, Red);
            c.FillRect(cx - 7, y + 9, 14, 4, Red);
        }
    }
}
