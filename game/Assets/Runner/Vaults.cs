using System;
using System.Collections.Generic;
using static EchoHeist.RunnerGame;

namespace EchoHeist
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

    [Serializable] public sealed class LayoutEdit {
        public string kind;
        public int index,x;
    }
    [Serializable] public sealed class CourseRow {
        public int left,right,ladder,crystal,hazard,guard,surface;
    }
    [Serializable] public sealed class VaultLayout {
        // Format 1 creates an independent practice or tournament course. The base
        // campaign, its saved progress and the competitive rules stay untouched.
        public int format,theme,start,gate,dashMs,echoMs;
        // Format 2 specifies ordered district crossings. One bit per crossing.
        public string plan;
        public int pulses,patrols;
        // Optional Build 36 challenge recipe per crossing. No downloaded code.
        public int[] acts,risks,tools;
        internal Chapter Director(int level) {
            if((acts?.Length??0)==0 && (risks?.Length??0)==0 && (tools?.Length??0)==0)return null;
            if(format!=2 || level<=10 || level>Vault.Count || string.IsNullOrEmpty(plan) ||
                plan.Length>7 || acts?.Length!=plan.Length || risks?.Length!=plan.Length || tools?.Length!=plan.Length)
                throw new ArgumentException("Incomplete encounter plan.");
            var baseRow=CampaignBook.Get(level);
            var sequence=new Beat[plan.Length];
            for(int i=0;i<sequence.Length;i++){
                int source=acts[i]/100, index=acts[i]%100-1;
                if(source<=10 || source>Vault.Count || CampaignBook.Get(source).Region!=baseRow.Region ||
                    index<0 || index>=CampaignBook.Get(source).Rooms.Length ||
                    risks[i]<0 || risks[i]>(int)Threat.Crush || tools[i]<1 || tools[i]>(int)Gift.Frost)
                    throw new ArgumentException("Invalid encounter.");
                var beat=CampaignBook.Get(source).Rooms[index];
                sequence[i]=new Beat(beat.Action,(Threat)risks[i],(Gift)tools[i],beat.Name);
            }
            return new Chapter(level,baseRow.Region,baseRow.Target,baseRow.Boss && sequence.Length>=3,sequence);
        }
        public CourseRow[] rows;
        public LayoutEdit[] edits=Array.Empty<LayoutEdit>();
        public void Apply(Vault map){
            if(map.Rooms!=null && (format!=0 || edits?.Length!=0))throw new ArgumentException("District geometry is fixed.");
            if(edits==null || edits.Length>32)throw new ArgumentException("Up to 32 edits are supported.");
            if(format!=0){
                if(format!=1 || edits.Length!=0)throw new ArgumentException("Unknown course format.");
                map.BuildCourse(this);return;
            }
            var used=new HashSet<string>();
            foreach(var edit in edits){
                if(edit==null || edit.index<0 || edit.x<0 || edit.x>1672 || !used.Add(edit.kind+"-"+edit.index))
                    throw new ArgumentException("Invalid or repeated edit.");
                int i=edit.index,x=edit.x;
                switch(edit.kind){
                    case "crystal":
                        if(i>=map.Gems.Count || !map.Deck[map.Gems[i].Floor].Covers(x))throw new ArgumentException("Crystal must touch its deck.");
                        map.Gems[i]=new Gem(x,map.Gems[i].Floor);break;
                    case "ladder":
                        if(i>=map.Ladders.Count)throw new ArgumentException("Unknown ladder.");
                        var l=map.Ladders[i];
                        if(!map.Deck[l.Top].Covers(x)||!map.Deck[l.Bottom].Covers(x))throw new ArgumentException("Both ladder ends need support.");
                        map.Ladders[i]=new Ladder(x,l.Top,l.Bottom);break;
                    case "hazard":
                        if(i>=map.Traps.Count || !map.Deck[map.Traps[i].Deck].Covers(x))throw new ArgumentException("Hazard must touch its deck.");
                        var trap=map.Traps[i];map.Traps[i]=new Trap(x,trap.Deck,trap.Type);break;
                    case "left": case "right":
                        if(i>=map.Deck.Count || i==map.Lift || i==map.LeftFloor || i==map.RightFloor)throw new ArgumentException("Foundation and lift edges are fixed.");
                        var d=map.Deck[i];float left=edit.kind=="left"?x:d.L,right=edit.kind=="right"?x:d.R;
                        if(right-left<88)throw new ArgumentException("Platform is too narrow.");
                        map.Deck[i]=new Floor(left,right,d.Y,d.Surface);break;
                    default:throw new ArgumentException("Unknown layout element.");
                }
            }
        }
    }

    public sealed partial class Vault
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
        public static readonly int[] Par={40,52,62,68,76,84,94,104,112,128};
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
        // Existing deck IDs stay stable for saves. Each pair of successive waypoints
        // defines the run along a terrace, starting at the old vault portal.
        public int BaseDecks,BaseLadders,BaseBots,Roof,Beacon,Relay=-1,RelayX,Stash,StashX,Bypass=-1,Entry,Rows;
        public float Left=35,Right=1637,Bottom=914,Top;
        public int[] Spine;
        public int LeftFloor,RightFloor;
        // Additional routes are appended after all v6 indices, including patrol lanes.
        public int CacheLadder;
        public Ladder CacheRoute => Ladders[CacheLadder];
        void EscapeRoutes(int n){
            CacheLadder=Ladders.Count;
            // Climb from the opposite wing, or follow the original gate. In both
            // cases all switches, crystals and mandatory links are required.
            switch(n){
                case 1:L(493,Entry,2);break;
                case 2:L(238,Entry,6);break;
                case 3:L(345,Entry,5);break;
                case 4:L(1160,Entry,5);break;
                case 5:L(510,Entry,4);break;
                case 6:L(587,Entry,6);break;
                case 7:L(1318,Entry,6);break;
                case 8:L(367,Entry,6);break;
                case 9:L(579,Entry,6);break;
                case 10:L(1442,Entry,8);break;
            }
            // The maintenance balcony occupies Entry+1. These ladders let a
            // cache carrier choose a different side of the skyline after entry.
            int DeckAt(int row)=>row==0?Entry:Entry+row+1;
            void Cut(int x,int from,int to)=>L(x,DeckAt(to),DeckAt(from));
            switch(n){
                case 2:Cut(1325,0,1);break;
                case 3:Cut(1122,0,1);break;
                case 4:Cut(1160,0,1);break;
                case 5:Cut(957,1,2);break;
                case 6:Cut(505,2,4);break;
                case 7:Cut(525,3,5);break;
                case 8:Cut(1060,4,6);break;
                case 9:Cut(557,4,6);break;
                case 10:Cut(943,5,7);Cut(1177,8,9);break;
            }
        }
        static readonly int[][] Skyline={
            new[]{742},
            new[]{657,1304},
            new[]{462,1184,327},
            new[]{984,1376,570},
            new[]{722,205,1020,1480},
            new[]{366,923,1450,691,220},
            new[]{1036,1478,782,297,986,1432},
            new[]{871,204,711,1378,580,234,1120},
            new[]{548,1130,1496,798,240,1274,629,161},
            new[]{216,914,1484,644,242,1170,1480,762,293,1304}
        };
        void Extend(int n){
            BaseDecks=Deck.Count;BaseLadders=Ladders.Count;BaseBots=Bots.Count;
            RightFloor=n==4?1:0;
            // Side walls respect the outer walkable lower deck, including the molten dock.
            Spine=Skyline[n-1];Rows=Spine.Length;
            int from=ExitDeck,x=Exit,alt=-1;
            for(int row=0;row<Rows;row++){
                int next=Spine[row],y=-34-row*228,idx=Deck.Count;
                int l=Math.Max(23,Math.Min(x,next)-133),r=Math.Min(1649,Math.Max(x,next)+133);
                if(row==0){l=23;r=1649;Entry=idx;}
                if(row==1){l=Math.Min(l,244);r=Math.Max(r,1428);}
                if(row>1 && row%3==2){if(x<next)l=38;else r=1634;}
                if(alt>0){l=Math.Min(l,alt-62);r=Math.Max(r,alt+62);}
                Surface surface=Surface.Steel;
                if(row>0 && row<Rows-1){
                    if(n==5 || n==9 && row==3)surface=Surface.Ice;
                    if(n==6 || n==10 && row==5)surface=x<next?Surface.Right:Surface.Left;
                    if((n==8 || n==10) && row==2)surface=Surface.Phase;
                    if(n==7 && row==3 || n==9 && row==5)surface=Surface.Rail;
                }
                F(l,r,y,surface);
                L(x,idx,from);
                if(alt>0){L(alt,idx,from);alt=-1;}
                if(row==0){
                    StashX=x>836?158:1514; Stash=idx;
                    if(n>=2){
                        // The outlying maintenance bay has a return ladder and a guarded jewel.
                        int bx=x>836?324:1348;
                        int by=y-114;
                        Stash=Deck.Count;
                        F(x>836?50:1250,x>836?422:1622,by);
                        L(bx,Stash,idx);
                        if(n>=3)B(Stash,bx,Kind.Guard);
                        alt=(x+next)/2;
                        if(Math.Abs(alt-(Exit>836?1252:420))<104)alt+=Exit>836?-165:165;
                    }
                }
                if(row==1 && n>=3){
                    // A recording on the lower violet pad powers the upper express ladder.
                    Bypass=Ladders.Count;
                    L(Exit>836?1252:420,idx,Entry);
                }
                if(row==Rows/2 && n>=3){Relay=idx;RelayX=next;}
                if(row>0 && row<Rows-1 && n>=4 && Math.Abs(x-next)>360 && (row%3==1 || n==4))
                    T(idx,(x+next)/2,n==4?Hazard.Arc:n==6?Hazard.Press:Hazard.Laser);
                if(row>1 && row<Rows-1 && row%3==0) B(idx,(x+next)/2,Kind.Guard);
                if(row>1 && row<Rows-1 && row%2==0 && surface!=Surface.Phase)
                    alt=x+(next-x)*2/3;
                Roof=from=idx;x=next;
            }
            Beacon=x;Top=Deck[Roof].Y-288;
        }
        public bool Custom;
        public float DashDelay=DashWait,EchoDelay=EchoWait;
        internal void BuildCourse(VaultLayout plan){
            void Require(bool ok){if(!ok)throw new ArgumentException("Invalid field course.");}
            Require(plan.rows!=null && plan.rows.Length>=2 && plan.rows.Length<=5);
            Require(plan.theme==1 || plan.theme==3 || plan.theme==4);
            Require(plan.start>=75 && plan.start<=1597 && plan.dashMs>=600 && plan.dashMs<=3500 && plan.echoMs>=3600 && plan.echoMs<=9000);
            Custom=true;Theme=plan.theme;Start=plan.start;Exit=plan.gate;Ground=LeftFloor=RightFloor=0;
            DashDelay=plan.dashMs/1000f;EchoDelay=plan.echoMs/1000f;
            Deck.Clear();Ladders.Clear();Gems.Clear();Bots.Clear();Traps.Clear();Plates.Clear();
            Lift=LinkDeck=Bridge=Relay=Bypass=-1;
            for(int i=0;i<plan.rows.Length;i++){
                var row=plan.rows[i];Require(row!=null && row.left>=0 && row.right<=1672 && row.right-row.left>=240);
                Require(i>0 || row.left==0 && row.right==1672 && row.ladder==0);
                Require(row.surface>=0 && row.surface<=3);
                bool On(int x)=>x>=row.left+48 && x<=row.right-48;
                Require(On(row.crystal));
                F(row.left,row.right,820-i*168,(Surface)row.surface);
                G(i,row.crystal);
                if(i>0){
                    Require(On(row.ladder) && Deck[i-1].Covers(row.ladder-32) && Deck[i-1].Covers(row.ladder+32));
                    L(row.ladder,i,i-1);
                }
                if(row.hazard!=0){Require(On(row.hazard) && (i>0 || Math.Abs(Start-row.hazard)>180));T(i,row.hazard);}
                if(row.guard!=0){Require(On(row.guard) && (i>0 || Math.Abs(Start-row.guard)>250));B(i,row.guard,Kind.Guard);}
            }
            ExitDeck=Deck.Count-1;Require(Deck[ExitDeck].Covers(Exit-48)&&Deck[ExitDeck].Covers(Exit+48));
            PatrolRoutes=Ladders.Count;Extend(1);
            CacheDeck=0;CacheX=Start<836?1550:122;
            CacheLadder=Ladders.Count;L( (int)(Deck[ExitDeck].L+Deck[ExitDeck].R)/2,Entry,ExitDeck);
        }
        public Vault(int n,VaultLayout district=null)
        {
            if(n>10){BuildDistrict(n,district);return;}
            if(district!=null)throw new ArgumentException("District route requires vault 11-50.");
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
            Extend(n);EscapeRoutes(n);
            CacheDeck=new[]{1,6,4,2,3,6,4,5,1,4}[n-1];
            CacheX=new[]{840,221,1450,328,1330,452,285,1480,156,165}[n-1];
        }
    }
}
