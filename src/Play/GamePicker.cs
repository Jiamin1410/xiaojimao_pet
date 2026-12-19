using System;
using System.Collections.Generic;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet.Catch
{
    // Each game registers its own icon, name and preparation step.
    internal sealed class GamePicker
    {
        internal sealed class Entry
        {
            internal readonly string Name;
            internal readonly BitmapSource Icon;
            internal readonly Action Prepare;
            internal Entry(string name,BitmapSource icon,Action prepare)
            {
                Name=name; Icon=icon; Prepare=prepare;
            }
        }

        readonly List<Entry> entries=new List<Entry>();
        int index,previous;
        internal int Count { get { return entries.Count; } }
        internal Entry Selected { get { return entries[index]; } }
        internal Entry Previous { get { return entries[previous]; } }
        internal double Progress { get; private set; }
        internal bool Open { get; private set; }
        internal double Slide { get; private set; }
        internal bool Visible { get { return Open || Progress>0; } }
        internal bool Moving { get { return Progress!=(Open ? 1 : 0) || Slide!=0; } }
        internal bool Ready { get { return Open && !Moving; } }

        internal void Register(string name,BitmapSource icon,Action prepare)
        {
            if(string.IsNullOrWhiteSpace(name) || icon==null || prepare==null)
                throw new ArgumentException(Lang.T("游戏需要名称、图标和准备动作"));
            entries.Add(new Entry(name,icon,prepare));
        }
        internal void Show() { if(Count>0) Open=true; }
        internal void Back() { Open=false; }
        internal void Browse(int direction)
        {
            if(!Ready || Count<2 || direction==0) return;
            previous=index;
            index=(index+Math.Sign(direction)+Count)%Count;
            Slide=Math.Sign(direction);
        }
        internal void Choose()
        {
            if(!Ready) return;
            Open=false; Progress=0;
            Selected.Prepare();
        }
        internal void Advance(double seconds)
        {
            // Share a reversible playhead so a quick Back never snaps to an endpoint.
            Progress=Math.Max(0,Math.Min(1,Progress+seconds*(Open ? 1/.42 : -1/.34)));
            Slide=Math.Sign(Slide)*Math.Max(0,Math.Abs(Slide)-seconds/.24);
        }
    }
}
