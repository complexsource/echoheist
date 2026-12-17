using System;

namespace EchoHeist
{
    // Units match the authored 1672 x 941 landscape composition. Y grows down.
    [Serializable]
    public sealed partial class RunnerGame
    {
        public const float Step = 1f/60, EchoWait = 5, DashWait = 1.1f;
        public readonly struct Floor
        {
            public readonly float L, R, Y;
            public readonly Surface Surface;
            public Floor(float left,float right,float top,Surface surface=Surface.Steel) { Surface=surface; L=left; R=right; Y=top; }
            public bool Covers(float x) => x>=L && x<=R;
        }
        public readonly struct Ladder
        {
            public readonly int X, Top, Bottom;
            public Ladder(int x,int top,int bottom) { X=x; Top=top; Bottom=bottom; }
        }
        [Serializable] public struct Gem
        {
            public int X, Floor;
            public bool Taken;
            public Gem(int x,int floor) { X=x; Floor=floor; Taken=false; }
        }
        [Serializable] public sealed class Bot
        {
            public float X, Stun, Stride, Speed;
            public int Dir, Deck;
            public Kind Kind;
            public float Y, Alert, Delay;
            public bool Paid, Fooled, Sighted;
            public int Ladder=-1, Target, Route=-1;
            public Bot(float x,int deck,int dir,Kind kind=Kind.Hunter) { Kind=kind; X=x; Deck=deck; Dir=dir; }
        }
        public enum Effect { Pickup, Jump, Dash, Echo, Strike, Hurt, Win, Land, Open, Step, Rung, Sync, Cache, Alert, Turn, Lift, Alarm, Scan, Ascent, Secure, Bounty, Express, Shutter, Quench, Vent, Clank, Skid, Charge, Sight, Reflect, Surge, Blossom, Pluck, Chime, Swoop, Petal }
        [NonSerialized] public Action<Effect,float,float> Emit;
        public readonly Floor[] Deck;
        public readonly Ladder[] Ladders;
        public Gem[] Gems;
        public Bot[] Bots;
        public readonly int Level, Exit, ExitDeck, Lift;
        public int Ground, Climbing=-1, Facing=1, Count, Score, Hits, Chain;
        public float X, Y, Vx, Vy, Clock, Dash, DashCooldown, Invincible, Landing, Echo, EchoCooldown,
            EchoX, EchoY, ChainTime, Stride, Pop;
        public int EchoDir, EchoDeck;
        public bool Playing, Won;
        public float coyote, jumpBuffer, grabLock;
        // Zero means no departure, so old saves also start armed. Index + 1 otherwise.
        public int Departed, SideTicks, NeutralTicks;
        // Presentation remembers the approach direction even while diagonal stick input changes.
        public int LadderLook;
        public float LastClimb,Slide;
        public int checkpoint;
        public float safeX;
        public readonly Vault Map;
        public int Lives, Mode, Switches, PeakChain, Stuns, Replays, Day;
        public float Respawn, TravelSpeed, Span=38, Pivot, LinkGrace, CachePop, FootTimer, LadderBlend, WardenPulse;
        public int Dashes, Jumps, Lures, Falls, ShieldSaves, Alarms, DeathCause, Phase, FootSide, Changes;
        public bool Secret, Linked, Detected, SawLink;
        public int AlertCount;
        public bool Ascending, Charged, Bounty, Express;
        public int SavedRow=-1, SeenRows, SeenDecks;
        public bool SummitReady => Ascending && (Map.Relay<0 || Charged);
        public int GoalX=>Ascending?Map.Beacon:Exit;
        public float GoalY=>Ascending?Deck[Map.Roof].Y:ExitY;
        public int RuleSet=HeistRules.Version;
        public bool SideExit;
        public int CrystalPoints,LostPoints;
        public int RoutePoints=>TrialPoints+(Linked?300:0)+HeistProfile.Bits(Switches)*150+
            (Ascending?250:0)+(Charged?200:0)+(Express?250:0);
        public int TreasurePoints=>(Secret?500:0)+(Bounty?750:0);
        public int PatrolPoints=>Stuns*100+Lures*50+(ScanResult==1?350:0);
        public int ClearPoints=>!Won?0:1000+Math.Max(0,1000-(int)(Clock*15*60/Math.Max(60,Target)))+
            (Hits==0?750:0)+(!Detected?500:0)+(Daily && HeistRules.Meets(this,HeistRules.Challenge(Day))?500:0);
        public int ReceiptTotal=>CrystalPoints+RoutePoints+TreasurePoints+PatrolPoints+ClearPoints-LostPoints;
        public bool CacheReady=>!District && RuleSet>=7 && Secret && Open;
        public bool CanClimb(int i){
            if(i>=Map.CacheLadder)return CacheReady && (Ascending || i==Map.CacheLadder);
            return i<Map.BaseLadders || Ascending && (i!=Map.Bypass || Express);
        }
        void Ascend(int deck,int x,bool side){
            Ascending=true;SideExit=side;checkpoint=deck;safeX=x;
            Score+=250;Burst(Effect.Ascent);
        }
        public int Row(int deck)=>deck<Map.Entry?0:1+(int)Math.Round((-34-Deck[deck].Y)/228f);
        public void Upgrade(){
            // Old campaign saves used the practice sentinel for the first difficulty.
            // Keep the checkpoint and past damage, allowing at least one last attempt.
            if(Mode==0 && Lives<0)Lives=Math.Max(1,StartingLives(0)-Math.Max(0,Hits));
            if(Panels!=null && (Panels.Length==Map.BaseDecks || Level==2 && Panels.Length==5))
                Array.Resize(ref Panels,Deck.Length);
            if(Bots!=null && Bots.Length==Map.BaseBots && Bots.Length<Map.Bots.Count){
                Array.Resize(ref Bots,Map.Bots.Count);
                for(int i=Map.BaseBots;i<Bots.Length;i++){Bots[i]=Map.Bots[i];Bots[i].Y=Deck[Bots[i].Deck].Y;}
            }
        }
        // The scout only monitors one deck. Foiling it is optional and never costs a life.
        public float Exposure;
        public int ScanResult;
        public int ScanDeck=>Level==5?3:Level==8?0:Level==10?5:-1;
        public float ScanX {
            get {
                var f=Deck[ScanDeck];
                float p=(Clock/(Level==10?2.25f:3.3f))%2;
                return f.L+105+(f.R-f.L-210)*(1-Math.Abs(1-p));
            }
        }
        void Observe(){
            if(ScanDeck<0 || ScanResult!=0)return;
            float x=ScanX;
            bool inside=!Hidden && Ground==ScanDeck && Math.Abs(X-x)<82;
            if((Echo>0 && EchoDeck==ScanDeck && Math.Abs(EchoX-x)<82) || (inside && Dash>0)){
                ScanResult=1;Score+=350;Exposure=0;Burst(Effect.Scan);return;
            }
            Exposure=inside?Exposure+Step:Math.Max(0,Exposure-Step*2);
            if(Exposure>=.48f){ScanResult=-1;Detected=true;AlertCount++;Burst(Effect.Scan);}
        }
        // Presentation follows the same fixed clock as the courier and the recorded double.
        public float Impact;
        public float Gait,AirBlend,AlignX,TurnFace=1,RunBlend,Brake,BoostBlend,Lean,FootLoad;
        public Trace Double;
        public bool Synced => Linked || !Map.NeedsLink;
        public bool OnPad(int x)=>Ground==Map.LinkDeck && Math.Abs(X-x)<54;
        public bool CopyOnPad(int x)=>Echo>0 && EchoDeck==Map.LinkDeck && Math.Abs(EchoX-x)<54;
        public bool OnLink => Map.LinkDeck>=0 && (OnPad(Map.LinkA)||OnPad(Map.LinkB));
        public int ComboPercent=>100+25*Math.Max(0,Chain-1);
        public bool Failed, AutoJump, Jumping, Daily, Weekly;
        // Persisted with the attempt, independent of the player's credit balance.
        public bool Continued;
        public bool CanContinue => Failed && !Won && !Continued && !Daily && !Weekly &&
            Mode==1 && Lives==0 && Hits>=3 && (DeathCause>=1 && DeathCause<=5 || DeathCause==7);
        // The optional first-room exercise is visual only. It cannot alter verified scores.
        public const int LessonA=498, LessonB=309, LessonFloor=2;
        public bool LessonSolved;
        public bool LessonReady => Level==1 && !LessonSolved && Ground==LessonFloor &&
            Math.Abs(X-LessonB)<54 && EchoCooldown<=0 && HasCrossing(LessonFloor,LessonA);
        public bool CanCastLink => OnLink && !Linked && EchoCooldown<=0 &&
            HasCrossing(Map.LinkDeck,OnPad(Map.LinkA)?Map.LinkB:Map.LinkA);
        bool HasCrossing(int deck,int target){
            for(int i=Written-1;i>=Math.Max(0,Written-History.Length);i--){
                var frame=History[i%History.Length];
                if(frame.Floor==deck && Math.Abs(frame.X-target)<54)return true;
            }
            return false;
        }
        public int Leg;
        public float[] Panels;
        public bool Open => All && (District ? CompletedRoom : Synced && Switches==(1<<Map.Plates.Count)-1);
        public float Deadline => Target*1.5f;
        [Serializable] public struct Trace
        {
            public float X,Y;
            public int Facing,Floor;
            public float Stride,Speed,Span,Vertical,Climb,Compression,Brace;
            public float Gait,Air,Offset,Turn,Run,Brake,Boost,Lean,Load,Beat;
            public bool Dashing,GardenGrip;
            public float Roll,Swim,Hang,Glide,Slide,Swing,Reach;
        }
        public Trace[] History=new Trace[216];
        public int Written, Read, ReplayEnd;
        readonly int[] queue, costs;
        public static int StartingLives(int mode)=>mode==0?5:mode==1?3:1;
        public RunnerGame(int level,int mode=1,bool daily=false,VaultLayout layout=null)
        {
            if(mode<0 || mode>2) throw new ArgumentOutOfRangeException(nameof(mode));
            Mode=mode; Daily=daily; Lives=StartingLives(mode); AutoJump=mode==0;
            if(layout!=null && layout.format!=0 && layout.format!=2 && level!=2)throw new ArgumentException("Field courses use the junction rules.");
            Level=level;directed=layout?.Director(level);
            Authored=directed!=null || layout==null || layout.format==0 && layout.edits?.Length==0;
            if(layout?.format==2)Map=new Vault(level,layout);
            else {Map=new Vault(level);layout?.Apply(Map);}
            Deck=Map.Deck.ToArray(); Ladders=Map.Ladders.ToArray(); Gems=Map.Gems.ToArray(); Bots=Map.Bots.ToArray();
            // Fill only the perimeter outside the foundation. Keep the lift shaft and all interior gaps.
            var lf=Deck[Map.LeftFloor];var rf=Deck[Map.RightFloor];
            if(!District)Deck[Map.LeftFloor]=new Floor(0,Map.LeftFloor==Map.RightFloor?1672:lf.R,lf.Y,lf.Surface);
            if(!District && Map.RightFloor!=Map.LeftFloor)Deck[Map.RightFloor]=new Floor(rf.L,1672,rf.Y,rf.Surface);
            queue=new int[Map.BaseDecks];costs=new int[Map.BaseDecks];
            Exit=Map.Exit; ExitDeck=Map.ExitDeck; Lift=Map.Lift; Ground=Map.Ground; X=Map.Start;
            if(District)TurnFace=Facing=Room.Dir;
            if(InBay)Swim=1;
            Y=Deck[Ground].Y; safeX=X; checkpoint=Ground;
            Panels=new float[Deck.Length];
            foreach(Bot b in Bots) b.Y=Deck[b.Deck].Y;
        }
        Floor Car()
        {
            float h=LiftHeight(Clock);
            return h>721 ? new Floor(650,975,h) : new Floor(685,963,h);
        }
        public void RestoreDeck()
        {
            if(District)RestoreChambers();
            if(Lift>=0) Deck[Lift]=Car();
        }
        public bool Solid(int i) => District ? DistrictSolid(i) : (i<Map.BaseDecks || Ascending) && Panels[i]>=0 && (i!=Map.Bridge || Linked || LinkGrace>0);
        public float Cycle=>Mode==0?4.5f:3.6f;
        public float TrapTime(Trap t)=>(Clock+t.X*.013f)%Cycle;
        public int Danger(Trap t)
        {
            float phase=TrapTime(t);
            return phase<.85f?2:phase>=(Mode==0?3.75f:2.85f)?1:0;
        }
        // Aim the last sky crystal into the landing arc. It remains within reach on foot.
        public float GemY(int i){
            float floor=Deck[Gems[i].Floor].Y;
            if(RuleSet<9 || !District || Room.World!=3 || i%3!=2)return floor-54;
            float normal=floor-124;
            if(!Garden || i/3!=Section || Grabbed || Ground>=0)return normal;
            // The final bloom lifts its crystal into a high crossing arc. At the
            // edge of the ordinary pickup volume it is already on the flight path.
            float f=Math.Max(0,Math.Min(1,(242-Math.Abs(Gems[i].X-X))/176));
            return normal-f*f*(3-2*f)*Math.Min(288,Math.Max(0,normal-Y+64));
        }

