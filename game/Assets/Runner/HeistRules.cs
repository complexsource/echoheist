using System;
using static System.Math;

namespace EchoHeist
{
    public static class HeistRules
    {
        public const int TapeLimit=60*240, Version=11;
        public static readonly string[] Tasks={"Escape with no hits","Leave Dash unused","Distract a patrol","Chain five crystals","Beat the target time","Find the hidden cache","Use two echoes","Stun two different patrols","Escape at least 20% under par","Use no more than one dash","Chain four crystals with no hits"};
        public static readonly string[] Titles={"One chance","Quiet feet","Double agent","Gold rush","Fast exit","Hidden cargo","Seeing double","Short circuit","Lightning run","One boost","Diamond cut"};
        public static int Today => (int)(DateTime.UtcNow-new DateTime(2025,1,1)).TotalDays;
        // Each block visits all five districts. Offset the route within each one
        // so five consecutive days do not all land on the same difficulty.
        static int Cycle(int period)=>(period%Vault.Count+Vault.Count)%Vault.Count;
        public static int DailyVault(int day){
            int d=Cycle(day), district=d%5;
            return 1+district*10+(d/5+district*3)%10;
        }
        public static int WeeklyVault(int week,int leg){
            int w=Cycle(week);
            return 1+(w+leg*2)%5*10+(w/5+leg*3)%10;
        }
        public static int Challenge(int day){
            int level=DailyVault(day),task=(day%Tasks.Length+Tasks.Length)%Tasks.Length;
            if(level<=10)return task==7 && level==1?2:task;
            // Crossings have no patrol stun counter. Use only objectives with
            // a verified route, including a dash-free variant where supported.
            if(task==0 || task==4 || task==5 || task==8)return task;
            if((task==6 || task==2) && level<=20)return 6;
            if(level==11 || level==18 || level==21 || level==31 || level==41)return task%2==0?1:9;
            return task%3==0?0:task%3==1?4:5;
        }
        public static bool Meets(RunnerGame g,int task)
        {
            switch(task){
                case 0:return g.Hits==0;
                case 1:return g.Dashes==0;
                case 2:return g.Lures>0;
                case 3:return g.PeakChain==5;
                case 4:return g.Clock<=Vault.Par[g.Level-1];
                case 5:return g.Secret;
                case 6:return g.Replays>=2;
                case 7:return g.Stuns>=2;
                case 8:return g.Clock<=Vault.Par[g.Level-1]*.8f;
                case 9:return g.Dashes<=1;
                default:return g.Hits==0 && g.PeakChain>=4;
            }
        }

        // All input sent to the simulation uses the same precision as an archived race.
        public static int Pack(float x,float y,int commands,bool held)=>
            ((int)Round(Max(-1,Min(1,x))*127)+127) | (((int)Round(Max(-1,Min(1,y))*127)+127)<<8) |
            ((commands&7)<<16) | (held?1<<19:0);
        public static void Apply(RunnerGame g,int input)
        {
            g.Tick(((input&255)-127)/127f,(((input>>8)&255)-127)/127f,
                (input&65536)!=0,(input&131072)!=0,(input&262144)!=0,(input&524288)!=0);
        }
        public static string Encode(int[] inputs,int length)
        {
            if(length<=0 || length>TapeLimit || length>inputs.Length)return "";
            var bytes=new byte[length*4];int cursor=0;
            for(int i=0;i<length;){
                int word=inputs[i], run=1;
                while(run<255 && i+run<length && inputs[i+run]==word)run++;
                bytes[cursor++]=(byte)run;bytes[cursor++]=(byte)word;
                bytes[cursor++]=(byte)(word>>8);bytes[cursor++]=(byte)(word>>16);i+=run;
            }
            return Convert.ToBase64String(bytes,0,cursor);
        }
        public static int Decode(string tape,int[] output)
        {
            if(string.IsNullOrEmpty(tape)||tape.Length>TapeLimit*6)return 0;
            byte[] b;try{b=Convert.FromBase64String(tape);}catch(FormatException){return 0;}
            if(b.Length%4!=0)return 0;
            int count=0;
            for(int i=0;i<b.Length;i+=4){
                int n=b[i],word=b[i+1]|b[i+2]<<8|b[i+3]<<16;
                if(n==0||count+n>output.Length||count+n>TapeLimit||b[i+1]==255||b[i+2]==255||b[i+3]>15)return 0;
                while(n-->0)output[count++]=word;
            }
            return count;
        }

