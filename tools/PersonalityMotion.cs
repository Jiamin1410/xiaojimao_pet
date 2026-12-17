using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Wpf=System.Windows.Media.Imaging;

// Compile alongside PersonalityKeys.cs. The confirmed keys are inputs, never outputs.
internal static class PersonalityMotion
{
    [STAThread]
    static int Main()
    {
        try { PersonalityKeys.BuildMotion(); return 0; }
        catch(Exception e) { Console.Error.WriteLine(e.Message); return 1; }
    }
}

internal static partial class PersonalityKeys
{
    const string Motion=Root+"motion/";

    static Bitmap Stand() { return (Bitmap)idle.Clone(); }

    // Eyes lead the muzzle, then the head and collar follow.
    static Bitmap Expect(int eyes,int muzzle,int head)
    {
        var b=Stand();
        if(head>0)
        {
            Copy(b,idle,0,head,N,82-head,0,-head);
            for(int y=82-head;y<82;y++)
            {
                Copy(b,idle,0,81,N,1,0,y-81);
                Block(b,35,y,71,1,idle.GetPixel(77,84));
            }
        }
        Coat(b,43,43-head,44,26);
        Copy(b,idle,45,47,7,9,0,-eyes);
        Copy(b,idle,78,47,8,9,0,-eyes);
        Copy(b,idle,54,47,18,10,0,-muzzle);
        Copy(b,idle,44,57,43,11,0,-muzzle);
        return b;
    }

    static Bitmap Grump(Bitmap key,int stage)
    {
        var b=Stand();
        Copy(b,key,43,56,40,14);
        if(stage>=1) Copy(b,key,42,45,47,10);
        if(stage==2)
        {
            Copy(b,key,34,58,6,4);
            Copy(b,key,87,58,6,4);
            for(int y=54;y<72;y++)
            {
                int x=y<63?16:20;
                Block(b,x,y,12,1,idle.GetPixel(34,y));
                Block(b,x,y,4,1,Ink);
            }
        }
        return b;
    }

    // Rebuild only the arm being lifted. The last block meets the torso in fur.
    static Bitmap Arms(bool both)
    {
        var b=Stand();
        for(int y=82;y<106;y++)
        {
            Copy(b,idle,0,107,34,1,0,y-107);
            if(both) Copy(b,idle,100,107,44,1,0,y-107);
        }
        return b;
    }

    static Bitmap Reach(bool both)
    {
        var b=Arms(both);
        Paw(b,4,75,4,
            "..#####..",
            ".#llllf#.",
            "#lffffff.",
            "#fffffff.",
            ".#ssffff.",
            "..###ssf.",
            ".....##..");
        if(both)
            Paw(b,104,75,4,
                "..#####..",
                ".#fllll#.",
                ".ffffffl#",
                ".fffffff#",
                ".ffffss#.",
                ".fss###..",
                "..##.....");
        return b;
    }

    static Bitmap WaveStep(int step)
    {
        var b=Arms(false);
        if(step==0)
            Paw(b,12,83,4,
                "...##..",
                ".##lff.",
                "#lffff.",
                "#fffff.",
                ".#ssff.",
                "..###..");
        if(step==1)
            Paw(b,4,63,4,
                "..###....",
                ".#lll#...",
                "#lffff#..",
                "#ffffff#.",
                ".#ffffff.",
                "..#ssfff.",
                "...#ssff.",
                "....###..");
        if(step==2) // Swing in toward the cheek, with the elbow anchored.
            Paw(b,8,55,4,
                "...###..",
                "..#lll#.",
                ".#lfff#.",
                ".#ffff#.",
                "#fffff#.",
                "#ffffff.",
                "#ffffff.",
                ".#fffff.",
                "..#sssf.",
                "...###..");
        if(step==3)
            Paw(b,2,59,4,
                "..###....",
                ".#lll#...",
                "#lfff#...",
                "#fffff#..",
                "#ffffff#.",
                ".#ffffff.",
                "..#fffff.",
                "...#ssff.",
                "....###..");
        return b;
    }

    static Bitmap Air(Bitmap source,int lift)
    {
        var b=new Bitmap(N,N,PixelFormat.Format32bppArgb);
        Copy(b,source,0,Math.Max(0,lift),N,N-Math.Abs(lift),0,-lift);
        return b;
    }

    static Bitmap Crouch(Bitmap key,int depth,bool smile)
    {
        var b=Stand();
        // Tuck the chest into the belly while leaving the soles fixed.
        Copy(b,idle,0,0,N,107,0,depth);
        if(smile) Copy(b,key,41,38,48,8,0,9+depth);
        return b;
    }

    static Bitmap Takeoff(Bitmap key)
    {
        using(var b=Reach(true))
        {
            Copy(b,key,41,38,48,8,0,9);
            return Air(b,3);
        }
    }

