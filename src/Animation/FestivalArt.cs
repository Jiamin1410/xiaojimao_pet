using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet
{
    // One accessory pixel covers three pixels in the 144px animation cells.
    internal sealed class FestivalArt : Kitchen.Pixels
    {
        const int Shadow=0xC8975B, Ink=0x241A1B, Snow=0xFFFDF2, Ice=0xBCD4EA, Gold=0xFFC33B, Light=0xFFF29A,
            Red=0xF3443C, Rose=0xFF8971, Wine=0xA52035, Mint=0x5ADABA, Pine=0x167068;

        private FestivalArt(int width,int height):base(width,height) {}

        // The 144px sprites have a flat crown from x=42 to x=107. At 3:1,
        // columns 7 through 28 sit on that flat span, centred at x=75.
        internal const int CrownX=75;

        // Height above the crown in source pixels.
        internal static int Rise(Festival day)
        {
            if(day==null)return 0;
            if(day==Festival.Birthday)return 50;
            if(day==Festival.Christmas)return 42;
            if(day==Festival.XiaoBai)return 37;
            return 31;
        }

        internal static BitmapSource Hat(Festival day)
        {
            var art=new FestivalArt(36,25);
            if(day==Festival.Spring) art.LionHat();
            else if(day==Festival.XiaoBai) art.XiaoBaiHat();
            else if(day==Festival.Birthday) art.PartyHat();
            else art.SantaHat();
            return art.Bitmap();
        }

        // Each row describes the left half. The little white dog's smile is offset
        // to the same side as the pet's muzzle and mirrors with the animation.
        private void Cap(params string[] rows)
        {
            for(int y=0;y<rows.Length;y++)
                for(int x=0;x<18;x++)
                {
                    int color;
                    switch(rows[y][x])
                    {
                        case '#':color=Ink;break;
                        case 'w':color=0xFFFFFF;break;
                        case 'b':color=0xD8E5FF;break;
                        case 'r':color=Red;break;
                        case 's':color=Wine;break;
                        case 'p':color=Rose;break;
                        case 'c':color=0xFFB35E;break;
                        default:continue;
                    }
                    Box(x,y,1,1,color);Box(35-x,y,1,1,color);
                    if(x>=4 && y+1<rows.Length && rows[y+1][x]=='.')
                    {
                        Box(x,y+1,1,1,Shadow);Box(35-x,y+1,1,1,Shadow);
                    }
                }
        }

        private void LionHat()
        {
            Cap(
                "................##",
                "......###......#ww",
                ".....#rrr#....#wwr",
                "....#rpprr####rrrs",
                "...#rssrrrcrrrcrrr",
                "...#rrrwwwwwrrrccr",
                "..#rrwwwwwwwwwrrrc",
                "..#rwww#####wwwrrc",
                ".#rrww#######wwrrr",
                ".#rrrw###ww##wwrrs",
                ".#rrrw###ww##wwr##",
                ".#rrrw######wr##rr",
                "#wrrrrwwwwwwr#rpps",
                "#wwwrrrwwrrrr#rrrr",
                "#wwwwwwwwwwwww####",
                "#rrwwwwwwwwwwwwwww",
                "#rrrwww###########",
                "#srr###...........",
                "#sr#..............",
                ".##...............");
        }

        private void XiaoBaiHat()
        {
            Cap(
                ".....####.........",
                "....#wwww#........",
                "...#wwwwww#.......",
                "..#wwwwwwww#.#####",
                ".#wwwwwwwww##wwwww",
                ".#wwwwwwwwbwwwwwww",
                "..#wwwwwwbwwwwwwww",
                "...#wwwwbwwwwwwwww",
                "....#wwwwwwwwwwwww",
                "...#wwwwwwwwwwwwww",
                "...#wwwwwwwwwwwwww",
                "..#wwwwwwwwwwwwwww",
                "..#wwwwwwwwwwwwwww",
                ".#wwwwwwwwwwwwwwww",
                ".#wwwwwwwwwwwwwwww",
                ".#wwwwwwwwwwwwwwww",
                "#wwwwwwwwbbbbbbbbb",
                "#wwwwbbbbbbbbbbbbb",
                "#wwwbbb###########",
                "#wbb###...........",
                "#bb#..............",
                ".##...............");
            Box(11,10,1,1,Ink);Box(19,10,1,1,Ink);
            Box(14,10,3,1,Ink);Box(15,11,1,2,Ink);
            Box(12,12,1,1,Ink);Box(18,12,1,1,Ink);
            Box(13,13,2,1,Ink);Box(16,13,2,1,Ink);
            Box(30,9,2,2,0xD8E5FF);Box(31,11,2,2,0xD8E5FF);
            Box(32,13,2,3,0xD8E5FF);Box(33,16,2,4,0xD8E5FF);
        }

        private void PartyHat()
        {
            // The party cone rests on the crown with a straight 66px base.
            for(int row=0;row<12;row++)
            {
                int half=3+row*8/11;
                int left=18-half;
                Box(left,5+row,2*half,1,Ink);
                bool stripe=row==3 || row==4 || row==8 || row==9;
                Box(left+1,5+row,2*half-2,1,stripe?Gold:Pine);
                Box(left+1,5+row,2*half-4,1,stripe?Light:Mint);
            }
            Box(14,11,2,2,Snow);Box(19,10,2,2,Red);
            Box(11,15,2,2,Red);Box(17,15,2,2,Snow);Box(23,15,2,2,Red);
            Box(7,17,22,1,Ink);
            Box(17,0,2,6,Ink);Box(16,1,4,6,Ink);
            Box(13,3,10,2,Ink);Box(14,5,8,1,Ink);
            Box(15,6,6,2,Ink);
            Box(17,1,2,5,Light);Box(14,4,8,1,Gold);
            Box(15,5,6,1,Gold);Box(16,6,1,1,Gold);Box(19,6,1,1,Gold);
            Box(17,3,1,2,Light);
        }

        private void SantaHat()
        {
            Round(10,0,23,16,6,Ink);Round(11,1,21,14,5,Wine);
            Round(11,1,18,10,5,Red);
            for(int y=2;y<19;y++)
            {
                int left=13-(y-2)*11/16, right=22+(y-2)/2;
                Box(left,y,right-left,1,Ink);
                Box(left+1,y,right-left-2,1,Wine);
                Box(left+1,y,right-left-4,1,Red);
            }
            Box(13,5,2,1,Rose);Box(11,7,2,2,Rose);
            Box(23,5,1,3,Ink);Box(24,8,1,3,Ink);Box(25,11,1,2,Ink);
            // Snowy trim follows the skull down on both sides.
            for(int x=0;x<36;x++)
            {
                int i=System.Math.Min(x,35-x);
                int drop=i<3?3:i<4?2:i<7?1:0;
                int y=12+drop;
                if(i==0){Box(x,y+1,1,5,Ink);continue;}
                Box(x,y,1,7,Ink);
                Box(x,y+1,1,5,Ice);
                if(i>1)Box(x,y+1,1,i>5?4:3,Snow);
                if(i>=4)Box(x,y+7,1,1,Shadow);
            }
            Round(27,7,9,10,3,Ink); Round(28,8,7,8,2,Ice);
            Round(28,8,6,6,2,Snow);
        }
    }
}
