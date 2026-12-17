using UnityEngine;
using static UnityEngine.Mathf;
using A=EchoHeist.ActionKey;

namespace EchoHeist
{
    internal sealed partial class RunnerArt
    {
        // The platform lips, locked aim, signal front and safe altitude share
        // coordinates with the simulation. No cues depend on wall-clock time.
        void DrawPassage(RunnerGame g){
            int zone=g.Zone,hue=Spectra[zone],d=g.RouteDirection;
            float y=g.Horizon,t=g.PassageTick/60f,bob=Quiet?0:Sin(3*t)*7;
            float sx=g.Axis(g.StationX),fx=g.Axis(g.FarX),end=g.Axis(g.PortalU),tx=g.Axis(g.TrapU);
            bool open=g.TrialOpen;
            int color=open?Cyan:g.EchoStation?Violet:0xffc150;
            float turn=g.Mechanism*2.5f;
            // Tapered islands with a continuous running surface and suspended
            // supports. The seam endpoints come from the physical floor.
            for(int i=0;i<16;i++){
                float a=i*105-4,b=a+105,ax=g.Axis(a),bx=g.Axis(b);
                float x=(ax+bx)*.5f,ay=g.FloorAt(a),by2=g.FloorAt(b),h=(ay+by2)/2;
                float depth=34+12*((g.ProfileKey+i*3)%5);
                Rope(zone==2?Prop.Wire:Prop.Metal,ax,ay+20,bx,by2+20,44,17);
                Rope(zone==3?Prop.Beam:zone==4?Prop.Wire:Prop.Metal,ax,ay+24,bx,by2+24,33,-8);
                Rope(Prop.Glow,ax,ay+2,bx,by2+2,3,-28);
                if(i%4==0){
                    Part(Prop.Metal,x,h+26+depth/2,39,36,depth,0,26);
                    for(int k=-1;k<=1;k+=2)Rope(Prop.Metal,x,h+depth+3,x+k*95,h+19,16,27);
                    Part(zone==3?Prop.Flower:zone==1?Prop.Coral:zone==4?Prop.Halo:Prop.Valve,x,h+60,-25,.72f,.72f,Quiet?0:t*27+i*37);
                    if(zone==3)for(int k=-1;k<=1;k+=2)Part(Prop.Leaf,x+k*50,h+49,15,k*.84f,.84f,k*18);
                    if(!Quiet)for(int j=0;j<4;j++){
                        float z=Repeat(t*89+i*134+j*111,470);
                        Light(x+Sin(z*.02f+i)*27,h-z,5+j,6+j,hue,.33f,65,zone==1);
                    }
                }else{
                    if(i%2==0)Part(Prop.Wire,x,h+21,-29,35,7,0,4);
                    Light(x,h+21,29,4,hue,.72f,-58);
                }
            }
            float sy=g.FloorAt(g.StationX),fy=g.FloorAt(g.FarX),ey=g.FloorAt(g.PortalU);
            float pickup=g.FloorAt(245),beam=g.FloorAt(g.BeamX);
            if(g.PinDeck && !g.Underpass){
                float hx=g.Axis(g.FerryU),hy=g.FloorAt(g.FerryU)-g.TravelHeight;
                Part(Prop.Lift,hx,hy,21,.86f,.8f);
                if(g.Suppressed)for(int i=-1;i<=1;i+=2)
                    Light(hx+i*59,hy+13,14,14,Violet,.95f,-45,true);
            }
            float shadow=Clamp01(1-g.Height/380);
            Light(g.X,y,40+12*shadow,6,hue,.14f+shadow*.53f,0);
            if(g.Underpass){
                for(int i=0;i<5;i++){
                    Part(Prop.Halo,g.Axis(764),y-156,90,1.7f+i*.86f,1.7f+i*.86f,i*42+(Quiet?0:t*17));
                    Light(g.Axis(764),y-156,76+31*i,76+31*i,0xffc953,.22f,20,true);
                }
                if(!g.Stashed)Solid(crystal,g.Axis(764),y-158+bob,-44,turn);
                Solid(door,end,ey-70,27);return;
            }
            if(g.HasLoft && !g.Stashed){
                Light(g.Axis(66),g.PassageBase-91,39,93,0xffc958,.45f);
                for(int s=-1;s<=1;s+=2)Rope(Prop.Wire,g.Axis(75),g.PassageBase-89,g.Axis(103),g.PassageBase-89+25*s,7,-68);
            }
            if(g.Gear!=Gift.None && g.LastBeat<0){
                float x=g.Axis(245);
                Part(g.Gear==Gift.Leap?Prop.Flower:g.Gear==Gift.Anchor?Prop.Halo:g.Gear==Gift.Guard?Prop.Shield:Prop.Valve,x,pickup-70+bob,-9,.85f,.85f,Quiet?0:t*41);
                Light(x,pickup-70+bob,45,45,hue,.74f,-97,true);
            }
            float plateY=sy-(g.UseHigh?149:g.TaskKey==A.Flip && g.Latched?290:0);
            if(g.PlatformRide){
                float x=g.Axis(g.Latched?g.FloatU:open?g.FarX:g.StationX);
                float h=g.FloorAt(g.Latched?g.FloatU:open?g.FarX:g.StationX)-(g.Latched?g.LiftTop:open?110:0);
                Part(zone==3?Prop.Scarab:Prop.Lift,x,h+(zone==3?28:0),-13);
                Rope(Prop.Wire,sx,sy+30,fx,fy-95,5,72);
            }else{
                Solid(pad,sx,sy,-38);
                Light(sx,plateY-11,81,12,color,.78f,-64);
                if(g.UseHigh)Part(zone==3?Prop.Bud:Prop.Halo,sx,plateY,-54,1,1,turn);
            }
            if(!open){
                if(g.EchoStation || g.TaskKey==A.Mirror || g.TaskKey==A.Flip){
                    for(int i=0;i<4;i++){
                        float f=Quiet?.25f*i:Repeat(t*.65f+i*.25f,1);
                        Light(Lerp(sx,fx,f),Lerp(sy,fy,f)-42-Sin(f*PI)*28,9,7,g.Partner?Cyan:Violet,.92f,-74);
                    }
                }
                Part(Prop.Halo,sx,plateY-68,31,.94f,.94f,Quiet?0:t*63);
                Light(sx,plateY-69,52,54,color,.86f,-64,true);
                if(g.UnderRoof){
                    Part(Prop.Lift,sx,plateY-140,32);
                    for(int i=-2;i<=2;i++)Part(Prop.Hot,sx+i*40,plateY-104,0,17,8);
                }
                if(g.TaskKey==A.Relay || g.TaskKey==A.Push){
                    Part(Prop.Metal,g.Carrying?g.X:g.Axis(g.Cargo),y-(g.Carrying?151:43),8,80,80,0,52);
                    Part(Prop.Valve,g.Carrying?g.X:g.Axis(g.Cargo),y-(g.Carrying?151:43),-34,1,1,turn);
                }
                if(g.Machine){
                    float m=Repeat(g.Mechanism,144);
                    Part(Prop.Valve,sx,sy-195,15,1.4f,1.4f,turn);
                    Light(sx,sy-195,54,54,g.Window?Cyan:0xff744c,.91f,-48,true);
                    Light(sx,sy-195,54+Min(m,144-m)*.58f,54+Min(m,144-m)*.58f,color,.83f,-48,true);
                }
                if(g.TaskKey==A.Chord){
                    for(int i=0;i<2;i++){
                        float x=sx+(i*2-1)*40,h=sy-191-i*57;
                        Part(Prop.Chime,x,h,46,1,1,Quiet?0:Sin(t*6+i)*15);
                        if((i==1)==g.CueUp)Light(x,h,48,48,0xffcf62,.94f,5,true);
                    }
                }
                if(g.OldShadow){
                    Replay(g.ShadowPose,false);
                    for(int i=8;i<=88;i+=8){
                        var p=g.History[(g.Written-i)%216];
                        Light(p.X,p.Y-38,6,6,Violet,.68f,-147);
                    }
                }
                if(g.TaskKey==A.Flip){
                    Part(Prop.Metal,(sx+fx)/2,y-394,35,Abs(sx-fx)+210,32,0,45);
                    Light(fx,fy-316,45,31,0xffda4a,.92f,-145,true);
                }
                if(g.RingTask && g.Latched){
                    float pulse=g.Axis(g.Signal);
                    Light(pulse,y-116,71,109,Cyan,.88f,-152,true);
                    if(g.TaskKey==A.Cool)Part(Prop.Cooler,pulse,y-139,32,d,1);
                    if(g.TaskKey==A.Gale || g.TaskKey==A.Resonate)
                        for(int i=0;i<4;i++)Light(pulse-i*27*d,y-179+12*i,69,6,hue,.69f,-46);
                    if(g.TaskKey==A.Rewind)for(int i=0;i<6;i++){
                        float x=g.StationX+29+i*60;
                        Part(Prop.Slab,g.Axis(x),y-128+Clamp01((x-g.Signal)/120)*128,9,1.2f,1);
                    }
                }
                if(g.EchoStation || g.TaskKey==A.Mirror || g.Carrying || g.TaskKey==A.Push || g.TaskKey==A.Flip){
                    Solid(pad,fx,fy,-33);
                    Light(fx,fy-17,84,19,g.Latched?Cyan:Violet,.86f,-136);
                    if(g.Partner)Light(sx,sy-70,77*g.Echo/3,77*g.Echo/3,Violet,.85f,-186,true);
                }
                if(g.ClosedBarrier)Part(Prop.Wire,sx+116*d,sy-70,18,6,143,0,7);
            }
            if(g.BossTarget){
                float aim=g.Axis(g.BossAim),h=g.FloorAt(g.BossAim)-g.BossAltitude-51;
                Light(aim,h,100,69,0xff6749,.86f,-185,true);
                float f=g.BossCountdown/(float)g.TellTicks;
                for(int k=-1;k<=1;k+=2){
                    float x=aim+k*(39+65*f);
                    Part(Prop.Hot,x,h,-165,6,93,0,4);
                    Rope(Prop.Hot,x,h-46,x-16*k,h-46,5,-166);
                }
            }
            if(g.Seal>0 || g.TargetStrike || g.TaskKey==A.Scout || g.TaskKey==A.Lure){
                bool scout=g.TaskKey==A.Scout;
                float chase=g.Marked?Pow(Clamp01(1-g.StrikeTime/24f),2):0;
                float ax=Lerp(g.Latched?sx:fx+Cos(t*2)*123,g.Axis(g.StrikeX),chase);
                float ay=Lerp(y-336+bob,y-66,chase);
                float scale=scout?.79f:g.Seal>0?1.75f:1;
                if(g.Seal>0){
                    if(g.BossTarget){
                        float q=1-g.BossCountdown/(float)g.TellTicks;
                        ax=Lerp(ax,g.Axis(g.BossAim),q);
                        ay=Lerp(ay,g.FloorAt(g.BossAim)-65,q*q*q*q);
                    }
                    for(int i=-1;i<=1;i++){
                        Part(Prop.Wire,ax+19*i,ay-81,12,11,28-10*Abs(i),-24*i,6);
                        Light(ax+19*i,ay-95+5*Abs(i),7,7,0xffc659,.96f);
                    }
                }
                if(open && !g.BossTarget && (g.Seal==0 || g.PhaseAge>g.TellTicks))
                    ay-=Min(360,(g.PhaseAge-(g.Seal>0?g.TellTicks:0))*10);
                Part(zone==3?Prop.Owl:zone==1?Prop.Ray:zone==2?Prop.Ram:zone==4?Prop.Wisp:Prop.Hound,ax,ay,38,-scale*d,scale,chase*32*d);
                if(zone==3 || zone==1)for(int wing=-1;wing<=1;wing+=2)
                    Part(zone==3?Prop.Feather:Prop.Fin,ax+wing*27*scale,ay,56,wing*scale*1.5f,scale,wing*(Quiet?23:12+Sin(t*10)*33));
                if(scout && !open){
                    Rope(g.Partner?Prop.Glow:Prop.Hot,ax,ay+31,g.Partner?sx:g.X,y-71,4,48);
                    Light(g.Partner?sx:g.X,y-69,57,64,g.Partner?Violet:0xff7065,.71f,-150,true);
                }
                if(g.Marked){
                    float x=g.Axis(g.StrikeX);
                    Light(x,y-42,105,55,0xff6048,.74f,-127,true);
                    Light(x,y-42,104*g.StrikeTime/g.TellTicks,54,0xffca63,.61f);
                    Rope(Prop.Hot,ax,ay,x,y-61,3,49);
                }
                if(g.Seal>0)for(int i=0;i<3;i++)
                    Light(ax+(i-1)*31,ay-95,10,10,i<g.Armour?0xffb445:Cyan,1,-76,true);
            }
            float by=beam-g.ExitHeight;
            Part(Prop.Slab,g.Axis(g.BeamX+21),by,16,4.51f,1);
            if(!g.HighRoute)Light(g.Axis(g.BeamX),by-33,23,23,0xffc24b,.8f,-22,true);
            if(g.Beat.Danger!=Threat.Clear){
                bool unsafeNow=g.Sweeping && !g.Suppressed && !g.TrialShelter;
                int c=unsafeNow?0xff463c:g.Telegraph?0xffbc39:Cyan;
                if(g.Beat.Danger==Threat.Rush)
                    Part(zone==3?Prop.Beetle:zone==1?Prop.Ray:Prop.Hound,tx,beam-36,-31,-d*.81f,.85f);
                else if(g.Beat.Danger==Threat.Crush){
                    Part(Prop.Lift,tx,unsafeNow?by+5:by-126,60,.63f,.92f);
                    Rope(Prop.Metal,tx,beam-324,tx,unsafeNow?by+5:by-118,29,73);
                }else{
                    Part(g.Beat.Danger==Threat.Scan?Prop.Eye:Prop.Valve,tx,beam-34,4,1,1,turn);
                    if(unsafeNow)Part(Prop.Hot,tx,beam-38,-64,98,66,0,12);
                }
                Light(tx,beam-38,58,42,c,.95f,-72,true);
                Light(tx,beam-38,58,41,c,unsafeNow?.62f:.1f,-85);
                for(int i=-1;i<=1;i++)Light(tx+24*i,beam+8,13,9,c,1,-105);
            }
            Solid(door,end,ey-70,27);
            Light(end,ey-70,117,128,open?Cyan:0xff735f,.56f,-52);
            if(open)for(int i=-1;i<=1;i+=2)Rope(Prop.Glow,end-32*d,ey-75+i*28,end,ey-75,9,-71);
            if(g.GuardTime>0 || g.AbilityTime>0 && g.Gear==Gift.Veil)
                Light(g.X,g.Y-65,74,85,g.GuardTime>0?0x7affbb:Violet,.88f,-188,true);
            if(!Quiet && g.AbilityTime>0 && (g.Gear==Gift.Speed||g.Gear==Gift.Burst||g.Gear==Gift.Leap))
                for(int i=-1;i<=1;i+=2)Part(Prop.Petal,g.X+18*i,g.Y-14,-128,i*.8f,.8f,i*34);
        }
    }
}