    static Bitmap OpenMouth(int amount)
    {
        var b=Stand();
        Coat(b,40,41,49,29);
        int w=4+amount*4, h=3+amount*4, x=63-w/2, y=60-amount*2;
        Copy(b,idle,54,47,18,10,0,-amount);
        Block(b,43,47,9,4,Ink);
        Block(b,77,47,9,4,Ink);
        Block(b,61,51-amount,4,y-51+amount,Ink);
        Block(b,x+2,y,w-4,h,Ink);
        Block(b,x,y+2,w,h-4,Ink);
        if(amount>1) Block(b,x+3,y+3,w-6,h-6,Color.FromArgb(80,49,26));
        return b;
    }

    static Bitmap Crack(Bitmap key,bool glance)
    {
        var b=Frame("sleep",4);
        Block(b,43,46,10,9,b.GetPixel(40,49));
        if(glance) Copy(b,key,43,46,9,9,1,0);
        else Block(b,45,50,7,3,Ink);
        return b;
    }

    sealed class Sequence : IDisposable
    {
        public readonly string Id;
        public readonly Bitmap[] Cells;
        public readonly int[] Order,Ms;
        public int Duration { get { return Ms.Sum(); } }

        // Entries are (cell index, milliseconds). Repeated poses share one cell.
        public Sequence(string id,Bitmap[] cells,params int[] timing)
        {
            Id=id; Cells=cells;
            Order=timing.Where((n,i)=>i%2==0).ToArray();
            Ms=timing.Where((n,i)=>i%2==1).ToArray();
            if(Order.Length!=Ms.Length || Order.First()!=0 || Order.Last()!=0 ||
                Ms.Any(n=>n<=0 || n%10!=0) ||
                !Order.Distinct().OrderBy(n=>n).SequenceEqual(Enumerable.Range(0,Cells.Length)))
                throw new InvalidDataException(id+" invalid sequence");
        }

        public Bitmap At(int ms)
        {
            if(ms>=0) for(int i=0;i<Ms.Length;i++)
            {
                if(ms<Ms[i]) return Cells[Order[i]];
                ms-=Ms[i];
            }
            return Cells[0];
        }

        public XElement Export()
        {
            string file=Id+"-sheet.png";
            using(var sheet=new Bitmap(N*Cells.Length,N,PixelFormat.Format32bppArgb))
            {
                for(int i=0;i<Cells.Length;i++)
                {
                    CheckCell(Cells[i],Cells[0],Id);
                    Copy(sheet,Cells[i],0,0,N,N,i*N);
                }
                sheet.Save(Motion+file,ImageFormat.Png);
            }
            Console.WriteLine("{0}: {1} cells, {2} frames, {3} ms",Id,Cells.Length,Order.Length,Duration);
            return new XElement("clip",new XAttribute("name",Id),new XAttribute("sheet",file),
                new XAttribute("frames",string.Join(",",Order)),new XAttribute("ms",string.Join(",",Ms)),
                new XAttribute("loop",false),new XAttribute("priority",0));
        }

        public void Dispose() { foreach(var cell in Cells) cell.Dispose(); }
    }

    static void CheckCell(Bitmap b,Bitmap rest,string id)
    {
        int sole=N-1;
        while(sole>0 && b.GetPixel(72,sole).A<128) sole--;
        int lift=129-sole;
        if(lift<0 || lift>(id=="B03"?9:0)) throw new InvalidDataException(id+" ground anchor");
        for(int y=0;y<N;y++)
        for(int x=0;x<N;x++)
        {
            var c=b.GetPixel(x,y);
            if(c.A>127 && (x==0 || y==0 || x==N-1 || y==N-1))
                throw new InvalidDataException(id+" clipped");
            if(x>=34 && x<112 && y>=47 && y<107 && c.A==0)
                throw new InvalidDataException(id+" gap inside torso");
            bool eye=x>=43 && x<53 && y>=46 && y<55;
            if((y+lift>=116 || (id=="C02" && !eye) ||
                (id=="B02" && x>=36)) && y+lift<N &&
                c.ToArgb()!=rest.GetPixel(x,y+lift).ToArgb())
                throw new InvalidDataException(id+" changed protected pixels at "+x+","+y);
        }
    }

