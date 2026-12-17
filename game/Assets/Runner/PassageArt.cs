using UnityEngine;
using static UnityEngine.Mathf;
using A=EchoHeist.ActionKey;

namespace EchoHeist
{
    internal sealed partial class RunnerArt
    {
        // The platform lips, locked aim, signal front and safe altitude share
        // coordinates with the simulation. No cues depend on wall-clock time.
        // Keep the route readable without sound. Ground marks follow the
        // locked strike, never the player's later position.
        void StrikeWarning(RunnerGame g,float aim,float remaining,int hue){
            float x=g.Axis(aim),h=g.FloorAt(aim)-g.BossAltitude-51;
            float width=g.WatchRange;
            Light(x,h,width,69,0xff6749,.86f,-185,true);
            for(int k=-1;k<=1;k+=2){
                float target=x+k*width;
                Part(Prop.Hot,target,h,-165,5,90,0,4);
                float mark=x+k*width*remaining;
                Rope(Prop.Glow,mark,h-53,mark-14*k,h-53,6,-166);
            }
            if(!Quiet)Light(x,h,Max(4,width*remaining),60*remaining+3,hue,.72f,-186,true);
        }
        void Landmark(RunnerGame g,float t,int col){
            float x=g.Axis(742+(g.Motif%6)*56),floor=g.FloorAt(g.Along);
            float y=floor-308+(g.Motif%4)*22,d=g.RouteDirection;
            float turn=Quiet?0:t*26;
            int side=g.Motif%2==0?-1:1;
            // These sit two depth layers behind the playable ledge.
            switch(g.Zone){
                case 0:
                    for(int k=-1;k<=1;k+=2){
                        Rope(Prop.Metal,x+k*125,y-76,x+k*125,y+96,9,108);
                        for(int j=0;j<3;j++)Light(x+k*125,y+15+j*23,6,6,j==g.PhaseStep?col:0xffb443,.83f,60);
                    }
                    Rope(Prop.Metal,x-132,y-61,x+132,y-61,19,132);
                    for(int j=0;j<4;j++)Rope(Prop.Wire,x-78+j*47,y-76,x-105+j*47,y-45,9,107);
                    break;
                case 1:
                    for(int j=0;j<4;j++){
                        float u=Quiet?.19f*j:Repeat(t*.24f+.25f*j,1);
                        float bx=x+76*Sin(u*6+j),by=y+110-u*217;
                        Light(bx,by,13+j*3,13+j*3,col,.78f,40,true);
                        Part(Prop.Fin,bx+23*side,by,150,side*.41f,.45f,turn+j*47);
                    }
                    Part(Prop.Reef,x,y+156,135,1.26f,1.28f);break;
                case 2:
                    for(int k=-1;k<=1;k+=2){
                        Part(Prop.Valve,x+k*57,y,147,1.72f,1.72f,turn*k*3);
                        Part(Prop.Metal,x+k*56,y+115,163,21,224,0,9);
                        Light(x+k*56,y,16,16,g.Suppressed?Cyan:0xff7821,.74f,60,true);
                    }
                    break;
                case 3:
                    for(int k=-1;k<=1;k+=2){
                        float px=x+side*85*k;
                        float sway=Quiet?0:12*Sin(t*2+.9f*k);
                        Rope(Prop.Beam,px,y-305,px+sway,y,5,166);
                        Part(Prop.Flower,px+sway,y,142,.7f,.7f,sway*2);
                        Part(Prop.Leaf,px+sway+k*23,y-34,153,k*.86f,.78f,sway+14*k);
                    }
                    break;
                default:
                    for(int j=0;j<3;j++)
                        Part(Prop.Halo,x,y,148+j*3,2.22f-j*.5f,2.22f-j*.5f,side*turn*(j-1)+12*j);
                    for(int j=0;j<2;j++){
                        float a=(turn*(j==0?2:-5)+g.Motif*14)*Deg2Rad,r=71-j*22;
                        Rope(Prop.Wire,x,y,x+r*Cos(a),y+r*Sin(a),7,107);
                    }
                    break;
            }
        }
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
            if(!g.Underpass && g.Seal==0 && !g.TargetStrike && !g.EchoStation && !g.Machine)Landmark(g,t,hue);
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
                if(g.RareLive){
                    float x=g.Axis(g.RareU),ry=g.Horizon-g.RareY-52;
                    Part(Prop.Halo,x,ry,3,1.23f,1.23f,Quiet?0:turn);
                    Light(x,ry,52,52,0xffbf50,.82f,-50,true);
                    Solid(crystal,x,ry+bob,-64,turn);
                    Light(x,ry+67,g.Encore*.29f,4,0xffd872,.95f,-18);
                }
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
            if(g.BossTarget)StrikeWarning(g,g.BossAim,g.BossCountdown/(float)g.TellTicks,hue);
            else if(g.Aftershock)StrikeWarning(g,g.SentinelAim,1-g.EncoreAge/(float)g.EncoreDelay,hue);
            if(g.Seal>0 || g.TargetStrike || g.TaskKey==A.Scout || g.TaskKey==A.Lure){
                bool scout=g.TaskKey==A.Scout;
                float chase=g.Marked?Pow(Clamp01(1-g.StrikeTime/24f),2):0;
                float ax=Lerp(g.Latched?sx:fx+Cos(t*2)*123,g.Axis(g.StrikeX),chase);
                float ay=Lerp(y-336+bob,y-66,chase);
                float scale=scout?.79f:g.Seal>0?1.75f:1;
                if(g.Seal>0){
                    float arrival=Quiet?1:SmoothStep(0,1,Clamp01(g.PassageTick/42f));
                    ay-=(1-arrival)*224;
                    ax+=d*(1-arrival)*133;
                    if(g.BossTarget || g.Aftershock){
                        float q=g.BossTarget?1-g.BossCountdown/(float)g.TellTicks:g.EncoreAge/(float)g.EncoreDelay;
                        float lockU=g.BossTarget?g.BossAim:g.SentinelAim;
                        ax=Lerp(ax,g.Axis(lockU),SmoothStep(0,1,q));
                        ay=Lerp(ay,g.FloorAt(lockU)-65-g.BossAltitude,q*q*q*q);
                        if(!Quiet)ax+=Sin(q*PI)*(zone==3?94:35)*d;
                    }
                    if(zone==0)for(int k=-1;k<=1;k+=2)Part(Prop.Shield,ax+k*73,ay+18,51,k*.78f,1.14f,-k*13);
                    if(zone==1)for(int k=0;k<4;k++)Part(Prop.Tendril,ax+d*(43+k*29),ay+12+Sin(t*4-k*.6f)*13,58,1-k*.14f,.88f,k*9);
                    if(zone==2)for(int k=-1;k<=1;k+=2)Part(Prop.Valve,ax+k*64,ay+7,41,.87f,.87f,k*turn);
                    if(zone==4)Part(Prop.Halo,ax,ay,59,2.28f,2.28f,turn);
                    if(open && !Quiet && g.PhaseAge>=g.TellTicks+5){
                        float u=Clamp01((g.PhaseAge-g.TellTicks-5)/35f);
                        for(int j=0;j<10 && u<1;j++){
                            float a=j*PI*.2f;
                            Light(g.Axis(g.BossAim)+Cos(a)*u*191,g.FloorAt(g.BossAim)-79-Sin(a)*u*121,
                                7,6,g.SealCounter?Cyan:hue,1-u,-73);
                        }
                    }
                    for(int i=-1;i<=1;i++){
                        Part(Prop.Wire,ax+19*i,ay-81,12,11,28-10*Abs(i),-24*i,6);
                        Light(ax+19*i,ay-95+5*Abs(i),7,7,0xffc659,.96f);
                    }
                }
                if(open && !g.BossTarget && !g.Aftershock && (g.Seal==0 || g.PhaseAge>=g.TellTicks+5)){
                    float outAge=g.PhaseAge-(g.Seal>0?g.TellTicks+5:0);
                    float f=SmoothStep(0,1,Clamp01(outAge/43f));
                    if(g.Seal>0){
                        float lockX=g.Axis(g.BossAim);
                        ax=Lerp(lockX,ax+d*173,f);
                        ay=Lerp(g.FloorAt(g.BossAim)-65-g.BossAltitude,ay-198,f);
                        scale*=1-.55f*f;
                    }else ay-=f*362;
                }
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
                if(g.Beat.Danger==Threat.Rush){
                    float cycle=g.PulseAge*PI*2/g.PulseTicks;
                    int face=Sin(cycle)>0?-d:d;
                    Part(zone==3?Prop.Beetle:zone==1?Prop.Ray:zone==2?Prop.Ram:zone==4?Prop.Wisp:Prop.Hound,tx,beam-36+bob,-31,face*.81f,.85f,Quiet?0:Sin(cycle*5)*5);
                    if(!Quiet && unsafeNow)for(int j=1;j<=3;j++)Light(tx-face*j*26,beam-36+j*6,12-j*2,4,c,1-j*.22f,-70);
                }
                else if(g.Beat.Danger==Threat.Crush){
                    Part(Prop.Lift,tx,unsafeNow?by+5:by-126,60,.63f,.92f);
                    Rope(Prop.Metal,tx,beam-324,tx,unsafeNow?by+5:by-118,29,73);
                }else{
                    Part(g.Beat.Danger==Threat.Scan?Prop.Eye:Prop.Valve,tx,beam-34,4,1,1,turn);
                    if(g.Beat.Danger==Threat.Scan){
                        float focus=g.TrialShelter?tx:g.X;
                        Rope(Prop.Wire,tx,beam-38,tx+Clamp(focus-tx,-135,135),beam-118,3,60);
                        Light(tx,beam-39,16,16,c,1,-75,true);
                    }else if(g.Beat.Danger==Threat.Sweep)
                        Part(Prop.Wire,tx,beam-34,-20,90,7,Quiet?0:turn*4,6);
                    if(unsafeNow){
                        for(int j=-2;j<=2;j++)
                            Part(Prop.Hot,tx+18*j,beam-37,-64,5,63+Sin(t*20+j)*6,0,7);
                    }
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
