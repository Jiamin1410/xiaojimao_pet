using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;

// Offline pose proofs for the 144px atlas. No dependencies on the running pet.
internal static partial class PersonalityKeys
{
    const int N=144;
    const string Root="art/personality/";
    static readonly Color Ink=Color.Black, Clear=Color.FromArgb(0,0,0,0);
    static Bitmap idle;
    static Color paw,shade,shine;
    static Bitmap Frame(string sheet,int frame)
    {
        using(var image=new Bitmap("art/animation/"+sheet+"-sheet.png"))
            return image.Clone(new Rectangle(N*frame,0,N,N),PixelFormat.Format32bppArgb);
    }

    static void Block(Bitmap b,int x,int y,int w,int h,Color color)
    {
        for(int j=y;j<y+h;j++)
            for(int i=x;i<x+w;i++) b.SetPixel(i,j,color);
    }

    static void Copy(Bitmap b,Bitmap src,int x,int y,int w,int h,int dx=0,int dy=0)
    {
        for(int j=y;j<y+h;j++)
            for(int i=x;i<x+w;i++) b.SetPixel(i+dx,j+dy,src.GetPixel(i,j));
    }

    // Work in whole sprite pixels. Use the neighbouring coat colour at the
    // same height to clear only the features that move in this pose.
    static void Coat(Bitmap b,int x,int y,int w,int h)
    {
        for(int j=y;j<y+h;j++)
        {
            Color a=idle.GetPixel(40,j), z=idle.GetPixel(88,j);
            for(int i=0;i<w;i++)
                b.SetPixel(x+i,j,Color.FromArgb(a.R+(z.R-a.R)*i/w,
                    a.G+(z.G-a.G)*i/w,a.B+(z.B-a.B)*i/w));
        }
    }

    static Bitmap LookUp()
    {
        Bitmap b=(Bitmap)idle.Clone();
        // Lift the head and collar, keeping the chest and soles planted.
        Copy(b,idle,0,3,N,79,0,-3);
        for(int y=79;y<82;y++)
        {
            Copy(b,idle,0,81,N,1,0,y-81);
            Block(b,35,y,71,1,idle.GetPixel(77,84));
        }
        Block(b,36,82,73,2,idle.GetPixel(77,84));
        Coat(b,43,43,44,23);
        Copy(b,idle,44,47,43,21,0,-10);
        // The nose rises a little higher than the eyes.
        Copy(b,idle,54,47,18,9,0,-12);
        Block(b,61,42,4,4,Ink);
        return b;
    }

    static void Paw(Bitmap b,int x,int y,int pitch,params string[] rows)
    {
        for(int j=0;j<rows.Length;j++)
            for(int i=0;i<rows[j].Length;i++)
            {
                char code=rows[j][i];
                if(code=='.') continue;
                Color c=code=='#'?Ink:code=='l'?shine:code=='s'?shade:paw;
                Block(b,x+i*pitch,y+j*pitch,pitch,pitch,c);
            }
    }

    static Bitmap Wave()
    {
        Bitmap b=(Bitmap)idle.Clone();
        // Raise the paw on the near side, clear of the long ear.
        for(int y=82;y<106;y++) Copy(b,idle,0,107,34,1,0,y-107);
        Paw(b,4,55,4,
            "..###....",
            ".#lll#...",
            "#lfff#...",
            "#lfff#...",
            "#fffff#..",
            ".#ffffff.",
            ".#ffffff.",
            "..#fffff.",
            "...#sssf.",
            "....###..");
        return b;
    }

    static Bitmap Jump()
    {
        var b=(Bitmap)idle.Clone();
        // Retract the idle arms, then build two round paws with open shoulders.
        for(int y=82;y<106;y++)
        {
            Copy(b,idle,0,107,34,1,0,y-107);
            Copy(b,idle,100,107,44,1,0,y-107);
        }
        Paw(b,2,63,4,
            "..###....",
            ".#lll#...",
            "#lffff#..",
            "#ffffff#.",
            ".#ffffff.",
            "..#ssfff.",
            "...#ssff.",
            "....###..");
        Paw(b,106,63,4,
            "....###..",
            "...#lll#.",
            "..#ffffl#",
            ".#ffffff#",
            ".ffffff#.",
            ".fffss#..",
            ".ffss#...",
            "..###....");
        foreach(int x in new[]{48,82})
        {
            Block(b,x-6,47,12,8,idle.GetPixel(x,37));
            Block(b,x-3,47,6,4,Ink);
            Block(b,x-6,51,4,4,Ink);
            Block(b,x+2,51,4,4,Ink);
        }
        Bitmap raised=new Bitmap(N,N,PixelFormat.Format32bppArgb);
        Copy(raised,b,0,9,N,N-9,0,-9);
        b.Dispose();
        return raised;
    }

    static Bitmap Pout()
    {
        Bitmap b=(Bitmap)idle.Clone();
        // One short step at each outer eye corner gives a mild scowl.
        Block(b,43,46,4,4,Ink);
        Block(b,84,46,4,4,Ink);
        Coat(b,43,57,40,12);
        Block(b,61,56,4,5,Ink);
        Block(b,56,61,14,4,Ink);
        Color tint=Color.FromArgb(232,166,124);
        Block(b,32,58,10,4,tint);
        Block(b,85,58,10,4,tint);
        // One extra step on the outer contour of the puffed cheek.
        for(int y=54;y<72;y++)
        {
            int x=y<63?14:18;
            Block(b,x,y,16,1,idle.GetPixel(34,y));
            Block(b,x,y,4,1,Ink);
        }

        Block(b,22,72,6,4,Ink);
        return b;
    }

