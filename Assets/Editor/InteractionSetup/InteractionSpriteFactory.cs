using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// Generates crisp pixel-art PNG sprites for the Interaction systems:
    /// 20 unique trash item icons, Robbery Bob sparkle glint, storage chest, leashed dog,
    /// Minecraft Chest 9-slice UI panels/slots, and courtyard test tiles.
    /// </summary>
    public static class InteractionSpriteFactory
    {
        public const string SpriteFolder = "Assets/Interaction/Sprites";
        private const float WorldPPU = 16f;

        private static readonly Color32 Ink = new Color32(42, 32, 28, 255);
        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        public static Dictionary<string, Sprite> GenerateAllSprites()
        {
            Directory.CreateDirectory(SpriteFolder);

            // 1. World & UI sprites
            Save("sparkle_glint", MakeSparkleGlint(24, 24));
            Save("sparkle_glow", MakeSparkleGlow(32, 32));
            Save("chest_closed", MakeChest(32, 32, false));
            Save("chest_open", MakeChest(32, 32, true));
            Save("dog_sprite", MakeGuardDog(32, 32));
            Save("leash_post", MakeLeashPost(20, 28));
            Save("radius_ring", MakeRadiusRing(128, 128));
            Save("prompt_e", MakePromptE(20, 20));
            Save("alert_bang", MakeAlertBang(16, 20));
            Save("mc_panel_bg", MakeMinecraftPanel(24, 24));
            Save("mc_slot_bg", MakeMinecraftSlot(24, 24));
            Save("ui_white", MakeSolid(16, 16, Color.white));
            Save("test_floor_tile", MakeTestFloor(32, 32));
            Save("test_wall_tile", MakeTestWall(32, 32));

            // 2. 20 Unique Trash Item Icons (24x24 pixel art)
            // Recyclable (Red Bin)
            Save("icon_plastic_bottles", MakeIconPlasticBottle());
            Save("icon_glass_jars", MakeIconGlassJar());
            Save("icon_cardboard", MakeIconCardboard());
            Save("icon_magazines", MakeIconMagazine());
            Save("icon_tin_cans", MakeIconTinCan());

            // Nabubulok (Green Bin)
            Save("icon_banana_peel", MakeIconBananaPeel());
            Save("icon_fish_bones", MakeIconFishBones());
            Save("icon_dried_leaves", MakeIconDriedLeaves());
            Save("icon_coffee_grounds", MakeIconCoffeeGrounds());
            Save("icon_leftover_rice", MakeIconLeftoverRice());

            // Di-Nabubulok (Blue Bin)
            Save("icon_styrofoam_cup", MakeIconStyrofoamCup());
            Save("icon_candy_wrapper", MakeIconCandyWrapper());
            Save("icon_dirty_diaper", MakeIconDirtyDiaper());
            Save("icon_broken_ceramic", MakeIconBrokenCeramic());
            Save("icon_used_tissue", MakeIconUsedTissue());

            // Special Waste (Black Bin)
            Save("icon_aa_battery", MakeIconBattery());
            Save("icon_broken_bulb", MakeIconBrokenBulb());
            Save("icon_expired_medicine", MakeIconMedicine());
            Save("icon_paint_can", MakeIconPaintCan());
            Save("icon_ewaste_charger", MakeIconCharger());

            AssetDatabase.Refresh();

            string[] files = Directory.GetFiles(SpriteFolder, "*.png");
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string file in files)
                {
                    string assetPath = file.Replace("\\", "/");
                    string key = Path.GetFileNameWithoutExtension(assetPath);
                    ConfigureImport(assetPath, key);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh();

            Dictionary<string, Sprite> result = new Dictionary<string, Sprite>();
            foreach (string file in files)
            {
                string assetPath = file.Replace("\\", "/");
                string key = Path.GetFileNameWithoutExtension(assetPath);
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sp != null) result[key] = sp;
            }
            return result;
        }

        private static void ConfigureImport(string assetPath, string key)
        {
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.filterMode = key == "sparkle_glow" ? FilterMode.Bilinear : FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.spritePixelsToUnits = key == "radius_ring" ? 32f : WorldPPU;
            ti.wrapMode = (key == "test_floor_tile" || key == "test_wall_tile") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

            // 9-slice borders for authentic crisp Minecraft Chest panel & slot bevels
            if (key == "mc_panel_bg")
            {
                ti.spriteBorder = new Vector4(5, 5, 5, 5);
            }
            else if (key == "mc_slot_bg")
            {
                ti.spriteBorder = new Vector4(3, 3, 3, 3);
            }

            TextureImporterSettings st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(st);
            ti.SaveAndReimport();
        }

        private static void Save(string key, Texture2D tex)
        {
            File.WriteAllBytes(Path.Combine(SpriteFolder, key + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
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

        private static void Frame(Texture2D t, int x, int y, int w, int h, Color32 c)
        {
            Rect(t, x, y, w, 1, c);
            Rect(t, x, y + h - 1, w, 1, c);
            Rect(t, x, y, 1, h, c);
            Rect(t, x + w - 1, y, 1, h, c);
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

        private static Texture2D MakeSolid(int w, int h, Color c)
        {
            Texture2D t = NewTex(w, h, c);
            t.Apply();
            return t;
        }

        // ---------------- WORLD & UI SPRITES ----------------

        private static Texture2D MakeSparkleGlint(int w, int h)
        {
            Texture2D t = NewTex(w, h, Clear);
            int cx = w / 2, cy = h / 2;
            Color32 gold = new Color32(255, 232, 118, 255);
            Color32 white = new Color32(255, 255, 255, 255);

            // Robbery Bob crisp 4-point star glint
            for (int i = -10; i <= 10; i++)
            {
                int thickness = Mathf.Abs(i) < 3 ? 2 : (Mathf.Abs(i) < 6 ? 1 : 0);
                Rect(t, cx + i, cy - thickness, 1, thickness * 2 + 1, gold);
                Rect(t, cx - thickness, cy + i, thickness * 2 + 1, 1, gold);
            }
            // Bright white star core & diagonals
            Rect(t, cx - 2, cy - 2, 5, 5, white);
            Rect(t, cx - 1, cy - 7, 3, 15, white);
            Rect(t, cx - 7, cy - 1, 15, 3, white);
            t.SetPixel(cx - 3, cy - 3, gold);
            t.SetPixel(cx + 3, cy - 3, gold);
            t.SetPixel(cx - 3, cy + 3, gold);
            t.SetPixel(cx + 3, cy + 3, gold);
            t.Apply();
            return t;
        }

        private static Texture2D MakeSparkleGlow(int w, int h)
        {
            Texture2D t = NewTex(w, h, Clear);
            float cx = (w - 1) * 0.5f, cy = (h - 1) * 0.5f, maxR = w * 0.48f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(1f - d / maxR);
                    a = a * a * 0.85f;
                    t.SetPixel(x, y, new Color(1f, 0.94f, 0.55f, a));
                }
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeChest(int w, int h, bool open)
        {
            Texture2D t = NewTex(w, h, Clear);
            Color32 wood = new Color32(174, 118, 52, 255);
            Color32 woodHi = new Color32(204, 146, 74, 255);
            Color32 woodDark = new Color32(118, 76, 34, 255);
            Color32 iron = new Color32(72, 68, 66, 255);
            Color32 latch = new Color32(236, 206, 86, 255);

            // Shadow
            Rect(t, 3, 2, 26, 4, new Color32(0, 0, 0, 75));
            // Chest body
            Rect(t, 4, 4, 24, 18, wood);
            Rect(t, 5, 16, 22, 5, woodHi);
            Rect(t, 4, 4, 24, 4, woodDark);
            // Planks
            Rect(t, 4, 10, 24, 1, woodDark);
            Rect(t, 4, 15, 24, 1, woodDark);
            // Iron corner bands
            Rect(t, 4, 4, 3, 18, iron);
            Rect(t, 25, 4, 3, 18, iron);

            if (open)
            {
                // Dark open interior + flipped lid at top
                Rect(t, 6, 15, 20, 7, new Color32(42, 28, 18, 255));
                Rect(t, 4, 22, 24, 7, woodHi);
                Rect(t, 4, 22, 3, 7, iron);
                Rect(t, 25, 22, 3, 7, iron);
                Rect(t, 14, 21, 4, 3, latch);
            }
            else
            {
                // Closed lid + gold latch
                Rect(t, 4, 18, 24, 8, woodHi);
                Rect(t, 4, 24, 24, 2, new Color32(224, 174, 102, 255));
                Rect(t, 4, 18, 3, 8, iron);
                Rect(t, 25, 18, 3, 8, iron);
                Rect(t, 4, 17, 24, 2, iron);
                Rect(t, 14, 14, 4, 6, latch);
                Frame(t, 14, 14, 4, 6, Ink);
            }

            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeGuardDog(int w, int h)
        {
            Texture2D t = NewTex(w, h, Clear);
            Color32 fur = new Color32(172, 114, 62, 255);
            Color32 furLight = new Color32(214, 164, 108, 255);
            Color32 furDark = new Color32(118, 74, 38, 255);
            Color32 collar = new Color32(216, 48, 52, 255);
            Color32 nose = new Color32(34, 28, 26, 255);

            // Shadow
            Rect(t, 6, 3, 20, 4, new Color32(0, 0, 0, 70));
            // Legs
            Rect(t, 8, 5, 4, 6, furDark);
            Rect(t, 19, 5, 4, 6, furDark);
            // Body
            Rect(t, 7, 9, 16, 10, fur);
            Rect(t, 10, 10, 10, 5, furLight);
            // Tail
            Rect(t, 4, 15, 4, 5, furDark);
            // Collar
            Rect(t, 18, 12, 4, 7, collar);
            Rect(t, 19, 11, 2, 2, new Color32(246, 210, 68, 255));
            // Head (facing right by default)
            Rect(t, 18, 14, 10, 10, fur);
            Rect(t, 22, 15, 7, 5, furLight);
            // Floppy ear
            Rect(t, 17, 17, 4, 7, furDark);
            // Eye + angry brow + nose
            Rect(t, 23, 20, 2, 2, nose);
            Rect(t, 22, 22, 4, 1, furDark);
            Rect(t, 27, 17, 2, 2, nose);

            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeLeashPost(int w, int h)
        {
            Texture2D t = NewTex(w, h, Clear);
            Color32 wood = new Color32(142, 92, 50, 255);
            Color32 woodHi = new Color32(176, 122, 72, 255);
            Color32 ring = new Color32(174, 182, 192, 255);

            Circle(t, 10, 5, 5, new Color32(0, 0, 0, 75));
            Rect(t, 7, 4, 6, 19, wood);
            Rect(t, 8, 5, 2, 17, woodHi);
            Rect(t, 6, 21, 8, 3, woodHi);
            // Metal leash ring
            Frame(t, 7, 14, 6, 5, ring);
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeRadiusRing(int w, int h)
        {
            Texture2D t = NewTex(w, h, Clear);
            float cx = (w - 1) * 0.5f, cy = (h - 1) * 0.5f;
            float outer = w * 0.485f, inner = w * 0.455f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= outer && d >= inner)
                    {
                        float angle = Mathf.Atan2(dy, dx);
                        bool dash = Mathf.Sin(angle * 24f) > -0.15f;
                        if (dash) t.SetPixel(x, y, new Color(0.95f, 0.28f, 0.24f, 0.48f));
                    }
                    else if (d < inner)
                    {
                        t.SetPixel(x, y, new Color(0.95f, 0.28f, 0.24f, 0.06f));
                    }
                }
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakePromptE(int w, int h)
        {
            Texture2D t = NewTex(w, h, Clear);
            Rect(t, 2, 2, 16, 16, new Color32(246, 244, 236, 255));
            Rect(t, 2, 2, 16, 3, new Color32(188, 184, 174, 255));
            Frame(t, 2, 2, 16, 16, Ink);
            // Letter E
            Color32 dark = new Color32(42, 34, 28, 255);
            Rect(t, 7, 6, 2, 9, dark);
            Rect(t, 7, 13, 6, 2, dark);
            Rect(t, 7, 10, 5, 2, dark);
            Rect(t, 7, 6, 6, 2, dark);
            t.Apply();
            return t;
        }

        private static Texture2D MakeAlertBang(int w, int h)
        {
            Texture2D t = NewTex(w, h, Clear);
            Color32 red = new Color32(236, 52, 48, 255);
            Color32 hi = new Color32(255, 160, 148, 255);
            Rect(t, 6, 8, 4, 9, red);
            Rect(t, 7, 11, 1, 5, hi);
            Rect(t, 6, 3, 4, 3, red);
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeMinecraftPanel(int w, int h)
        {
            // Classic Minecraft GUI gray container (#C6C6C6) with crisp white top-left bevel and #555555 bottom-right bevel
            Texture2D t = NewTex(w, h, new Color32(198, 198, 198, 255));
            Color32 border = new Color32(24, 24, 24, 255);
            Color32 light = new Color32(255, 255, 255, 255);
            Color32 dark = new Color32(85, 85, 85, 255);

            Frame(t, 0, 0, w, h, border);
            // Top & Left inner bright bevel
            Rect(t, 1, h - 4, w - 3, 3, light);
            Rect(t, 1, 2, 3, h - 3, light);
            // Bottom & Right inner dark bevel
            Rect(t, 2, 1, w - 3, 3, dark);
            Rect(t, w - 4, 1, 3, h - 3, dark);
            // Corner blend pixels
            Rect(t, 1, 1, 3, 3, new Color32(198, 198, 198, 255));
            Rect(t, w - 4, h - 4, 3, 3, new Color32(198, 198, 198, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeMinecraftSlot(int w, int h)
        {
            // Classic Minecraft recessed slot (#8B8B8B) with #373737 top/left shadow and #FFFFFF bottom/right highlight
            Texture2D t = NewTex(w, h, new Color32(139, 139, 139, 255));
            Color32 shadow = new Color32(55, 55, 55, 255);
            Color32 highlight = new Color32(255, 255, 255, 255);

            Rect(t, 0, h - 2, w - 1, 2, shadow);
            Rect(t, 0, 1, 2, h - 1, shadow);
            Rect(t, 1, 0, w - 1, 2, highlight);
            Rect(t, w - 2, 0, 2, h - 1, highlight);
            Rect(t, 0, 0, 2, 2, new Color32(139, 139, 139, 255));
            Rect(t, w - 2, h - 2, 2, 2, new Color32(139, 139, 139, 255));
            t.Apply();
            return t;
        }

        private static Texture2D MakeTestFloor(int w, int h)
        {
            Texture2D t = NewTex(w, h, new Color32(208, 204, 196, 255));
            Color32 seam = new Color32(178, 174, 166, 255);
            Color32 hi = new Color32(222, 218, 210, 255);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (x % 16 == 0 || y % 16 == 0) t.SetPixel(x, y, seam);
                    else if (x % 16 == 1 || y % 16 == 15) t.SetPixel(x, y, hi);
                }
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeTestWall(int w, int h)
        {
            Texture2D t = NewTex(w, h, new Color32(128, 96, 68, 255));
            Color32 mortar = new Color32(82, 58, 40, 255);
            Color32 hi = new Color32(154, 118, 86, 255);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool odd = ((y / 8) % 2) == 1;
                    int ox = (x + (odd ? 8 : 0)) % 16;
                    int oy = y % 8;
                    if (ox == 0 || oy == 0) t.SetPixel(x, y, mortar);
                    else if (oy == 6) t.SetPixel(x, y, hi);
                }
            }
            t.Apply();
            return t;
        }

        // ---------------- 20 TRASH ITEM ICONS (24x24) ----------------

        private static Texture2D MakeIconPlasticBottle()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Rect(t, 8, 3, 8, 13, new Color32(138, 212, 246, 255));
            Rect(t, 10, 16, 4, 3, new Color32(168, 226, 252, 255));
            Rect(t, 9, 19, 6, 3, new Color32(46, 128, 218, 255));
            Rect(t, 8, 8, 8, 4, new Color32(236, 72, 68, 255));
            Rect(t, 10, 4, 2, 11, new Color32(218, 244, 255, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconGlassJar()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Rect(t, 6, 4, 12, 13, new Color32(184, 232, 224, 255));
            Rect(t, 8, 6, 3, 9, new Color32(232, 252, 248, 255));
            Rect(t, 7, 17, 10, 4, new Color32(194, 152, 74, 255));
            Rect(t, 8, 19, 8, 1, new Color32(234, 200, 116, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconCardboard()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Rect(t, 4, 4, 16, 14, new Color32(192, 142, 86, 255));
            Rect(t, 4, 14, 16, 5, new Color32(216, 170, 112, 255));
            Rect(t, 10, 12, 4, 7, new Color32(236, 212, 162, 255));
            Rect(t, 6, 7, 5, 3, new Color32(154, 106, 58, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconMagazine()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Rect(t, 5, 3, 14, 18, new Color32(246, 242, 234, 255));
            Rect(t, 5, 16, 14, 5, new Color32(224, 66, 82, 255));
            Rect(t, 7, 9, 10, 5, new Color32(84, 168, 220, 255));
            Rect(t, 7, 5, 8, 2, new Color32(142, 146, 156, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconTinCan()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Rect(t, 7, 4, 10, 15, new Color32(182, 188, 196, 255));
            Rect(t, 7, 17, 10, 3, new Color32(216, 222, 228, 255));
            Rect(t, 7, 8, 10, 6, new Color32(212, 68, 56, 255));
            Rect(t, 9, 5, 2, 12, new Color32(234, 238, 242, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconBananaPeel()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Color32 yellow = new Color32(244, 208, 58, 255);
            Color32 dark = new Color32(194, 152, 34, 255);
            Rect(t, 10, 14, 4, 6, new Color32(118, 86, 44, 255));
            Rect(t, 4, 6, 6, 5, yellow);
            Rect(t, 8, 10, 8, 6, yellow);
            Rect(t, 14, 6, 6, 5, yellow);
            Rect(t, 9, 5, 6, 5, dark);
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconFishBones()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Color32 bone = new Color32(236, 232, 220, 255);
            Rect(t, 5, 11, 14, 2, bone);
            Rect(t, 16, 8, 4, 8, bone);
            Rect(t, 4, 8, 3, 8, bone);
            Rect(t, 9, 7, 2, 10, bone);
            Rect(t, 12, 8, 2, 8, bone);
            t.SetPixel(18, 13, Ink);
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconDriedLeaves()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Circle(t, 10, 12, 5, new Color32(174, 114, 52, 255));
            Circle(t, 14, 10, 5, new Color32(142, 88, 40, 255));
            Rect(t, 10, 11, 5, 2, new Color32(204, 148, 78, 255));
            Rect(t, 6, 6, 3, 2, new Color32(104, 68, 34, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconCoffeeGrounds()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Circle(t, 12, 9, 6, new Color32(94, 60, 38, 255));
            Circle(t, 12, 12, 4, new Color32(118, 78, 50, 255));
            Rect(t, 5, 5, 14, 4, new Color32(72, 44, 28, 255));
            t.SetPixel(10, 11, new Color32(146, 102, 68, 255));
            t.SetPixel(14, 9, new Color32(146, 102, 68, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconLeftoverRice()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Rect(t, 5, 5, 14, 7, new Color32(198, 118, 76, 255));
            Circle(t, 12, 13, 6, new Color32(246, 244, 236, 255));
            t.SetPixel(10, 15, new Color32(214, 210, 198, 255));
            t.SetPixel(14, 14, new Color32(214, 210, 198, 255));
            t.SetPixel(12, 17, new Color32(112, 168, 86, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconStyrofoamCup()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Rect(t, 8, 4, 8, 14, new Color32(242, 244, 248, 255));
            Rect(t, 6, 16, 12, 3, new Color32(224, 228, 234, 255));
            Rect(t, 10, 6, 2, 9, new Color32(204, 210, 218, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconCandyWrapper()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Rect(t, 8, 8, 8, 8, new Color32(236, 92, 156, 255));
            Rect(t, 4, 9, 4, 6, new Color32(248, 184, 72, 255));
            Rect(t, 16, 9, 4, 6, new Color32(248, 184, 72, 255));
            Rect(t, 10, 10, 4, 4, new Color32(252, 246, 248, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconDirtyDiaper()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Rect(t, 5, 11, 14, 7, new Color32(238, 236, 226, 255));
            Rect(t, 8, 6, 8, 6, new Color32(224, 220, 206, 255));
            Rect(t, 5, 14, 3, 2, new Color32(108, 174, 228, 255));
            Rect(t, 16, 14, 3, 2, new Color32(108, 174, 228, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconBrokenCeramic()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Circle(t, 10, 12, 6, new Color32(236, 238, 242, 255));
            Rect(t, 13, 6, 6, 6, new Color32(214, 218, 224, 255));
            Rect(t, 9, 9, 2, 7, new Color32(84, 132, 198, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconUsedTissue()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Circle(t, 11, 11, 5, new Color32(242, 242, 238, 255));
            Circle(t, 14, 13, 4, new Color32(224, 224, 218, 255));
            Circle(t, 9, 14, 3, new Color32(248, 248, 246, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconBattery()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Rect(t, 8, 4, 8, 14, new Color32(48, 52, 58, 255));
            Rect(t, 8, 13, 8, 5, new Color32(218, 152, 42, 255));
            Rect(t, 10, 18, 4, 2, new Color32(198, 204, 210, 255));
            Rect(t, 11, 8, 2, 3, new Color32(246, 214, 58, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconBrokenBulb()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Circle(t, 12, 14, 6, new Color32(252, 236, 142, 255));
            Rect(t, 9, 5, 6, 4, new Color32(154, 160, 168, 255));
            // Crack line
            Rect(t, 12, 13, 2, 5, new Color32(62, 62, 68, 255));
            Rect(t, 14, 16, 3, 2, Clear);
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconMedicine()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Rect(t, 7, 4, 10, 12, new Color32(212, 126, 52, 255));
            Rect(t, 8, 16, 8, 4, new Color32(242, 242, 242, 255));
            Rect(t, 8, 7, 8, 6, new Color32(248, 246, 240, 255));
            Rect(t, 11, 8, 2, 4, new Color32(216, 48, 52, 255));
            Rect(t, 10, 9, 4, 2, new Color32(216, 48, 52, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconPaintCan()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Rect(t, 6, 4, 12, 14, new Color32(186, 192, 198, 255));
            Rect(t, 6, 14, 12, 4, new Color32(72, 168, 224, 255));
            Rect(t, 8, 10, 3, 5, new Color32(72, 168, 224, 255));
            Rect(t, 13, 12, 2, 4, new Color32(72, 168, 224, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeIconCharger()
        {
            Texture2D t = NewTex(24, 24, Clear);
            Rect(t, 8, 10, 8, 8, new Color32(62, 66, 74, 255));
            Rect(t, 9, 18, 2, 3, new Color32(212, 216, 220, 255));
            Rect(t, 13, 18, 2, 3, new Color32(212, 216, 220, 255));
            Rect(t, 11, 5, 2, 5, new Color32(42, 46, 52, 255));
            Rect(t, 6, 5, 6, 2, new Color32(42, 46, 52, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }
    }
}
