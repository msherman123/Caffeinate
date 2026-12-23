using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Caffeinate
{
    /// <summary>
    /// Draws the coffee cup used in the window, the tray and the .exe icon.
    /// tools\make-icon.ps1 compiles this file with the old C# 5 compiler, so keep the syntax simple.
    /// </summary>
    public static class CupIcon
    {
        // All shapes are laid out on a 24 x 24 grid.
        private static readonly Geometry Body =
            Frozen("M4,10 H16 V15.5 A4.5,4.5 0 0 1 11.5,20 H8.5 A4.5,4.5 0 0 1 4,15.5 Z");
        private static readonly Geometry Handle =
            Frozen("M16,11.7 H17.6 A2.5,2.5 0 0 1 17.6,16.7 H15.8");
        private static readonly Geometry Steam =
            Frozen("M7.6,7.4 C6.5,6 8.7,5 7.6,3.4 M12.4,7.4 C11.3,6 13.5,5 12.4,3.4");

        public static void DrawCup(DrawingContext dc, Rect area, Brush brush, bool steam)
        {
            double scale = Math.Min(area.Width, area.Height) / 24.0;
            // Without steam the cup alone would sit low, so lift it to the middle.
            double lift = steam ? 0 : 3;
            dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, area.X, area.Y - lift * scale));

            Pen pen = new Pen(brush, 1.9);
            pen.StartLineCap = PenLineCap.Round;
            pen.EndLineCap = PenLineCap.Round;

            dc.DrawGeometry(brush, null, Body);
            dc.DrawGeometry(null, pen, Handle);
            if (steam) dc.DrawGeometry(null, pen, Steam);
            dc.Pop();
        }

        /// <summary>A rounded colored tile with the cup on it.</summary>
        public static BitmapSource RenderTile(int pixels, Color tile, Color cup, bool steam)
        {
            DrawingVisual visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                double radius = pixels * 0.22;
                dc.DrawRoundedRectangle(new SolidColorBrush(tile), null, new Rect(0, 0, pixels, pixels), radius, radius);
                double inset = pixels * 0.06;
                Rect area = new Rect(inset, inset, pixels - 2 * inset, pixels - 2 * inset);
                DrawCup(dc, area, new SolidColorBrush(cup), steam);
            }
            RenderTargetBitmap bitmap = new RenderTargetBitmap(pixels, pixels, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            bitmap.Freeze();
            return bitmap;
        }

        public static byte[] ToPng(BitmapSource bitmap)
        {
            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (MemoryStream stream = new MemoryStream())
            {
                encoder.Save(stream);
                return stream.ToArray();
            }
        }

        private static Geometry Frozen(string path)
        {
            Geometry geometry = Geometry.Parse(path);
            geometry.Freeze();
            return geometry;
        }
    }
}
