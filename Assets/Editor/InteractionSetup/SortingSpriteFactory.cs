using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// Generates crisp pixel-art sprites for the Sorting Minigame and 3-Star Results UI:
    /// 4 color-coded sorting bins (Green, Blue, Red, Black), filled/empty gold stars,
    /// countdown clock icon, and locked-level padlock icon.
    /// </summary>
    public static class SortingSpriteFactory
    {
        public const string SpriteFolder = "Assets/Interaction/Sprites/Sorting";

        private static readonly Color32 Ink = new Color32(34, 28, 26, 255);
        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        public static Dictionary<string, Sprite> GenerateAllSprites()
        {
            Directory.CreateDirectory(SpriteFolder);

            // 4 Sorting Bins (40x48 pixel art)
            Save("bin_green", MakeTrashBin(
                new Color32(54, 164, 82, 255),
                new Color32(84, 198, 108, 255),
                new Color32(34, 114, 54, 255),
                0)); // Leaf emblem
            Save("bin_blue", MakeTrashBin(
                new Color32(46, 124, 212, 255),
                new Color32(86, 160, 238, 255),
                new Color32(28, 84, 152, 255),
                1)); // Residual slash/cup emblem
            Save("bin_red", MakeTrashBin(
                new Color32(214, 62, 62, 255),
                new Color32(242, 102, 98, 255),
                new Color32(150, 36, 38, 255),
                2)); // Recycle triangle emblem
            Save("bin_black", MakeTrashBin(
                new Color32(52, 56, 66, 255),
                new Color32(82, 88, 100, 255),
                new Color32(30, 32, 38, 255),
                3)); // Hazard diamond emblem

            // 3-Star Icons (32x32)
            Save("star_filled", MakeStar(32, true));
            Save("star_empty", MakeStar(32, false));

            // Timer Clock & Padlock Icons (24x24)
            Save("icon_clock", MakeClockIcon(24));
            Save("icon_lock", MakeLockIcon(24));

            AssetDatabase.Refresh();

            string[] files = Directory.GetFiles(SpriteFolder, "*.png");
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string file in files)
                {
                    string assetPath = file.Replace("\\", "/");
                    ConfigureImport(assetPath);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh();

            Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
            foreach (string file in files)
            {
                string assetPath = file.Replace("\\", "/");
                string key = Path.GetFileNameWithoutExtension(assetPath);
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sp != null) sprites[key] = sp;
            }

            return sprites;
        }

        private static void ConfigureImport(string assetPath)
        {
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.spritePixelsToUnits = 16f;
            ti.wrapMode = TextureWrapMode.Clamp;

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

        private static Texture2D MakeTrashBin(Color32 body, Color32 light, Color32 dark, int emblemType)
        {
            Texture2D t = NewTex(40, 48, Clear);

            // Base shadow & wheels
            Rect(t, 6, 2, 28, 3, new Color32(0, 0, 0, 70));
            Rect(t, 8, 3, 4, 4, new Color32(42, 44, 48, 255));
            Rect(t, 28, 3, 4, 4, new Color32(42, 44, 48, 255));

            // Tapered bin body
            Rect(t, 8, 6, 24, 28, body);
            Rect(t, 7, 16, 26, 18, body);
            // Left highlight & right shading
            Rect(t, 9, 8, 4, 24, light);
            Rect(t, 27, 8, 5, 24, dark);
            // Vertical bin ribs
            Rect(t, 14, 9, 2, 21, dark);
            Rect(t, 24, 9, 2, 21, dark);

            // Rim & Lid
            Rect(t, 4, 34, 32, 6, light);
            Rect(t, 4, 34, 32, 2, dark);
            // Lid handle
            Rect(t, 15, 40, 10, 4, dark);
            Rect(t, 17, 41, 6, 2, light);

            // Center emblem badge
            Rect(t, 14, 14, 12, 12, new Color32(246, 246, 242, 255));
            Color32 emblemColor = emblemType == 3 ? new Color32(246, 202, 46, 255) : dark;

            if (emblemType == 0)
            {
                // Leaf (Nabubulok)
                Circle(t, 20, 20, 4, emblemColor);
                Rect(t, 19, 16, 2, 8, light);
            }
            else if (emblemType == 1)
            {
                // Residual icon (Di-Nabubulok)
                Rect(t, 17, 16, 6, 8, emblemColor);
                Rect(t, 16, 22, 8, 2, emblemColor);
            }
            else if (emblemType == 2)
            {
                // Recycle triangle (Recyclable)
                Rect(t, 19, 22, 2, 2, emblemColor);
                Rect(t, 17, 19, 6, 2, emblemColor);
                Rect(t, 16, 16, 8, 2, emblemColor);
                Rect(t, 19, 18, 2, 2, new Color32(246, 246, 242, 255));
            }
            else
            {
                // Hazard bolt (Special Waste)
                Rect(t, 16, 16, 8, 8, new Color32(34, 36, 42, 255));
                Rect(t, 19, 20, 3, 3, emblemColor);
                Rect(t, 18, 17, 3, 3, emblemColor);
            }

            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeStar(int size, bool filled)
        {
            Texture2D t = NewTex(size, size, Clear);
            float cx = (size - 1) * 0.5f;
            float cy = (size - 1) * 0.5f;
            float outerR = size * 0.44f;
            float innerR = size * 0.19f;

            Vector2[] verts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = Mathf.Deg2Rad * (90f + i * 36f);
                float r = (i % 2 == 0) ? outerR : innerR;
                verts[i] = new Vector2(cx + Mathf.Cos(angle) * r, cy + Mathf.Sin(angle) * r);
            }

            Color32 mainColor = filled ? new Color32(252, 206, 48, 255) : new Color32(72, 76, 88, 255);
            Color32 hiColor = filled ? new Color32(255, 238, 134, 255) : new Color32(96, 102, 116, 255);
            Color32 shadeColor = filled ? new Color32(214, 152, 24, 255) : new Color32(50, 54, 64, 255);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (PointInPolygon(new Vector2(x, y), verts))
                    {
                        Color32 c = y > cy + 2f ? hiColor : (y < cy - 3f ? shadeColor : mainColor);
                        t.SetPixel(x, y, c);
                    }
                }
            }

            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static bool PointInPolygon(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                    (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y + 0.00001f) + poly[i].x))
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        private static Texture2D MakeClockIcon(int size)
        {
            Texture2D t = NewTex(size, size, Clear);
            int c = size / 2;
            Circle(t, c, c, 9, new Color32(220, 226, 234, 255));
            Circle(t, c, c, 7, new Color32(250, 250, 248, 255));
            Rect(t, c - 1, c, 2, 5, Ink);
            Rect(t, c, c - 1, 4, 2, new Color32(214, 58, 54, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeLockIcon(int size)
        {
            Texture2D t = NewTex(size, size, Clear);
            // Shackle
            Rect(t, 8, 12, 2, 7, new Color32(194, 200, 208, 255));
            Rect(t, 14, 12, 2, 7, new Color32(194, 200, 208, 255));
            Rect(t, 8, 17, 8, 2, new Color32(194, 200, 208, 255));
            // Body
            Rect(t, 6, 4, 12, 9, new Color32(226, 178, 56, 255));
            Rect(t, 11, 6, 2, 4, Ink);
            Outline(t, Ink);
            t.Apply();
            return t;
        }
    }
}
