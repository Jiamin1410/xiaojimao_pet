using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet
{
    // Shared by the food basket, meal animation and desktop call button.
    internal static class FoodBook
    {
        internal static BitmapSource FoodIcon(BitmapSource atlas,int id)
        {
            if(id>=FoodCatalog.FirstTravelSnack) return new TravelSprite().Snack(id);
            if(id>=12)return new Kitchen.Sprite().Draw(id+9);
            var cut=new CroppedBitmap(atlas,new Int32Rect(id%4*48,id/4*48,48,48));
            cut.Freeze();return cut;
        }
        internal static BitmapSource Mask(BitmapSource image)
        {
            int w=image.PixelWidth,h=image.PixelHeight;
            var pixels=new byte[w*h*4];
            new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0).CopyPixels(pixels,w*4,0);
            for(int j=0;j<pixels.Length;j+=4){
                pixels[j]=106;pixels[j+1]=125;pixels[j+2]=140;
            }
            var mask=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,w*4);
            mask.Freeze();return mask;
        }

        static Brush Paint(string hex)
        {
            var brush=(Brush)new BrushConverter().ConvertFromString(hex);
            brush.Freeze();
            return brush;
        }

        internal static Image Picture(BitmapSource source,int size)
        {
            var image=new Image {Source=source,Width=size,Height=size,Stretch=Stretch.Uniform};
            RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.NearestNeighbor);
            return image;
        }

        static ControlTemplate Template(double radius)
        {
            var border=new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));
            border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty,new TemplateBindingExtension(Control.BorderThicknessProperty));
            border.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));
            var template=new ControlTemplate(typeof(Button)) {VisualTree=border};
            foreach(var property in new[]{UIElement.IsMouseOverProperty,UIElement.IsKeyboardFocusedProperty})
            {
                var hover=new Trigger {Property=property,Value=true};
                hover.Setters.Add(new Setter(Control.BorderBrushProperty,Paint("#90AB75")));
                template.Triggers.Add(hover);
            }
            var pressed=new Trigger {Property=ButtonBase.IsPressedProperty,Value=true};
            pressed.Setters.Add(new Setter(UIElement.OpacityProperty,0.76));
            template.Triggers.Add(pressed);
            return template;
        }
        static readonly ControlTemplate Rounded=Template(12), Small=Template(9);
        internal static Button ActionButton(string label,UIElement content,Action click,string fill,
            string edge="Transparent",bool small=false)
        {
            var button=new Button {Content=content,Background=Paint(fill),BorderBrush=Paint(edge),
                BorderThickness=new Thickness(1),Template=small?Small:Rounded,Cursor=System.Windows.Input.Cursors.Hand};
            AutomationProperties.SetName(button,label);
            button.Click+=delegate{click();};
            return button;
        }
    }
}
