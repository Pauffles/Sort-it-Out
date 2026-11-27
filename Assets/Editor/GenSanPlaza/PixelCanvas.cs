using System.IO;
using UnityEngine;

namespace GenSanPlazaEditor
{
    /// <summary>
    /// Tiny CPU pixel canvas used to compose pixel-art sprites. Origin is bottom-left (same as Texture2D).
    /// </summary>
    public sealed class PixelCanvas
    {
        public readonly int W;
        public readonly int H;
        public readonly Color32[] P;

        public PixelCanvas(int w, int h)
        {
            W = w;
            H = h;
            P = new Color32[w * h];
        }

        public static PixelCanvas Load(string assetPath)
        {
            byte[] bytes = File.ReadAllBytes(assetPath);
            Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(bytes);
            PixelCanvas c = new PixelCanvas(t.width, t.height);
            Color32[] src = t.GetPixels32();
            System.Array.Copy(src, c.P, src.Length);
            Object.DestroyImmediate(t);
            return c;
        }

        public bool In(int x, int y)
        {
            return x >= 0 && y >= 0 && x < W && y < H;
        }

        public Color32 Get(int x, int y)
        {
            return In(x, y) ? P[y * W + x] : new Color32(0, 0, 0, 0);
        }

        public void Set(int x, int y, Color32 c)
        {
            if (In(x, y)) P[y * W + x] = c;
        }

        public PixelCanvas Clone()
        {
            PixelCanvas c = new PixelCanvas(W, H);
            System.Array.Copy(P, c.P, P.Length);
            return c;
        }

        public void FillRect(int x, int y, int w, int h, Color32 c)
        {
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++)
                    Set(xx, yy, c);
        }

        public void DrawFrame(int x, int y, int w, int h, Color32 c)
        {
            FillRect(x, y, w, 1, c);
            FillRect(x, y + h - 1, w, 1, c);
            FillRect(x, y, 1, h, c);
            FillRect(x + w - 1, y, 1, h, c);
        }

        public void Ellipse(int cx, int cy, int rx, int ry, Color32 c)
        {
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                for (int x = cx - rx; x <= cx + rx; x++)
                {
                    float dx = (x - cx) / (rx + 0.4f);
                    float dy = (y - cy) / (ry + 0.4f);
                    if (dx * dx + dy * dy <= 1f) Set(x, y, c);
                }
            }
        }

        public void Disc(int cx, int cy, int r, Color32 c)
        {
            Ellipse(cx, cy, r, r, c);
        }

        public void Line(int x0, int y0, int x1, int y1, Color32 c)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = -Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            while (true)
            {
                Set(x0, y0, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        public void Tri(int x0, int y0, int x1, int y1, int x2, int y2, Color32 c)
        {
            int minX = Mathf.Min(x0, Mathf.Min(x1, x2));
            int maxX = Mathf.Max(x0, Mathf.Max(x1, x2));
            int minY = Mathf.Min(y0, Mathf.Min(y1, y2));
            int maxY = Mathf.Max(y0, Mathf.Max(y1, y2));
            float d = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2);
            if (Mathf.Abs(d) < 0.0001f) return;
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float a = ((y1 - y2) * (x - x2) + (x2 - x1) * (y - y2)) / d;
                    float b = ((y2 - y0) * (x - x2) + (x0 - x2) * (y - y2)) / d;
                    float g = 1f - a - b;
                    if (a >= 0f && b >= 0f && g >= 0f) Set(x, y, c);
                }
            }
        }

        /// <summary>Copies the opaque pixels of a region of <paramref name="s"/> onto this canvas.</summary>
        public void Stamp(PixelCanvas s, int sx, int sy, int sw, int sh, int dx, int dy)
        {
            for (int j = 0; j < sh; j++)
            {
                for (int i = 0; i < sw; i++)
                {
                    Color32 p = s.Get(sx + i, sy + j);
                    if (p.a > 0) Set(dx + i, dy + j, p);
                }
            }
        }

        public void Stamp(PixelCanvas s, int dx, int dy)
        {
            Stamp(s, 0, 0, s.W, s.H, dx, dy);
        }

        public PixelCanvas Crop(int x, int y, int w, int h)
        {
            PixelCanvas c = new PixelCanvas(w, h);
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                    c.P[j * w + i] = Get(x + i, y + j);
            return c;
        }

        /// <summary>Crop using top-left pixel coordinates.</summary>
        public PixelCanvas CropPx(int x, int yTop, int w, int h)
        {
            return Crop(x, H - yTop - h, w, h);
        }

        /// <summary>Crop one 16x16 tile addressed by (column,row) counted from the top-left.</summary>
        public PixelCanvas CropTL(int col, int row)
        {
            return Crop(col * 16, H - (row + 1) * 16, 16, 16);
        }

        public void FillTiled(PixelCanvas tile, int x, int y, int w, int h)
        {
            for (int yy = 0; yy < h; yy++)
                for (int xx = 0; xx < w; xx++)
                    Set(x + xx, y + yy, tile.P[(yy % tile.H) * tile.W + (xx % tile.W)]);
        }

        public void Shade(int x, int y, int w, int h, float f)
        {
            for (int yy = y; yy < y + h; yy++)
            {
                for (int xx = x; xx < x + w; xx++)
                {
                    if (!In(xx, yy)) continue;
                    Color32 c = P[yy * W + xx];
                    if (c.a == 0) continue;
                    P[yy * W + xx] = new Color32(
                        (byte)Mathf.Clamp(c.r * f, 0f, 255f),
                        (byte)Mathf.Clamp(c.g * f, 0f, 255f),
                        (byte)Mathf.Clamp(c.b * f, 0f, 255f),
                        c.a);
                }
            }
        }

        /// <summary>Adds a 1px outline around every opaque shape (inside the canvas bounds).</summary>
        public void Outline(Color32 ink)
        {
            Color32[] src = (Color32[])P.Clone();
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    if (src[y * W + x].a != 0) continue;
                    bool near =
                        (x > 0 && src[y * W + x - 1].a != 0) ||
                        (x < W - 1 && src[y * W + x + 1].a != 0) ||
                        (y > 0 && src[(y - 1) * W + x].a != 0) ||
                        (y < H - 1 && src[(y + 1) * W + x].a != 0);
                    if (near) P[y * W + x] = ink;
                }
            }
        }

        public PixelCanvas Rotate90()
        {
            PixelCanvas c = new PixelCanvas(H, W);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    c.P[(W - 1 - x) * H + y] = P[y * W + x];
            return c;
        }

        /// <summary>Copy that keeps only rows y0 (inclusive) to y1 (exclusive).</summary>
        public PixelCanvas Rows(int y0, int y1)
        {
            PixelCanvas c = new PixelCanvas(W, H);
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(H, y1); y++)
                for (int x = 0; x < W; x++)
                    c.P[y * W + x] = P[y * W + x];
            return c;
        }

        public Texture2D ToTexture()
        {
            Texture2D t = new Texture2D(W, H, TextureFormat.RGBA32, false);
            t.SetPixels32(P);
            t.Apply();
            return t;
        }
    }
}
