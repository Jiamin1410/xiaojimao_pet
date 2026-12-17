using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

// Run from the repository root. Only writes static assets in art/food.
internal static class PackFood
{
    const string Root="art/food/";
    const int Cell=48, Extent=40, Columns=4, Rows=3;
    static readonly string[] Keys={
        "corn","bread","carrot","apple",
        "milk","strawberry","bone-biscuit","drumstick",
        "strawberry-cake","honey","mystery-mushroom","star-pudding"
    };
    static readonly string[] Names={
        "玉米","小面包","胡萝卜","苹果",
        "牛奶","草莓","骨头饼干","大鸡腿",
        "草莓蛋糕","蜂蜜罐","神秘蘑菇","星星布丁"
    };

    // Same 40px bounding box and nearest-neighbour sampling as the treasure set.
    static Bitmap Extract(Bitmap src,int index)
    {
        int side=src.Width/Columns;
        int x0=index%Columns*side, y0=index/Columns*side;
        int left=side,right=-1,top=side,bottom=-1;
        for(int y=0;y<side;y++)
        for(int x=0;x<side;x++)
        {
            if(src.GetPixel(x0+x,y0+y).A<160) continue;
            left=Math.Min(left,x);right=Math.Max(right,x);
            top=Math.Min(top,y);bottom=Math.Max(bottom,y);
        }
        int w=right-left+1,h=bottom-top+1;
        if(w<side/3 || h<side/3 || left==0 || top==0 || right==side-1 || bottom==side-1)
            throw new InvalidDataException("Check source bounds for "+Keys[index]);
        double scale=(double)Extent/Math.Max(w,h);
        int width=(int)Math.Round(w*scale),height=(int)Math.Round(h*scale);
        var icon=new Bitmap(Cell,Cell,PixelFormat.Format32bppArgb);
        int count=0;
        for(int y=0;y<height;y++)
        for(int x=0;x<width;x++)
        {
            Color pixel=src.GetPixel(x0+left+(2*x+1)*w/(2*width),y0+top+(2*y+1)*h/(2*height));
            if(pixel.A<128) continue;
            icon.SetPixel((Cell-width)/2+x,(Cell-height)/2+y,Color.FromArgb(255,pixel));
            count++;
        }
        if(count<250) throw new InvalidDataException("Check alpha for "+Keys[index]);
        Console.WriteLine("{0:D2} {1}: {2}x{3}, {4} opaque",index,Keys[index],width,height,count);
        return icon;
    }

    static void Main()
    {
        Directory.CreateDirectory(Root+"icons");
        using(var source=new Bitmap(Root+"source.png"))
        using(var sheet=new Bitmap(Columns*Cell,Rows*Cell))
        using(var atlas=Graphics.FromImage(sheet))
        using(var catalog=new Bitmap(Columns*216,Rows*216))
        using(var g=Graphics.FromImage(catalog))
        using(var font=new Font("Microsoft YaHei UI",18,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var ink=new SolidBrush(Color.FromArgb(73,48,35)))
        using(var center=new StringFormat{Alignment=StringAlignment.Center})
        {
            if(source.Width%Columns!=0 || source.Width*Rows!=source.Height*Columns ||
               Keys.Length!=Columns*Rows || Names.Length!=Keys.Length)
                throw new InvalidDataException("Expected a 4 by 3 sheet of square cells.");
            g.Clear(Color.FromArgb(255,249,235));
            g.InterpolationMode=InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            for(int i=0;i<Keys.Length;i++)
            using(var icon=Extract(source,i))
            {
                int col=i%Columns,row=i/Columns;
                icon.Save(Root+"icons/"+i.ToString("D2")+"-"+Keys[i]+".png",ImageFormat.Png);
                atlas.DrawImageUnscaled(icon,col*Cell,row*Cell);
                int cx=col*216+108,y=row*216;
                g.DrawImage(icon,new Rectangle(cx-72,y+20,144,144),0,0,Cell,Cell,GraphicsUnit.Pixel);
                g.DrawString(Names[i],font,ink,cx,y+166,center);
            }
            sheet.Save(Root+"food.png",ImageFormat.Png);
            catalog.Save(Root+"catalog.png",ImageFormat.Png);
        }
    }
}
