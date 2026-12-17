using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Xml.Linq;

// Compile with PersonalityKeys.cs and PersonalityMotion.cs to share the B03 art.
internal static class WakeStretch
{
    [STAThread]
    static int Main()
    {
        try { PersonalityKeys.BuildWake(); return 0; }
        catch(Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
    }
}

internal static partial class PersonalityKeys
{
    // Half-open paws between the standing arms and B03's horizontal reach.
    static Bitmap Unfold()
    {
        var b=Arms(true);
        Paw(b,10,79,4,
            "...###.",
            ".##llff",
            "#lfffff",
            "#ffffff",
            "#ffffsf",
            ".#sssff",
            "..###..");
        Paw(b,106,79,4,
            ".###...",
            "ffll##.",
            "fffffl#",
            "ffffff#",
            "fsffff#",
            "ffsss#.",
            "..###..");
        return b;
    }

    // Leave the face, centre of the collar, breathing torso and feet untouched.
    static void Shoulders(Bitmap frame,Bitmap pose,int top,int bottom,int lift)
    {
        int h=bottom-top;
        Copy(frame,pose,0,top-lift,36,h,0,lift);
        Copy(frame,pose,101,top-lift,N-101,h,0,lift);
    }

    internal static void BuildWake()
    {
        const string path="art/animation/wake";
        var clip=XDocument.Load("assets/approved-animations.xml").Root.Elements("clip")
            .Single(e=>(string)e.Attribute("name")=="WakeUp");
        var delays=((string)clip.Attribute("ms")).Split(',').Select(int.Parse).ToArray();
        if((string)clip.Attribute("frames")!="0,1,2,3,4,5,6,7,8" || delays.Length!=9)
            throw new InvalidDataException("Unexpected wake sequence");
        using(idle=Frame("idle",0))
        using(var sheet=new Bitmap(N*9,N,PixelFormat.Format32bppArgb))
        {
            SampleCoat();
            using(var low=Unfold())
            using(var mid=Reach(true))
            using(var high=Jump())
            using(var preview=new GifLoop(path+".gif"))
            using(var board=new Bitmap(N*2,N*2))
            using(var g=Graphics.FromImage(board))
            for(int i=0;i<9;i++)
            using(var b=Frame("wake",i))
            {
                switch(i)
                {
                    case 3: case 7: Shoulders(b,low,77,106,0); break;
                    case 4: case 6: Shoulders(b,mid,73,103,0); break;
                    case 5: Shoulders(b,high,63,96,9); break;
                }
                Validate(b,"WakeUp");
                Copy(sheet,b,0,0,N,N,i*N);
                g.Clear(Color.FromArgb(255,249,235));
                Place(g,b,N,260,2);
                preview.Add(board,delays[i]);
            }
            CheckGif(path+".gif",delays);
            sheet.Save(path+"-sheet.png",ImageFormat.Png);
        }
    }
}
