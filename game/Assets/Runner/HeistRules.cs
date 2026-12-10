using System;
using static System.Math;

namespace ShadowRunner
{
    public static class HeistRules
    {
        public const int TapeLimit=60*240, Version=4;
        public static readonly string[] Tasks={"Escape with no hits","Leave Dash unused","Distract a patrol","Build a 5x chain","Beat the target time","Find the hidden cache","Use two echoes","Stun two different patrols","Escape at least 20% under par","Use no more than one dash","Reach a 4x chain with no hits"};
        public static readonly string[] Titles={"One chance","Quiet feet","Double agent","Gold rush","Fast exit","Hidden cargo","Seeing double","Short circuit","Lightning run","One boost","Diamond cut"};
        public static int Today => (int)(DateTime.UtcNow-new DateTime(2025,1,1)).TotalDays;
        public static int DailyVault(int day)=>day%10+1;
        public static int WeeklyVault(int week,int leg)=>(week*3+leg*3)%10+1;
        public static int Challenge(int day)=>day%Tasks.Length==7 && DailyVault(day)==1?2:day%Tasks.Length;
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
                float bias=Y!=0 || attached?.74f:X!=0?1.26f:1.08f;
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
        public struct ActionQueue
        {
            int dash,echo;
            static bool Ready(int requested,float cooldown,ref int ticks)
            {
                if(requested!=0 && cooldown<=.125f)ticks=9;
                if(ticks<=0)return false;
                ticks--;
                if(cooldown>RunnerGame.Step)return false;
                ticks=0;return true;
            }
            public int Consume(int pressed,float dashCooldown,float echoCooldown)
            {
                int result=pressed&1;
                if(Ready(pressed&2,dashCooldown,ref dash))result|=2;
                if(Ready(pressed&4,echoCooldown,ref echo))result|=4;
                return result;
            }
        }
        public static float ButtonRadius(int i,bool large)=>(i==0?82:66)*(large?1.14f:1);
        public static float Target(int i,bool large)=>ButtonRadius(i,large)+18;
        public static float ButtonX(int i,bool large)=>i==0?1546:i==1?(large?1315:1342):1478;
        public static float ButtonY(int i,bool large)=>i==0?809:i==1?834:large?589:615;
    }
}
