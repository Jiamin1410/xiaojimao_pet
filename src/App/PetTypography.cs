using System;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace XiaoJiMaoDesktopPet
{
    internal static class PetTypography
    {
        internal static readonly FontFamily Pixel=Load();

        static FontFamily Load()
        {
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","expedition","font");
            return File.Exists(Path.Combine(path,"fusion-pixel-12px-proportional-zh_hans.ttf"))
                ? new FontFamily(new Uri(path+Path.DirectorySeparatorChar),"./#Fusion Pixel 12px Prop zh-Hans")
                : new FontFamily("Microsoft YaHei UI");
        }

        internal static void Apply(DependencyObject element)
        {
            System.Windows.Documents.TextElement.SetFontFamily(element,Pixel);
            TextOptions.SetTextFormattingMode(element,TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(element,TextRenderingMode.Grayscale);
        }
    }
}
