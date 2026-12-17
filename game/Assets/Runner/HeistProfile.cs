using System;

namespace EchoHeist
{
    [Serializable]
    public sealed partial class HeistProfile
    {
        public int Unlocked=1, Mode=1, Suit, LastDay, DailyBest, Clears, Clean, Medals, DailyClears;
        public int Credits,Stamp, LastPaid=-1, Week=-1, Leg, WeeklyPoints, Owned, Reach, Opacity=2, Sensitivity=1;
        public int[] Gear=new int[6];
        public bool Race=true, Wide, Shake=true;
        public int Season;
        public long IntroMask,Caches,Contracts;
        // One claim per UTC day. Competition rewards are based on server-verified finishes.
        public int CheckDay=-1,LoginChain,EventWeek=-1,EventMask,Style,Styles;
        public static readonly string[] Looks={"Locker","Afterglow","Sea glass","Ultraviolet","Solar flare","Blue shift","Firefly","Neon fox","Pearl diver","Cinder knight","Nightwing","Eclipse"};
        public static readonly int[] Tints={0,0xff5984,0x46ffbe,0xbd84ff,0xffa947,0x5acaff,0xdaff54,0xff73ac,0x50edeb,0xff8634,0xa5ff70,0xffda83};
        public static readonly string[] Festivals={"SOLAR CIRCUIT","BLUE HOUR","FIREFLY NIGHTS"};
        public bool OwnStyle(int i)=>i==0 || i>0 && i<Looks.Length && (i>=7?Mastered(i-7):(Styles&(1<<i))!=0);
        public bool Wear(int i){
            if(i<0||i>=Looks.Length)return false;
            if(!OwnStyle(i)){
                if(i>2||Credits<i*100)return false;
                Credits-=i*100;Styles|=1<<i;
            }
            Style=i;return true;
        }
        // Offline goals only award device-local credits. Never use them as proof
        // for a leaderboard entry, premium entitlement or financial transaction.
        public int GoalPool,GoalDay=-1,GoalBits,SwapSlot=-1,GoalRewardDay=-1;
        public static readonly string[] GoalNames={
            "Build a chain of four","Collect the hidden cache","Beat the target time",
            "Stun a patrol","Escape without damage","Use an Echo","Find the rooftop stash","Use one dash or less","Deflect a sentinel","Finish without an alarm","Use Echo and beat par"};
        public int GoalAt(int day,int slot){
            int pool=day==GoalDay && GoalPool==0?8:GoalNames.Length;
            int index=(day*5+slot*3)%pool;
            return day==GoalDay && SwapSlot==slot?(day*5+1)%pool:index;
        }
        public int GoalsOn(int day)=>GoalDay==day?GoalBits:0;
        bool StartGoals(int day){
            if(day<0 || day<GoalDay)return false;
            if(day>GoalDay){GoalPool=GoalNames.Length;GoalDay=day;GoalBits=0;SwapSlot=-1;}
            return true;
        }
        public bool SwapGoal(int day,int slot){
            if(slot<0 || slot>2 || !StartGoals(day) || SwapSlot>=0 || (GoalBits&(1<<slot))!=0 || Bits(GoalBits)>=2)return false;
            SwapSlot=slot;
            return true;
        }
        public static bool GoalMet(RunnerGame g,int goal){
            switch(goal){
                case 0:return g.PeakChain>=4;
                case 1:return g.Secret;
                case 2:return g.Clock<=g.Target;
                case 3:return g.Stuns>0;
                case 4:return g.Hits==0;
                case 5:return g.Replays>0;
                case 6:return g.Bounty;
                case 8:return g.Deflections>0;
                case 9:return !g.Detected && g.Alarms==0;
                case 10:return g.Replays>0 && g.Clock<=g.Target;
                default:return g.Dashes<=1;
            }
        }
        public int RecordGoals(RunnerGame g,int day){
            if(!g.Won || g.Continued || g.Failed || g.Daily && g.Day!=day ||
                g.Weekly && WeekOf(g.Day)!=WeekOf(day) || !StartGoals(day))return 0;
            for(int i=0;i<3;i++)if(GoalMet(g,GoalAt(day,i)))GoalBits|=1<<i;
            if(Bits(GoalBits)<2 || GoalRewardDay>=day)return 0;
            GoalRewardDay=day;
            Credits+=40;
            return 40;
        }
        public static int VisitPrize(int visits)=>visits%7==0?100:10+5*((visits-1)%7);
        public int CheckIn(int day,int verifiedStreak=0){
            if(day<=CheckDay)return 0;
            LoginChain=verifiedStreak>0?verifiedStreak:LoginChain+1;
            CheckDay=day;
            int prize=VisitPrize(LoginChain);
            Credits+=prize;return prize;
        }
        // Keep noncompetitive local participation distinct from verified runs.
        // Both paths share the claim mask so reconnecting cannot grant a prize twice.
        public int LocalWeek=-1,LocalSeason=-1;
        public long LocalWins,LocalClean,LocalEchoes,LocalDistricts;
        public int RecordLocalEvent(RunnerGame g,int day){
            int week=WeekOf(day),month=week/4;
            if(!g.Won || g.Failed || g.Continued || day<0 || week<LocalWeek || month<LocalSeason ||
                g.Daily && day!=g.Day || g.Weekly && week!=WeekOf(g.Day))return 0;
            if(week!=LocalWeek){LocalWeek=week;Clear(WonFlag|CleanFlag|EchoFlag);LocalWins=LocalClean=LocalEchoes=0;}
            if(month!=LocalSeason){LocalSeason=month;Clear(MonthFlag);LocalDistricts=0;}
            if(g.Level>50)Mark(g.Level-1,WonFlag|MonthFlag|(g.Hits==0?CleanFlag:0)|(g.Replays>0?EchoFlag:0));
            long bit=g.Level<=50?1L<<(g.Level-1):0;
            LocalWins|=bit;
            if(g.Hits==0)LocalClean|=bit;
            if(g.Replays>0)LocalEchoes|=bit;
            LocalDistricts|=bit;
            return EventRewards(week,Bits(LocalWins)+Extras(WonFlag),Bits(LocalClean)+Extras(CleanFlag),Bits(LocalEchoes)+Extras(EchoFlag),Bits(LocalDistricts)+Extras(MonthFlag));
        }
        public int EventRewards(int week,int wins,int clean,int echoes,int month){
            if(week<EventWeek)return 0;
            if(week>EventWeek){EventWeek=week;EventMask=0;}
            int mask=(wins>=3?1:0)|(clean>=1?2:0)|(echoes>=2?4:0);
            int prize=Bits(mask & ~EventMask)*40;
            EventMask|=mask;Credits+=prize;
            if(EventMask==7)Styles|=1<<3;
            if(month>=6)Styles|=1<<(4+week/4%3);
            return prize;
        }
        public int[] LegacyBest,LegacyRuns,LegacyTimes,LegacyRoutes,LegacyMillis;
        public void NewSeason(){
            if(Season>=7)return;
            if(Season==6){
                PriorBest=Best;PriorTimes=Times;PriorRuns=Runs;PriorRoutes=Routes;PriorMillis=Millis;PriorDaily=DailyBest;
                if(Leg>0 && Leg<3 && RelayVersion<CampaignBook.Revision){
                    LastRelay=Leg;LastRelayPoints=WeeklyPoints;LastRelayWeek=Week;
                    Leg=WeeklyPoints=0;
                }
            }else
            if(Clears>0 || Array.Exists(Runs,x=>x>0)){
                LegacyBest=Best;LegacyTimes=Times;LegacyRuns=Runs;LegacyRoutes=Routes;LegacyMillis=Millis;
            }
            Times=new int[Vault.Count*3];
            Best=new int[Vault.Count*3];Runs=new int[15];Routes=new int[15];Millis=new int[15];
            DailyBest=0;Season=7;
        }
        // Per-control size, opacity, response, distance from side and vertical position.
        // Store positions relative to the safe edge so layouts survive aspect changes and mirroring.
        public int[] Touch;
        public void InitTouch(bool reset=false){
            if(!reset && Touch!=null && Touch.Length==20 && TouchValid())return;
            if(reset){Fixed=false;Large=false;Opacity=2;Sensitivity=1;Reach=0;}
            Touch=new int[20];
            for(int i=0;i<4;i++){
                int n=i*5;
                Touch[n]=Large?114:100;
                Touch[n+1]=55+19*Opacity;
                Touch[n+2]=i==0?75+25*Sensitivity:100;
                Touch[n+3]=(i==0?168:i==1?144:i==2?384:229)+Reach*33;
                Touch[n+4]=(i==0?773:i==1?797:i==2?830:568)-Reach*36;
                Confine(i);
            }
        }
        public float ControlRadius(int i)=>(i==0?128:i==1?86:70)*Touch[i*5]*.01f;
        public float HitRadius(int i)=>ControlRadius(i)+18+(Touch[i*5+2]-100)*.30f;
        public void Confine(int i){
            int n=i*5, margin=(int)Math.Ceiling(ControlRadius(i))+14;
            Touch[n+3]=Math.Max(margin,Math.Min(539-margin,Touch[n+3]));
            Touch[n+4]=Math.Max(320+margin,Math.Min(941-margin,Touch[n+4]));
        }
        public bool TouchValid(){
            for(int i=0;i<4;i++){
                int n=i*5;
                if(Touch[n]<80 || Touch[n]>135 || Touch[n+1]<30 || Touch[n+1]>100 || Touch[n+2]<50 || Touch[n+2]>150)return false;
                float r=ControlRadius(i)+13;
                if(Touch[n+3]<r || Touch[n+3]>539-r || Touch[n+4]<320+r || Touch[n+4]>941-r)return false;
                for(int j=1;j<i;j++){
                    float dx=Touch[n+3]-Touch[j*5+3],dy=Touch[n+4]-Touch[j*5+4],gap=ControlRadius(i)+ControlRadius(j)+9;
                    if(dx*dx+dy*dy<gap*gap)return false;
                }
            }
            return true;
        }
        public bool TryLayout(int i,int percent,int x,int y){
            int n=i*5,old=Touch[n],ox=Touch[n+3],oy=Touch[n+4];
            Touch[n]=percent;Touch[n+3]=x;Touch[n+4]=y;Confine(i);
            if(TouchValid())return true;
            Touch[n]=old;Touch[n+3]=ox;Touch[n+4]=oy;return false;
        }
        public bool SetLarge(bool large){
            int[] original=(int[])Touch.Clone();
            for(int i=0;i<4;i++){Touch[i*5]=large?114:100;Confine(i);}
            if(!TouchValid()){Touch=original;return false;}
            Large=large;return true;
        }
        // Completion is derived from the existing save, including pre-1.3 runs.
        public int Pin, Favorite;
        public const long Full=(1L<<50)-1;
        // Preserve old record slots 0..29 and the first ten earned cosmetics.
        public static int Slot(int mode,int n)=>n<50?n/10*30+mode*10+n%10:3*n+mode;
        public bool NeonComplete=>Array.IndexOf(Stars,0,0,10)<0;
        public bool NeonPerfect {
            get {
                if((Caches&1023)!=1023 || (Contracts&1023)!=1023)return false;
                for(int i=0;i<10;i++)if(Stars[i]!=3)return false;
                return true;
            }
        }
        public int RelayVersion;
        bool ExpandProgress(){
            // An unfinished relay cannot mix legs from different schedules.
            // Completed weeks stay claimed. Never change earned balances.
            if(RelayVersion<8 && Leg>0 && Leg<3)Leg=WeeklyPoints=0;
            // Early cloud clients omitted untouched arrays. Deserialization then
            // supplies current-sized empty defaults beside the old 30 scores.
            if(Best?.Length==30 && Unlocked>=1 && Unlocked<=10 &&
               (Stars?.Length==10 || Stars?.Length==Vault.Count && Array.TrueForAll(Stars,v=>v==0)) &&
               (Times?.Length==30 || Times?.Length==Vault.Count*3 && Array.TrueForAll(Times,v=>v==0))){
                Array.Resize(ref Stars,Vault.Count); Array.Resize(ref Best,Vault.Count*3); Array.Resize(ref Times,Vault.Count*3);
                if(NeonComplete)Unlocked=11;
            }
            if(Stars?.Length<Vault.Count)ExtendStorage(Vault.Count);
            return ValidFinds() && Stars?.Length==Vault.Count && Best?.Length==Vault.Count*3 && Times?.Length==Vault.Count*3 &&
                Unlocked>=1 && Unlocked<=Vault.Count && ((Caches|Contracts|LocalWins|LocalClean|LocalEchoes|LocalDistricts)&~Full)==0;
        }
        public bool Complete => Array.IndexOf(Stars,0)<0;
        public bool Perfect => Complete && Total==CampaignBook.StarTotal && CacheTotal==Vault.Count && ContractTotal==Vault.Count;
        public static int Bits(long mask){int n=0;for(;mask>0;mask&=mask-1)n++;return n;}
        public int Progress => Total+CacheTotal+ContractTotal;
        public string Rank => Perfect?"PHANTOM":Complete?"VAULT ACE":Progress>=200?"SUNKEEPER":Progress>=150?"STAR RIDER":Progress>=100?"WIND DANCER":Progress>=65?"TIDECALLER":Progress>=40?"SPECTER":Total>=12?"INFILTRATOR":Total>=3?"RUNNER":"RECRUIT";
        public string Title => Pin>0 && Pin<=Badges.Length && (Medals&(1<<(Pin-1)))!=0?Badges[Pin-1].ToUpperInvariant():Rank;
        public int Pursuit {
            get {
                if(!Complete)return Next;
                for(int i=0;i<Vault.Count;i++)if(!Paid(i))return i+1;
                for(int i=0;i<Vault.Count;i++)if(!Cached(i))return i+1;
                for(int i=0;i<Vault.Count;i++)if(Stars[i]<3)return i+1;
                return Vault.Count;
            }
        }
        public static readonly string[] Brief=Vault.Expand(new[]{
            "Collect five crystals in a chain","Power the optional Echo bridge","Link the pads and find the cache",
            "Ride out in 62 seconds or less","Stun two different patrols","Beat the clock with no damage",
            "Link the pads and use three echoes","Escape in 84 seconds or less","Link the pads and stun two patrols","Escape the Warden with three stars"},r=>r.Contract);
        public static bool Mission(RunnerGame g){
            if(g.Level>10){
                switch(g.Level){
                    case 11:case 18:case 21:case 31:case 41:return g.Dashes==0;
                    case 12:case 14:case 22:case 25:case 32:case 35:case 43:return g.Secret;
                    case 17:case 27:case 37:case 47:return g.Secret && g.Clock<=g.Target;
                    case 24:case 33:case 44:return g.Clock<=g.Target;
                    case 15:case 19:case 26:case 29:case 30:case 36:case 39:case 40:case 46:case 49:case 50:return g.Stars==3;
                    default:return g.Hits==0;
                }
            }
            switch(g.Level){
                case 1:return g.PeakChain>=5;
                case 2:return g.Linked;
                case 3:return g.Linked && g.Secret;
                case 4:return g.Clock<=62;
                case 5:return g.Stuns>=2;
                case 6:return g.Stars==3;
                case 7:return g.Linked && g.Replays>=3;
                case 8:return g.Clock<=84;
                case 9:return g.Linked && g.Stuns>=2;
                default:return g.Stars==3;
            }
        }
        public void SaveLook(){
            Favorite=1<<24;
            for(int i=0;i<6;i++) Favorite|=Equipped(i)<<(i*4);
        }
        public bool Recall(){
            if((Favorite&(1<<24))==0)return false;
            for(int i=0;i<6;i++){
                int choice=(Favorite>>(i*4))&15;
                if(choice>=Count[i] || !Own(i,choice))return false;
            }
            for(int i=0;i<6;i++)Equip(i,(Favorite>>(i*4))&15);
            return true;
        }
        public bool Audio=true, Buzz=true, Mirror, Assist, Saver, Trained, Large, Fixed, Reduced;
        public int[] Best=new int[Vault.Count*3], Stars=new int[Vault.Count], Times=new int[Vault.Count*3];
        public int[] Runs=new int[15], Routes=new int[15], Millis=new int[15];
        public int Total { get { int n=0; foreach(int v in Stars) n+=v; return n; } }
        public int Suits => Total>=20?4:Total>=10?3:Total>=3?2:1;
        public bool Valid => ExpandProgress() && GoalBits>=0 && GoalBits<8 && SwapSlot>=-1 && SwapSlot<=2 && OwnStyle(Style) && LoginChain>=0 && LoginChain<=1000000 && EventMask>=0 && EventMask<8 && Mode>=0 && Mode<=2 && Runs?.Length==15 && Routes?.Length==15 &&
            Millis?.Length==15 && Gear?.Length==6 && Suit>=0 && Suit<6 && Own(0,Suit) && ValidKit();
        public static readonly string[] Modes={"EASY","NORMAL","EXPERT"};
        public static readonly string[] Badges={"First extraction","Clean getaway","Chain reaction","Misdirection","Quick hands","Against the clock","Master thief","Perfect score","Twin signal","Collector","Full manifest","Silent route","Ghost story","Diversion","Against the odds","Grounded","Under par","No shortcuts","Overtime","Seven mornings","Relay crew","Last light","Master of disguise","Perfect ten",
            "Signal breaker","Deep silence","Cold forged","Cloud dancer","First light","Parry","Untouchable"};
        public static readonly string[] Goals={"Clear a vault","Take no damage","Chain five crystals","Use an echo and escape","Beat a target time","Win a daily heist","Clear Chrono Core","Earn 30 stars","Synchronize a pair of violet pads","Find a hidden cache","Find 10 caches","Escape without raising an alert","Project three echoes in one escape","Lure two patrols in one escape","Win on Expert","Escape without jumping","Finish 20% faster than target","Escape without a dash","Meet a daily bonus goal","Complete seven daily heists","Finish the weekly relay","Beat Chrono Core on Expert","Own an upgrade in every category","Make 10 clean escapes",
            "Bring down the Watch in vault 10","Outswim Leviathan in vault 20","Quench the Brass King in vault 30",
            "Escape Nightwing in vault 40","Defeat the Mirror in vault 50","Reflect a strike and escape","Deflect twice in one clean escape"};
        public static int Today => HeistRules.Today;
        public static int WeekOf(int day)=>(day+2)/7; // Monday, UTC
        public static readonly int[] Count={6,5,5,5,5,4};
        public static readonly int[] Payout={40,60,0,80,0,100,0};
        public static readonly int[] Track={-1,-1,4,-1,17,-1,9};
        public int Equipped(int slot)=>slot==0?Suit:Gear[slot];
        public bool Gift(int s,int i)=>s==2 && i==4 || s==3 && i==4 || s==4 && i>=3 || s==5 && i==3;
        public bool Own(int slot,int i){
            if(Gift(slot,i))return slot==2?NeonComplete:slot==3?(Medals&(1<<20))!=0:slot==5?NeonPerfect:i==3?Bits(Contracts)>=5:Bits(Contracts)>=10;
            return i==0 || slot==0 && i<Suits || (Owned & (1<<(slot*5+i)))!=0;
        }
        public int Cost(int slot,int i)=>Gift(slot,i) || slot==0 && i<4 || Array.IndexOf(Track,slot*5+i)>=0?0:50+i*25;
        bool ValidKit(){
            for(int i=1;i<6;i++)if(Gear[i]<0 || Gear[i]>=Count[i] || !Own(i,Gear[i]))return false;
            return Stamp>=0 && Stamp<7 && Leg>=0 && Leg<=3 && Reach>=0 && Reach<=2 &&
                Opacity>=0 && Opacity<=2 && Sensitivity>=0 && Sensitivity<=2;
        }
        public bool Equip(int slot,int index)
        {
            if(slot<0 || slot>=Count.Length || index<0 || index>=Count[slot])return false;
            if(!Own(slot,index)){
                int cost=Cost(slot,index);
                if(cost==0 || Credits<cost)return false;
                Credits-=cost; Owned|=1<<(slot*5+index);
            }
            if(slot==0)Suit=index;else Gear[slot]=index;
            bool set=true;
            for(int s=0;s<6;s++){
                bool ok=false;for(int i=1;i<Count[s];i++)ok|=Own(s,i);
                set&=ok;
            }
            if(set)Medals|=1<<22;
            return true;
        }
        public int Next { get { for(int i=0;i<Vault.Count;i++) if(Stars[i]==0)return i+1;return Vault.Count; } }
        public void Record(RunnerGame g)
        {
            if(!g.Won || g.Failed) return;
            int n=g.Level-1, id=Slot(g.Mode,n), time=(int)Math.Round(g.Clock*1000);
            // A recovered campaign escape advances the story exactly once. It cannot
            // improve a record, contract, badge, paid grant or online leaderboard.
            if(g.Continued){
                if(g.Daily || g.Weekly || g.Lives<0 || g.Mode!=1)return;
                Unlocked=Math.Max(Unlocked,Math.Min(Vault.Count,g.Level+1));
                if(Stars[n]==0){Stars[n]=1;Credits+=30;}
                return;
            }
            int before=Medals;
            if(g.Weekly){
                int week=WeekOf(g.Day);
                if(week<Week || g.Level!=HeistRules.WeeklyVault(week,g.Leg) || g.Leg!=(Week==week?Leg:0) || g.Leg>=3)return;
                if(Week!=week){ Leg=WeeklyPoints=0; Week=week; }
                RelayVersion=HeistRules.Version;WeeklyPoints+=g.Score;
                if(++Leg==3){Credits+=150;Medals|=1<<20;}
            }
            else if(g.Daily)
            {
                if(g.Day>LastPaid){
                    int item=Track[Stamp];
                    Credits+=Payout[Stamp]+(item>=0 && (Owned&(1<<item))!=0?120:0);
                    if(item>=0)Owned|=1<<item;
                    Stamp=(Stamp+1)%7;LastPaid=g.Day;
                }
                if(LastDay>g.Day)return;
                if(LastDay!=g.Day) { DailyBest=0; DailyClears++; }
                LastDay=g.Day; DailyBest=Math.Max(DailyBest,g.Score);
            }
            else
            {
                Unlocked=Math.Max(Unlocked,Math.Min(Vault.Count,g.Level+1));
                if(!Paid(n) && Mission(g)){
                    if(n<50)Contracts|=1L<<n;else Mark(n,ContractFlag);
                    Credits+=50;
                }
                Discover(g,n);
                Credits+=Math.Max(0,g.Stars-Stars[n])*30;
                Stars[n]=Math.Max(Stars[n],g.Stars);
                if(g.RuleSet<CampaignBook.Revision && Season>=7){
                    if(HasArchive && id<PriorBest.Length){
                        PriorBest[id]=Math.Max(PriorBest[id],g.Score);
                        if(PriorTimes[id]==0 || time<PriorTimes[id])PriorTimes[id]=time;
                    }
                    return;
                }
                Best[id]=Math.Max(Best[id],g.Score);
                if(Times[id]==0 || time<Times[id]) Times[id]=time;
                int end=g.Mode*5+5;
                for(int i=end-5;i<end;i++)
                {
                    if(g.Score<Runs[i] || g.Score==Runs[i] && time>=Millis[i]) continue;
                    for(int j=end-1;j>i;j--){ Runs[j]=Runs[j-1];Routes[j]=Routes[j-1];Millis[j]=Millis[j-1]; }
                    Runs[i]=g.Score;Routes[i]=g.Level;Millis[i]=time;break;
                }
            }
            Clears++; Medals|=1;
            if(g.Hits==0){ Clean++; Medals|=2; }
            if(g.PeakChain>=5) Medals|=4;
            if(g.Replays>0) Medals|=8;
            if(g.Clock<=g.Target) Medals|=16;
            if(g.Daily) Medals|=32;
            if(g.Level==10 && !g.Daily && !g.Weekly) Medals|=64;
            if(Total>=30) Medals|=128;
            if(g.Linked)Medals|=1<<8;
            if(g.Secret){
                if(!Cached(n))Credits+=40;
                if(n<50)Caches|=1L<<n;else Mark(n,CacheFlag);
                Medals|=1<<9;
            }
            if(Bits(Caches)>=10)Medals|=1<<10;
            if(!g.Detected)Medals|=1<<11;
            if(g.Replays>=3)Medals|=1<<12;
            if(g.Lures>=2)Medals|=1<<13;
            if(g.Mode==2)Medals|=1<<14;
            if(g.Jumps==0)Medals|=1<<15;
            if(g.Clock<=g.Target*.8f)Medals|=1<<16;
            if(g.Dashes==0)Medals|=1<<17;
            if(g.Daily && HeistRules.Meets(g,HeistRules.Challenge(g.Day)))Medals|=1<<18;
            if(DailyClears>=7)Medals|=1<<19;
            if(g.Level==10 && g.Mode==2)Medals|=1<<21;
            if(Clean>=10)Medals|=1<<23;
            if(g.Finale && g.Zone<5 && !g.Weekly && !g.Daily)Medals|=1<<(24+g.Zone);
            if(g.Deflections>0)Medals|=1<<29;
            if(g.Deflections>=2 && g.Hits==0)Medals|=1<<30;
            for(int b=0;b<Badges.Length;b++)if(((Medals^before)&(1<<b))!=0)Credits+=15;
        }
    }
}