    static Sequence Animate(string id)
    {
        var key=new Bitmap(Root+"keys/"+id+".png");
        Validate(key,id);
        switch(id)
        {
            case "A02": return new Sequence(id,new[]{Stand(),Expect(3,0,0),Expect(6,3,0),Expect(8,7,1),key},
                0,120, 1,110, 2,100, 3,100, 4,580, 3,120, 4,340, 3,110, 2,90, 1,60, 0,180);
            case "A03": return new Sequence(id,new[]{Stand(),Grump(key,0),Grump(key,1),Grump(key,2),key},
                0,100, 1,130, 2,120, 3,100, 4,860, 3,160, 2,120, 1,220, 0,200);
            case "B02": return new Sequence(id,new[]{Stand(),WaveStep(0),Reach(false),WaveStep(1),key,WaveStep(2),WaveStep(3)},
                0,120, 1,70, 2,70, 3,80, 4,100, 5,140, 4,90, 6,140, 4,90, 5,150, 4,90, 6,130,
                4,140, 3,90, 2,80, 1,70, 0,180);
            case "B03": return new Sequence(id,new[]{Stand(),Crouch(key,2,false),Crouch(key,5,true),
                    Takeoff(key),Air(key,-2),key,Crouch(key,2,true),Crouch(key,0,true)},
                0,120, 1,70, 2,110, 3,60, 4,70, 5,110, 4,70, 3,60, 2,80, 6,60, 7,240, 0,180);
            case "C01": return new Sequence(id,new[]{Stand(),Frame("idle",3),Frame("idle",4),
                    OpenMouth(1),OpenMouth(2),OpenMouth(3),key},
                0,100, 1,170, 2,150, 3,140, 4,160, 5,160, 6,670, 5,140, 4,110, 3,90, 2,210, 1,120, 0,180);
            case "C02": return new Sequence(id,new[]{Frame("sleep",4),Crack(key,false),key,Crack(key,true)},
                0,300, 1,180, 2,410, 3,330, 2,300, 1,150, 0,280);
            default: throw new ArgumentException(id);
        }
    }

    internal static void BuildMotion()
    {
        Directory.CreateDirectory(Motion);
        using(idle=Frame("idle",0))
        {
            SampleCoat();
            var clips=Ids.Select(Animate).ToArray();
            try
            {
                var xml=new XElement("animations",new XAttribute("cell",N),new XAttribute("anchorX",72),
                    new XAttribute("anchorY",130),new XAttribute("mirror",false),clips.Select(c=>c.Export()));
                xml.Save(Motion+"animations.xml");
                Preview(clips);
            }
            finally { foreach(var clip in clips) clip.Dispose(); }
        }
    }

    // The GIF is a review copy. Keep the PNG cells and XML timings lossless.
    // Use one stable, undithered palette across the loop to avoid flicker.
    sealed class GifLoop : IDisposable
    {
        readonly BinaryWriter output;
        readonly Dictionary<int,byte> indices=new Dictionary<int,byte>();
        Wpf.BitmapPalette palette;

        public GifLoop(string path) { output=new BinaryWriter(File.Create(path)); }

        void Header(int w,int h,int[] pixels)
        {
            // Preserve the blush and mouth colours absent from the first idle frame.
            var accents=new[]{paw,shade,shine,Ink,Color.FromArgb(232,166,124),
                Color.FromArgb(80,49,26),Color.FromArgb(132,78,44)};
            var common=pixels.GroupBy(v=>v).OrderByDescending(g=>g.Count()).Select(g=>g.Key);
            var colors=accents.Select(c=>c.ToArgb()).Concat(common).Distinct()
                .Take(256).Select(v=>Color.FromArgb(v)).ToList();
            while(colors.Count<256) colors.Add(Color.Black);
            palette=new Wpf.BitmapPalette(colors.Select(c=>System.Windows.Media.Color.FromRgb(c.R,c.G,c.B)).ToList());
            output.Write(System.Text.Encoding.ASCII.GetBytes("GIF89a"));
            output.Write((ushort)w); output.Write((ushort)h);
            output.Write(new byte[]{247,0,0});
            for(int i=0;i<colors.Count;i++)
            {
                Color c=colors[i];
                indices[c.ToArgb()]=(byte)i;
                output.Write(new byte[]{c.R,c.G,c.B});
            }
            output.Write(new byte[]{33,255,11});
            output.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0"));
            output.Write(new byte[]{3,1,0,0,0});
        }

        byte Nearest(int pixel)
        {
            Color c=Color.FromArgb(pixel);
            int best=int.MaxValue;
            byte index=0;
            for(int i=0;i<palette.Colors.Count;i++)
            {
                var p=palette.Colors[i];
                int r=p.R-c.R,g=p.G-c.G,b=p.B-c.B;
                int diff=r*r+g*g+b*b;
                if(diff<best) { best=diff; index=(byte)i; }
            }
            indices[pixel]=index;
            return index;
        }

