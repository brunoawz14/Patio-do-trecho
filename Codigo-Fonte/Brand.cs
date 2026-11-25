using System.Drawing;
using System.Drawing.Drawing2D;

namespace RotaSave
{
    internal static class Brand
    {
        internal const string Name = "Pátio do Trecho";
        internal const string Executable = "Patio-do-Trecho";
        internal const string Version = "0.6.2";
        internal const string AssemblyVersion = "0.6.2.0";
        internal const string PixKey = "a97467fa-38e5-49e7-b5c3-eaa345a7ce62";

        internal static void DrawMark(Graphics graphics, float x, float y, float size)
        {
            GraphicsState state = graphics.Save();
            try
            {
                graphics.TranslateTransform(x, y);
                graphics.ScaleTransform(size / 64, size / 64);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var plate = new GraphicsPath())
                using (var amber = new SolidBrush(Color.FromArgb(247, 195, 97)))
                using (var asphalt = new SolidBrush(Color.FromArgb(25, 27, 31)))
                {
                    plate.AddArc(1, 1, 28, 28, 180, 90);
                    plate.AddArc(35, 1, 28, 28, 270, 90);
                    plate.AddArc(35, 35, 28, 28, 0, 90);
                    plate.AddArc(1, 35, 28, 28, 90, 90);
                    plate.CloseFigure();
                    graphics.FillPath(amber, plate);
                    graphics.FillRectangle(asphalt, 7, 17, 32, 22);
                    graphics.FillPolygon(asphalt, new[] { new Point(44, 23), new Point(51, 23), new Point(57, 31),
                        new Point(57, 44), new Point(43, 44), new Point(43, 25) });
                    graphics.FillPolygon(amber, new[] { new Point(46, 26), new Point(50, 26), new Point(54, 32), new Point(46, 32) });
                    graphics.FillRectangle(asphalt, 9, 41, 46, 3);
                    foreach (int wheel in new[] { 12, 23, 46 })
                    {
                        graphics.FillEllipse(asphalt, wheel, 42, 9, 9);
                        graphics.FillEllipse(amber, wheel + 3, 45, 3, 3);
                    }
                }
            }
            finally { graphics.Restore(state); }
        }
    }
}
