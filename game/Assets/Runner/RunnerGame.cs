using System;

namespace ShadowRunner
{
    // Units match the authored 1672 x 941 landscape composition. Y grows down.
    public sealed class RunnerGame
    {
        public const float Step = 1f/60, EchoWait = 5, DashWait = 1.1f;
        public readonly struct Floor
        {
            public readonly float L, R, Y;
            public Floor(float left,float right,float top) { L=left; R=right; Y=top; }
            public bool Covers(float x) => x>=L && x<=R;
        }
        public readonly struct Ladder
        {
            public readonly int X, Top, Bottom;
            public Ladder(int x,int top,int bottom) { X=x; Top=top; Bottom=bottom; }
        }
        public struct Gem
        {
            public int X, Floor;
            public bool Taken;
            public Gem(int x,int floor) { X=x; Floor=floor; Taken=false; }
        }
        public sealed class Bot
        {
            public float X, Stun, Stride, Speed;
            public int Dir, Deck;
            public Bot(float x,int deck,int dir) { X=x; Deck=deck; Dir=dir; }
        }
        public enum Effect { Pickup, Jump, Dash, Echo, Strike, Hurt, Win, Land, Open }
        public Action<Effect,float,float> Emit;
        public readonly Floor[] Deck;
        public readonly Ladder[] Ladders;
        public readonly Gem[] Gems;
        public readonly Bot[] Bots;
        public readonly int Level, Exit, ExitDeck, Lift;
        public int Ground, Climbing=-1, Facing=1, Count, Score, Hits, Chain;
        public float X, Y, Vx, Vy, Clock, Dash, DashCooldown, Invincible, Landing, Echo, EchoCooldown,
            EchoX, EchoY, ChainTime, Stride, Pop;
        public int EchoDir, EchoDeck;
        public bool Playing, Won;
        float coyote, jumpBuffer, grabLock;
        int checkpoint;
        float safeX;
        public RunnerGame(int level)
        {
            Level=level;
            if(level==1)
            {
                Deck=new[]{new Floor(25,1645,802), new Floor(288,967,601), new Floor(30,629,426),
                    new Floor(846,1136,416),new Floor(1136,1642,442),new Floor(1420,1640,240)};
                Ladders=new[]{new Ladder(427,2,1),new Ladder(900,3,1),new Ladder(1538,5,4),new Ladder(650,1,0)};
                Gems=new[]{new Gem(309,2),new Gem(668,1),new Gem(392,0),new Gem(827,0),new Gem(1190,0),
                    new Gem(1010,3),new Gem(1260,4),new Gem(1485,4)};
                Bots=new[]{new Bot(117,2,1),new Bot(1070,0,-1)};
                Exit=1562; ExitDeck=5; Lift=-1; Ground=2; X=498;
            }
            else
            {
                Deck=new[]{new Floor(125,650,729),new Floor(975,1540,729),new Floor(165,605,465),
                    new Floor(1135,1610,501),new Floor(114,455,211),new Floor(1094,1610,305),
                    new Floor(685,963,716)};
                Ladders=new[]{new Ladder(309,4,2),new Ladder(444,2,0),new Ladder(1539,5,3),new Ladder(1281,3,1)};
                Gems=new[]{new Gem(384,0),new Gem(585,0),new Gem(530,2),new Gem(353,4),
                    new Gem(824,6),new Gem(1080,1),new Gem(1410,1),new Gem(1190,3),new Gem(1281,5),new Gem(1410,5)};
                Bots=new[]{new Bot(390,2,1),new Bot(1460,1,-1)};
                Exit=186; ExitDeck=4; Lift=6; Ground=0; X=242;
            }
            Y=Deck[Ground].Y; safeX=X; checkpoint=Ground;
        }
        public float GemY(int i) => Deck[Gems[i].Floor].Y-54;
        public float ExitY => Deck[ExitDeck].Y;
        public bool All => Count==Gems.Length;
        public int Stars => Won ? 1+(Hits==0?1:0)+(Clock<(Level==1?30:45)?1:0) : 0;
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
        public void Tick(float dx,float dy,bool jump,bool dash,bool echo)
        {
            if(Won) return;
            if(!Playing && !jump && !dash && !echo && Math.Abs(dx)+Math.Abs(dy)<.15f) return;
            Playing=true;
            Clock+=Step;
            float oldLift=0;
            if(Lift>=0)
            {
                oldLift=Deck[Lift].Y;
                Deck[Lift]=new Floor(685,963,LiftHeight(Clock));
                if(Ground==Lift) Y=Deck[Lift].Y;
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
                Burst(Effect.Echo);
            }
            if(Echo>0)
            {
                if(EchoDeck>=0)
                {
                    Floor deck=Deck[EchoDeck];
                    EchoY=deck.Y;
                    if(EchoX<=deck.L+12) EchoDir=1;
                    if(EchoX>=deck.R-12) EchoDir=-1;
                    EchoX+=EchoDir*Step*280;
                }
            }
            if(dash && DashCooldown<=0)
            {
                Dash=.19f; DashCooldown=DashWait; Climbing=-1; Vy=0; grabLock=.2f;
                Burst(Effect.Dash);
            }
            if(Climbing<0 && Dash<=0 && grabLock<=0 && Math.Abs(dy)>.43f && Math.Abs(dy)>.65f*Math.Abs(dx))
            {
                for(int i=0;i<Ladders.Length;i++)
                {
                    Ladder a=Ladders[i];
                    if(Math.Abs(X-a.X)>52 || Y<Deck[a.Top].Y-6 || Y>Deck[a.Bottom].Y+10) continue;
                    if(dy<0 && Y<=Deck[a.Top].Y+3 || dy>0 && Y>=Deck[a.Bottom].Y-3) continue;
                    Ground=-1; Climbing=i; X=a.X; Vx=Vy=0; jumpBuffer=0; break;
                }
            }
            if(Climbing>=0 && (jumpBuffer>0 || (Math.Abs(dx)>.78f && Math.Abs(dy)<.3f)))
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
                Vx=Dash>0 ? Facing*1020 : Approach(Vx,dx*441,(Ground<0?2200:3600)*Step);
                float next=X+Vx*Step;
                if(Ground>=0 && !Deck[Ground].Covers(next))
                {
                    int adjacent=-1;
                    for(int i=0;i<Deck.Length;i++)
                        if(Deck[i].Covers(next) && Math.Abs(Deck[i].Y-Y)<32) adjacent=i;
                    if(adjacent>=0) { Ground=adjacent; Y=Deck[Ground].Y; }
                    else if(Math.Abs(dx)>.48f && dy<.45f && Dash<=0 && AutoLeap()) Jump();
                    else Ground=-1;
                }
                X=Math.Max(35,Math.Min(1637,next));
                if(Level==2 && Ground>=0 && Ground!=Lift)
                    X=Math.Max(Deck[Ground].L,Math.Min(Deck[Ground].R,X));
                if(Ground<0)
                {
                    float old=Y;
                    if(Dash<=0) Vy+=2000*Step;
                    Y+=Vy*Step;
                    for(int i=0;i<Deck.Length;i++)
                    {
                        Floor deck=Deck[i];
                        if(!deck.Covers(X) || old>(i==Lift?oldLift:deck.Y)+.2f || Y<deck.Y || Vy<0) continue;
                        if(Vy>450) { Landing=.16f; Emit?.Invoke(Effect.Land,X,deck.Y); }
                        Ground=i; Y=deck.Y; Vy=0; break;
                    }
                }
                if(Ground>=0) Stride+=Math.Abs(Vx)*Step*.044f;
            }
            if(Y>914) Hurt(true);
            if(Ground>=0 && Ground!=Lift && Invincible<=0 && Deck[Ground].L+60<X && X<Deck[Ground].R-60)
            {
                bool clear=true;
                foreach(Bot b in Bots) if(b.Deck==Ground && Math.Abs(b.X-X)<180) clear=false;
                if(clear) { checkpoint=Ground; safeX=X; }
            }
            foreach(Bot bot in Bots) Patrol(bot);
            for(int i=0;i<Gems.Length;i++)
            {
                if(Gems[i].Taken || Math.Abs(X-Gems[i].X)>50 || Math.Abs(Y-55-GemY(i))>67) continue;
                Gems[i].Taken=true; Count++; Chain=Math.Min(5,Chain+1); ChainTime=2.25f;
                Score+=100+25*(Chain-1); Pop=.32f;
                Emit?.Invoke(Effect.Pickup,Gems[i].X,GemY(i));
                if(All) Emit?.Invoke(Effect.Open,Exit,ExitY-64);
            }
            if(All && Ground==ExitDeck && Math.Abs(X-Exit)<61)
            {
                Won=true; Score+=500+Math.Max(0,1000-(int)(Clock*15))+(Hits==0?500:0);
                Burst(Effect.Win);
            }
        }
        bool AutoLeap()
        {
            if(Level==1) return Ground==2 && Vx>0 || Ground==3 && Vx<0;
            if(Ground==Lift) return true;
            if(Ground==0 || Ground==2) return Vx>0;
            if(Ground==1 || Ground==3 || Ground==5) return Vx<0;
            return false;
        }
        void Jump()
        {
            Ground=-1; Vy=-746; jumpBuffer=coyote=0; grabLock=.16f;
            Emit?.Invoke(Effect.Jump,X,Y);
        }
        void Patrol(Bot b)
        {
            b.Stun=Dec(b.Stun);
            if(b.Stun>0) { b.Speed=0; return; }
            Floor f=Deck[b.Deck];
            float target=Echo>0?EchoX:X;
            bool chase=f.Covers(target) && (Echo>0 || Math.Abs(Y-f.Y)<95 && Math.Abs(X-b.X)<430);
            if(chase && Math.Abs(target-b.X)>10) b.Dir=target>b.X?1:-1;
            if(b.X<=f.L+42) b.Dir=1;
            if(b.X>=f.R-42) b.Dir=-1;
            b.Speed=(chase?196:100)*b.Dir;
            b.X+=b.Speed*Step; b.Stride+=Math.Abs(b.Speed)*Step*.058f;
            if(Echo>0 && Math.Abs(EchoX-b.X)<54 && Math.Abs(EchoY-f.Y)<77)
            { b.Stun=2.4f; Emit?.Invoke(Effect.Strike,b.X,f.Y-52); return; }
            if(Math.Abs(b.X-X)>56 || Math.Abs(f.Y-Y)>79) return;
            if(Dash>0) { b.Stun=2.5f; Score+=75; Emit?.Invoke(Effect.Strike,b.X,f.Y-52); }
            else if(Invincible<=0) Hurt(false);
        }
        void Hurt(bool fall)
        {
            Burst(Effect.Hurt); Hits++; Invincible=2; ChainTime=0; Score=Math.Max(0,Score-100);
            if(!fall) { Vy=-330; Ground=-1; Vx=Facing*160; }
            else { X=safeX; Ground=checkpoint; Y=Deck[checkpoint].Y; Vx=Vy=0; }
            Climbing=-1; Dash=0; grabLock=.12f;
        }
    }
}
