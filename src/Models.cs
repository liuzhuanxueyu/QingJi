using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace QingJi
{
    public class ImageRef
    {
        public string Id { get; set; }
        public string NoteId { get; set; }
        public string RelPath { get; set; }
        public string OriginalName { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public long CreatedMs { get; set; }
    }

    public class NoteMeta
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Rtf { get; set; }
        public string PlainText { get; set; }
        public int Tint { get; set; }
        public bool Pinned { get; set; }
        public bool AlwaysOnTop { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int W { get; set; }
        public int H { get; set; }
        public long CreatedMs { get; set; }
        public long UpdatedMs { get; set; }
        public List<ImageRef> Images { get; set; }

        public NoteMeta()
        {
            Images = new List<ImageRef>();
            Title = "";
            Rtf = "";
            PlainText = "";
            W = 0;
            H = 0;
        }

        public string DisplayTitle
        {
            get { return TextUtil.MakeTitle(Title, PlainText, Images == null ? 0 : Images.Count); }
        }

        public string Preview
        {
            get { return TextUtil.MakePreview(PlainText, Images == null ? 0 : Images.Count); }
        }
    }

    public static class TextUtil
    {
        public static string NormalizeSpace(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace('\uFFFC', ' ');
            s = Regex.Replace(s, "\\s+", " ").Trim();
            return s;
        }

        public static string MakeTitle(string title, string plain, int imageCount)
        {
            string t = NormalizeSpace(title);
            if (t.Length > 0) return t;
            string p = NormalizeSpace(plain);
            if (p.Length > 0)
            {
                if (p.Length > 20) p = p.Substring(0, 20).TrimEnd() + "…";
                return p;
            }
            if (imageCount > 0) return "图片便签";
            return "无标题便签";
        }

        public static string MakePreview(string plain, int imageCount)
        {
            string p = NormalizeSpace(plain);
            if (p.Length > 140) p = p.Substring(0, 140).TrimEnd() + "…";
            if (p.Length == 0 && imageCount > 0) return "共 " + imageCount + " 张图片";
            return p;
        }

        public static string FriendlyDate(long ms, bool withTime)
        {
            DateTime dt = DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime;
            DateTime now = DateTime.Now;
            if (dt.Date == now.Date) return withTime ? "今天 " + dt.ToString("HH:mm") : "今天 " + dt.ToString("HH:mm");
            if (dt.Date == now.Date.AddDays(-1)) return withTime ? "昨天 " + dt.ToString("HH:mm") : "昨天 " + dt.ToString("HH:mm");
            if (dt.Year == now.Year) return dt.ToString("M月d日");
            return dt.ToString("yyyy年M月d日");
        }

        public static string FriendlyTime(long ms)
        {
            DateTime dt = DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime;
            DateTime now = DateTime.Now;
            if (dt.Date == now.Date) return dt.ToString("HH:mm");
            if (dt.Date == now.Date.AddDays(-1)) return "昨天 " + dt.ToString("HH:mm");
            if (dt.Year == now.Year) return dt.ToString("M月d日 HH:mm");
            return dt.ToString("yyyy年M月d日");
        }

        public static long NowMs()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        /// <summary>
        /// Wraps text to at most maxLines lines for a given pixel width, adding an ellipsis when truncated.
        /// </summary>
        public static string WrapLines(string text, Font font, int maxWidth, int maxLines)
        {
            string src = NormalizeSpace(text);
            if (src.Length == 0 || maxLines <= 0 || maxWidth <= 0) return "";
            TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            List<string> lines = new List<string>();
            int pos = 0;
            int len = src.Length;
            for (int line = 0; line < maxLines && pos < len; line++)
            {
                while (pos < len && src[pos] == ' ') pos++;
                if (pos >= len) break;
                StringBuilder acc = new StringBuilder();
                while (pos < len)
                {
                    char ch = src[pos];
                    string trial = acc.ToString() + ch;
                    int w = TextRenderer.MeasureText(trial, font, new Size(int.MaxValue, int.MaxValue), flags).Width;
                    if (w > maxWidth && acc.Length > 0) break;
                    if (w > maxWidth && acc.Length == 0) { acc.Append(ch); pos++; break; }
                    acc.Append(ch);
                    pos++;
                }
                string s = acc.ToString().TrimEnd();
                if (line == maxLines - 1 && pos < len)
                {
                    while (s.Length > 0 && TextRenderer.MeasureText(s + "…", font, new Size(int.MaxValue, int.MaxValue), flags).Width > maxWidth)
                        s = s.Substring(0, s.Length - 1).TrimEnd();
                    s += "…";
                }
                lines.Add(s);
            }
            return string.Join("\n", lines.ToArray());
        }
    }
}