        // Feet are the simulation origin. Sweep the suit through the collectible's
        // expanded bounds, in relative coordinates so the moving lift is covered too.
        static bool Slab(float at,float delta,float half,ref float start,ref float end){
            if(Math.Abs(delta)<.0001f)return Math.Abs(at)<=half;
            float a=(-half-at)/delta,b=(half-at)/delta;
            start=Math.Max(start,Math.Min(a,b));end=Math.Min(end,Math.Max(a,b));
            return start<=end;
        }
        public static bool Contact(float fromX,float fromY,float toX,float toY,float halfX,float halfY){
            float lo=0,hi=1;
            return Slab(fromX,toX-fromX,halfX,ref lo,ref hi) &&
                Slab(fromY,toY-fromY,halfY,ref lo,ref hi);
        }
        bool TouchGem(int i,float fromX,float fromY,float liftChange=0){
            float x=Gems[i].X,y=GemY(i),offset=InBay?69:Inverted!=0?-64:64;
            return Contact(fromX-x,fromY-offset-y+liftChange,X-x,Y-offset-y,
                InBay?92:66,InBay?97:InForge && Dash>0?121:89);
        }
        public float ExitY => Deck[ExitDeck].Y;
        public bool All => Count==Gems.Length;
        public int Stars => !Won?0:Continued?1:1+(Hits==0?1:0)+(Clock<=Target?1:0);
        public static float LiftHeight(float time)
        {
            // Pauses at both docks leave enough time for a player to board.
            float t=(time%7.2f)/3.6f;
            t=Math.Min(1,Math.Max(0,(1-Math.Abs(t-1)-.22f)/.66f));
            return 727-432*t*t*(3-2*t);
        }
        static float Approach(float a,float b,float delta) => a<b ? Math.Min(b,a+delta) : Math.Max(b,a-delta);
        static float Dec(float value) => Math.Max(0,value-Step);
        void Burst(Effect e) => Emit?.Invoke(e,X,Y-45);
        public void Tick(float dx,float dy,bool jump,bool dash,bool echo,bool held=true)
        {
            if(Won || Failed) return;
            if(Respawn>0) { Respawn=Dec(Respawn); return; }
            if(!Playing && !jump && !dash && !echo && Math.Abs(dx)+Math.Abs(dy)<.15f) return;
            Playing=true;
            Clock+=Step;
            if(Inside){PassageInput(dx,dy,jump,dash,echo,held);return;}
            int casts=Replays;
            if(District)DistrictTick(dx,dy,jump,dash,echo,held);
            else TowerTick(dx,dy,jump,dash,echo,held);
            if(!Inside && RuleSet>=11)Watch(casts);
        }
        void TowerTick(float dx,float dy,bool jump,bool dash,bool echo,bool held)
        {
            float lastX=X,lastY=Y,previousVx=Vx;
            Pivot=Dec(Pivot); CachePop=Dec(CachePop); FootTimer=Dec(FootTimer); WardenPulse=Dec(WardenPulse);
            if(LinkGrace>0){
                LinkGrace=Dec(LinkGrace);
                if(!Linked && LinkGrace<=0 && Map.Bridge>=0 && Ground==Map.Bridge)Ground=-1;
            }
            if(Daily && Clock>Deadline) { DeathCause=6; Failed=true; return; }
            for(int i=0;i<Deck.Length;i++)
            {
                if(Panels[i]<0) Panels[i]=Math.Min(0,Panels[i]+Step);
                else if(Panels[i]>0)
                {
                    Panels[i]-=Step;
                    if(Panels[i]<=0) { Panels[i]=-2.3f; if(Ground==i) Ground=-1; }
                }
                else if(Ground==i && Deck[i].Surface==Surface.Phase) Panels[i]=i<Map.BaseDecks?1.05f:1.55f+(Deck[i].R-Deck[i].L)/441f;
            }
            bool wasOpen=Open;
            float oldLift=0;
            if(Lift>=0)
            {
                oldLift=Deck[Lift].Y;
                Deck[Lift]=Car();
                if(Ground==Lift && Math.Abs(oldLift-Deck[Lift].Y)>.0001f && (Deck[Lift].Y<=295 || Deck[Lift].Y>=727)) Burst(Effect.Lift);
                if(Ground==Lift) { Y=Deck[Lift].Y; X=Math.Max(Deck[Lift].L,Math.Min(Deck[Lift].R,X)); }
            }
            Landing=Dec(Landing); Invincible=Dec(Invincible); Dash=Dec(Dash); DashCooldown=Dec(DashCooldown);
            Echo=Dec(Echo); EchoCooldown=Dec(EchoCooldown); grabLock=Dec(grabLock); Pop=Dec(Pop);
            ChainTime=Dec(ChainTime); if(ChainTime<=0) Chain=0;
            coyote=Ground>=0 ? .115f : Dec(coyote);
            jumpBuffer=jump ? .14f : Dec(jumpBuffer);
            int approachFacing=Facing;
            if(Climbing<0 && Math.Abs(dx)>.17f)LadderLook=0;
            if(Math.Abs(dx)>.17f && Dash<=0){
                int direction=dx>0?1:-1;
                if(Facing!=direction && Ground>=0 && Math.Abs(Vx)>80){ Pivot=.115f; Changes++;Burst(Effect.Turn); }
                Facing=direction;
            }
            if(echo && EchoCooldown<=0)
            {
                Echo=3.6f; EchoCooldown=Map.EchoDelay; EchoX=X; EchoY=Y; EchoDir=Facing; EchoDeck=Ground; Double=Capture();
                Read=Math.Max(0,Written-History.Length); ReplayEnd=Written; Replays++; Burst(Effect.Echo);
            }
            if(Echo>0 && Read<ReplayEnd)
            {
                var p=History[Read++%History.Length];
                Double=p; EchoX=p.X; EchoY=p.Y; EchoDir=p.Facing; EchoDeck=p.Floor;
            }
            History[Written++%History.Length]=Capture();
            if(RuleSet>=8 && Skyline(dy,dash,echo,jump))return;
            if(Hidden)dx=dy=0;
            if(dash && DashCooldown<=0)
            {
                Dashes++; Jumping=false; Dash=.19f; DashCooldown=Map.DashDelay; Climbing=-1; Vy=0; grabLock=.2f;
                Burst(Effect.Dash);
            }
            // A held climb command must not pull a jump back to the same ladder.
            if(Departed!=0){
                if(Math.Abs(dy)<.18f)NeutralTicks++;else NeutralTicks=0;
                if(NeutralTicks>=2 || dy*LastClimb<-.16f || Ground>=0)Departed=0;
            }
            if(Climbing<0 && Dash<=0 && grabLock<=0 && !jump && Math.Abs(dy)>.36f && Math.Abs(dy)>.65f*Math.Abs(dx))
            {
                int pick=-1;
                float nearest=Ground>=0?63:RuleSet>=9 && Vy>0?61:53;
                for(int i=0;i<Ladders.Length;i++)
                {
                    Ladder a=Ladders[i];
                    float distance=Math.Abs(X-a.X);
                    if(!CanClimb(i) || i+1==Departed || distance>=nearest || !Solid(a.Bottom))continue;
                    if(i==Map.CacheLadder && !Ascending){
                        if(Ground!=a.Bottom || dy>=0)continue;
                    }else if(!Solid(a.Top))continue;
                    if(Y<Deck[a.Top].Y-6 || Y>Deck[a.Bottom].Y+10)continue;
                    if(dy<0 && Y<=Deck[a.Top].Y+3 || dy>0 && Y>=Deck[a.Bottom].Y-3)continue;
                    if(Ground>=0 && Ground!=a.Top && Ground!=a.Bottom)continue;
                    pick=i;nearest=distance;
                }
                if(pick>=0){
                    if(!Ascending && pick==Map.CacheLadder)Ascend(Ground,Ladders[pick].X,true);
                    LadderLook=approachFacing;AlignX=X-Ladders[pick].X;
                    Jumping=false;Ground=-1;Climbing=pick;Vx=Vy=0;SideTicks=0;
                    LastClimb=dy;Landing=0;Departed=0;
                }
            }
            if(Climbing>=0){
                Ladder a=Ladders[Climbing];
                bool sideways=Math.Abs(dx)>.54f && Math.Abs(dy)<.23f;
                bool lost=!Solid(a.Top) || !Solid(a.Bottom);
                if(Math.Abs(dy)>.18f)LastClimb=dy;
                SideTicks=sideways?SideTicks+1:0;
                int end=Math.Abs(Y-Deck[a.Top].Y)<=31?a.Top:Math.Abs(Y-Deck[a.Bottom].Y)<=31?a.Bottom:-1;
                if(jumpBuffer>0 || lost || sideways && (end>=0 || SideTicks>=7)){
                    Departed=Climbing+1;NeutralTicks=SideTicks=0;
                    Climbing=-1;grabLock=.10f;coyote=.10f;
                    if(jumpBuffer<=0 && !lost && end>=0){
                        Ground=end;Y=Deck[end].Y;Vy=0;Stride=FootSide*(float)Math.PI;
                    }else if(sideways){
                        Vx=dx*165;
                    }
                }
            }
            if(Climbing>=0)
            {
                Ladder a=Ladders[Climbing]; X=a.X; Y+=dy*325*Step;
                Stride=(Y-Deck[a.Top].Y-14)*(float)Math.PI/31;
                float rung=Deck[a.Top].Y+14;
                if(Math.Floor((lastY-rung)/31)!=Math.Floor((Y-rung)/31))Emit?.Invoke(Effect.Rung,X,Y);
                if(Y<=Deck[a.Top].Y || Y>=Deck[a.Bottom].Y)
                {
                    Ground=Y<=Deck[a.Top].Y?a.Top:a.Bottom;
                    Climbing=-1; Y=Deck[Ground].Y; grabLock=.08f; SideTicks=0; Stride=FootSide*(float)Math.PI;
                }
            }
            else
            {
                if(jumpBuffer>0 && coyote>0 && Dash<=0) Jump();
                Surface surface=Ground<0?Surface.Steel:Deck[Ground].Surface;
                float belt=surface==Surface.Left?-94:surface==Surface.Right?94:0;
                Vx=Dash>0 ? Facing*1020 : Approach(Vx,dx*441+belt,(Ground<0?2350:surface==Surface.Ice?1250:3880)*Step);
                if(!held && Jumping && Vy< -310) { Vy=-310; Jumping=false; }
                float proposed=X+Vx*Step;
                float next=Math.Max(Map.Left,Math.Min(Map.Right,proposed));
                if(next!=proposed){Vx=0;Dash=0;}
                if(Ground>=0 && !Deck[Ground].Covers(next))
                {
                    int adjacent=-1;
                    for(int i=0;i<Deck.Length;i++)
                        if(Solid(i) && Deck[i].Covers(next) && Math.Abs(Deck[i].Y-Y)<32) adjacent=i;
                    if(adjacent>=0) { Ground=adjacent; Y=Deck[Ground].Y; }
                    else if(AutoJump && Math.Abs(dx)>.68f && dy<.45f && Dash<=0 && AutoLeap()) Jump();
                    else Ground=-1;
                }
                X=next;
                if(Level==4 && Ground>=0 && Ground<Map.BaseDecks && Ground!=Lift)
                    X=Math.Max(Deck[Ground].L,Math.Min(Deck[Ground].R,X));
                if(Ground<0)
                {
                    float old=Y;
                    if(Dash<=0) Vy+=2000*Step;
                    Y+=Vy*Step;
                    for(int i=0;i<Deck.Length;i++)
                    {
                        Floor deck=Deck[i];
                        if(!Solid(i) || !deck.Covers(X) || old>(i==Lift?oldLift:deck.Y)+.2f || Y<deck.Y || Vy<0) continue;
                        if(Vy>450) { Impact=Math.Min(1,Math.Max(.26f,(Vy-300)/680));Landing=.16f; Emit?.Invoke(Effect.Land,X,deck.Y); }
                        Ground=i; Jumping=false; Y=deck.Y; Vy=0; break;
                    }
                }
                if(Ground>=0 && Dash<=0){
                    float distance=X-lastX-belt*Step;
                    if(Landing>=.16f){
                        // Start the landing foot over the contact point, not mid-swing.
                        Span=HeistRules.StepLength(Vx-belt);Stride=FootSide*(float)Math.PI;
                    }
                    // The planted boot skids while momentum still opposes steering.
                    // Never run the support phase backwards during a quick turn.
                    if((surface==Surface.Ice && Math.Abs(dx)<.12f) || distance*Facing<0)distance=0;
                    TravelSpeed=distance/Step;
                    if(Math.Abs(distance)>.02f){
                        if(Span<38)Span=38;
                        float half=Stride/(float)Math.PI;
                        float nextPhase=half+distance*Facing/Span;
                        if(Math.Floor(nextPhase)!=Math.Floor(half)){
                            float newSpan=HeistRules.StepLength(TravelSpeed);
                            float knot=distance*Facing>=0?(float)Math.Floor(nextPhase):(float)Math.Ceiling(nextPhase);
                            nextPhase=knot+(nextPhase-knot)*Span/newSpan;Span=newSpan;
                            if(FootTimer<=0){ FootTimer=.09f;FootSide^=1;Emit?.Invoke(Effect.Step,X,Y); }
                        }
                        Stride=(nextPhase+2)%2*(float)Math.PI;
                    }
                }
            }
            if(Ground<0 || Dash>0)TravelSpeed=0;
            LadderBlend=Approach(LadderBlend,Climbing>=0?1:0,Step*12);
            AlignX=Approach(AlignX,0,Step*610);
            TurnFace=Approach(TurnFace,LadderLook==0?Facing:LadderLook,Step*21);
            bool airborne=Climbing<0 && Ground<0 && Dash<=0;
            AirBlend=Approach(AirBlend,airborne?1:0,Step*(airborne?16:19));
            bool skid=RuleSet>=9 && Ground>=0 && (
                Deck[Ground].Surface==Surface.Rail && (Dash>0 || Math.Abs(Vx)>265) ||
                Deck[Ground].Surface==Surface.Ice && Math.Abs(dx)<.12f && Math.Abs(Vx)>96);
            Slide=Approach(Slide,skid?1:0,Step*(skid?11:15));
            float speed=Math.Abs(TravelSpeed);
            Gait=Approach(Gait,speed>10 && !airborne?1:0,Step*(speed>10?20:10));
            RunBlend=Approach(RunBlend,Math.Min(1,speed/425),Step*7);
            Brake=Approach(Brake,Ground>=0 && (Pivot>0 || Math.Abs(dx)<.12f && speed>85)?1:0,Step*12);
            BoostBlend=Approach(BoostBlend,Dash>0?1:0,Step*(Dash>0?23:10));
            float acceleration=Math.Max(-1,Math.Min(1,(Vx-previousVx)*Facing/63));
            Lean=Approach(Lean,Ground>=0 && Dash<=0?acceleration:0,Step*11);
            FootLoad=Approach(FootLoad,Landing>0?Math.Min(1,Landing*9)*Math.Max(.26f,Impact):0,Step*21);
            if(Y>Map.Bottom) { DeathCause=1;Falls++;Hurt(true); return; }
            // Resolve a touch on the same tick as damage before checkpoint recovery.
            if(RuleSet>=9)for(int i=0;i<Gems.Length;i++)
                if(!Gems[i].Taken && TouchGem(i,lastX,lastY,Gems[i].Floor==Lift?Deck[Lift].Y-oldLift:0))Acquire(i);
            foreach(Trap t in Map.Traps)
                if(Danger(t)==2 && Math.Abs(X-t.X)<(t.Type==Hazard.Press?56:37) &&
                    Math.Abs(Y-Deck[t.Deck].Y)<(t.Type==Hazard.Press?85:42) && Invincible<=0 && Dash<=0)
                { DeathCause=3+(int)t.Type; Hurt(false); return; }
            if(Ground>=0 && Ground<Map.BaseDecks)SeenDecks|=1<<Ground;
            if(Ground>=0 && Ground<Map.BaseDecks && !Ascending && Ground!=Lift && Invincible<=0 && Deck[Ground].L+60<X && X<Deck[Ground].R-60)
            {
                bool clear=Ground!=Map.Bridge && Deck[Ground].Surface!=Surface.Phase && Deck[Ground].Surface!=Surface.Rail;
                foreach(Trap t in Map.Traps) if(t.Deck==Ground && Math.Abs(t.X-X)<115) clear=false;
                foreach(Bot b in Bots) if(b.Deck==Ground && Math.Abs(b.X-X)<180) clear=false;
                if(clear) { checkpoint=Ground; safeX=X; }
            }
            foreach(Bot bot in Bots) { if(Ascending!=(bot.Deck>=Map.BaseDecks))continue;Patrol(bot); if(Respawn>0 || Failed) return; }
            Observe();
            if(!Secret && (RuleSet<9?Ground==Map.CacheDeck && Math.Abs(X-Map.CacheX)<38:
                Math.Abs(X-Map.CacheX)<=56 && Math.Abs(Y-Deck[Map.CacheDeck].Y)<=64)){
                Secret=true; CachePop=.7f;Score+=500;Burst(Effect.Cache);
            }
            if(Level==1 && !LessonSolved && Ground==LessonFloor && Math.Abs(X-LessonB)<54 &&
                Echo>0 && EchoDeck==LessonFloor && Math.Abs(EchoX-LessonA)<54)LessonSolved=true;
            if(Map.LinkDeck>=0 && !Linked){
                if(OnLink)SawLink=true;
                if(CopyOnPad(Map.LinkA) || CopyOnPad(Map.LinkB))LinkGrace=1.25f;
                if(OnPad(Map.LinkA) && CopyOnPad(Map.LinkB) || OnPad(Map.LinkB) && CopyOnPad(Map.LinkA)){
                    Linked=true; Score+=300;Burst(Effect.Sync);
                }
            }
            for(int i=0;i<Map.Plates.Count;i++)
            {
                var plate=Map.Plates[i];
                if((Switches&(1<<i))==0 && (Ground==plate.Floor && Math.Abs(X-plate.X)<51 ||
                    Echo>0 && EchoDeck==plate.Floor && Math.Abs(EchoX-plate.X)<51))
                { Switches|=1<<i; Score+=150; Emit?.Invoke(Effect.Open,plate.X,Deck[plate.Floor].Y); }
            }
            if(RuleSet<9)for(int i=0;i<Gems.Length;i++)
                if(!Gems[i].Taken && Math.Abs(X-Gems[i].X)<=50 && Math.Abs(Y-55-GemY(i))<=67)Acquire(i);
            if(!wasOpen && Open) Emit?.Invoke(Effect.Open,Exit,ExitY-64);
            if(!Ascending && Open && Ground==ExitDeck && Math.Abs(X-Exit)<61){
                Ascend(ExitDeck,Exit,false);
            }
            if(Ascending && Ground>=Map.Entry){
                int row=Row(Ground);
                SeenRows|=1<<row;
                if((Ground!=Map.Stash || Ground==Map.Entry) && row>SavedRow && (row==1 || (row-1)%(Mode==0?1:2)==0)
                    && Deck[Ground].Surface==Surface.Steel && SafeStop()){
                    checkpoint=Ground;safeX=X;SavedRow=row;Burst(Effect.Secure);
                }
                if(Ground==Map.Relay && !Charged && Math.Abs(X-Map.RelayX)<55){
                    Charged=true;Score+=200;Burst(Effect.Sync);
                }
                if(!Express && Map.Bypass>=0 && Echo>0 && EchoDeck==Map.Entry &&
                   Math.Abs(EchoX-Ladders[Map.Bypass].X)<68){
                    Express=true;Score+=250;Burst(Effect.Express);
                }
            }
            if(Ascending && !Bounty && (RuleSet<9?Ground==Map.Stash && Math.Abs(X-Map.StashX)<52:
                Math.Abs(X-Map.StashX)<=80 && Math.Abs(Y-Deck[Map.Stash].Y)<=75)){
                Bounty=true;Score+=750;Burst(Effect.Bounty);
            }
            if(SummitReady && Ground==Map.Roof && Math.Abs(X-Map.Beacon)<61)
            {
                if(Evolved){BeginPassage();return;}
                Won=true;
                Score+=ClearPoints;
                Burst(Effect.Win);
            }
        }
        bool SafeStop(){
            foreach(Trap t in Map.Traps) if(t.Deck==Ground && Math.Abs(X-t.X)<150)return false;
            foreach(Bot b in Bots) if(b.Deck==Ground && Math.Abs(X-b.X)<185)return false;
            return true;
        }
        // Look ahead a fraction of a second during a fall. This is a pose cue only.
        float BraceForLanding(){
            if(Ground>=0 || Climbing>=0 || Vy<220 || Dash>0)return 0;
            float range=Math.Min(145,Vy*.135f+16),nearest=range;
            for(int i=0;i<Deck.Length;i++){
                float dy=Deck[i].Y-Y;
                if(dy>=0 && dy<nearest && Solid(i) && Deck[i].Covers(X+Vx*dy/Vy))nearest=dy;
            }
            return 1-nearest/range;
        }
        public Trace Capture()=>new Trace{X=X,Y=Y,Roll=Roll,Swim=Swim,Hang=Hang,Glide=Glide,Swing=Sway,Reach=Pull,GardenGrip=Garden,Slide=Slide,Brace=BraceForLanding(),Facing=Facing,Floor=Ground,Stride=Stride,Speed=TravelSpeed,
            Gait=Gait,Air=AirBlend,Offset=AlignX,Turn=TurnFace,Run=RunBlend,Brake=Brake,Boost=BoostBlend,Lean=Lean,Load=FootLoad,Beat=Clock,
            Span=Span,Vertical=Ground<0 && Climbing<0 && !OnRungs?Vy==0?1:Vy:0,Climb=LadderBlend,Compression=Landing/.16f,Dashing=Dash>0};
        bool AutoLeap()
        {
            float flightSpeed=Vx;
            for(int i=0;i<Deck.Length;i++)
            {
                if(i==Ground || !Solid(i)) continue;
                var dest=Deck[i];
                float y=i==Lift?LiftHeight(Clock+.73f):dest.Y;
                if(Math.Abs(y-Y)<40 && dest.Covers(X+flightSpeed*.73f)) return true;
            }
            return false;
        }
        void Jump()
        {
            Jumps++;Jumping=true; Ground=-1; Vy=-746; jumpBuffer=coyote=0; grabLock=Departed!=0?.10f:.16f;
            Emit?.Invoke(Effect.Jump,X,Y);
        }
        int Route(int from,int to,float x)
        {
            // Reverse breadth-first search. At equal depth use the nearest reachable ladder.
            if(to<0 || to>=Map.BaseDecks || from==to) return -1;
            for(int i=0;i<costs.Length;i++) costs[i]=99;
            int head=0,tail=0; queue[tail++]=to; costs[to]=0;
            while(head<tail)
            {
                int d=queue[head++];
                for(int j=0;j<Map.PatrolRoutes;j++)
                {
                    var a=Ladders[j];
                    int f=a.Top==d?a.Bottom:a.Bottom==d?a.Top:-1;
                    if(f<0 || costs[f]!=99 || !Solid(f)) continue;
                    costs[f]=costs[d]+1; queue[tail++]=f;
                }
            }
            int pick=-1; float best=float.MaxValue;
            for(int i=0;i<Map.PatrolRoutes;i++)
            {
                var a=Ladders[i]; int f=a.Top==from?a.Bottom:a.Bottom==from?a.Top:-1;
                if(f<0 || costs[f]>=costs[from]) continue;
                if(Math.Abs(a.X-x)<best) { best=Math.Abs(a.X-x); pick=i; }
            }
            return pick;
        }
        void Patrol(Bot b)
        {
            b.Stun=Dec(b.Stun);
            if(b.Stun>0) { b.Speed=0; return; }
            bool fooled=Echo>0 && !(b.Kind==Kind.Tracker && Echo<2.2f);
            b.Fooled=fooled;
            float target=fooled?EchoX:X;
            int goal=fooled?EchoDeck:Hidden?-1:Ground;
            float scale=Mode==0?.69f:Mode==2?1.14f:1;
            if(b.Ladder>=0)
            {
                b.Y=Approach(b.Y,Deck[b.Target].Y,Step*scale*(b.Kind==Kind.Climber?258:145));
                b.Stride=(b.Y-Deck[Ladders[b.Ladder].Top].Y-14)*(float)Math.PI/31;
                if(b.Y==Deck[b.Target].Y) { b.Deck=b.Target; b.Ladder=-1; b.Delay=.38f; }
            }
            else
            {
                Floor f=Deck[b.Deck]; b.Y=f.Y;
                b.Delay=Dec(b.Delay);
                float priorAlert=b.Alert;
                bool near=Math.Abs(target-b.X)<(b.Kind==Kind.Tracker?800:530) || fooled || b.Kind==Kind.Warden;
                if(near && goal>=0 && (goal==b.Deck || b.Kind!=Kind.Guard))
                    b.Alert=Math.Min(1,b.Alert+Step*2.5f);
                else b.Alert=Dec(b.Alert);
                bool chase=b.Alert>=.68f && goal>=0;
                if(chase && !fooled && goal==b.Deck && near && (priorAlert<.68f || !b.Sighted)){
                    Detected=true;AlertCount++;Emit?.Invoke(Effect.Alert,b.X,b.Y-80);
                }
                b.Sighted=chase && !fooled && goal==b.Deck && near;
                int route=chase && b.Kind!=Kind.Guard && b.Delay<=0?Route(b.Deck,goal,b.X):-1;
                if(route>=0) target=Ladders[route].X;
                else if(goal!=b.Deck) chase=false;
                if(chase && Math.Abs(target-b.X)>3) b.Dir=target>b.X?1:-1;
                float speed=chase?177+Level*3:95;
                if(b.Kind==Kind.Warden){
                    int phase=Count>=14?2:Count>=7?1:0;
                    if(phase>Phase){Phase=phase;Alarms++;WardenPulse=1.1f;Burst(Effect.Alarm);}
                    speed+=phase*30;
                }
                b.Speed=speed*scale*b.Dir;
                if(route>=0 && Math.Abs(b.X-target)<6)
                {
                    b.X=target;b.Ladder=route;
                    b.Target=Ladders[route].Top==b.Deck?Ladders[route].Bottom:Ladders[route].Top;
                }
                else
                {
                    b.X+=b.Speed*Step;
                    if(b.Deck==Map.LeftFloor || b.Deck==Map.RightFloor)f=Map.Deck[b.Deck];
                    if(b.X<=f.L+30) { b.Dir=1; b.X=f.L+30; }
                    if(b.X>=f.R-30) { b.Dir=-1; b.X=f.R-30; }
                    b.Stride+=Math.Abs(b.Speed)*Step*(float)Math.PI/43;
                }
            }
            bool lure=fooled && Math.Abs(EchoX-b.X)<52 && Math.Abs(EchoY-b.Y)<69;
            float across=Math.Abs(b.X-X),above=Math.Abs(b.Y-Y);
            // Round the top corners of the harm volume. A boot just skimming a visor is safe.
            if(!lure){
                if(across>49 || above>73)return;
                if(Dash<=0){
                    if(RuleSet<9 || Y>=b.Y){if(across+above>116)return;}
                    else{
                        float edge=Math.Max(0,across-24)/25,top=Math.Max(0,above-52)/21;
                        if(edge*edge+top*top>1)return;
                    }
                }
            }
            if(lure || Dash>0)
            {
                b.Stun=b.Kind==Kind.Warden?1.1f:2.5f;
                if(!b.Paid) { Score+=lure?150:100; b.Paid=true; Stuns++;if(lure)Lures++; }
                Emit?.Invoke(Effect.Strike,b.X,b.Y-52);
            }
            else if(!Hidden && Invincible<=0) {DeathCause=2;Hurt(false);}
        }
        void Hurt(bool fall)
        {
            Burst(Effect.Hurt); Hits++; Chain=0; ChainTime=0; LostPoints+=Math.Min(Score,100);Score=Math.Max(0,Score-100);
            if(Lives>0 && --Lives==0) { Failed=true; return; }
            // Historical respawns already have two seconds of protection. Re-site
            // only if the surface itself is gone.
            if(!District && RuleSet>=7 && !Solid(checkpoint))FindLanding();
            ReturnToCheckpoint();
        }
        // Continue and practice cannot be encoded as competitive input. They never
        // change the respawn positions of historical verified routes.
        public bool Recover(bool practice=false)
        {
            if(Won || Daily || Weekly || (!practice && !CanContinue))return false;
            if(!Inside && !District && !FindLanding())return false;
            Continued=true; Lives=practice?-1:1; Failed=false; DeathCause=0;
            Chain=0; ChainTime=0; EchoCooldown=DashCooldown=LinkGrace=coyote=Landing=0;
            ReturnToCheckpoint();
            return true;
        }
        bool FindLanding()
        {
            // Preserve the earned deck when a patrol has walked onto the checkpoint.
            // A fallback is always a stable floor, never a temporary bridge or lift.
            for(int pass=0;pass<3;pass++){
                int index=pass==0?checkpoint:pass==1 && Ascending?ExitDeck:Map.Ground;
                if(index<0 || index>=Deck.Length || index==Lift || index==Map.Bridge ||
                    !Solid(index) || Deck[index].Surface==Surface.Phase || Deck[index].Surface==Surface.Rail)continue;
                var f=Deck[index];
                if(f.R-f.L<82)continue;
                float x=Math.Max(f.L+40,Math.Min(f.R-40,pass==0?safeX:pass==1 && Ascending?Exit:Map.Start));
                for(int j=0;j<=2*(int)((f.R-f.L)/24+1);j++){
                    float at=x+((j+1)/2)*24*(j%2==0?1:-1);
                    if(at<f.L+40 || at>f.R-40)continue;
                    bool clear=true;
                    foreach(var t in Map.Traps)if(t.Deck==index && Math.Abs(t.X-at)<130)clear=false;
                    foreach(var b in Bots)if(Math.Abs(b.Y-f.Y)<84 && Math.Abs(b.X-at)<112)clear=false;
                    if(!clear)continue;
                    safeX=at;checkpoint=index;return true;
                }
            }
            return false;
        }
        void ReturnToCheckpoint()
        {
            if(Inside){RestartPassage();Respawn=.35f;Invincible=1;return;}
            Hidden=false;ZipTicks=0;Hang=Slide=0;LockTicks=WatchTicks=Afterglow=0;Exposed=false;
            if(District)RestartRoom();
            Invincible=Mode==0?2.4f:2; Respawn=.44f; X=safeX; Ground=checkpoint; Y=Deck[Ground].Y; Vx=Vy=TravelSpeed=Stride=LadderBlend=0;
            Gait=AirBlend=RunBlend=Brake=AlignX=BoostBlend=Lean=FootLoad=0;LadderLook=0;TurnFace=Facing;
            Written=Read=ReplayEnd=0; Echo=Dash=jumpBuffer=0; Jumping=false; Climbing=-1; grabLock=.12f; Departed=SideTicks=NeutralTicks=0;
        }
    }
}
