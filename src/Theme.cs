using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

namespace QingJi
{
    public static class Ui
    {
        public static float Scale = 1f;

        public static void Init()
        {
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    Scale = g.DpiX / 96f;
                    if (Scale < 1f) Scale = 1f;
                }
            }
            catch { Scale = 1f; }
        }

        public static int S(float v)
        {
            return (int)Math.Round(v * Scale);
        }

        public static float Sf(float v)
        {
            return v * Scale;
        }
    }

    public class PaperStyle
    {
        public string Name;
        public Color Bg;
        public Color Card;
        public Color Line;
        public Color Accent;
        public Color AccentDark;
        public Color Swatch;
    }

    public static class Palette
    {
        private static Color C(int r, int g, int b) { return Color.FromArgb(255, r, g, b); }

        public static readonly Color Bg = C(0xF7, 0xFA, 0xF6);
        public static readonly Color SidebarBg = C(0xFC, 0xFD, 0xFB);
        public static readonly Color Card = C(0xFF, 0xFF, 0xFF);
        public static readonly Color Ink = C(0x2E, 0x42, 0x3B);
        public static readonly Color InkSoft = C(0x5E, 0x73, 0x6B);
        public static readonly Color Muted = C(0x93, 0xA4, 0x9D);
        public static readonly Color Line = C(0xE5, 0xEE, 0xE8);
        public static readonly Color LineSoft = C(0xEE, 0xF4, 0xF0);
        public static readonly Color Mint = C(0x79, 0xB8, 0xA4);
        public static readonly Color MintDark = C(0x5C, 0x9E, 0x8A);
        public static readonly Color MintDeep = C(0x45, 0x84, 0x72);
        public static readonly Color MintSoft = C(0xDC, 0xEF, 0xE7);
        public static readonly Color MintWash = C(0xEC, 0xF6, 0xF1);
        public static readonly Color Peach = C(0xF2, 0xB4, 0x9D);
        public static readonly Color PeachWash = C(0xFD, 0xED, 0xE5);
        public static readonly Color Lavender = C(0xB7, 0xA7, 0xDE);
        public static readonly Color LavenderWash = C(0xF2, 0xED, 0xFA);
        public static readonly Color Sky = C(0x9C, 0xC6, 0xE2);
        public static readonly Color SkyWash = C(0xEB, 0xF4, 0xFB);
        public static readonly Color Butter = C(0xF1, 0xD3, 0x8B);
        public static readonly Color ButterWash = C(0xFC, 0xF5, 0xDF);
        public static readonly Color Danger = C(0xD9, 0x78, 0x70);
        public static readonly Color DangerDark = C(0xC5, 0x65, 0x5D);
        public static readonly Color DangerWash = C(0xFC, 0xEC, 0xEA);
        public static readonly Color ViewerBg = C(0x24, 0x31, 0x2D);

        public static readonly PaperStyle[] Papers = BuildPapers();

        private static PaperStyle[] BuildPapers()
        {
            PaperStyle[] p = new PaperStyle[6];
            p[0] = new PaperStyle { Name = "奶白", Bg = C(0xFF, 0xFE, 0xFB), Card = C(0xFF, 0xFF, 0xFF), Line = C(0xE8, 0xEF, 0xEA), Accent = C(0x79, 0xB8, 0xA4), AccentDark = C(0x4E, 0x8C, 0x7A), Swatch = C(0xB9, 0xD9, 0xCD) };
            p[1] = new PaperStyle { Name = "薄荷", Bg = C(0xF1, 0xFA, 0xF6), Card = C(0xF9, 0xFD, 0xFB), Line = C(0xD8, 0xEB, 0xE2), Accent = C(0x6F, 0xAF, 0x9B), AccentDark = C(0x43, 0x84, 0x73), Swatch = C(0x8A, 0xC8, 0xB4) };
            p[2] = new PaperStyle { Name = "蜜桃", Bg = C(0xFF, 0xF5, 0xEF), Card = C(0xFF, 0xFB, 0xF8), Line = C(0xF5, 0xDD, 0xD1), Accent = C(0xE3, 0xA1, 0x88), AccentDark = C(0xB9, 0x77, 0x5F), Swatch = C(0xF3, 0xB9, 0xA3) };
            p[3] = new PaperStyle { Name = "薰衣草", Bg = C(0xF6, 0xF2, 0xFC), Card = C(0xFC, 0xFA, 0xFF), Line = C(0xE3, 0xDB, 0xF3), Accent = C(0xA5, 0x94, 0xD2), AccentDark = C(0x78, 0x67, 0xA8), Swatch = C(0xB8, 0xA9, 0xDF) };
            p[4] = new PaperStyle { Name = "晴空", Bg = C(0xF1, 0xF8, 0xFD), Card = C(0xFA, 0xFD, 0xFF), Line = C(0xD6, 0xE7, 0xF3), Accent = C(0x7F, 0xAF, 0xD0), AccentDark = C(0x54, 0x85, 0xA8), Swatch = C(0x9F, 0xC7, 0xE2) };
            p[5] = new PaperStyle { Name = "奶油", Bg = C(0xFF, 0xFA, 0xEC), Card = C(0xFF, 0xFE, 0xF8), Line = C(0xF0, 0xE3, 0xBF), Accent = C(0xCD, 0xAA, 0x5A), AccentDark = C(0x9D, 0x7F, 0x3A), Swatch = C(0xF0, 0xD4, 0x8D) };
            return p;
        }

        public static PaperStyle Paper(int tint)
        {
            int n = Papers.Length;
            int i = ((tint % n) + n) % n;
            return Papers[i];
        }
    }

    public static class Gfx
    {
        public static Color Alpha(Color c, int a)
        {
            if (a < 0) a = 0; if (a > 255) a = 255;
            return Color.FromArgb(a, c.R, c.G, c.B);
        }

        public static Color Blend(Color a, Color b, float t)
        {
            if (t < 0) t = 0; if (t > 1) t = 1;
            return Color.FromArgb(
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            if (r.Width <= 0 || r.Height <= 0) { p.AddRectangle(new RectangleF(r.X, r.Y, Math.Max(0.1f, r.Width), Math.Max(0.1f, r.Height))); return p; }
            float d = rad * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d <= 0.2f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static GraphicsPath Round(Rectangle r, float rad)
        {
            return Round(new RectangleF(r.X, r.Y, r.Width, r.Height), rad);
        }

        public static void FillRound(Graphics g, RectangleF r, float rad, Color color)
        {
            using (GraphicsPath p = Round(r, rad))
            using (SolidBrush b = new SolidBrush(color))
                g.FillPath(b, p);
        }

        public static void DrawRound(Graphics g, RectangleF r, float rad, Color color, float width)
        {
            using (GraphicsPath p = Round(r, rad))
            using (Pen pen = new Pen(color, width))
            {
                pen.Alignment = PenAlignment.Center;
                g.DrawPath(pen, p);
            }
        }

        public static void FillRoundGradient(Graphics g, RectangleF r, float rad, Color c1, Color c2, Color c3, float angle)
        {
            using (GraphicsPath p = Round(r, rad))
            using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), c1, c3, angle))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Colors = new Color[] { c1, c2, c3 };
                cb.Positions = new float[] { 0f, 0.55f, 1f };
                lb.InterpolationColors = cb;
                g.FillPath(lb, p);
            }
        }

        public static void Shadow(Graphics g, RectangleF r, float rad, float dy, int layers, int alpha, Color tint)
        {
            for (int i = layers; i >= 1; i--)
            {
                RectangleF rr = new RectangleF(r.X - i * 0.7f, r.Y + dy + i * 0.5f, r.Width + i * 1.4f, r.Height + i * 1.0f);
                FillRound(g, rr, rad + i * 0.5f, Alpha(tint, Math.Max(1, alpha / i)));
            }
        }

        public static void DrawImageCover(Graphics g, Image img, RectangleF r, float rad)
        {
            if (img == null || r.Width <= 0 || r.Height <= 0) return;
            GraphicsState st = g.Save();
            using (GraphicsPath p = Round(r, rad))
            {
                g.SetClip(p, CombineMode.Intersect);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float ir = (float)img.Width / img.Height;
                float rr = r.Width / r.Height;
                RectangleF dest;
                if (ir > rr)
                {
                    float dw = r.Height * ir;
                    dest = new RectangleF(r.X + (r.Width - dw) / 2f, r.Y, dw, r.Height);
                }
                else
                {
                    float dh = r.Width / ir;
                    dest = new RectangleF(r.X, r.Y + (r.Height - dh) / 2f, r.Width, dh);
                }
                g.DrawImage(img, dest);
            }
            g.Restore(st);
        }
    }

    public static class Fonts
    {
        private static readonly string FamilyName;
        private static readonly Dictionary<string, Font> Cache = new Dictionary<string, Font>();

        static Fonts()
        {
            FamilyName = PickFamily();
        }

        private static string PickFamily()
        {
            string[] names = new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI" };
            foreach (string n in names)
            {
                try
                {
                    using (FontFamily ff = new FontFamily(n)) { return ff.Name; }
                }
                catch { }
            }
            return SystemFonts.MessageBoxFont.FontFamily.Name;
        }

        public static string Family { get { return FamilyName; } }

        public static Font F(float pt, FontStyle style)
        {
            string key = pt.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "|" + (int)style;
            Font f;
            if (!Cache.TryGetValue(key, out f))
            {
                try { f = new Font(FamilyName, pt, style, GraphicsUnit.Point); }
                catch { f = new Font(SystemFonts.MessageBoxFont.FontFamily, pt, style, GraphicsUnit.Point); }
                Cache[key] = f;
            }
            return f;
        }

        public static Font Regular(float pt) { return F(pt, FontStyle.Regular); }
        public static Font Bold(float pt) { return F(pt, FontStyle.Bold); }
        public static Font Italic(float pt) { return F(pt, FontStyle.Italic); }
    }

    public enum IconKind
    {
        Close, Minimize, Plus, Search, Pin, PinFilled, Trash, Image, ChevronLeft, ChevronRight, Spark, Check, Leaf, External
    }

    public static class Icons
    {
        public static void Draw(Graphics g, IconKind kind, RectangleF r, Color color, float stroke)
        {
            GraphicsState st = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float k = Math.Min(r.Width, r.Height) / 24f;
            if (k <= 0) { g.Restore(st); return; }
            g.TranslateTransform(r.X + (r.Width - 24f * k) / 2f, r.Y + (r.Height - 24f * k) / 2f);
            g.ScaleTransform(k, k);
            float pw = Math.Max(0.8f, stroke / k);

            using (Pen pen = new Pen(color, pw))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                using (SolidBrush br = new SolidBrush(color))
                {
                    switch (kind)
                    {
                        case IconKind.Close:
                            g.DrawLine(pen, 6.5f, 6.5f, 17.5f, 17.5f);
                            g.DrawLine(pen, 17.5f, 6.5f, 6.5f, 17.5f);
                            break;
                        case IconKind.Minimize:
                            g.DrawLine(pen, 6f, 12f, 18f, 12f);
                            break;
                        case IconKind.Plus:
                            g.DrawLine(pen, 12f, 5.5f, 12f, 18.5f);
                            g.DrawLine(pen, 5.5f, 12f, 18.5f, 12f);
                            break;
                        case IconKind.Search:
                            g.DrawEllipse(pen, 4.2f, 4.2f, 11.6f, 11.6f);
                            g.DrawLine(pen, 14.5f, 14.5f, 19.4f, 19.4f);
                            break;
                        case IconKind.Pin:
                        case IconKind.PinFilled:
                            using (GraphicsPath p = new GraphicsPath())
                            {
                                p.AddPolygon(new PointF[] {
                                    new PointF(8.2f, 3.8f), new PointF(15.8f, 3.8f), new PointF(14.5f, 9.4f),
                                    new PointF(17.2f, 9.4f), new PointF(17.2f, 10.8f), new PointF(12.8f, 10.8f),
                                    new PointF(12.8f, 20.2f), new PointF(11.2f, 20.2f), new PointF(11.2f, 10.8f),
                                    new PointF(6.8f, 10.8f), new PointF(6.8f, 9.4f), new PointF(9.5f, 9.4f)
                                });
                                p.CloseFigure();
                                if (kind == IconKind.PinFilled) g.FillPath(br, p);
                                else g.DrawPath(pen, p);
                            }
                            break;
                        case IconKind.Trash:
                            g.DrawLine(pen, 4.8f, 7f, 19.2f, 7f);
                            g.DrawLines(pen, new PointF[] { new PointF(9.2f, 7f), new PointF(9.2f, 4.6f), new PointF(14.8f, 4.6f), new PointF(14.8f, 7f) });
                            using (GraphicsPath p = new GraphicsPath())
                            {
                                p.AddLine(7.0f, 7f, 8.0f, 19.2f);
                                p.AddArc(8.0f, 18.0f, 2.6f, 2.6f, 180, -90);
                                p.AddLine(10.6f, 20.6f, 13.4f, 20.6f);
                                p.AddArc(13.4f, 18.0f, 2.6f, 2.6f, 270, -90);
                                p.AddLine(16.0f, 19.2f, 17.0f, 7f);
                                g.DrawPath(pen, p);
                            }
                            g.DrawLine(pen, 10.2f, 10.4f, 10.5f, 17.2f);
                            g.DrawLine(pen, 13.8f, 10.4f, 13.5f, 17.2f);
                            break;
                        case IconKind.Image:
                            using (GraphicsPath p = Gfx.Round(new RectangleF(3.4f, 4.8f, 17.2f, 14.4f), 3.4f))
                                g.DrawPath(pen, p);
                            g.FillEllipse(br, 7.4f, 8.4f, 2.8f, 2.8f);
                            g.DrawLines(pen, new PointF[] { new PointF(4.6f, 17.2f), new PointF(9.4f, 12.6f), new PointF(12.6f, 15.4f), new PointF(15.4f, 12.8f), new PointF(19.6f, 16.8f) });
                            break;
                        case IconKind.ChevronLeft:
                            g.DrawLines(pen, new PointF[] { new PointF(14.5f, 5.5f), new PointF(8f, 12f), new PointF(14.5f, 18.5f) });
                            break;
                        case IconKind.ChevronRight:
                            g.DrawLines(pen, new PointF[] { new PointF(9.5f, 5.5f), new PointF(16f, 12f), new PointF(9.5f, 18.5f) });
                            break;
                        case IconKind.Spark:
                            using (GraphicsPath p = new GraphicsPath())
                            {
                                p.AddPolygon(new PointF[] {
                                    new PointF(12f, 2.2f), new PointF(14.2f, 8.9f), new PointF(20.8f, 11.2f),
                                    new PointF(14.2f, 13.5f), new PointF(12f, 20.8f), new PointF(9.8f, 13.5f),
                                    new PointF(3.2f, 11.2f), new PointF(9.8f, 8.9f)
                                });
                                g.FillPath(br, p);
                            }
                            break;
                        case IconKind.Check:
                            g.DrawLines(pen, new PointF[] { new PointF(5f, 12.4f), new PointF(9.8f, 17.2f), new PointF(19f, 7.2f) });
                            break;
                        case IconKind.Leaf:
                            using (GraphicsPath p = new GraphicsPath())
                            {
                                p.AddBezier(5f, 18.8f, 5.2f, 10.2f, 10.4f, 5.2f, 20f, 4.8f);
                                p.AddBezier(20f, 4.8f, 19.4f, 14.2f, 14.6f, 19.2f, 6.2f, 19.2f);
                                p.AddBezier(6.2f, 19.2f, 5.4f, 19.2f, 5f, 19f, 5f, 18.8f);
                                g.DrawPath(pen, p);
                                g.DrawLine(pen, 5.2f, 19.2f, 13.8f, 10.8f);
                            }
                            break;
                        case IconKind.External:
                            g.DrawLines(pen, new PointF[] { new PointF(13.5f, 5.5f), new PointF(18.5f, 5.5f), new PointF(18.5f, 10.5f) });
                            g.DrawLine(pen, 18.5f, 5.5f, 11.5f, 12.5f);
                            g.DrawLines(pen, new PointF[] { new PointF(10.5f, 7.5f), new PointF(6f, 7.5f), new PointF(6f, 18f), new PointF(16.5f, 18f), new PointF(16.5f, 13.5f) });
                            break;
                    }
                }
            }
            g.Restore(st);
        }
    }

    public static class ImageHelper
    {
        public static Bitmap LoadOrientedBitmap(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            return LoadOrientedBitmap(bytes);
        }

        public static Bitmap LoadOrientedBitmap(byte[] bytes)
        {
            using (MemoryStream ms = new MemoryStream(bytes))
            using (Image src = Image.FromStream(ms, true, true))
            {
                int orientation = 1;
                try
                {
                    foreach (int id in src.PropertyIdList)
                    {
                        if (id == 0x0112)
                        {
                            PropertyItem pi = src.GetPropertyItem(id);
                            if (pi.Value != null && pi.Value.Length >= 2) orientation = BitConverter.ToUInt16(pi.Value, 0);
                            break;
                        }
                    }
                }
                catch { orientation = 1; }

                Bitmap work;
                bool disposeWork = false;
                if (orientation >= 2 && orientation <= 8)
                {
                    RotateFlipType rf = RotateFlipType.RotateNoneFlipNone;
                    switch (orientation)
                    {
                        case 2: rf = RotateFlipType.RotateNoneFlipX; break;
                        case 3: rf = RotateFlipType.Rotate180FlipNone; break;
                        case 4: rf = RotateFlipType.Rotate180FlipX; break;
                        case 5: rf = RotateFlipType.Rotate90FlipX; break;
                        case 6: rf = RotateFlipType.Rotate90FlipNone; break;
                        case 7: rf = RotateFlipType.Rotate270FlipX; break;
                        case 8: rf = RotateFlipType.Rotate270FlipNone; break;
                    }
                    work = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(work))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(src, 0, 0, src.Width, src.Height);
                    }
                    work.RotateFlip(rf);
                    disposeWork = true;
                }
                else
                {
                    work = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(work))
                    {
                        g.Clear(Color.White);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(src, 0, 0, src.Width, src.Height);
                    }
                    disposeWork = true;
                }

                Bitmap result = new Bitmap(work.Width, work.Height, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(result))
                {
                    g.CompositingMode = CompositingMode.SourceCopy;
                    g.DrawImageUnscaled(work, 0, 0);
                }
                if (disposeWork && work != null) work.Dispose();
                return result;
            }
        }

        public static ImageFormat FormatFromExt(string ext)
        {
            ext = (ext ?? "").ToLowerInvariant();
            if (ext == ".jpg" || ext == ".jpeg") return ImageFormat.Jpeg;
            if (ext == ".bmp") return ImageFormat.Bmp;
            if (ext == ".gif") return ImageFormat.Gif;
            if (ext == ".tif" || ext == ".tiff") return ImageFormat.Tiff;
            return ImageFormat.Png;
        }

        public static bool IsImageExt(string ext)
        {
            ext = (ext ?? "").ToLowerInvariant();
            return ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp" || ext == ".gif" || ext == ".tif" || ext == ".tiff";
        }
    }

    public class ThumbCache : IDisposable
    {
        private readonly DataStore _store;
        private readonly Dictionary<string, Bitmap> _cache = new Dictionary<string, Bitmap>();
        private readonly int _side;

        public ThumbCache(DataStore store)
        {
            _store = store;
            _side = Math.Min(320, Math.Max(180, Ui.S(200)));
        }

        public Image Get(string relPath)
        {
            if (string.IsNullOrEmpty(relPath)) return null;
            Bitmap cached;
            if (_cache.TryGetValue(relPath, out cached)) return cached;
            try
            {
                string full = _store.ResolveRelPath(relPath);
                if (!File.Exists(full)) return null;
                using (Bitmap src = ImageHelper.LoadOrientedBitmap(full))
                {
                    Bitmap bmp = new Bitmap(_side, _side, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.Clear(Color.White);
                        float ir = (float)src.Width / src.Height;
                        RectangleF dest;
                        if (ir > 1f)
                        {
                            float dw = _side * ir;
                            dest = new RectangleF((_side - dw) / 2f, 0, dw, _side);
                        }
                        else
                        {
                            float dh = _side / ir;
                            dest = new RectangleF(0, (_side - dh) / 2f, _side, dh);
                        }
                        g.DrawImage(src, dest);
                    }
                    _cache[relPath] = bmp;
                    return bmp;
                }
            }
            catch { return null; }
        }

        public void Dispose()
        {
            foreach (Bitmap b in _cache.Values) { try { b.Dispose(); } catch { } }
            _cache.Clear();
        }
    }
}