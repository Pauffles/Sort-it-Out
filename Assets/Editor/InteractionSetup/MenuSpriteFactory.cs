using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// Generates crisp pixel-art sprites for the Main Menu Settings UI
    /// and the Robbery Bob-style Level Select neighborhood roadmap.
    /// </summary>
    public static class MenuSpriteFactory
    {
        public const string SpriteFolder = "Assets/Interaction/Sprites/Menu";

        private static readonly Color32 Ink = new Color32(34, 28, 26, 255);
        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        public static Dictionary<string, Sprite> GenerateAllSprites()
        {
            Directory.CreateDirectory(SpriteFolder);

            Save("level_map_bg", MakeRobberyBobMap(480, 270));
            Save("map_pin", MakeMapPin(48));
            Save("ui_checkmark", MakeCheckmark(24));
            Save("ui_slider_handle", MakeSliderHandle(24));
            Save("ui_dropdown_arrow", MakeDropdownArrow(16));

            AssetDatabase.Refresh();

            string[] files = Directory.GetFiles(SpriteFolder, "*.png");
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string file in files)
                {
                    ConfigureImport(file.Replace("\\", "/"));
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
                string path = file.Replace("\\", "/");
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) result[Path.GetFileNameWithoutExtension(path)] = sp;
            }
            return result;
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

        private static Texture2D MakeRobberyBobMap(int w, int h)
        {
            // Warm vintage heist neighborhood map palette (Robbery Bob inspired!)
            Color32 grass = new Color32(138, 178, 104, 255);
            Color32 grassDark = new Color32(122, 162, 90, 255);
            Color32 sidewalk = new Color32(214, 206, 188, 255);
            Color32 road = new Color32(82, 86, 94, 255);
            Color32 roadDash = new Color32(238, 214, 126, 255);
            Color32 plazaStone = new Color32(226, 214, 188, 255);
            Color32 trailDot = new Color32(252, 224, 96, 255);

            Texture2D t = NewTex(w, h, grass);
            System.Random rng = new System.Random(42);
            for (int i = 0; i < 650; i++)
            {
                Rect(t, rng.Next(0, w - 3), rng.Next(0, h - 3), 3, 2, grassDark);
            }

            // Neighborhood road grid (sidewalks + dark asphalt roads)
            Rect(t, 0, 74, w, 34, sidewalk);
            Rect(t, 0, 80, w, 22, road);

            Rect(t, 0, 174, w, 34, sidewalk);
            Rect(t, 0, 180, w, 22, road);

            Rect(t, 92, 0, 34, h, sidewalk);
            Rect(t, 98, 0, 22, h, road);

            Rect(t, 224, 0, 34, h, sidewalk);
            Rect(t, 230, 0, 22, h, road);

            Rect(t, 356, 0, 34, h, sidewalk);
            Rect(t, 362, 0, 22, h, road);

            // Road yellow dashed centerlines
            for (int x = 6; x < w; x += 14)
            {
                Rect(t, x, 90, 8, 2, roadDash);
                Rect(t, x, 190, 8, 2, roadDash);
            }
            for (int y = 6; y < h; y += 14)
            {
                Rect(t, 108, y, 2, 8, roadDash);
                Rect(t, 240, y, 2, 8, roadDash);
                Rect(t, 372, y, 2, 8, roadDash);
            }

            // Central GenSan Plaza green block with circular stone plaza & fountain
            Rect(t, 134, 114, 84, 54, new Color32(118, 166, 92, 255));
            Rect(t, 134, 137, 84, 8, plazaStone);
            Rect(t, 172, 114, 8, 54, plazaStone);
            Circle(t, 176, 141, 16, plazaStone);
            Circle(t, 176, 141, 7, new Color32(104, 184, 218, 255));

            // Neighborhood rooftops (colorful Robbery Bob top-down buildings)
            DrawRoofBlock(t, 22, 120, 56, 42, new Color32(182, 88, 72, 255), new Color32(146, 66, 54, 255));
            DrawRoofBlock(t, 24, 24, 54, 38, new Color32(168, 124, 72, 255), new Color32(132, 94, 52, 255));
            DrawRoofBlock(t, 142, 24, 68, 40, new Color32(74, 118, 168, 255), new Color32(52, 88, 132, 255));
            DrawRoofBlock(t, 272, 118, 70, 46, new Color32(62, 108, 166, 255), new Color32(42, 80, 128, 255)); // City Hall style
            DrawRoofBlock(t, 276, 22, 64, 42, new Color32(194, 112, 66, 255), new Color32(154, 84, 48, 255));
            DrawRoofBlock(t, 404, 118, 56, 46, new Color32(174, 86, 76, 255), new Color32(138, 64, 56, 255));
            DrawRoofBlock(t, 406, 26, 54, 38, new Color32(84, 136, 112, 255), new Color32(62, 104, 84, 255));
            DrawRoofBlock(t, 140, 216, 72, 34, new Color32(176, 144, 88, 255), new Color32(140, 112, 66, 255));
            DrawRoofBlock(t, 276, 216, 68, 34, new Color32(138, 92, 148, 255), new Color32(106, 68, 116, 255));
            DrawRoofBlock(t, 404, 216, 56, 34, new Color32(184, 104, 68, 255), new Color32(148, 78, 48, 255));

            // Scattered tropical trees around yards & plaza
            Vector2Int[] trees =
            {
                new Vector2Int(14, 170), new Vector2Int(84, 152), new Vector2Int(144, 158),
                new Vector2Int(208, 122), new Vector2Int(268, 168), new Vector2Int(346, 122),
                new Vector2Int(398, 164), new Vector2Int(398, 62), new Vector2Int(132, 62),
                new Vector2Int(268, 64), new Vector2Int(80, 228), new Vector2Int(218, 232)
            };
            foreach (Vector2Int p in trees)
            {
                Circle(t, p.x + 2, p.y - 2, 8, new Color32(0, 0, 0, 48));
                Circle(t, p.x, p.y, 8, new Color32(62, 112, 54, 255));
                Circle(t, p.x - 1, p.y + 1, 5, new Color32(92, 150, 74, 255));
            }

            // Robbery Bob dotted heist trail connecting Level 1 -> Level 2 -> Level 3 node locations
            // Normalized coords matching LevelSelect node anchors:
            // Node 1: (0.22, 0.42), Node 2: (0.50, 0.60), Node 3: (0.78, 0.42)
            Vector2 n1 = new Vector2(w * 0.22f, h * 0.42f);
            Vector2 n2 = new Vector2(w * 0.50f, h * 0.60f);
            Vector2 n3 = new Vector2(w * 0.78f, h * 0.42f);

            DrawCurvedTrail(t, n1, new Vector2(w * 0.34f, h * 0.62f), n2, trailDot);
            DrawCurvedTrail(t, n2, new Vector2(w * 0.66f, h * 0.62f), n3, trailDot);

            // Subtle dark vignette at map edges so UI header and nodes pop
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)w) * 2f - 1f;
                    float ny = (y / (float)h) * 2f - 1f;
                    float edge = Mathf.Clamp01((nx * nx * 0.32f + ny * ny * 0.38f) - 0.12f);
                    if (edge > 0f)
                    {
                        Color c = t.GetPixel(x, y);
                        t.SetPixel(x, y, Color.Lerp(c, new Color(0.08f, 0.10f, 0.14f, 1f), edge * 0.45f));
                    }
                }
            }

            t.Apply();
            return t;
        }

        private static void DrawRoofBlock(Texture2D t, int x, int y, int w, int h, Color32 main, Color32 shade)
        {
            Rect(t, x + 3, y - 3, w, h, new Color32(0, 0, 0, 52));
            Rect(t, x, y, w, h, main);
            Rect(t, x, y, w, h / 2, shade);
            Rect(t, x, y + h / 2 - 1, w, 2, new Color32(230, 224, 212, 160));
            // Crisp dark border
            Rect(t, x, y, w, 1, Ink);
            Rect(t, x, y + h - 1, w, 1, Ink);
            Rect(t, x, y, 1, h, Ink);
            Rect(t, x + w - 1, y, 1, h, Ink);
        }

        private static void DrawCurvedTrail(Texture2D t, Vector2 p0, Vector2 ctrl, Vector2 p2, Color32 dotColor)
        {
            int steps = 16;
            for (int i = 1; i < steps; i++)
            {
                float u = i / (float)steps;
                float inv = 1f - u;
                Vector2 pt = inv * inv * p0 + 2f * inv * u * ctrl + u * u * p2;
                int px = Mathf.RoundToInt(pt.x);
                int py = Mathf.RoundToInt(pt.y);
                Circle(t, px, py, 4, Ink);
                Circle(t, px, py, 3, dotColor);
            }
        }

        private static Texture2D MakeMapPin(int size)
        {
            Texture2D t = NewTex(size, size, Clear);
            int c = size / 2;
            Circle(t, c, c, c - 2, new Color32(248, 248, 248, 255));
            Circle(t, c, c, c - 5, new Color32(226, 226, 226, 255));
            Circle(t, c - 3, c + 4, c - 12, new Color32(255, 255, 255, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeCheckmark(int size)
        {
            Texture2D t = NewTex(size, size, Clear);
            Color32 white = new Color32(255, 255, 255, 255);
            // Crisp checkmark strokes
            for (int i = 0; i < 6; i++) Rect(t, 4 + i, 11 - i, 3, 3, white);
            for (int i = 0; i < 11; i++) Rect(t, 9 + i, 6 + i, 3, 3, white);
            t.Apply();
            return t;
        }

        private static Texture2D MakeSliderHandle(int size)
        {
            Texture2D t = NewTex(size, size, Clear);
            int c = size / 2;
            Circle(t, c, c, c - 2, new Color32(250, 250, 250, 255));
            Circle(t, c, c, c - 5, new Color32(224, 232, 242, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeDropdownArrow(int size)
        {
            Texture2D t = NewTex(size, size, Clear);
            Color32 white = new Color32(240, 244, 248, 255);
            for (int row = 0; row < 5; row++)
            {
                int w = 9 - row * 2;
                Rect(t, (size - w) / 2, 10 - row, w, 1, white);
            }
            t.Apply();
            return t;
        }
    }
}
