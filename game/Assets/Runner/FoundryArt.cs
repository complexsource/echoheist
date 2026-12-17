using UnityEngine;
using static UnityEngine.Mathf;

namespace EchoHeist
{
    internal sealed partial class RunnerArt
    {
        // The machine lights sample the same simulation state as their contacts.
        // Only the idle fans and exhaust use the presentation clock.
        float HammerLift(RunnerGame g){
            if(g.Coolant>0)return 1;
            return SmoothStep(0,1,Min(Clamp01((g.PulsePhase-.86f)*4),Clamp01((g.PulsePeriod-g.PulsePhase)*9)));
        }
        void DrawFoundry(RunnerGame g,Vault.Chamber c){
            float t=Quiet?0:time;
            int d=c.Dir,deck=c.Y-c.Rise,socket=c.At(g.Station),dock=c.At(c.Dock);
            const int amber=0xffb435;
            if(c.Hoist){
                float top=g.Deck[c.Floor+1].Y;
                if(g.HasRungs){
                    Part(Prop.Steps,dock,c.Y,0,1,c.Rise/200f);
                    if(!g.Powered){
                        float h=deck-35-7*Sin(5*t);
                        for(int s=-1;s<=1;s+=2)
                            Rope(Prop.Glow,dock,h,dock+s*17,h+15,7,-45);
                    }
                }else{
                    for(int j=-1;j<=1;j+=2)Rope(Prop.Wire,dock+j*84,c.Y,dock+j*84,deck-155,10,58);
                    Solid(pad,c.At(c.Pad),c.Y,-45);
                    for(int j=-1;j<=1;j++)Light(c.At(c.Pad)+j*22,c.Y-10,14,19,g.Powered?Cyan:Violet,.94f,-73);
                    Light(dock,top-15,82,18,g.Powered?Cyan:Violet,.8f,-80);
                }
                Part(Prop.Lift,dock,top,-8);
            }
            // A striped baffle retracts as the runner exits the skid.
            if(g.LowDuct){
                float openness=g.Cooled?Clamp01((g.CoolingWindow-g.Coolant)*5):0;
                float lift=c.Pulse?HammerLift(g):1;
                float h=deck-lift*(88+104*openness);
                Part(Prop.Shield,socket,h,0);
                Light(socket,h,158,16,g.Cooled?Cyan:amber,.7f,-71);
                if(!g.Cooled && !g.HammerDown)for(int s=-1;s<=1;s+=2)
                    Rope(Prop.Glow,socket-88*d,deck-38,socket-88*d+s*16,deck-54,6,-52);
            }
            if(g.HasValve){
                float vy=deck-69;
                Part(Prop.Metal,socket,deck-29,23,18,62,0,14);
                Part(Prop.Valve,socket,vy,-27,1,1,g.Valve*238);
                for(int k=0;k<9;k++){
                    float a=(k-4)*.34f;
                    Light(socket+60*Sin(a),vy-60*Cos(a),10,10,g.Valve*9>=k+1?Cyan:amber,.93f,-86);
                }
            }
            if(c.Form==6){
                for(int s=-1;s<=1;s+=2){
                    float px=socket+s*22;
                    Part(Prop.Metal,px,deck-86,14,19,178,0,19);
                    for(int k=0;k<6;k++)Part(g.Cooled?Prop.Glow:Prop.Wire,px,deck-23-k*24,-6,26,10,0,12);
                }
                if(!g.Cooled)for(int j=0;j<6;j++){
                    float f=Repeat(t*1.8f+j*.17f,1);
                    Light(socket+d*(86-f*168),deck-80,12,139,Violet,.94f*Sin(f*PI),-61);
                }
            }
            if(g.HasDrone)Cooler(g,c,socket,deck,t);
            if(!g.Cooled && (g.HasDrone || g.HasValve)){
                float lockX=c.At(g.HasValve && g.Valve<1?g.Station+110:1149+c.Offset);
                Part(Prop.Metal,lockX,deck-52,-17,17,104,0,16);
                Part(Prop.Hot,lockX,deck-55,-28,7,94);
                Light(lockX,deck-55,42,116,0xff481a,.5f,-41);
            }
            if(g.HasHeat){
                Burners(c.At(1268),c.Y,g.Cooled && !g.Venting,t);
                if(g.Coolant>0 && g.Coolant<.65f)
                    Light(c.At(1268),c.Y-9,157,44,amber,.83f+.15f*Sin(t*16),-101);
            }
            if(c.Gap)Burners(c.At(382),c.Y+86,false,t);
            if(c.Pulse){
                float x=c.At(c.HazardX);
                int tint=g.HammerDown?0xff3421:g.HammerWarning?amber:Cyan;
                if(!g.LowDuct){
                    float head=deck-1-178*HammerLift(g);
                    Part(Prop.Metal,x,head-184,12,32,302,0,18);
                    Part(Prop.Wire,x-8,head-184,-1,6,293,0,7);
                    Solid(piston,x,head,-29);
                }
                for(int k=-1;k<=1;k++)Light(x+32*k,deck-10,22,13,tint,.97f,-101);
                if(g.HammerDown && !Quiet && g.PulsePhase<.33f){
                    float spark=g.PulsePhase*3;
                    for(int j=-4;j<=4;j++){
                        float a=Abs(j)*.23f;
                        Light(x+j*(16+spark*22),deck-9-(28+77*a)*Sin(spark*PI),
                            10,5,j%2==0?0xffedbc:amber,1-spark,-84);
                    }
                }
                if(g.HammerWarning || g.HammerDown){
                    Light(x,deck-64,106,151,tint,.39f,-84);
                    for(int k=-1;k<=1;k+=2)Part(Prop.Hot,x+k*52,deck-58,-64,4,112);
                }
            }
            if(g.NeedsFuse){
                float gate=c.At(1570);
                Part(Prop.Metal,gate,c.Y-191,-61,88,29,0,12);
                Part(g.Fuse?Prop.Glow:Prop.Hot,gate,c.Y-191,-80,g.Fuse?70:21,14);
                if(!g.Fuse)Light(g.EnemyX,g.EnemyY-86,34,34,amber,.9f,-254,true);
            }
            float belt=g.Deck[c.Floor].Surface==Surface.Left?-1:1;
            if(c.Form==6 && !g.Cooled)belt=Sign(g.MagnetPull)*d;
            for(int i=0;i<5;i++){
                float u=52+i*86+Repeat(t*117*belt*d,86);
                if(!c.Pit(u) && u<c.Dock-98)Light(c.At(u),c.Y,39,6,amber,.89f,-90);
            }
        }
        // A quiet, static representation for the map outside the live room.
        void FoundryMap(RunnerGame g,Vault.Chamber c){
            int deck=c.Y-c.Rise,x=c.At(c.Machine(g.Level));
            if(c.Hoist){
                if(c.Rungs)Part(Prop.Steps,c.At(c.Dock),c.Y,0,1,c.Rise/200f);
                else Solid(pad,c.At(c.Pad),c.Y,-45);
                Part(Prop.Lift,c.At(c.Dock),g.Deck[c.Floor+1].Y,-8);
            }
            if(c.Duct(g.Level))Part(Prop.Shield,x,deck-88,0);
            else if(c.Pulse)Solid(piston,c.At(c.HazardX),deck-160,-29);
            if(c.Form==0 || c.Form==9 || c.Crucible(g.Level,g.Map.Rooms.Length))Part(Prop.Cooler,x,deck-179,-29);
            if(c.Form==2 || c.Form==5 || c.Crucible(g.Level,g.Map.Rooms.Length))Part(Prop.Valve,x,deck-69,-27);
            if(c.Beast)Part(c.Form==7 || c.Form==9?Prop.Ram:Prop.Beetle,c.At(1350),c.Y-37,-204);
        }
        void Burners(float x,float y,bool cold,float t){
            Part(Prop.Burner,x,y+6,-45);
            Light(x,y-15,196,85,cold?Cyan:0xff4712,.59f,-71);
            for(int j=-2;j<=2;j++){
                float nozzle=x+j*25,wave=Sin(t*14+3*j)+Sin(t*23+j*.8f);
                if(!cold)Part(Prop.Torch,nozzle,y-6,-67,1,.93f+.13f*wave,3*wave);
                Light(nozzle,y-13,23,cold?21:65,cold?Cyan:0xffbc36,.88f,-89);
                if(!Quiet){
                    float a=Repeat(j*.36f+t*(cold?.96f:1.42f),1);
                    Light(nozzle+wave*a*14,y-16-a*117,cold?14+a*26:6,cold?26:11,
                        cold?0xb2fcff:0xffc039,(1-a)*(cold?.48f:1),-94);
                }
            }
        }
        void Cooler(RunnerGame g,Vault.Chamber c,float socket,int deck,float t){
            float fly=g.Coolant<=0?0:SmoothStep(0,1,Min((g.CoolingWindow-g.Coolant)*2.3f,g.Coolant*3));
            float x=Lerp(socket,c.At(1268),fly),y=Lerp(deck-179,c.Y-174,fly)-Sin(fly*PI)*84+Sin(t*4)*6;
            Part(Prop.Cooler,x,y,-29,1,1,-c.Dir*Sin(fly*PI)*12);
            for(int s=-1;s<=1;s+=2){
                Part(Prop.Glow,x+s*46,y-23,-33,18+26*Abs(Cos(t*21)),3);
                Light(x+s*46,y+18,15,25,Cyan,.72f,-47);
            }
            if(fly<=0){
                Light(x,y+3,123,107,Violet,.48f,-22,true);
                Light(socket,deck-6,131,17,Violet,.91f,-46);
            }else{
                for(int j=-2;j<=2;j++){
                    float f=Quiet?.8f:Repeat(t*3+j*.41f,1);
                    float to=c.At(1268+j*23);
                    Rope(Prop.Glow,x,y+24,to,c.Y-10,2,-35);
                    Light(Lerp(x,to,f),Lerp(y+21,c.Y-12,f),9+f*13,24,0xbdfffa,.86f,-48);
                }
            }
        }
    }
}
