using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Xml;

namespace XiaoJiMaoDesktopPet
{
    internal sealed class AnimationClip
    {
        public readonly string Name;
        public readonly BitmapSource[] Frames;
        public readonly bool Loop;
        public readonly bool MirrorRight;
        public readonly int Priority;
        private readonly double[] ends;

        public AnimationClip(string name, BitmapSource[] frames, double[] ends, bool loop, bool mirrorRight, int priority)
        {
            Name=name;
            Frames=frames;
            this.ends=ends;
            Loop=loop;
            MirrorRight=mirrorRight;
            Priority=priority;
        }

        public double Duration { get { return ends[ends.Length-1]; } }

        public int FrameIndex(double elapsed)
        {
            for(int i=0;i<ends.Length-1;i++)
                if(elapsed<ends[i]) return i;
            return ends.Length-1;
        }
    }

    internal sealed class AssetManager : IDisposable
    {
        private readonly Dictionary<string,AnimationClip> clips = new Dictionary<string,AnimationClip>();
        public int Cell { get; private set; }
        public Point Anchor { get; private set; }
        public bool Mirror { get; private set; }
        public Int32Rect BlinkBounds { get; private set; }
        public BitmapSource[] BlinkOverlays { get; private set; }
        public AnimationClip this[string name] { get { return clips[name]; } }

        public AssetManager(string root)
        {
            string folder=Path.Combine(root,"assets");
            string approved=Path.Combine(folder,"approved-animations.xml");
            string manifest=File.Exists(approved)?approved:Path.Combine(folder,"animations.xml");
            if(!File.Exists(manifest)) throw new FileNotFoundException(Lang.T("缺少动画配置，请保留完整的 assets 文件夹"),manifest);
            LoadAtlas(manifest);
        }

        private static BitmapSource Read(string path)
        {
            BitmapImage image=new BitmapImage();
            image.BeginInit();
            image.CacheOption=BitmapCacheOption.OnLoad;
            image.UriSource=new Uri(Path.GetFullPath(path));
            image.EndInit();
            image.Freeze();
            return image;
        }

        private void LoadAtlas(string file)
        {
            XmlDocument document=new XmlDocument();
            document.XmlResolver=null;
            document.Load(file);
            XmlElement root=document.DocumentElement;
            Cell=int.Parse(root.GetAttribute("cell"),CultureInfo.InvariantCulture);
            Anchor=new Point(int.Parse(root.GetAttribute("anchorX")),int.Parse(root.GetAttribute("anchorY")));
            Mirror=root.GetAttribute("mirror")!="false";
            if(Cell<=0 || Anchor.X<0 || Anchor.X>Cell || Anchor.Y<0 || Anchor.Y>Cell)
                throw new InvalidDataException(Lang.T("动画画布或地面锚点无效"));

            var sheets=new Dictionary<string,BitmapSource>();
            var sharedFrames=new Dictionary<BitmapSource,Dictionary<int,BitmapSource>>();
            foreach(XmlElement node in root.SelectNodes("clip"))
            {
                string filename=node.HasAttribute("sheet")?node.GetAttribute("sheet"):root.GetAttribute("sheet");
                BitmapSource sheet;
                if(!sheets.TryGetValue(filename,out sheet))
                {
                    sheet=Read(Path.Combine(Path.GetDirectoryName(file),filename));
                    if(sheet.PixelWidth%Cell!=0 || sheet.PixelHeight%Cell!=0)
                        throw new InvalidDataException(Lang.T("动画图集的尺寸与单帧画布不符：")+filename);
                    sheets.Add(filename,sheet);
                    sharedFrames.Add(sheet,new Dictionary<int,BitmapSource>());
                }
                int columns=sheet.PixelWidth/Cell;
                string[] ids=node.GetAttribute("frames").Split(',');
                BitmapSource[] frames=new BitmapSource[ids.Length];
                for(int i=0;i<frames.Length;i++)
                {
                    int id=int.Parse(ids[i],CultureInfo.InvariantCulture);
                    if(id<0 || id>=columns*(sheet.PixelHeight/Cell)) throw new InvalidDataException(Lang.T("动画帧越界：")+filename);
                    Dictionary<int,BitmapSource> cache=sharedFrames[sheet];
                    BitmapSource frame;
                    if(!cache.TryGetValue(id,out frame))
                    {
                        frame=Crop(sheet,new Int32Rect(id%columns*Cell,id/columns*Cell,Cell,Cell));
                        cache.Add(id,frame);
                    }
                    frames[i]=frame;
                }

                string name=node.GetAttribute("name");
                bool mirrorRight=node.HasAttribute("mirror")?node.GetAttribute("mirror")=="true":Mirror;
                clips.Add(name,new AnimationClip(name,frames,ReadTimings(node,frames.Length),
                    node.GetAttribute("loop")=="true",mirrorRight,int.Parse(node.GetAttribute("priority"))));
            }
            foreach(string name in new[]{"Idle","Walk","WalkStart","WalkEnd","Blink","Sleep","WakeUp","LieDown","Dragged","Fall","Land","Petting","Feed","Cry"})
                if(!clips.ContainsKey(name)) throw new InvalidDataException(Lang.T("缺少必要动画：")+name);
            if(root.HasAttribute("blinkBounds"))
            {
                string[] bounds=root.GetAttribute("blinkBounds").Split(',');
                if(bounds.Length!=4) throw new InvalidDataException(Lang.T("眨眼区域需要四个值"));
                BlinkBounds=new Int32Rect(int.Parse(bounds[0]),int.Parse(bounds[1]),int.Parse(bounds[2]),int.Parse(bounds[3]));
                if(BlinkBounds.X<0 || BlinkBounds.Y<0 || BlinkBounds.Width<=0 || BlinkBounds.Height<=0 ||
                    BlinkBounds.X+BlinkBounds.Width>Cell || BlinkBounds.Y+BlinkBounds.Height>Cell)
                    throw new InvalidDataException(Lang.T("眨眼区域越界"));
                BlinkOverlays=Array.ConvertAll(clips["Blink"].Frames,frame=>Crop(frame,BlinkBounds));
            }
        }

        private static double[] ReadTimings(XmlElement node,int frameCount)
        {
            double[] ends=new double[frameCount];
            if(node.HasAttribute("ms"))
            {
                string[] durations=node.GetAttribute("ms").Split(',');
                if(durations.Length!=frameCount) throw new InvalidDataException(Lang.T("动画帧数与时长数不匹配"));
                long elapsed=0;
                for(int i=0;i<frameCount;i++)
                {
                    int next=int.Parse(durations[i],CultureInfo.InvariantCulture);
                    if(next<=0) throw new InvalidDataException(Lang.T("动画帧时长必须大于零"));
                    elapsed+=next;
                    ends[i]=elapsed/1000.0;
                }
            }
            else
            {
                double fps=double.Parse(node.GetAttribute("fps"),CultureInfo.InvariantCulture);
                if(double.IsNaN(fps)||fps<=0||fps>60) throw new InvalidDataException(Lang.T("动画 FPS 必须在 0–60 范围内"));
                for(int i=0;i<frameCount;i++) ends[i]=(i+1)/fps;
            }
            return ends;
        }

        private static BitmapSource Crop(BitmapSource source,Int32Rect box)
        {
            CroppedBitmap crop=new CroppedBitmap(source,box);
            crop.Freeze();
            return crop;
        }

        public void Dispose() { clips.Clear(); BlinkOverlays=null; }
    }
}
