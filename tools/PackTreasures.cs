using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using XiaoJiMaoDesktopPet;

// Offline sprite packing and static layout proofs. No save file or running pet needed.
internal static class PackTreasures
{
    const string Root="art/treasures/";
    const int Size=48, Columns=4;
    static readonly string[] Files={
        "leaf","pebble","button","yarn","clover","shell","bell","star",
        "feather","moon-candy","letter"
    };

    static Bitmap Extract(Bitmap source,int id)
    {
        int cell=source.Width/Columns;
        int x0=id%Columns*cell, y0=id/Columns*cell;
        int l=x0+cell,r=x0,t=y0+cell,b=y0;
        for(int y=y0;y<y0+cell;y++)
            for(int x=x0;x<x0+cell;x++)
                if(source.GetPixel(x,y).A>=160)
                {
                    l=Math.Min(x,l); r=Math.Max(x,r);
                    t=Math.Min(y,t); b=Math.Max(y,b);
                }
        int w=r-l+1,h=b-t+1;
        if(w<140 || h<140 || l==x0 || t==y0 || r==x0+cell-1 || b==y0+cell-1)
            throw new InvalidDataException("Check cell "+id);
        double scale=40.0/Math.Max(w,h);
        int width=(int)Math.Round(w*scale), height=(int)Math.Round(h*scale);
        var icon=new Bitmap(Size,Size);
        for(int y=0;y<height;y++)
            for(int x=0;x<width;x++)
            {
                Color pixel=source.GetPixel(l+(2*x+1)*w/(2*width),t+(2*y+1)*h/(2*height));
                if(pixel.A>=128)
                    icon.SetPixel((Size-width)/2+x,(Size-height)/2+y,Color.FromArgb(255,pixel));
            }
        Console.WriteLine("{0,2} {1} {2}x{3} -> {4}x{5}",id,Files[id],w,h,width,height);
        return icon;
    }

    static void Place(Graphics g,Bitmap image,int cx,int cy,int size)
    {
        g.InterpolationMode=InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.DrawImage(image,new Rectangle(cx-size/2,cy-size/2,size,size),
            0,0,image.Width,image.Height,GraphicsUnit.Pixel);
    }

    // Glints are only part of the placement proof. The actual icons have clean edges.
    static void Glint(Graphics g,int x,int y,int radius)
    {
        using(var gold=new SolidBrush(Color.FromArgb(255,206,83)))
        {
            g.FillRectangle(gold,x-1,y-radius,2,2*radius);
            g.FillRectangle(gold,x-radius+1,y-1,2*radius-2,2);
            g.FillRectangle(Brushes.LemonChiffon,x-2,y-2,4,4);
        }
    }

    static void Overhead(Graphics g,Bitmap pet,Bitmap icon,int cx,int top)
    {
        Place(g,pet,cx,top+119,121);
        Place(g,icon,cx,top+32,Size);
        Glint(g,cx-32,top+27,6);
        Glint(g,cx+30,top+42,5);
        Glint(g,cx+22,top+10,4);
    }

    static void Main()
    {
        Directory.CreateDirectory(Root+"icons");
        using(var source=new Bitmap(Root+"source.png"))
        using(var idle=new Bitmap("art/animation/idle-sheet.png"))
        using(var pet=idle.Clone(new Rectangle(0,0,144,144),PixelFormat.Format32bppArgb))
        using(var sheet=new Bitmap(Columns*Size,3*Size))
        using(var proof=new Bitmap(864,648))
        using(var overhead=new Bitmap(912,408))
        using(var g=Graphics.FromImage(proof))
        using(var stage=Graphics.FromImage(overhead))
        using(var atlas=Graphics.FromImage(sheet))
        using(var font=new Font("Microsoft YaHei UI",18,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var ink=new SolidBrush(Color.FromArgb(73,48,35)))
        using(var center=new StringFormat {Alignment=StringAlignment.Center})
        {
            if(source.Width*3!=source.Height*4 || Files.Length!=Expedition.Names.Length)
                throw new InvalidDataException("Atlas does not match collection");
            g.Clear(Color.FromArgb(255,249,235));
            stage.Clear(Color.FromArgb(43,58,82));
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            for(int i=0;i<Files.Length;i++)
            using(var icon=Extract(source,i))
            {
                int col=i%Columns,row=i/Columns;
                icon.Save(Root+"icons/"+i.ToString("D2")+"-"+Files[i]+".png",ImageFormat.Png);
                atlas.DrawImageUnscaled(icon,Size*col,Size*row);
                int x=108+216*col,y=216*row;
                Place(g,icon,x,y+92,144);
                g.DrawString(Expedition.Names[i],font,ink,x,y+166,center);
                Overhead(stage,pet,icon,i<6?76+152*i:152+152*(i-6),i<6?12:218);
                if(i==7) Overhead(g,pet,icon,756,452);
            }
            sheet.Save(Root+"treasures.png",ImageFormat.Png);
            proof.Save(Root+"catalog.png",ImageFormat.Png);
            overhead.Save(Root+"overhead.png",ImageFormat.Png);
        }
    }
}
