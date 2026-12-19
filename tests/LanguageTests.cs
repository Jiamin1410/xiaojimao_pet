using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace XiaoJiMaoDesktopPet
{
    internal sealed partial class PetWindow
    {
        internal static void CheckLanguage(string file)
        {
            File.WriteAllText(file,"Hunger=60\nDesktopCalls=false\nCatchBest=123\nFoodStock=-1,5,5,4,7,9,2,4,1,3,4,0,6,6,5,4,3");
            var pet=new PetWindow(file);
            var route=Destination.Routes[0];
            try {
                Tests.Check(!Lang.English && FoodCatalog.Names[0]=="玉米","legacy Chinese default");
                pet.ToggleStatus();
                var button=DiningTests.Find((Canvas)pet.statusCard.Child,"Switch to English");
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,button));
                Tests.Check(pet.Title=="XiaoJiMao Desktop Pet" && pet.dog.ContextMenu==pet.ContextMenu,"live pet menu");
                Tests.Check(route.Name=="Cherry Vale" && Festival.Christmas.Name=="Christmas","live static records");
                Tests.Check(FoodCatalog.Names[0]=="Corn" && Kitchen.Cooking.Dishes[8]=="Fried Rice","live catalogs");
                Tests.Check(PetAttributes.Load(file).English,"switch saves immediately");
                var panel=DiningTests.Open(pet.state,file,(meal,delta)=>{});
                DiningTests.Click(panel,"Strawberry");
                DiningTests.Capture(panel,pet.state,"english-basket");
                DiningTests.Click(panel,"Rice","Add to pot","Egg","Start cooking");
                panel.Tick(10);
                DiningTests.Capture(panel,pet.state,"english-stove");
                panel.Close();
                var journal=new TravelBook(pet.state.Trip,new TravelArt().Standing,(a,b)=>{});
                try {
                    JournalTests.Click(journal,"Bellflower Cape");
                    JournalTests.Capture(journal,"english-trip");
                    JournalTests.Click(journal,"Read letter","Local finds");
                    JournalTests.Capture(journal,"english-place");
                } finally { journal.Close(); }
            } finally { pet.Close(); }
            pet=new PetWindow(file);
            try {
                Tests.Check(Lang.English && pet.state.CatchBest==123,"English restart preserves progress");
                var item=pet.ContextMenu.Items.OfType<MenuItem>().Single(m=>(string)m.Header=="切换到中文");
                item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent,item));
                Tests.Check(!PetAttributes.Load(file).English && route.Name=="落樱溪谷" && FoodCatalog.Names[0]=="玉米","switch back");
            } finally { pet.Close(); Lang.English=false; }
        }
    }
}
