using System;
using System.Collections.Generic;
using static ShadowRunner.RunnerGame;

namespace ShadowRunner
{
    public enum Surface { Steel, Ice, Left, Right, Phase, Rail, Bridge }
    public enum Hazard { Arc, Press, Laser }
    public enum Kind { Hunter, Guard, Climber, Tracker, Warden }
    public readonly struct Trap
    {
        public readonly int X, Deck;
        public readonly Hazard Type;
        public Trap(int x, int deck, Hazard type) { X=x; Deck=deck; Type=type; }
    }

    public sealed class Vault
    {
        public static readonly string[] Names={"Skyline Relay","Neon Junction","Central Station","Molten Vault","Frozen Circuit",
            "Gearworks","Shadow District","Reactor Depths","Sky Fortress","Chrono Core"};
        public static readonly string[] Hints={
            "Collect all 8 crystals. Climb the yellow ladders to reach the exit.",
            "Link the violet pair with Echo to power a shortcut.",
            "Cross both violet pads. Stay on the second and cast Echo.",
            "Wait for the lift to dock. Walk aboard and dash past the guard.",
            "Ice extends your slide. Brake early and jump the electric arcs.",
            "Ride the belts. Pass the presses when their lights turn blue.",
            "Sync both violet pads above. Trackers see through late echoes.",
            "Striped panels fall away. Cross quickly or drop to a lower route.",
            "Sync the top left pads and arm both amber switches.",
            "Link the upper pads. Each alarm makes the Warden faster."};
        public static readonly int[] Par={35,42,50,52,55,58,62,68,72,85};
        public readonly List<Floor> Deck=new List<Floor>();
        public readonly List<Ladder> Ladders=new List<Ladder>();
        public readonly List<Gem> Gems=new List<Gem>();
        public readonly List<Bot> Bots=new List<Bot>();
        public readonly List<Trap> Traps=new List<Trap>();
        public readonly List<Gem> Plates=new List<Gem>();
        public int Exit, ExitDeck, Start, Ground, Lift=-1, Theme, PatrolRoutes;
        public int LinkDeck=-1, LinkA, LinkB, Bridge=-1, CacheX, CacheDeck;
        public bool NeedsLink => LinkDeck>=0 && Bridge<0;
        void Link(int deck,int a,int b){ LinkDeck=deck;LinkA=a;LinkB=b; }
        void F(int l,int r,int y, Surface s=Surface.Steel) => Deck.Add(new Floor(l,r,y,s));
        void L(int x,int top,int bottom) => Ladders.Add(new Ladder(x,top,bottom));
        void G(int deck,params int[] xs) { foreach(int x in xs) Gems.Add(new Gem(x,deck)); }
        void B(int deck,int x,Kind kind=Kind.Hunter) => Bots.Add(new Bot(x,deck,-1,kind));
        void T(int deck,int x,Hazard type=Hazard.Arc) => Traps.Add(new Trap(x,deck,type));
        void P(int deck,int x) => Plates.Add(new Gem(x,deck));
        public Vault(int n)
        {
            Start=235; Exit=1490; ExitDeck=3;
            // Floor numbers are local to a vault. Each climb connects two explicit surfaces.
            switch(n)
            {
                case 1:
                    F(25,1645,802); F(288,967,601); F(30,629,426); F(846,1136,416); F(1136,1642,442); F(1420,1640,240);
                    L(427,2,1); L(900,3,1); L(1538,5,4); L(650,1,0);
                    G(2,309); G(1,668); G(0,392,827,1190); G(3,1010); G(4,1260,1485);
                    B(0,1070,Kind.Guard); Exit=1562; ExitDeck=5; Ground=2; Start=498; break;
                case 2:
                    Theme=1;
                    F(55,1617,769); F(88,736,585); F(916,1580,585); F(385,1320,395); F(1030,1608,207);
                    L(297,1,0); L(658,1,0); L(1005,2,0); L(1458,2,0); L(470,3,1); L(1224,3,2); L(1120,4,3);
                    G(0,491,877,1300); G(1,179,568); G(2,1120,1370); G(3,642,950); G(4,1300);
                    B(2,1350,Kind.Guard); B(3,730); ExitDeck=4;
                    Link(1,205,610); Bridge=5; F(736,916,585,Surface.Bridge);
                    F(64,332,395); L(147,6,1); L(860,3,5); break;
                case 3:
                    Theme=1;
                    F(50,1622,777); F(70,1190,591); F(1340,1610,591); F(165,548,408); F(698,1560,408);
                    F(70,450,223); F(450,993,223,Surface.Rail); F(993,1580,223);
                    L(222,1,0); L(883,1,0); L(1460,2,0); L(332,3,1); L(762,4,1); L(1416,4,2); L(255,5,3); L(1140,7,4);
                    G(0,476,877,1290); G(1,473,729,1115); G(2,1503); G(3,424); G(4,889,1300); G(6,670); G(7,1240);
                    P(5,144); B(1,1000); B(4,1220,Kind.Guard); ExitDeck=7;break;
                case 4:
                    Theme=2;
                    F(125,650,729); F(975,1540,729); F(165,605,465); F(1135,1610,501); F(114,455,211); F(1094,1610,305); F(685,963,727);
                    L(309,4,2); L(444,2,0); L(1539,5,3); L(1281,3,1);
                    G(0,384,585); G(2,245,530); G(4,353); G(6,824); G(1,1080,1410); G(3,1190,1445); G(5,1281,1410);
                    B(2,390,Kind.Guard); B(1,1460,Kind.Guard); Exit=186; ExitDeck=4; Lift=6; Start=242; break;
                case 5:
                    Theme=3;
                    F(55,1617,773); F(80,865,583,Surface.Ice); F(1010,1590,583); F(290,1410,399,Surface.Ice);
                    F(85,783,218); F(953,1590,218,Surface.Ice);
                    L(341,1,0); L(789,1,0); L(1205,2,0); L(1490,2,0); L(552,3,1); L(1290,3,2); L(377,4,3); L(1060,5,3);
                    G(0,490,902,1350);G(1,213,652);G(2,1100,1400);G(3,468,782,1180);G(4,216,617);G(5,1030,1270);
                    B(0,1190,Kind.Guard); B(3,880); B(4,649,Kind.Climber); T(3,978); P(4,128); ExitDeck=5;break;
                case 6:
                    Theme=4;
                    F(64,1608,769);F(70,560,585);F(560,1120,585,Surface.Right);F(1120,1602,585);
                    F(75,775,395,Surface.Left);F(944,1588,395);F(355,1300,207);
                    L(359,1,0); L(803,2,0); L(1480,3,0); L(235,4,1); L(649,4,2); L(1057,5,2); L(1390,5,3); L(446,6,4); L(1160,6,5);
                    G(0,420,930,1290); G(1,150,461); G(2,753,1020); G(3,1405); G(4,300,688); G(5,1128,1490); G(6,649,940);
                    B(3,1354,Kind.Climber); B(0,921); B(6,980,Kind.Guard);T(2,918,Hazard.Press); T(5,1260,Hazard.Press); P(4,131);
                    Exit=1210; ExitDeck=6; break;
                case 7:
                    Theme=1;
                    F(50,1620,780);F(120,656,595);F(826,1535,595);F(53,1512,408);F(112,514,221);F(514,1060,221,Surface.Rail);F(1060,1597,221);
                    L(196,1,0);L(583,1,0);L(937,2,0);L(1440,2,0);L(430,3,1);L(1098,3,2);L(1350,3,2);L(276,4,3);L(1204,6,3);
                    G(0,382,750,1180);G(1,316,547);G(2,1000,1210,1477);G(3,183,573,873,1240);G(4,157,385);G(5,731);G(6,1353);
                    B(3,920,Kind.Tracker);B(2,1233,Kind.Climber);B(1,511); P(6,1503);T(0,990);ExitDeck=4;Exit=200;break;
                case 8:
                    Theme=4;
                    F(66,1606,770); F(91,550,585); F(550,1010,585,Surface.Phase); F(1010,1590,585);
                    F(144,760,400); F(920,1530,400,Surface.Left); F(74,532,214); F(532,988,214,Surface.Phase); F(988,1594,214);
                    L(198,1,0);L(456,1,0);L(1142,3,0);L(1500,3,0);L(363,4,1);L(1322,5,3);L(245,6,4);L(1100,8,5);
                    G(0,365,752,1227);G(1,280,476);G(2,798);G(3,1120,1402);G(4,269,637);G(5,1017,1443);G(6,183,438);G(7,727);G(8,1293);
                    B(0,1101);B(3,1450,Kind.Guard);B(4,610,Kind.Climber);B(8,1400,Kind.Tracker);
                    P(6,134);T(0,933,Hazard.Laser);T(3,1268,Hazard.Press);ExitDeck=8;break;
                case 9:
                    Theme=3;
                    F(85,1594,776); F(122,560,592,Surface.Ice); F(713,1544,592); F(68,490,406);
                    F(490,1116,406,Surface.Rail); F(1116,1604,406); F(85,805,220,Surface.Ice); F(947,1590,220);
                    L(352,1,0);L(799,2,0);L(1197,2,0);L(1465,2,0);L(220,3,1);L(1274,5,2);L(1520,5,2);L(414,6,3);L(1328,7,5);
                    G(0,511,849,1090,1340);G(1,230,467);G(2,810,1080,1390);G(3,328);G(4,691,969);G(5,1434);G(6,224,609,745);G(7,1034,1324);
                    B(3,386,Kind.Tracker);B(0,1051);B(2,1291,Kind.Climber);B(7,1444,Kind.Guard);
                    P(6,142);P(2,1522);T(2,953);T(0,671,Hazard.Laser);T(5,1195);ExitDeck=7;break;
                case 10:
                    Theme=4;
                    F(57,1616,783);F(72,670,599);F(670,994,599,Surface.Phase);F(994,1596,599);
                    F(85,698,410,Surface.Right);F(862,1580,410,Surface.Left);F(68,517,219);F(517,1132,219,Surface.Rail);F(1132,1606,219);
                    L(290,1,0);L(570,1,0);L(1080,3,0);L(1490,3,0);L(173,4,1);L(456,4,1);L(1200,5,3);L(1470,5,3);L(359,6,4);L(1322,8,5);
                    G(0,368,737,1058,1322);G(1,215,450);G(2,860);G(3,1072,1260,1516);G(4,291,607);G(5,965,1382);G(6,164,443);G(7,718,1004);G(8,1216,1450);
                    B(0,1410,Kind.Warden);B(3,1118,Kind.Climber);B(4,432,Kind.Tracker);B(6,222,Kind.Guard);B(5,1444);
                    P(1,126);P(8,1530);T(0,886,Hazard.Laser);T(3,1376,Hazard.Press);T(5,1101);Exit=823;ExitDeck=7;break;
                default: throw new ArgumentOutOfRangeException(nameof(n));
            }
            switch(n){
                case 3: Link(5,144,392);break;
                case 7: Link(6,1503,1160);break;
                case 9: Link(6,142,701);break;
                case 10: Link(8,1520,1203);break;
            }
            // Maintenance ladders sit outside the patrol network. Append so old ladder indices stay valid.
            PatrolRoutes=Ladders.Count;
            switch(n){
                case 2:L(948,3,2);break;
                case 3:L(930,6,4);break;
                case 5:L(718,4,3);break;
                case 6:L(530,6,4);break;
                case 7:L(869,5,3);break;
                case 8:L(1421,8,5);break;
                case 9:L(1094,4,2);break;
                case 10:L(940,7,5);break;
            }
            CacheDeck=new[]{1,6,4,2,3,6,4,5,1,4}[n-1];
            CacheX=new[]{840,221,1450,328,1330,452,285,1480,156,165}[n-1];
        }
    }
}
