using System;

namespace ShadowRunner
{
    // Units match the authored 1672 x 941 landscape composition. Y grows down.
    [Serializable]
    public sealed class RunnerGame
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
            public bool Paid;
            public int Ladder=-1, Target, Route=-1;
            public Bot(float x,int deck,int dir,Kind kind=Kind.Hunter) { Kind=kind; X=x; Deck=deck; Dir=dir; }
        }
        public enum Effect { Pickup, Jump, Dash, Echo, Strike, Hurt, Win, Land, Open }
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
        public int checkpoint;
        public float safeX;
        public readonly Vault Map;
        public int Lives, Mode, Switches, PeakChain, Stuns, Replays, Day;
        public float Respawn;
        public bool Failed, AutoJump, Jumping, Daily;
        public float[] Panels;
        public bool Open => All && Switches==(1<<Map.Plates.Count)-1;
        public float Deadline => Vault.Par[Level-1]*1.5f;
        [Serializable] public struct Trace
        {
            public float X,Y;
            public int Facing,Floor;
        }
        public Trace[] History=new Trace[216];
        public int Written, Read, ReplayEnd;
        readonly int[] queue=new int[20], costs=new int[20];
        public RunnerGame(int level,int mode=1,bool daily=false)
        {
            if(mode<0 || mode>2) throw new ArgumentOutOfRangeException(nameof(mode));
            Mode=mode; Daily=daily; Lives=mode==0?-1:mode==1?3:1; AutoJump=mode==0;
            Level=level; Map=new Vault(level);
            Deck=Map.Deck.ToArray(); Ladders=Map.Ladders.ToArray(); Gems=Map.Gems.ToArray(); Bots=Map.Bots.ToArray();
            Exit=Map.Exit; ExitDeck=Map.ExitDeck; Lift=Map.Lift; Ground=Map.Ground; X=Map.Start;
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
            if(Lift>=0) Deck[Lift]=Car();
        }
        public bool Solid(int i) => Panels[i]>=0;
        public int Danger(Trap t)
        {
            float phase=(Clock+t.X*.013f)%(Mode==0?4.5f:3.6f);
            return phase<.85f?2:phase>=(Mode==0?3.75f:2.85f)?1:0;
        }
        public float GemY(int i) => Deck[Gems[i].Floor].Y-54;
        public float ExitY => Deck[ExitDeck].Y;
        public bool All => Count==Gems.Length;
        public int Stars => Won ? 1+(Hits==0?1:0)+(Clock<=Vault.Par[Level-1]?1:0) : 0;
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
            if(Daily && Clock>Deadline) { Failed=true; return; }
            for(int i=0;i<Deck.Length;i++)
            {
                if(Panels[i]<0) Panels[i]=Math.Min(0,Panels[i]+Step);
                else if(Panels[i]>0)
                {
                    Panels[i]-=Step;
                    if(Panels[i]<=0) { Panels[i]=-2.3f; if(Ground==i) Ground=-1; }
                }
                else if(Ground==i && Deck[i].Surface==Surface.Phase) Panels[i]=1.05f;
            }
            bool wasOpen=Open;
            float oldLift=0;
            if(Lift>=0)
            {
                oldLift=Deck[Lift].Y;
                Deck[Lift]=Car();
                if(Ground==Lift) { Y=Deck[Lift].Y; X=Math.Max(Deck[Lift].L,Math.Min(Deck[Lift].R,X)); }
            }
            Landing=Dec(Landing); Invincible=Dec(Invincible); Dash=Dec(Dash); DashCooldown=Dec(DashCooldown);
            Echo=Dec(Echo); EchoCooldown=Dec(EchoCooldown); grabLock=Dec(grabLock); Pop=Dec(Pop);
            ChainTime=Dec(ChainTime); if(ChainTime<=0) Chain=0;
            coyote=Ground>=0 ? .115f : Dec(coyote);
            jumpBuffer=jump ? .14f : Dec(jumpBuffer);
            if(Math.Abs(dx)>.17f && Dash<=0) Facing=dx>0?1:-1;
            if(echo && EchoCooldown<=0)
            {
                Echo=3.6f; EchoCooldown=EchoWait; EchoX=X; EchoY=Y; EchoDir=-Facing; EchoDeck=Ground;
                Read=Math.Max(0,Written-History.Length); ReplayEnd=Written; Replays++; Burst(Effect.Echo);
            }
            if(Echo>0 && Read<ReplayEnd)
            {
                var p=History[Read++%History.Length];
                EchoX=p.X; EchoY=p.Y; EchoDir=p.Facing; EchoDeck=p.Floor;
            }
            History[Written++%History.Length]=new Trace{X=X,Y=Y,Facing=Facing,Floor=Ground};
            if(dash && DashCooldown<=0)
            {
                Jumping=false; Dash=.19f; DashCooldown=DashWait; Climbing=-1; Vy=0; grabLock=.2f;
                Burst(Effect.Dash);
            }
            if(Climbing<0 && Dash<=0 && grabLock<=0 && Math.Abs(dy)>.43f && Math.Abs(dy)>.65f*Math.Abs(dx))
            {
                for(int i=0;i<Ladders.Length;i++)
                {
                    Ladder a=Ladders[i];
                    if(Math.Abs(X-a.X)>52 || Y<Deck[a.Top].Y-6 || Y>Deck[a.Bottom].Y+10) continue;
                    if(dy<0 && Y<=Deck[a.Top].Y+3 || dy>0 && Y>=Deck[a.Bottom].Y-3) continue;
                    Jumping=false; Ground=-1; Climbing=i; Vx=Vy=0; jumpBuffer=0; break;
                }
            }
            if(Climbing>=0 && jumpBuffer>0)
            {
                Climbing=-1; grabLock=.25f; coyote=.1f; jumpBuffer=.1f;
            }
            if(Climbing>=0)
            {
                Ladder a=Ladders[Climbing]; X=a.X; Y+=dy*325*Step;
                Stride+=Math.Abs(dy)*Step*15;
                if(Y<=Deck[a.Top].Y || Y>=Deck[a.Bottom].Y)
                {
                    Ground=Y<=Deck[a.Top].Y?a.Top:a.Bottom;
                    Climbing=-1; Y=Deck[Ground].Y; grabLock=.08f;
                }
            }
            else
            {
                if(jumpBuffer>0 && coyote>0 && Dash<=0) Jump();
                Surface surface=Ground<0?Surface.Steel:Deck[Ground].Surface;
                float belt=surface==Surface.Left?-94:surface==Surface.Right?94:0;
                Vx=Dash>0 ? Facing*1020 : Approach(Vx,dx*441+belt,(Ground<0?2350:surface==Surface.Ice?1250:3880)*Step);
                if(!held && Jumping && Vy< -310) { Vy=-310; Jumping=false; }
                float next=X+Vx*Step;
                if(Ground>=0 && !Deck[Ground].Covers(next))
                {
                    int adjacent=-1;
                    for(int i=0;i<Deck.Length;i++)
                        if(Solid(i) && Deck[i].Covers(next) && Math.Abs(Deck[i].Y-Y)<32) adjacent=i;
                    if(adjacent>=0) { Ground=adjacent; Y=Deck[Ground].Y; }
                    else if(AutoJump && Math.Abs(dx)>.68f && dy<.45f && Dash<=0 && AutoLeap()) Jump();
                    else Ground=-1;
                }
                X=Math.Max(35,Math.Min(1637,next));
                if(Level==4 && Ground>=0 && Ground!=Lift)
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
                        if(Vy>450) { Landing=.16f; Emit?.Invoke(Effect.Land,X,deck.Y); }
                        Ground=i; Jumping=false; Y=deck.Y; Vy=0; break;
                    }
                }
                if(Ground>=0) Stride+=Math.Abs(Vx)*Step*.044f;
            }
            if(Y>914) { Hurt(true); return; }
            foreach(Trap t in Map.Traps)
                if(Danger(t)==2 && Math.Abs(X-t.X)<(t.Type==Hazard.Press?56:37) &&
                    Math.Abs(Y-Deck[t.Deck].Y)<(t.Type==Hazard.Press?85:42) && Invincible<=0 && Dash<=0)
                { Hurt(false); return; }
            if(Ground>=0 && Ground!=Lift && Invincible<=0 && Deck[Ground].L+60<X && X<Deck[Ground].R-60)
            {
                bool clear=Deck[Ground].Surface!=Surface.Phase && Deck[Ground].Surface!=Surface.Rail;
                foreach(Trap t in Map.Traps) if(t.Deck==Ground && Math.Abs(t.X-X)<115) clear=false;
                foreach(Bot b in Bots) if(b.Deck==Ground && Math.Abs(b.X-X)<180) clear=false;
                if(clear) { checkpoint=Ground; safeX=X; }
            }
            foreach(Bot bot in Bots) { Patrol(bot); if(Respawn>0 || Failed) return; }
            for(int i=0;i<Map.Plates.Count;i++)
            {
                var plate=Map.Plates[i];
                if((Switches&(1<<i))==0 && (Ground==plate.Floor && Math.Abs(X-plate.X)<51 ||
                    Echo>0 && EchoDeck==plate.Floor && Math.Abs(EchoX-plate.X)<51))
                { Switches|=1<<i; Score+=150; Emit?.Invoke(Effect.Open,plate.X,Deck[plate.Floor].Y); }
            }
            for(int i=0;i<Gems.Length;i++)
            {
                if(Gems[i].Taken || Math.Abs(X-Gems[i].X)>50 || Math.Abs(Y-55-GemY(i))>67) continue;
                Gems[i].Taken=true; Count++; Chain=Math.Min(5,Chain+1); ChainTime=2.25f;
                PeakChain=Math.Max(PeakChain,Chain); Score+=100+25*(Chain-1); Pop=.32f;
                Emit?.Invoke(Effect.Pickup,Gems[i].X,GemY(i));

            }
            if(!wasOpen && Open) Emit?.Invoke(Effect.Open,Exit,ExitY-64);
            if(Open && Ground==ExitDeck && Math.Abs(X-Exit)<61)
            {
                Won=true; Score+=1000+Math.Max(0,1000-(int)(Clock*15))+(Hits==0?500:0);
                Burst(Effect.Win);
            }
        }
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
            Jumping=true; Ground=-1; Vy=-746; jumpBuffer=coyote=0; grabLock=.16f;
            Emit?.Invoke(Effect.Jump,X,Y);
        }
        int Route(int from,int to,float x)
        {
            // Reverse breadth-first search. At equal depth use the nearest reachable ladder.
            if(to<0 || from==to) return -1;
            for(int i=0;i<Deck.Length;i++) costs[i]=99;
            int head=0,tail=0; queue[tail++]=to; costs[to]=0;
            while(head<tail)
            {
                int d=queue[head++];
                foreach(var a in Ladders)
                {
                    int f=a.Top==d?a.Bottom:a.Bottom==d?a.Top:-1;
                    if(f<0 || costs[f]!=99 || !Solid(f)) continue;
                    costs[f]=costs[d]+1; queue[tail++]=f;
                }
            }
            int pick=-1; float best=float.MaxValue;
            for(int i=0;i<Ladders.Length;i++)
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
            float target=fooled?EchoX:X;
            int goal=fooled?EchoDeck:Ground;
            float scale=Mode==0?.69f:Mode==2?1.14f:1;
            if(b.Ladder>=0)
            {
                b.Y=Approach(b.Y,Deck[b.Target].Y,Step*scale*(b.Kind==Kind.Climber?258:145));
                b.Stride+=Step*11;
                if(b.Y==Deck[b.Target].Y) { b.Deck=b.Target; b.Ladder=-1; b.Delay=.38f; }
            }
            else
            {
                Floor f=Deck[b.Deck]; b.Y=f.Y;
                b.Delay=Dec(b.Delay);
                bool near=Math.Abs(target-b.X)<(b.Kind==Kind.Tracker?800:530) || fooled || b.Kind==Kind.Warden;
                if(near && goal>=0 && (goal==b.Deck || b.Kind!=Kind.Guard))
                    b.Alert=Math.Min(1,b.Alert+Step*2.5f);
                else b.Alert=Dec(b.Alert);
                bool chase=b.Alert>=.68f && goal>=0;
                int route=chase && b.Kind!=Kind.Guard && b.Delay<=0?Route(b.Deck,goal,b.X):-1;
                if(route>=0) target=Ladders[route].X;
                else if(goal!=b.Deck) chase=false;
                if(chase && Math.Abs(target-b.X)>3) b.Dir=target>b.X?1:-1;
                float speed=chase?177+Level*3:95;
                if(b.Kind==Kind.Warden) speed+=Count*3;
                b.Speed=speed*scale*b.Dir;
                if(route>=0 && Math.Abs(b.X-target)<6)
                {
                    b.X=target;b.Ladder=route;
                    b.Target=Ladders[route].Top==b.Deck?Ladders[route].Bottom:Ladders[route].Top;
                }
                else
                {
                    b.X+=b.Speed*Step;
                    if(b.X<=f.L+30) { b.Dir=1; b.X=f.L+30; }
                    if(b.X>=f.R-30) { b.Dir=-1; b.X=f.R-30; }
                    b.Stride+=Math.Abs(b.Speed)*Step*.058f;
                }
            }
            bool lure=fooled && Math.Abs(EchoX-b.X)<52 && Math.Abs(EchoY-b.Y)<69;
            if(!lure && (Math.Abs(b.X-X)>49 || Math.Abs(b.Y-Y)>73)) return;
            if(lure || Dash>0)
            {
                b.Stun=b.Kind==Kind.Warden?1.1f:2.5f;
                if(!b.Paid) { Score+=lure?100:150; b.Paid=true; Stuns++; }
                Emit?.Invoke(Effect.Strike,b.X,b.Y-52);
            }
            else if(Invincible<=0) Hurt(false);
        }
        void Hurt(bool fall)
        {
            Burst(Effect.Hurt); Hits++; Chain=0; ChainTime=0; Score=Math.Max(0,Score-100);
            if(Lives>0 && --Lives==0) { Failed=true; return; }
            Invincible=2; Respawn=.44f; X=safeX; Ground=checkpoint; Y=Deck[Ground].Y; Vx=Vy=0;
            Written=Read=ReplayEnd=0; Echo=Dash=jumpBuffer=0; Jumping=false; Climbing=-1; grabLock=.12f;
        }
    }
}