        public void Add(Bitmap board,int delay)
        {
            int w=board.Width,h=board.Height;
            var data=board.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            int[] pixels=new int[w*h];
            try { System.Runtime.InteropServices.Marshal.Copy(data.Scan0,pixels,0,pixels.Length); }
            finally { board.UnlockBits(data); }
            if(palette==null) Header(w,h,pixels);
            var bytes=new byte[pixels.Length];
            for(int i=0;i<pixels.Length;i++)
                if(!indices.TryGetValue(pixels[i],out bytes[i])) bytes[i]=Nearest(pixels[i]);
            var indexed=Wpf.BitmapSource.Create(w,h,96,96,System.Windows.Media.PixelFormats.Indexed8,palette,bytes,w);
            var encoder=new Wpf.GifBitmapEncoder();
            encoder.Frames.Add(Wpf.BitmapFrame.Create(indexed));
            // WPF writes the compressed image. Supply the timing block explicitly.
            using(var stream=new MemoryStream())
            {
                encoder.Save(stream);
                var raw=stream.ToArray();
                int p=13+PaletteSize(raw[10]);
                while(raw[p]==33)
                {
                    p+=2;
                    while(raw[p]!=0) p+=raw[p]+1;
                    p++;
                }
                if(raw[p]!=44 || raw[raw.Length-1]!=59) throw new InvalidDataException("Invalid GIF frame");
                output.Write(new byte[]{33,249,4,4});
                output.Write((ushort)(delay/10));
                output.Write((ushort)0);
                output.Write(raw,p,9);
                output.Write((byte)0);
                p+=10+PaletteSize(raw[p+9]);
                output.Write(raw,p,raw.Length-1-p);
            }
        }

        static int PaletteSize(byte flags) { return (flags&128)!=0 ? 6<<(flags&7) : 0; }
        public void Dispose() { output.Write((byte)59); output.Dispose(); }
    }

    static void CheckGif(string file,int[] delays)
    {
        using(var gif=Image.FromFile(file))
        {
            if(gif.GetFrameCount(FrameDimension.Time)!=delays.Length ||
                BitConverter.ToInt16(gif.GetPropertyItem(0x5101).Value,0)!=0)
                throw new InvalidDataException(file+" GIF loop or frame count");
            var ticks=gif.GetPropertyItem(0x5100).Value;
            for(int i=0;i<delays.Length;i++)
                if(BitConverter.ToInt32(ticks,i*4)*10!=delays[i])
                    throw new InvalidDataException(file+" GIF frame delay");
        }
    }

    static void Preview(Sequence[] clips)
    {
        var delays=new List<int>();
        using(var gif=new GifLoop(Root+"preview.gif"))
        using(var board=new Bitmap(600,424))
        using(var g=Graphics.FromImage(board))
        using(var font=new Font("Microsoft YaHei UI",15,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var code=new Font("Consolas",15,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var ink=new SolidBrush(Color.FromArgb(71,49,32)))
        using(var accent=new SolidBrush(Color.FromArgb(75,108,77)))
        using(var guide=new Pen(Color.FromArgb(224,209,177)))
        {
            g.Clear(Color.FromArgb(255,249,235));
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            for(int i=0;i<clips.Length;i++)
            {
                int x=i%3*200+100,y=i/3*212;
                g.DrawLine(guide,x-71,y+157,x+71,y+157);
                g.DrawString(Ids[i],code,accent,x-59,y+174);
                g.DrawString(Names[i],font,ink,x-23,y+171);
            }
            int[] start={200,400,300,450,100,350};
            using(var bg=(Bitmap)board.Clone())
            {
                var prev=new Bitmap[clips.Length];
                int delay=0;
                for(int t=0;t<3000;t+=50)
                {
                    var cells=clips.Select((c,i)=>c.At(t-start[i])).ToArray();
                    if(!prev.SequenceEqual(cells))
                    {
                        if(delay>0) { gif.Add(board,delay); delays.Add(delay); }
                        g.DrawImageUnscaled(bg,0,0);
                        for(int i=0;i<cells.Length;i++)
                            Place(g,cells[i],i%3*200+100,i/3*212+156,1);
                        prev=cells;
                        delay=0;
                    }
                    delay+=50;
                }
                gif.Add(board,delay);
                delays.Add(delay);
            }
        }
        CheckGif(Root+"preview.gif",delays.ToArray());
        foreach(var c in clips)
        {
            string file=Motion+c.Id+".gif";
            var timing=(int[])c.Ms.Clone();
            timing[timing.Length-1]+=500;
            using(var gif=new GifLoop(file))
            using(var board=new Bitmap(N*2,N*2))
            using(var g=Graphics.FromImage(board))
            {
                for(int i=0;i<c.Order.Length;i++)
                {
                    g.Clear(Color.FromArgb(255,249,235));
                    Place(g,c.Cells[c.Order[i]],N,260,2);
                    gif.Add(board,timing[i]);
                }
            }
            CheckGif(file,timing);
        }
    }
}
