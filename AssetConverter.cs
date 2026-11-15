using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

// Converts the archived character animations into uniformly sized pixel frames.
// The coordinates below refer to the dog's body and paws, not hearts or other effects.
internal static class AssetConverter
{
    private sealed class Clip
    {
        public string Name;
        public float Scale, CenterX, FloorY;
        public Clip(string name, float scale, float centerX, float floorY)
        { Name = name; Scale = scale; CenterX = centerX; FloorY = floorY; }
    }

    private static readonly Clip[] Clips = {
        new Clip("roll",  1.27f, 115, 178),
        new Clip("feed",  1.10f, 119, 191),
        new Clip("happy", 1.42f, 110, 173),
        new Clip("run",   1.25f, 165, 204),
        new Clip("greet", 1.18f, 121, 185),
        new Clip("angry", 0.78f, 160, 284),
        new Clip("cry",   1.18f, 100, 161)
    };

    private static void Main()
    {
        string root = AppDomain.CurrentDomain.BaseDirectory;
        string output = Path.Combine(root, "sprites");
        Directory.CreateDirectory(output);
        using (Bitmap preview = new Bitmap(7 * 208, 3 * 222, PixelFormat.Format32bppArgb))
        using (Graphics pg = Graphics.FromImage(preview))
        {
            pg.Clear(Color.FromArgb(255, 245, 237, 218));
            for (int c = 0; c < Clips.Length; c++)
                ConvertClip(root, output, Clips[c], preview, pg, c);
            preview.Save(Path.Combine(root, "pixel-preview.png"), ImageFormat.Png);
        }
    }

    private static void ConvertClip(string root, string output, Clip clip, Bitmap preview, Graphics pg, int column)
    {
        string input = Path.Combine(root, "reference-assets", clip.Name + ".gif");
        string folder = Path.Combine(output, clip.Name);
        Directory.CreateDirectory(folder);
        using (Image gif = Image.FromFile(input))
        {
            FrameDimension dimension = new FrameDimension(gif.FrameDimensionsList[0]);
            int count = gif.GetFrameCount(dimension);
            Console.WriteLine(clip.Name + ": " + count + " frames");
            for (int i = 0; i < count; i++)
            {
                gif.SelectActiveFrame(dimension, i);
                using (Bitmap normalized = new Bitmap(192, 192, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(normalized))
                {
                    g.Clear(Color.Transparent);
                    g.CompositingMode = CompositingMode.SourceOver;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    float x = 96 - clip.CenterX * clip.Scale;
                    float y = 166 - clip.FloorY * clip.Scale;
                    g.DrawImage(gif, x, y, gif.Width * clip.Scale, gif.Height * clip.Scale);
                    using (Bitmap pixels = new Bitmap(96, 96, PixelFormat.Format32bppArgb))
                    using (Graphics small = Graphics.FromImage(pixels))
                    {
                        small.Clear(Color.Transparent);
                        small.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        small.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        small.DrawImage(normalized, new Rectangle(0, 0, 96, 96));
                        pixels.Save(Path.Combine(folder, i.ToString("D3") + ".png"), ImageFormat.Png);
                        int row = i == 0 ? 0 : i == count / 2 ? 1 : i == count - 1 ? 2 : -1;
                        if (row >= 0)
                        {
                            pg.InterpolationMode = InterpolationMode.NearestNeighbor;
                            pg.PixelOffsetMode = PixelOffsetMode.Half;
                            pg.DrawImage(pixels, new Rectangle(column * 208 + 8, row * 222 + 22, 192, 192));
                            using (Font font = new Font("Arial", 11, FontStyle.Bold))
                                pg.DrawString(clip.Name + " / " + i, font, Brushes.SaddleBrown, column * 208 + 8, row * 222 + 3);
                        }
                    }
                }
            }
        }
    }
}
