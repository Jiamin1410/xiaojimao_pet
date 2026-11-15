using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet
{
    internal static class PixelPet
    {
        private static readonly Color Ink = Color.FromArgb(48, 37, 31);
        private static readonly Color Fur = Color.FromArgb(231, 189, 132);
        private static readonly Color Light = Color.FromArgb(247, 216, 168);
        private static readonly Color Ear = Color.FromArgb(202, 149, 98);
        private static readonly Color Shade = Color.FromArgb(196, 147, 101);
        private static readonly Color Coral = Color.FromArgb(234, 112, 113);
        private static readonly Color Tear = Color.FromArgb(103, 185, 227);

        public static BitmapSource Frame(string action, double seconds, double duration, bool night)
        {
            using (Bitmap picture = DrawFrame(action, seconds, duration, night))
            using (MemoryStream stream = new MemoryStream())
            {
                picture.Save(stream, ImageFormat.Png);
                stream.Position = 0;
                BitmapImage frame = new BitmapImage();
                frame.BeginInit();
                frame.CacheOption = BitmapCacheOption.OnLoad;
                frame.StreamSource = stream;
                frame.EndInit();
                frame.Freeze();
                return frame;
            }
        }

        public static Bitmap DrawFrame(string action, double seconds, double duration, bool night)
        {
            Bitmap image = new Bitmap(64, 64, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(image))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                double beat = Math.Sin(seconds * 7.5);
                double progress = duration <= 0 ? 0 : Math.Max(0, Math.Min(1, seconds / duration));
                bool rolling = action == "roll";
                bool running = action == "run";
                bool dancing = action == "dance";
                bool crying = action == "cry";
                bool angry = action == "angry";
                bool feeding = action == "feed";
                bool sleeping = action == "sleep";
                bool greeting = action == "greet";
                bool happy = action == "happy";

                float leftArm = 7f, rightArm = -7f;
                float leftLeg = 0f, rightLeg = 0f;
                float headTilt = 0f;
                float bodyTilt = 0f;
                float earSwing = (float)(Math.Sin(seconds * 3.5) * 1.0);
                if (greeting) { rightArm = -60f + (float)(beat * 13); headTilt = -4f; }
                if (happy) { leftArm = 45f; rightArm = -45f; headTilt = (float)(beat * 2); }
                if (dancing)
                {
                    leftArm = 65f + (float)(beat * 12);
                    rightArm = -65f + (float)(beat * 12);
                    leftLeg = (float)(beat * 3);
                    rightLeg = -leftLeg;
                    headTilt = (float)(beat * 3);
                    bodyTilt = (float)(beat * 3);
                }
                if (running)
                {
                    leftArm = 25f + (float)(beat * 35);
                    rightArm = -25f + (float)(beat * 35);
                    leftLeg = (float)(beat * 5);
                    rightLeg = -leftLeg;
                    bodyTilt = -8f;
                    earSwing = (float)(beat * 2);
                }
                if (rolling)
                {
                    bodyTilt = (float)(360 * Ease(progress));
                    leftArm = 40f; rightArm = -40f;
                    leftLeg = (float)(beat * 2); rightLeg = -leftLeg;
                }
                if (crying) { leftArm = -26f; rightArm = 26f; headTilt = -6f; earSwing = -2f; }
                if (angry) { leftArm = 24f; rightArm = -24f; headTilt = 3f; }
                if (feeding) { rightArm = 32f + (float)(beat * 12); headTilt = (float)(beat * 2); }
                if (sleeping) { bodyTilt = 7f; headTilt = 8f; earSwing = -1f; }

                GraphicsState whole = g.Save();
                g.TranslateTransform(32f, 34f);
                g.RotateTransform(bodyTilt);
                g.TranslateTransform(-32f, -34f);

                DrawTail(g, running ? (float)(beat * 3) : (float)(Math.Sin(seconds * 5) * 2));
                DrawLeg(g, 22f + leftLeg, sleeping ? 51f : 48f);
                DrawLeg(g, 38f + rightLeg, sleeping ? 51f : 48f);
                Blob(g, Fur, 19, 31, 30, sleeping ? 23 : 25);
                Blob(g, Light, 23, 38, 22, 14, false);

                DrawEar(g, 12f, 20f + earSwing, -10f + earSwing * 2);
                DrawEar(g, 54f, 20f - earSwing, 11f - earSwing * 2);
                GraphicsState head = g.Save();
                g.TranslateTransform(33f, 28f);
                g.RotateTransform(headTilt);
                g.TranslateTransform(-33f, -28f);
                Blob(g, Fur, 14, 10, 38, 34);
                Blob(g, Light, 18, 13, 29, 14, false);
                DrawFace(g, action, seconds);
                g.Restore(head);

                DrawArm(g, 19, 37, leftArm);
                DrawArm(g, 47, 37, rightArm);
                using (Pen collar = new Pen(Coral, 3f))
                {
                    collar.StartCap = LineCap.Square; collar.EndCap = LineCap.Square;
                    g.DrawArc(collar, 20, 32, 27, 17, 11, 158);
                }
                g.Restore(whole);

                if (feeding) DrawBowl(g, seconds);
                if (crying) DrawTears(g, seconds);
                if (angry) DrawAnger(g);
                if (happy) DrawHeart(g, 50, 11);
                if (dancing) DrawNote(g, 52, 10, beat);
                if (sleeping) DrawSleep(g, seconds);
                if (night && action == "idle") DrawStar(g, 54, 8);
            }
            return image;
        }

        private static double Ease(double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return t * t * (3 - 2 * t);
        }

        private static void Blob(Graphics g, Color color, int x, int y, int width, int height, bool outline = true)
        {
            using (SolidBrush brush = new SolidBrush(color)) g.FillEllipse(brush, x, y, width, height);
            if (outline) using (Pen pen = new Pen(Ink, 2f)) g.DrawEllipse(pen, x, y, width, height);
        }

        private static void DrawLeg(Graphics g, float x, float y)
        {
            Blob(g, Fur, (int)x, (int)y, 10, 12);
            using (SolidBrush shine = new SolidBrush(Light)) g.FillRectangle(shine, x + 3, y + 4, 3, 4);
        }

        private static void DrawArm(Graphics g, float shoulderX, float shoulderY, float angle)
        {
            GraphicsState state = g.Save();
            g.TranslateTransform(shoulderX, shoulderY);
            g.RotateTransform(angle);
            Blob(g, Fur, -4, -2, 9, 18);
            using (SolidBrush shine = new SolidBrush(Light)) g.FillRectangle(shine, -1, 8, 3, 4);
            g.Restore(state);
        }

        private static void DrawEar(Graphics g, float x, float y, float angle)
        {
            GraphicsState state = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(angle);
            Blob(g, Ear, -5, -3, 12, 24);
            using (SolidBrush shine = new SolidBrush(Fur)) g.FillRectangle(shine, -1, 3, 3, 9);
            g.Restore(state);
        }

        private static void DrawTail(Graphics g, float swing)
        {
            using (Pen outline = new Pen(Ink, 4f))
            using (Pen inside = new Pen(Fur, 2f))
            {
                PointF[] points = { new PointF(47, 45), new PointF(55 + swing, 42), new PointF(57 + swing, 37) };
                g.DrawLines(outline, points); g.DrawLines(inside, points);
            }
        }

        private static void DrawFace(Graphics g, string action, double seconds)
        {
            bool closed = action == "sleep" || (action == "idle" && seconds % 5.3 < 0.15);
            using (SolidBrush ink = new SolidBrush(Ink))
            {
                if (closed)
                {
                    g.FillRectangle(ink, 23, 28, 5, 2);
                    g.FillRectangle(ink, 38, 28, 5, 2);
                }
                else
                {
                    g.FillRectangle(ink, 24, 26, 3, 4);
                    g.FillRectangle(ink, 39, 26, 3, 4);
                }
                g.FillRectangle(ink, 31, 31, 5, 3);
            }
            using (SolidBrush cheek = new SolidBrush(Color.FromArgb(245, 157, 142)))
            {
                g.FillRectangle(cheek, 18, 32, 4, 2);
                g.FillRectangle(cheek, 44, 32, 4, 2);
            }
            if (action == "cry" || action == "angry")
            {
                using (Pen mouth = new Pen(Ink, 2f)) g.DrawArc(mouth, 28, 35, 11, 7, 205, 130);
            }
            else if (action == "sleep")
            {
                using (SolidBrush ink = new SolidBrush(Ink)) g.FillRectangle(ink, 32, 36, 3, 2);
            }
            else
            {
                using (Pen mouth = new Pen(Ink, 2f)) g.DrawArc(mouth, 27, 30, 13, 10, 20, 140);
                if (action == "happy" || action == "greet" || action == "dance")
                    using (SolidBrush tongue = new SolidBrush(Coral)) g.FillRectangle(tongue, 32, 38, 4, 4);
            }
            if (action == "angry") using (SolidBrush ink = new SolidBrush(Ink))
            {
                g.FillRectangle(ink, 23, 23, 6, 2);
                g.FillRectangle(ink, 37, 23, 6, 2);
            }
        }

        private static void DrawTears(Graphics g, double seconds)
        {
            int fall = (int)(seconds * 11) % 8;
            using (SolidBrush water = new SolidBrush(Tear))
            {
                g.FillRectangle(water, 23, 31 + fall, 3, 6);
                g.FillRectangle(water, 40, 31 + (fall + 4) % 8, 3, 6);
                g.FillRectangle(water, 22, 39 + fall, 4, 2);
            }
        }

        private static void DrawBowl(Graphics g, double seconds)
        {
            using (SolidBrush bowl = new SolidBrush(Color.FromArgb(226, 125, 91)))
            using (SolidBrush food = new SolidBrush(Color.FromArgb(146, 92, 56)))
            using (Pen outline = new Pen(Ink, 2f))
            {
                g.FillEllipse(food, 22, 53, 21, 6);
                g.FillPie(bowl, 20, 51, 25, 10, 0, 180);
                g.DrawArc(outline, 20, 51, 25, 10, 0, 180);
                if (Math.Sin(seconds * 9) > 0) g.FillRectangle(food, 31, 46, 3, 3);
            }
        }

        private static void DrawHeart(Graphics g, int x, int y)
        {
            using (SolidBrush pink = new SolidBrush(Coral))
            {
                g.FillRectangle(pink, x + 2, y, 3, 3);
                g.FillRectangle(pink, x + 7, y, 3, 3);
                g.FillRectangle(pink, x + 1, y + 3, 10, 4);
                g.FillRectangle(pink, x + 3, y + 7, 6, 3);
                g.FillRectangle(pink, x + 5, y + 10, 2, 2);
            }
        }

        private static void DrawNote(Graphics g, int x, int y, double beat)
        {
            using (SolidBrush ink = new SolidBrush(Color.FromArgb(126, 100, 172)))
            {
                int bob = beat > 0 ? 0 : 2;
                g.FillRectangle(ink, x + 4, y + bob, 2, 10);
                g.FillRectangle(ink, x, y + 8 + bob, 5, 3);
                g.FillRectangle(ink, x + 4, y + bob, 5, 2);
            }
        }

        private static void DrawAnger(Graphics g)
        {
            using (SolidBrush red = new SolidBrush(Coral))
            {
                g.FillRectangle(red, 53, 13, 7, 2);
                g.FillRectangle(red, 57, 9, 2, 9);
            }
        }

        private static void DrawSleep(Graphics g, double seconds)
        {
            using (SolidBrush ink = new SolidBrush(Color.FromArgb(112, 118, 161)))
            {
                int bob = (int)(seconds * 2) % 4;
                g.FillRectangle(ink, 51, 14 - bob, 7, 2);
                g.FillRectangle(ink, 55, 16 - bob, 3, 2);
                g.FillRectangle(ink, 51, 18 - bob, 7, 2);
            }
        }

        private static void DrawStar(Graphics g, int x, int y)
        {
            using (SolidBrush star = new SolidBrush(Color.FromArgb(237, 199, 99)))
            {
                g.FillRectangle(star, x + 2, y, 2, 7);
                g.FillRectangle(star, x, y + 2, 6, 2);
            }
        }
    }
}