        // Phase is measured between successive left foot strikes. A fixed local
        // counter-translation cancels the body's travel while the sole is planted.
        public static void Sole(float phase,float span,int sign,out float x,out float lift,out float toe)
        {
            float f=phase/(2*(float)PI)+(sign<0?.5f:0);
            float d=(f-(float)Floor(f))*2*span;
            const float plant=40;
            x=20-d;lift=toe=0;
            if(d<=plant)return;
            float t=(d-plant)/(2*span-plant);
            float a=(float)Sin(PI*t);
            x=-20+40*t*t*(3-2*t);
            lift=(10+.31f*(span-40))*a*(1.18f-.36f*t);
            toe=a*(-42+58*t);
        }
        public static void Rung(float phase,int sign,out float height,out float reach)
        {
            float cycle=phase/(2*(float)PI)+(sign<0?.5f:0);
            cycle-=(float)Floor(cycle);
            // On the support half the ankle tracks the rung in world space.
            height=9+31*(cycle<.5f?cycle*2:(1-cycle)*2);
            reach=15+11*Max(0,-(float)Sin(2*PI*cycle));
        }
        public static float StepLength(float speed)=>40+42*Max(0,Min(1,(Abs(speed)-80)/350));
        // Stick is in units of thumb travel. Keep an established axis through the
        // diagonal band until the player deliberately changes direction.
        public struct Stick
        {
            public float X,Y;
            public void Move(float x,float y,bool attached)
            {
                float ax=Abs(x),ay=Abs(y),mag=Max(ax,ay);
                if(mag<(X==0 && Y==0?.125f:.085f)){ X=Y=0;return; }
                float bias=attached?.72f:Y!=0?.81f:X!=0?1.19f:1.04f;
                if(ay>ax*bias){
                    X=0;Y=Sign(y)*Scale(ay);
                }else{
                    X=Sign(x)*Scale(ax);Y=0;
                }
            }
            static float Scale(float amount)
            {
                float a=Max(0,Min(1,(amount-.085f)/.755f));
                // Fine adjustments by the centre, full tilt before the rim.
                return a<=0?0:Min(1,.18f+.82f*a*(.7f+.30f*a));
            }
        }
        // Process at the fixed tick BEFORE recording. Guides, Arena and the score
        // verifier all receive ordinary two-axis inputs, including the upward kick.
        public struct SwimControl
        {
            int kick;
            float coastX,coastY;
            public static float Pressure(float reach){
                // A small dead zone and a long precision band for lining up with bells.
                float f=Max(0,Min(1,(reach-.105f)/.78f));
                return f*(.69f+.31f*f);
            }
            public int Sample(RunnerGame g,float x,float y,int actions,bool held){
                if(g.Transfer>0 || g.Respawn>0){
                    this=default;
                    return Pack(0,0,0,false);
                }
                if((actions&1)!=0)kick=10;
                if(y>.22f)kick=0; // Deliberate dive always wins.
                else if(held || kick>0)y=-1;
                if(kick>0)kick--;
                var c=g.Room;
                float u=g.U;
                if(x==0 && y==0){
                    // Short, bounded glide on release. Do not coast into a lock or through a dash.
                    float drag=g.BellInReach || g.Dash>0?0:.86f;
                    x=coastX*drag;y=coastY*drag;
                    if(x*x+y*y<.0025f)x=y=0;
                }
                if(c.Form!=0 && Abs(u-514)<95){
                    float open=c.LowReef?-1:1;
                    float clearance=(g.Y-c.ReefLip)*open;
                    // Slide along the stone when pushing into it. Never override a deliberate dive or climb.
                    if(clearance<10 && x*c.Dir*(514-u)>0 && Abs(y)<.15f && Abs(x)>.2f)
                        y=open*Abs(x)*.82f;
                    // Skim the edge when crossing instead of diving into the slab and being ejected sideways.
                    if(Abs(u-514)<57 && clearance<39 && y*open<0)y=0;
                }
                if(g.Y>=c.Y && y>0 || g.Y<=c.Y-482 && y<0)y=0;
                float length=Max(1,(float)Sqrt(x*x+y*y));
                coastX=x/length;coastY=y/length;
                return Pack(coastX,coastY,actions,held);
            }
        }
        public struct ActionQueue
        {
            int dash,echo;
            static bool Ready(int requested,float cooldown,ref int ticks,bool bell=false)
            {
                if(requested!=0 && cooldown<=(bell?.28f:.125f))ticks=bell?18:9;
                if(ticks<=0)return false;
                ticks--;
                if(cooldown>RunnerGame.Step)return false;
                ticks=0;return true;
            }
            public int Consume(int pressed,float dashCooldown,float echoCooldown,bool bell=false)
            {
                int result=pressed&1;
                if(Ready(pressed&2,dashCooldown,ref dash))result|=2;
                if(Ready(pressed&4,echoCooldown,ref echo,bell))result|=4;
                return result;
            }
        }
    }
}