    static Bitmap Yawn()
    {
        Bitmap b=(Bitmap)idle.Clone();
        Coat(b,40,41,49,29);
        Copy(b,idle,54,47,18,10,0,-6);
        Block(b,43,47,9,4,Ink); Block(b,77,47,9,4,Ink);
        Block(b,61,49,4,4,Ink);
        Block(b,57,51,12,4,Ink);
        Block(b,53,55,20,13,Ink);
        Block(b,57,68,12,4,Ink);
        Block(b,57,55,12,13,Color.FromArgb(80,49,26));
        Block(b,59,64,8,3,Color.FromArgb(132,78,44));
        return b;
    }

    static Bitmap Peek()
    {
        Bitmap b=Frame("sleep",4);
        using(var open=Frame("fall",0)) Copy(b,open,43,46,10,9);
        return b;
    }

    static readonly string[] Ids={"A02","A03","B02","B03","C01","C02"};
    static readonly string[] Names={"抬头期待","生气鼓脸","挥手招呼","开心蹦跳","打哈欠","偷睁一只眼"};
    static void Place(Graphics g,Bitmap b,int cx,int floor,int scale)
    {
        g.InterpolationMode=InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.DrawImage(b,new Rectangle(cx-N*scale/2,floor-130*scale,N*scale,N*scale),0,0,N,N,GraphicsUnit.Pixel);
    }

    static void Proof(Bitmap[] poses)
    {
        using(Bitmap board=new Bitmap(3*324,2*354))
        using(Graphics g=Graphics.FromImage(board))
        using(Font font=new Font("Microsoft YaHei UI",20,FontStyle.Bold,GraphicsUnit.Pixel))
        using(Font code=new Font("Consolas",17,FontStyle.Bold,GraphicsUnit.Pixel))
        using(Brush ink=new SolidBrush(Color.FromArgb(71,49,32)))
        using(Brush accent=new SolidBrush(Color.FromArgb(75,108,77)))
        using(Pen guide=new Pen(Color.FromArgb(224,209,177),2))
        {
            g.Clear(Color.FromArgb(255,249,235));
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            for(int i=0;i<poses.Length;i++)
            {
                int x=i%3*324+162,y=i/3*354;
                int floor=y+277;
                g.DrawLine(guide,x-123,floor+1,x+123,floor+1);
                Place(g,poses[i],x,floor,2);
                g.DrawString(Ids[i],code,accent,x-75,y+301);
                g.DrawString(Names[i],font,ink,x-29,y+296);
            }
            board.Save(Root+"overview.png",ImageFormat.Png);
        }
        using(var asleep=Frame("sleep",4))
        using(var pairs=new Bitmap(2*340,3*196))
        using(var g=Graphics.FromImage(pairs))
        using(var font=new Font("Microsoft YaHei UI",14,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var ink=new SolidBrush(Color.FromArgb(73,49,31)))
        {
            g.Clear(Color.FromArgb(255,249,235));
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            for(int i=0;i<poses.Length;i++)
            {
                int x=i%2*340,y=i/2*196;
                Place(g,Ids[i]=="C02"?asleep:idle,x+86,y+146,1);
                Place(g,poses[i],x+244,y+146,1);
                g.DrawString(Ids[i]+"    "+Names[i],font,ink,x+111,y+154);
            }
            pairs.Save(Root+"pairs.png",ImageFormat.Png);
        }
    }
    static void Validate(Bitmap key,string id)
    {
        int lift=id=="B03"?9:0;
        using(var original=id=="C02"?Frame("sleep",4):Frame("idle",0))
        for(int y=0;y<N;y++)
            for(int x=0;x<N;x++)
            {
                Color c=key.GetPixel(x,y);
                if(c.A>127 && (x==0 || y==0 || x==N-1 || y==N-1))
                    throw new Exception(id+" touches a cell boundary");
                if(x>=34 && x<112 && y>=47 && y<107 && c.A==0)
                    throw new Exception(id+" has a gap in the face or torso");
                bool eye=x>=43 && x<53 && y>=46 && y<55;
                if(id=="B02" && x>=32 && x<36 && y>=75 && y<91 &&
                    c.ToArgb()!=paw.ToArgb())
                    throw new Exception("B02 has a seam at the raised shoulder");
                if((y+lift>=116 || (id=="C02" && !eye)) && y+lift<N &&
                    c.ToArgb()!=original.GetPixel(x,y+lift).ToArgb())
                    throw new Exception(id+" changed a protected region");
            }
    }

    static void SampleCoat()
    {
        paw=idle.GetPixel(112,87);
        shade=idle.GetPixel(117,99);
        shine=idle.GetPixel(114,45);
    }

    static void Main()
    {
        Directory.CreateDirectory(Root+"keys");
        using(idle=Frame("idle",0))
        {
            SampleCoat();
            var poses=new[]{LookUp(),Pout(),Wave(),Jump(),Yawn(),Peek()};
            for(int i=0;i<poses.Length;i++) Validate(poses[i],Ids[i]);
            Proof(poses);
            for(int i=0;i<poses.Length;i++)
            {
                poses[i].Save(Root+"keys/"+Ids[i]+".png",ImageFormat.Png);
                poses[i].Dispose();
            }
        }
    }
}
