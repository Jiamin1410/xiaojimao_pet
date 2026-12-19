using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;

namespace XiaoJiMaoDesktopPet.Kitchen
{
    // Only unconsumed food needs effect data. No ingredient lists or per-pot history.
    internal sealed class ServingStack
    {
        internal Recipe Food;
        internal int Count;
        internal bool Matches(Recipe r)
        {
            return Food.Id==r.Id&&Food.Hunger==r.Hunger&&Food.Loves==r.Loves&&Food.Kind==r.Kind&&Food.Tier==r.Tier;
        }
    }

    // Shared rules for ingredient selection, album counts and remaining servings.
    internal abstract class KitchenState
    {
        internal string Feedback {get;set;}
        internal abstract bool Favourite(int id);
        internal abstract bool Known(int id);
        internal abstract int Quantity(int id);
        protected abstract bool CommitCook(Recipe dish);
        protected virtual bool AllowUse(Recipe dish,bool eat) {return true;}
        protected abstract bool CommitUse(Recipe dish,bool eat);
        internal bool Unlimited(int id) {return Quantity(id)<0;}
        internal void Cancel() {active=null;pot.Clear();}
        readonly List<int> pot=new List<int>();
        readonly int[] made=new int[Cooking.Dishes.Length];
        readonly List<ServingStack> pantry=new List<ServingStack>();
        readonly byte[] warnings=new byte[(Cooking.Failures.Length+7)/8];
        int failureExample=-1;
        int[] active;
        // A revealed dish is already counted and paid for, but is not edible until explicitly kept.
        internal Recipe Pending {get;private set;}
        internal bool Busy {get{return active!=null;}}
        internal int Made(int id) {return made[id];}
        internal int Total {get{return made.Sum();}}
        internal int Discovered {get{return made.Count(n=>n>0);}}
        internal int Left(int id=-1) {return pantry.Where(s=>id<0||s.Food.Id==id).Sum(s=>s.Count);}
        internal ServingStack[] Stock(int id) {return pantry.Where(s=>s.Food.Id==id).ToArray();}
        bool Warned(int index) {return index>=0&&(warnings[index/8]&(1<<(index%8)))!=0;}
        static int FailureIndex(IEnumerable<int> items)
        {
            int[] sorted=items.OrderBy(i=>i).ToArray();
            return Array.FindIndex(Cooking.Failures,p=>p.SequenceEqual(sorted));
        }
        internal bool Warn {get{return pot.Count>=3&&Warned(FailureIndex(pot));}}
        internal Recipe Example(int id)
        {
            if(made[id]==0)return null;
            if(id!=0)return Cooking.Example(id,Favourite);
            return Cooking.Resolve(Cooking.Failures[failureExample],Favourite);
        }
        internal int[] Items {get{return pot.ToArray();}}
        internal int Count {get{return pot.Count;}}
        internal int Free(int i) {return Unlimited(i)?int.MaxValue:Math.Max(0,Quantity(i)-pot.Count(n=>n==i));}
        internal bool Available(int[] items)
        {
            return Cooking.Valid(items) && items.GroupBy(x=>x).All(g=>Unlimited(g.Key)||g.Count()<=Quantity(g.Key));
        }
        internal bool Add(int i)
        {
            if(Pending!=null||Busy||pot.Count>=4||i<0||i>=Cooking.Names.Length||Free(i)<=0) return false;
            pot.Add(i);return true;
        }
        internal void Remove(int slot) {if(!Busy&&slot>=0&&slot<Count) pot.RemoveAt(slot);}
        internal void Clear() {if(!Busy) pot.Clear();}
        internal bool Pick(int[] items)
        {
            if(Pending!=null||Busy||!Available(items)) return false;
            pot.Clear();pot.AddRange(items);return true;
        }
        internal bool Begin()
        {
            if(Pending!=null||Busy||!Available(Items)) return false;
            active=Items;
            return true;
        }
        internal Recipe Finish(bool awaitChoice=false)
        {
            if(!Busy)return null;
            int[] items=active;
            active=null;
            if(!Available(items)||Total==int.MaxValue){
                Feedback=Lang.T("食材不足或图鉴已满，这一锅没有扣料。");
                pot.Clear();return null;
            }
            Feedback="";
            var dish=Cooking.Resolve(items,Favourite);
            int oldExample=failureExample;
            bool hadWarning=Warn;
            Credit(dish,1,awaitChoice?0:1);
            if(awaitChoice)Pending=dish;
            if(!CommitCook(dish)){
                made[dish.Id]--;
                if(awaitChoice)Pending=null;
                else RemoveServing(dish);
                if(dish.Bad&&!hadWarning){
                    int index=FailureIndex(items);
                    warnings[index/8]&=(byte)~(1<<(index%8));
                    failureExample=oldExample;
                }
                return null;
            }
            pot.Clear();
            return dish;
        }
        protected bool ResolvePending(bool keep,Func<bool> save)
        {
            Recipe dish=Pending;
            if(dish==null||save==null)return false;
            Pending=null;
            if(keep)Store(dish,1);
            if(save())return true;
            if(keep)RemoveServing(dish);
            Pending=dish;
            Feedback=Lang.T("未能保存选择，料理还在锅里，请重试。");
            return false;
        }
        protected void RestorePending(Recipe dish)
        {
            if(dish!=null&&Left(dish.Id)<Made(dish.Id))Pending=dish;
        }
        protected void Credit(Recipe r,int times,int portions)
        {
            made[r.Id]=checked(made[r.Id]+times);
            if(r.Bad){
                int index=FailureIndex(r.Items);
                if(index<0)throw new FormatException();
                if(failureExample<0)failureExample=index;
                warnings[index/8]|=(byte)(1<<(index%8));
            }
            if(portions>0)Store(r,portions);
        }
        void Store(Recipe r,int count)
        {
            var stack=pantry.Find(s=>s.Matches(r));
            if(stack==null){
                stack=new ServingStack {Food=Cooking.Serving(r.Id,r.Hunger,r.Loves,r.Kind,r.Tier)};
                pantry.Add(stack);
            }
            stack.Count=checked(stack.Count+count);
        }
        bool RemoveServing(Recipe dish)
        {
            var stack=pantry.Find(s=>s.Matches(dish));
            if(stack==null)return false;
            if(--stack.Count==0)pantry.Remove(stack);
            return true;
        }
        internal bool Consume(Recipe dish,bool eat=false)
        {
            if(Pending!=null||Busy||dish==null)return false;
            Feedback="";
            var stack=pantry.Find(s=>s.Matches(dish));
            if(stack==null||!AllowUse(dish,eat))return false;
            int index=pantry.IndexOf(stack);
            RemoveServing(dish);
            if(CommitUse(dish,eat))return true;
            if(stack.Count++==0)pantry.Insert(index,stack);
            return false;
        }
        protected void ResetAlbum()
        {
            Pending=null;pantry.Clear();Array.Clear(made,0,made.Length);Array.Clear(warnings,0,warnings.Length);
            failureExample=-1;
        }
        protected void WriteAlbum(TextWriter writer)
        {
            writer.WriteLine(string.Join(",",made));
            writer.WriteLine(failureExample+"|"+Convert.ToBase64String(warnings));
            foreach(var s in pantry){
                Recipe r=s.Food;
                writer.WriteLine(string.Join(",",r.Id,r.Hunger,r.Loves,r.Kind,r.Tier,s.Count));
            }
        }
        protected static int[] Numbers(string s) {return s.Split(',').Select(x=>int.Parse(x)).ToArray();}
        protected void ReadAlbum(string[] lines)
        {
            if(lines.Length<2)throw new FormatException();
            int[] totals=Numbers(lines[0]);
            string[] failure=lines[1].Split('|');
            if(failure.Length!=2)throw new FormatException();
            failureExample=int.Parse(failure[0]);
            byte[] flags=Convert.FromBase64String(failure[1]);
            if(totals.Length!=made.Length||totals.Any(n=>n<0)||flags.Length!=warnings.Length||
                totals.Sum(n=>(long)n)>int.MaxValue)throw new FormatException();
            totals.CopyTo(made,0);flags.CopyTo(warnings,0);
            if((made[0]>0)!=Enumerable.Range(0,Cooking.Failures.Length).Any(Warned))throw new FormatException();
            if(made[0]==0?failureExample!=-1:failureExample>=Cooking.Failures.Length||!Warned(failureExample))
                throw new FormatException();
            foreach(string line in lines.Skip(2))
            {
                int[] a=Numbers(line);
                if(a.Length!=6||a[5]<=0)throw new FormatException();
                var r=Cooking.Serving(a[0],a[1],a[2],a[3],a[4]);
                Store(r,a[5]);
                if(Left(r.Id)>made[r.Id])throw new FormatException();
            }
        }

    }
}
