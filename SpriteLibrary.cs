using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet
{
    internal sealed class SpriteLibrary
    {
        private readonly Dictionary<string, BitmapSource[]> clips = new Dictionary<string, BitmapSource[]>();

        public SpriteLibrary(string baseDirectory)
        {
            string root = Path.Combine(baseDirectory, "sprites");
            foreach (string name in new string[] { "roll", "feed", "happy", "run", "greet", "angry", "cry" })
            {
                string folder = Path.Combine(root, name);
                if (!Directory.Exists(folder)) throw new FileNotFoundException("缺少像素动作素材：" + folder);
                string[] files = Directory.GetFiles(folder, "*.png");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                if (files.Length == 0) throw new FileNotFoundException("像素动作素材为空：" + folder);
                BitmapSource[] frames = new BitmapSource[files.Length];
                for (int i = 0; i < files.Length; i++)
                {
                    BitmapImage image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.UriSource = new Uri(files[i], UriKind.Absolute);
                    image.EndInit();
                    image.Freeze();
                    frames[i] = image;
                }
                clips[name] = frames;
            }
        }

        public BitmapSource Frame(string action, double seconds, double duration)
        {
            BitmapSource[] frames;
            if (action == "idle") return clips["greet"][0];
            if (action == "sleep")
            {
                frames = clips["greet"];
                int resting = Math.Min(9, frames.Length - 1);
                double enter = Math.Min(1, seconds / 0.9);
                double leave = Math.Min(1, Math.Max(0, duration - seconds) / 0.9);
                return frames[(int)Math.Round(resting * Math.Min(enter, leave))];
            }
            frames = clips[action == "dance" ? "happy" : action];
            double progress = Math.Max(0, Math.Min(1, seconds / Math.Max(0.1, duration)));
            if (action == "roll")
            {
                int step = (int)Math.Round(progress * 2 * (frames.Length - 1));
                int index = step < frames.Length ? step : 2 * (frames.Length - 1) - step;
                return frames[index];
            }
            if (action == "cry") return frames[(int)(seconds * 5) % frames.Length];
            return frames[Math.Min(frames.Length - 1, (int)(progress * frames.Length))];
        }
    }
}
