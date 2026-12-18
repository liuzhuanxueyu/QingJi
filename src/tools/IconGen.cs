using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class IconGen
{
    static GraphicsPath Round(RectangleF r, float rad)
    {
        float d = rad * 2f;
        GraphicsPath p = new GraphicsPath();
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static Color C(int r, int g, int b) { return Color.FromArgb(255, r, g, b); }

    public static Bitmap Draw(int size)
    {
        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        float k = size / 256f;
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);

            // Background rounded tile
            RectangleF bgRect = new RectangleF(10 * k, 10 * k, 236 * k, 236 * k);
            using (GraphicsPath bg = Round(bgRect, 60 * k))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(bgRect, C(160, 219, 201), C(92, 166, 146), 48f))
                    g.FillPath(lb, bg);
                // Soft highlight in top-left
                using (GraphicsPath hl = new GraphicsPath())
                {
                    hl.AddEllipse(22 * k, 6 * k, 170 * k, 130 * k);
                    using (PathGradientBrush pb = new PathGradientBrush(hl))
                    {
                        pb.CenterColor = Color.FromArgb(70, 255, 255, 255);
                        pb.SurroundColors = new Color[] { Color.FromArgb(0, 255, 255, 255) };
                        g.FillPath(pb, hl);
                    }
                }
                // subtle border inner
                using (Pen bp = new Pen(Color.FromArgb(55, 255, 255, 255), 2.2f * k))
                    g.DrawPath(bp, bg);
            }

            // Little sparkle dot top right
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(190, 255, 255, 255)))
            {
                g.FillEllipse(sb, 202 * k, 46 * k, 13 * k, 13 * k);
                g.FillEllipse(sb, 218 * k, 70 * k, 7 * k, 7 * k);
            }

            // Note sheet with folded corner
            float nx = 64 * k, ny = 48 * k, nw = 128 * k, nh = 160 * k, fold = 42 * k;
            using (GraphicsPath note = new GraphicsPath())
            {
                float r = 20 * k;
                note.AddArc(nx, ny, r * 2, r * 2, 180, 90);
                note.AddLine(nx + r, ny, nx + nw - fold, ny);
                note.AddLine(nx + nw - fold, ny, nx + nw, ny + fold);
                note.AddLine(nx + nw, ny + fold, nx + nw, ny + nh - r);
                note.AddArc(nx + nw - r * 2, ny + nh - r * 2, r * 2, r * 2, 0, 90);
                note.AddArc(nx, ny + nh - r * 2, r * 2, r * 2, 90, 90);
                note.CloseFigure();
                // shadow under note
                using (GraphicsPath sh = (GraphicsPath)note.Clone())
                {
                    using (Matrix m = new Matrix()) { m.Translate(0, 7 * k); sh.Transform(m); }
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(36, 44, 86, 73))) g.FillPath(sb, sh);
                }
                using (SolidBrush sb = new SolidBrush(C(255, 254, 250))) g.FillPath(sb, note);
                // Fold triangle
                using (GraphicsPath fp = new GraphicsPath())
                {
                    fp.AddPolygon(new PointF[] {
                        new PointF(nx + nw - fold, ny),
                        new PointF(nx + nw, ny + fold),
                        new PointF(nx + nw - fold, ny + fold)
                    });
                    using (SolidBrush sb = new SolidBrush(C(246, 197, 172))) g.FillPath(sb, fp);
                }
                using (Pen lp = new Pen(Color.FromArgb(70, 165, 190, 180), 2.4f * k))
                    g.DrawLine(lp, nx + nw - fold, ny + fold, nx + nw, ny + fold);
            }

            // Lines on the note
            using (Pen p1 = new Pen(C(116, 185, 166), 10 * k)) { p1.StartCap = LineCap.Round; p1.EndCap = LineCap.Round; g.DrawLine(p1, 88 * k, 112 * k, 168 * k, 112 * k); }
            using (Pen p2 = new Pen(C(164, 199, 188), 9 * k)) { p2.StartCap = LineCap.Round; p2.EndCap = LineCap.Round; g.DrawLine(p2, 88 * k, 137 * k, 156 * k, 137 * k); }
            using (Pen p3 = new Pen(C(164, 199, 188), 9 * k)) { p3.StartCap = LineCap.Round; p3.EndCap = LineCap.Round; g.DrawLine(p3, 88 * k, 161 * k, 140 * k, 161 * k); }
            // Peach dot as a bullet
            using (SolidBrush sb = new SolidBrush(C(243, 180, 157))) g.FillEllipse(sb, 88 * k, 173 * k, 10 * k, 10 * k);
            using (Pen p4 = new Pen(C(164, 199, 188), 9 * k)) { p4.StartCap = LineCap.Round; p4.EndCap = LineCap.Round; g.DrawLine(p4, 106 * k, 178 * k, 140 * k, 178 * k); }
        }
        return bmp;
    }

    static byte[] PngBytes(Bitmap bmp)
    {
        using (MemoryStream ms = new MemoryStream()) { bmp.Save(ms, ImageFormat.Png); return ms.ToArray(); }
    }

    static byte[] DibBytes(Bitmap bmp)
    {
        int w = bmp.Width, h = bmp.Height;
        int maskStride = ((w + 31) / 32) * 4;
        int xorSize = w * h * 4;
        int andSize = maskStride * h;
        using (MemoryStream ms = new MemoryStream())
        using (BinaryWriter bw = new BinaryWriter(ms))
        {
            bw.Write((uint)40);
            bw.Write(w);
            bw.Write(h * 2);
            bw.Write((short)1);
            bw.Write((short)32);
            bw.Write((uint)0);
            bw.Write((uint)(xorSize + andSize));
            bw.Write(0); bw.Write(0); bw.Write(0u); bw.Write(0u);
            // XOR bottom-up BGRA
            for (int y = h - 1; y >= 0; y--)
                for (int x = 0; x < w; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    bw.Write(c.B); bw.Write(c.G); bw.Write(c.R); bw.Write(c.A);
                }
            // AND mask
            for (int y = h - 1; y >= 0; y--)
            {
                byte[] row = new byte[maskStride];
                for (int x = 0; x < w; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    if (c.A < 16) row[x / 8] |= (byte)(0x80 >> (x % 8));
                }
                bw.Write(row);
            }
            return ms.ToArray();
        }
    }

    public static void Main(string[] args)
    {
        string outDir = args.Length > 0 ? args[0] : ".";
        int[] sizes = new int[] { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
        List<byte[]> frames = new List<byte[]>();
        foreach (int s in sizes)
        {
            using (Bitmap b = Draw(s))
            {
                if (s >= 128) frames.Add(PngBytes(b));
                else frames.Add(DibBytes(b));
                if (s == 256) b.Save(Path.Combine(outDir, "icon_preview.png"), ImageFormat.Png);
            }
        }
        string ico = Path.Combine(outDir, "app.ico");
        using (FileStream fs = new FileStream(ico, FileMode.Create))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((short)0); bw.Write((short)1); bw.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                int s = sizes[i];
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)0); bw.Write((byte)0);
                bw.Write((short)1); bw.Write((short)32);
                bw.Write((uint)frames[i].Length);
                bw.Write((uint)offset);
                offset += frames[i].Length;
            }
            foreach (byte[] f in frames) bw.Write(f);
        }
        Console.WriteLine("icon written: " + ico + " (" + new FileInfo(ico).Length + " bytes)");
    }
}