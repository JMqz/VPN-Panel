// The app symbol (geometric raven on a six-sided shield) for icons: exe icon, taskbar and tray.
// Only System.Drawing here: build.ps1 also compiles this file alone to generate vpn.ico.
// The connect button draws the same shapes in MainWindow.xaml (128 x 128 space): change both together.

using System;
using System.IO;
using SD = System.Drawing;
using SDD = System.Drawing.Drawing2D;

namespace VpnPanel
{
    public static class RavenArt
    {
        public const int Off = 0, On = 1, Warn = 2;

        public static readonly SD.Color DefaultAccent = SD.Color.FromArgb(61, 220, 151);
        static readonly SD.Color Navy = SD.Color.FromArgb(18, 19, 21);
        static readonly SD.Color OffFill = SD.Color.FromArgb(28, 30, 33);
        static readonly SD.Color OffLine = SD.Color.FromArgb(88, 93, 100);
        static readonly SD.Color OffRaven = SD.Color.FromArgb(154, 160, 168);
        static readonly SD.Color WarnFill = SD.Color.FromArgb(255, 213, 36);

        // Straight-edged shapes, as x,y pairs
        static readonly float[] Shield = { 64, 8, 103, 27, 103, 77, 64, 120, 25, 77, 25, 27 };
        static readonly float[] Body = { 95, 45, 70, 50, 78, 72, 62, 90, 52, 89, 35, 108, 41, 84, 39, 58, 50, 37, 65, 31 };
        static readonly float[] Wing = { 56, 52, 69, 71, 42, 90 };
        static readonly float[] Eye = { 66, 36, 70, 40, 66, 44, 62, 40 };

        static SDD.GraphicsPath Poly(float[] p)
        {
            var pts = new SD.PointF[p.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = new SD.PointF(p[2 * i], p[2 * i + 1]);
            var path = new SDD.GraphicsPath();
            path.AddPolygon(pts);
            return path;
        }

        // The raven in the 128 x 128 space. detail: 0 = silhouette, 1 = with the eye, 2 = eye and wing
        static void DrawRaven(SD.Graphics g, SD.Color fill, SD.Color cut, int detail)
        {
            using (var b = new SD.SolidBrush(fill))
            using (var path = Poly(Body))
                g.FillPath(b, path);
            if (detail >= 2)
            {
                using (var pen = new SD.Pen(cut, 3f) { LineJoin = SDD.LineJoin.Round })
                using (var path = Poly(Wing))
                    g.DrawPath(pen, path);
            }
            if (detail >= 1)
            {
                using (var eye = new SD.SolidBrush(cut))
                using (var path = Poly(Eye))
                {
                    if (detail == 1)
                    {
                        // larger eye where there are few pixels
                        var m = new SDD.Matrix();
                        m.Translate(66, 40); m.Scale(1.5f, 1.5f); m.Translate(-66, -40);
                        path.Transform(m);
                    }
                    g.FillPath(eye, path);
                }
            }
        }

        public static SD.Bitmap Medallion(int s, int state, SD.Color accent)
        {
            var bmp = new SD.Bitmap(s, s);
            using (SD.Graphics g = SD.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SDD.SmoothingMode.AntiAlias;
                g.PixelOffsetMode = SDD.PixelOffsetMode.HighQuality;
                g.Clear(SD.Color.Transparent);

                SD.Color fill = state == Warn ? WarnFill : state == On ? accent : OffFill;
                SD.Color raven = state == Off ? OffRaven : Navy;
                int detail = s >= 32 ? 2 : s >= 20 ? 1 : 0;

                // shield: 78 x 112 around (64, 64), fitted to the bitmap
                float k = s / 118f;
                g.TranslateTransform(s / 2f, s / 2f);
                g.ScaleTransform(k, k);
                g.TranslateTransform(-64, -64);
                using (var b = new SD.SolidBrush(fill))
                using (var path = Poly(Shield))
                    g.FillPath(b, path);
                if (state == Off)
                {
                    using (var pen = new SD.Pen(OffLine, Math.Max(3f, 1.3f / k)) { LineJoin = SDD.LineJoin.Round })
                    using (var path = Poly(Shield))
                        g.DrawPath(pen, path);
                }

                // raven: scaled down and nudged so the tail tip stays inside the shield (same numbers as MainWindow.xaml)
                g.TranslateTransform(69, 61);
                g.ScaleTransform(0.78f, 0.78f);
                g.TranslateTransform(-64, -64);
                DrawRaven(g, raven, fill, detail);
            }
            return bmp;
        }

        // .ico with PNG-compressed entries
        public static byte[] Ico(int[] sizes, SD.Color accent)
        {
            var pngs = new byte[sizes.Length][];
            for (int i = 0; i < sizes.Length; i++)
            {
                using (var bmp = Medallion(sizes[i], On, accent))
                using (var ms = new MemoryStream())
                {
                    bmp.Save(ms, SD.Imaging.ImageFormat.Png);
                    pngs[i] = ms.ToArray();
                }
            }
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write((ushort)0);
                bw.Write((ushort)1);
                bw.Write((ushort)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    bw.Write((byte)(sizes[i] % 256));
                    bw.Write((byte)(sizes[i] % 256));
                    bw.Write((byte)0);
                    bw.Write((byte)0);
                    bw.Write((ushort)1);
                    bw.Write((ushort)32);
                    bw.Write((uint)pngs[i].Length);
                    bw.Write((uint)offset);
                    offset += pngs[i].Length;
                }
                for (int i = 0; i < pngs.Length; i++) bw.Write(pngs[i]);
                bw.Flush();
                return ms.ToArray();
            }
        }
    }
}
