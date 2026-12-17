using UnityEngine;
using static UnityEngine.Mathf;

namespace EchoHeist
{
    internal sealed partial class RunnerArt
    {
        // Unit scenery reused by both the live camera and route cameras. Only
        // moving parts need an individual transform. Static decks batch per room.
        enum Prop { Beam,Wire,Metal,Glow,Hot,Eye,Petal,Feather,Root,Halo,Valve,Flower,Slab,Coral,Ray,Owl,Beetle,Wisp,Hound,Leg,Fin,Shell,Lift,Reed,Fluke,Tendril,Reef,Cooler,Burner,Torch,Shield,Steps,Ram,Scarab,Bud,Leaf,Chime,Briar,Count }
        Mesh[] pieces;
        void DisposeDistrict(){
            if(pieces==null)return;
            foreach(var p in pieces)if(p)Object.Destroy(p);
            pieces=null;
        }
        void PrepareDistrict(RunnerGame g){
            if(pieces!=null)return;
            pieces=new Mesh[(int)Prop.Count];
            for(int i=0;i<pieces.Length;i++){
                var m=new RunnerMesh();
                var type=(Prop)i;
                const int coal=0x15142e,ice=0x97fffb,coral=0xff4775,brass=0xffac3a;
                void Orb(float x,float y,float z,float w,float h,float d,int color,float tilt=0,float glow=0)=>
                    m.Form(x,y,z,w,h,d,color,.82f,tilt,0,glow);
                switch(type){
                    case Prop.Beam:case Prop.Wire:case Prop.Metal:case Prop.Glow:case Prop.Hot:
                        m.Bar(0,0,0,1,1,1,i==0?0x367b75:i==1?0xc78a51:i==2?0x354461:i==3?0x6ffff1:0xff6851,0,i>=3?.95f:.08f);break;
                    case Prop.Eye:
                        Orb(0,0,0,14,14,12,ice,0,.94f);break;
                    case Prop.Scarab:
                        Orb(0,-1,0,78,33,24,0x112a43);
                        Orb(0,9,-8,78,24,24,0x18a899);
                        Orb(0,12,-17,53,18,19,0x74efba);
                        m.Bar(0,24,1,186,11,42,0x235957);
                        m.Bar(0,30,-7,184,5,47,0xc2ff92,0,.77f);
                        Orb(59,1,-21,29,20,15,coal);
                        for(int k=0;k<2;k++)Orb(51+15*k,2,-35,5,8,4,ice,0,1);
                        for(int k=0;k<3;k++)Orb(-41+k*24,-3,-28,7,6,4,brass,0,.63f);
                        break;
                    case Prop.Leaf:
                        Orb(0,0,0,54,15,15,0x157877,0,.03f);
                        Orb(0,5,-9,53,11,11,0x48cb92,0,.07f);
                        m.Bar(0,5,-17,89,3,4,0xd7ff8a,0,.58f);
                        for(int k=-1;k<=1;k++)m.Bar(k*23,0,-17,15,2,4,0xb0e778,31,.25f);
                        break;
                    case Prop.Bud:
                        for(int k=0;k<6;k++){
                            float a=k*PI/3;
                            Orb(Cos(a)*22,Sin(a)*22,0,31,14,15,0x6536a6,60*k);
                            Orb(Cos(a)*26,Sin(a)*26,-12,23,10,9,0xbb77ff,60*k,.43f);
                        }
                        Orb(0,0,-21,21,21,13,coal);
                        for(int k=-1;k<=1;k++)
                            m.Bar(k*8,0,-35,4,k==0?24:14,4,0xffdbf9,0,.89f);
                        break;
                    case Prop.Chime:
                        Orb(0,8,0,19,22,17,0xe27a2c);
                        Orb(0,12,-4,16,17,15,0xffd967,0,.32f);
                        m.Bar(0,-9,0,45,7,33,brass,0,.53f);
                        Orb(0,-17,0,6,8,7,0xffefa0,0,.84f);
                        break;
                    case Prop.Briar:
                        for(int k=-2;k<=2;k++){
                            Orb(19*k,27-Abs(k)*9,0,13,45-Abs(k)*6,12,0xa22456,-k*13);
                            Orb(23*k,63-Abs(k)*16,-4,9,19,10,0xff4057,-k*13,.56f);
                            Orb(24*k,74-Abs(k)*16,-8,5,10,5,0xffd4a0,-k*13,.9f);
                        }
                        break;
                    case Prop.Petal:
                        Orb(0,0,0,24,11,8,0xff87c4,0,.18f);Orb(3,3,-4,17,6,5,0xffbcce);break;
                    case Prop.Feather:
                        for(int j=0;j<4;j++){
                            Orb(43-j*3,12-j*7,1+j,50-j*5,10,7,0x553578,23-j*7);
                            Orb(70-j*5,21-j*10,-4,18-j,5,5,0xff8a44,23-j*7,.32f);
                        }break;
                    case Prop.Fin:
                        Orb(21,0,0,36,23,12,0x31254f,9);
                        Orb(26,5,-5,31,16,10,0xb12a62,13);
                        Orb(30,16,-12,28,4,3,0xffbd69,13,.89f);
                        Orb(28,1,-15,13,3,2,coral,13,1);break;
                    case Prop.Fluke:
                        Orb(13,1,0,29,11,7,0x452446,16);
                        Orb(16,6,-4,27,6,4,0xff7060,16,.68f);
                        Orb(34,13,-6,12,3,2,0xffeca5,19,1);break;
                    case Prop.Tendril:
                        Orb(0,-13,0,4,17,4,0xfa5184,0,.72f);
                        Orb(0,-29,0,5,6,5,0xffe2a0,0,1);break;
                    case Prop.Reef:
                        m.Bar(0,0,0,108,100,46,0x112338);
                        m.Bar(0,0,-18,88,99,22,0x275273);
                        for(int s=-1;s<=1;s+=2){
                            m.Bar(s*49,0,-25,6,98,6,0x57bbc2,0,.46f);
                            for(int k=-2;k<=2;k++)m.Bar(s*24,k*20,-32,28,7,5,0x142f4d,s*17);
                        }
                        break;
                    case Prop.Root:
                        for(int j=0;j<5;j++)Orb(j*14,Sin(j*1.1f)*8,0,16,7,7,j%2==0?0x48c67a:0xa5dd5b,j%2==0?34:-34);
                        break;
                    case Prop.Halo:case Prop.Valve:
                        for(int j=0;j<16;j++){
                            float a=j*PI/8;
                            m.Bar(35*Cos(a),35*Sin(a),0,16,6,10,type==Prop.Halo?0xca8aff:brass,90+j*22.5f,.61f);
                            if(type==Prop.Valve && j%4==0)m.Bar(Cos(a)*46,Sin(a)*46,0,29,12,13,brass,j*22.5f);
                        }
                        if(type==Prop.Valve){
                            m.Bar(0,0,0,73,7,7,brass);m.Bar(0,0,0,7,73,7,brass);
                            Orb(0,0,-8,13,13,12,coal);Orb(0,0,-16,8,8,5,ice,0,.65f);
                        }break;
                    case Prop.Flower:
                        for(int j=0;j<8;j++){
                            float a=j*PI/4;Orb(31*Cos(a),28*Sin(a),0,25,14,11,j%2==0?coral:0xff86b5,j*45,.23f);
                        }
                        Orb(0,0,-14,23,23,17,brass);Orb(0,3,-26,15,14,9,0xffef90,0,.64f);
                        break;
                    case Prop.Slab:
                        m.Bar(0,-10,0,51,20,40,0x766ddd);m.Bar(0,0,-6,51,5,53,0xabe3ff,0,.86f);
                        m.Bar(0,-14,-21,18,18,5,brass,45,.5f);
                        break;
                    case Prop.Coral:
                        for(int j=-3;j<=3;j++){
                            Orb(13*j,36-Abs(j)*9,6,11,49-Abs(j)*6,12,j%2==0?coral:0xe7869a,-j*12);
                            Orb(20*j,80-Abs(j)*17,-4,7,11,8,0xffb398,-j*15,.42f);
                        }break;
                    case Prop.Reed:
                        for(int j=0;j<6;j++)Orb(j*11,10+j%2*8,0,8,27,10,j%2==0?0x2ca285:0x208691,22-j*8);break;
                    case Prop.Ray:
                        Orb(0,0,0,57,40,32,0x40183a);
                        Orb(0,5,-7,53,36,31,0xd53d56);
                        Orb(0,24,-22,42,15,14,0xff7957);
                        Orb(0,-11,-18,47,25,22,0xffda98);
                        m.Form(0,0,-32,47,23,15,coal,.59f);
                        for(int s=-1;s<=1;s+=2){
                            Orb(s*20,2,-47,14,7,4,0xff345f,s*23,1);
                            Orb(s*20,2,-51,9,4,2,0xfff9bd,s*23,1);
                            Orb(s*42,21,-30,6,6,5,brass,0,.87f);
                        }
                        Orb(0,34,-27,9,6,4,0xffea96,0,1);break;
                    case Prop.Cooler:
                        // Ceramic hull, recessed visor and two independent impellers.
                        Orb(0,2,0,38,23,23,0x1c5373);
                        Orb(0,9,-3,35,22,24,0xc8efff);
                        Orb(0,6,-13,29,15,19,coal);
                        for(int s=-1;s<=1;s+=2){
                            Orb(s*11,6,-31,4,8,4,ice,0,.98f);
                            m.Bar(s*38,2,2,24,8,9,0x3680a0);
                            Orb(s*46,4,-4,11,12,11,0x408ad9);
                            m.Bar(s*46,12,0,5,18,6,ice,0,.67f);
                            Orb(s*46,-8,-3,7,6,6,ice,0,.95f);
                        }
                        m.Bar(0,-17,0,22,14,17,coal);
                        m.Bar(0,-25,0,25,6,19,ice,0,1);
                        break;
                    case Prop.Burner:
                        for(int j=-2;j<=2;j++){
                            m.Bar(j*25,0,-5,24,21,24,coal);
                            m.Bar(j*25,6,-6,20,9,26,0x909ab0);
                            m.Bar(j*25,11,-4,13,4,16,brass,0,.84f);
                        }
                        m.Bar(0,-8,-19,132,10,10,0x474661);
                        break;
                    case Prop.Torch:
                        Orb(0,29,0,13,32,10,0xff390a,-5,.85f);
                        Orb(2,47,-6,8,35,7,0xff950e,5,.92f);
                        Orb(0,21,-12,8,24,6,0xffed7a,-4,1);
                        break;
                    case Prop.Shield:
                        m.Bar(0,25,0,144,45,44,coal);
                        m.Bar(0,49,0,151,12,48,0x696c83);
                        m.Bar(0,4,0,150,9,48,0xff7e1c,0,.79f);
                        for(int k=-2;k<=2;k++)m.Bar(k*25,26,-24,12,32,6,brass,-32,.55f);
                        m.Bar(0,91,8,45,78,35,0x405573);
                        for(int k=0;k<4;k++)m.Bar(0,62+k*17,-13,54,6,9,0x1b2336);
                        break;
                    case Prop.Steps:
                        for(int s=-1;s<=1;s+=2){
                            m.Bar(s*37,100,5,14,216,18,0x23273b);
                            m.Bar(s*37,100,-5,9,214,12,brass,0,.36f);
                        }
                        for(int k=1;k<=6;k++)m.Bar(0,k*29,-3,69,8,11,0xffd875,0,.41f);
                        break;
                    case Prop.Ram:
                        m.Bar(0,-12,0,90,34,43,0x2c1c35);
                        Orb(0,8,0,51,30,26,0xc63620);
                        m.Bar(0,6,-25,69,22,12,coal);
                        m.Bar(0,6,-34,54,7,8,0xff3831,0,1);
                        for(int s=-1;s<=1;s+=2){
                            m.Bar(s*41,28,0,16,46,21,brass,-s*31,.26f);
                            m.Bar(s*41,-6,-12,11,31,26,0xa4a0b5,s*12);
                            Orb(s*27,-23,-21,16,16,8,0x171426);
                            Orb(s*27,-23,-29,10,10,4,0xde622a,0,.6f);
                        }
                        break;
                    case Prop.Owl:case Prop.Beetle:case Prop.Wisp:
                        bool owl=type==Prop.Owl,bug=type==Prop.Beetle;
                        int hue=owl?0x5f337e:bug?0xcd4526:0x5b449e;
                        Orb(0,0,0,43,owl?47:bug?29:35,29,hue);
                        Orb(0,-8,-13,31,owl?34:21,19,owl?0xdba279:0x242040);
                        for(int s=-1;s<=1;s+=2){
                            if(owl || bug)Orb(s*28,25,0,11,27,8,hue,-s*34);
                            Orb(s*18,5,-26,19,18,12,coal);
                            Orb(s*17,5,-38,10,11,5,owl?brass:coral,0,.95f);
                            Orb(s*17,5,-41,4,8,3,0xfff3c4,0,.85f);
                            if(bug)for(int k=0;k<3;k++)m.Bar(s*(22+k*11),-24+k*3,3,8,29,8,0x54243b,s*27);
                        }
                        if(owl)Orb(0,-7,-34,6,11,7,brass);
                        if(type==Prop.Wisp)for(int j=-2;j<=2;j++)Orb(j*13,-30,2,8,25-j*j*2,12,0x9e61ea,-16,.32f);
                        break;
                    case Prop.Hound:
                        Orb(-5,40,0,41,19,21,0x742343,-7);Orb(12,42,0,23,25,23,0xb73934);
                        m.Form(33,61,0,25,22,20,coal,.5f,8);
                        m.Bar(42,63,-19,30,7,3,coral,10,1);
                        m.Bar(52,51,0,26,14,24,0xbc3448,4);
                        m.Bar(18,79,0,14,29,18,0xc64d47,35);
                        m.Bar(-51,50,0,42,9,9,0xe3424b,-29);
                        m.Bar(-66,58,-1,12,9,11,0xff9551,-29,1);
                        for(int j=0;j<3;j++)m.Bar(-26+j*10,42,-20,5,19,5,coral,29,.85f);break;
                    case Prop.Leg:
                        Orb(0,-10,0,9,16,9,0x361e37,10);m.Bar(3,-24,0,9,19,11,0x9e3b4b,14);
                        m.Bar(7,-33,-2,19,9,15,0xf25553);break;
                    case Prop.Shell:
                        Orb(0,2,0,46,34,26,0x421938);
                        Orb(0,9,-6,43,31,25,0xde3876,0,.23f);
                        Orb(-9,27,-21,22,8,6,0xffb0a5,12,.61f);
                        Orb(0,-10,-18,49,12,17,0x291536);
                        Orb(0,-14,-24,44,6,13,0xff597f,0,.86f);
                        for(int j=-1;j<=1;j+=2)Orb(j*13,2,-34,6,9,5,0xfff7e1,0,1);
                        break;
                    case Prop.Lift:
                        m.Bar(0,-17,0,204,35,42,0x522e32);m.Bar(0,-4,-7,204,9,55,0xffb450);
                        for(int j=-4;j<=4;j++)m.Bar(j*21,-19,-23,12,21,6,0xff952e,-23,.24f);
                        break;
                }
                pieces[i]=m.Finish(type.ToString());
            }
        }
        void Part(Prop part,float x,float y,float z,float sx=1,float sy=1,float angle=0,float depth=1){
            Draw(pieces[(int)part],Matrix4x4.TRS(new Vector3(x,-y,z),Quaternion.Euler(0,0,angle),new Vector3(sx,sy,depth)),metal,scenery);
        }
        void Rope(Prop part,float x,float y,float x2,float y2,float width,float z){
            float a=x2-x,b=y-y2;
            Part(part,(x+x2)/2,(y+y2)/2,z,Sqrt(a*a+b*b),width,Atan2(b,a)*Rad2Deg,width);
        }
        static readonly int[] Spectra={0x47faff,0x54ffc0,0xffac39,0xff9ade,0xbe9cff};
        // Sentinels use the existing material, prop pool and additive batch.
        // Brackets stay readable without flashes or colour discrimination.
        void SentinelArt(RunnerGame g){
            if(g.Transfer>0 || g.Respawn>0)return;
            int z=g.Zone;
            float t=Quiet?0:time,phase=t*3;
            if(g.Finale && g.Armour>0){
                float px=Clamp(g.X+(836-g.X)*.63f,210,1462);
                float py=(g.District?g.Room.Y-435:g.Y-231)+13*Sin(phase);
                py=Clamp(py,bounds.yMin+135,bounds.yMax-115);
                int hue=Spectra[z];float scale=1.22f+(3-g.Armour)*.14f;
                float tilt=Sin(phase*.6f)*9;
                Light(px,py,130,108,hue,.52f,105);
                for(int s=-1;s<=1;s+=2){
                    float flap=s*Sin(phase*1.3f)*24;
                    if(z==0)Part(Prop.Slab,px+58*s,py,75,1.15f,1,flap+67*s);
                    if(z==1){
                        Part(Prop.Fin,px+49*s,py,78,2*s,1.85f,flap);
                        Part(Prop.Fluke,px+127*s,py-31*s*Sin(flap*Deg2Rad),78,s*1.3f,1.35f,flap*1.2f);
                    }
                    if(z==2)Part(Prop.Valve,px+62*s,py-22,86,.9f,.9f,s*t*70);
                    if(z==3)Part(Prop.Feather,px+27*s,py,77,s*1.6f,1.35f,flap+s*12);
                    if(z==4)Part(Prop.Halo,px+50*s*Cos(phase),py+Sin(phase)*29*s,90,1.75f,.87f,s*phase*24);
                }
                Part(z==0?Prop.Hound:z==1?Prop.Ray:z==2?Prop.Ram:z==3?Prop.Owl:Prop.Wisp,px,py+(z==0?63:0),51,scale,scale,tilt);
                for(int i=0;i<g.Armour;i++)Light(px+30*(i-(g.Armour-1)*.5f),py-68,11,12,hue,.94f,-48,true);
            }
            if(g.LockTicks<=0 && g.Afterglow<=0)return;
            float x=g.MarkX,y=g.MarkY-44;
            bool active=g.LockTicks>0;
            int tone=active?(g.Escaped?Cyan:g.Exposed?0xff486b:0xffc64a):g.Reflected?Cyan:0xff8669;
            float pulse=active?Clamp01((float)g.LockTicks/g.Windup):0;
            float w=g.RadiusX,h=g.RadiusY;
            if(!active){Light(x,y,w*1.35f,h*1.35f,tone,g.Afterglow/30f,-368,true);return;}
            if(z==1)Light(x,y,w,h,tone,.97f,-376,true);
            if(z==3)for(int s=-1;s<=1;s+=2)for(int k=-1;k<=1;k+=2)
                Rope(g.Escaped?Prop.Glow:Prop.Hot,x+w*s,y,x,y+h*k,3,-366);
            if(z!=1 && z!=3){
                for(int s=-1;s<=1;s+=2){
                    Part(g.Escaped?Prop.Glow:Prop.Hot,x+w*s,y,-366,3,h*2,0,2);
                    for(int k=-1;k<=1;k+=2)Light(x+s*(w-11),y+k*h,25,7,tone,.96f,-372);
                }
            }
            Light(x,y-h-10,w,6,0x0c223c,.72f,-375);
            Light(x,y-h-10,w*pulse,5,tone,1,-376);
            if(!Quiet && !g.Escaped)Light(x,y,w*(.65f+pulse),h*(.65f+pulse),tone,.42f,-345,true);
        }
        void Hound(RunnerGame.Bot b){
            int dir=b.Dir;
            for(int s=-1;s<=1;s+=2)for(int k=-1;k<=1;k+=2){
                float p=Sin(b.Stride)*s*k;
                Part(Prop.Leg,b.X+s*24,b.Y-35-7*Max(0,p),-212+k*14,dir,b.Stun>0?.45f:1,p*29);
            }
            Part(Prop.Hound,b.X,b.Y+(b.Stun>0?18:3*Cos(b.Stride*2)),-216,dir,1,dir*Sin(b.Stride*2)*3);
        }
        void Manta(RunnerGame g,Vault.Chamber c,bool live){
            float x=live && g.Awake?g.EnemyX:c.At(1340);
            float y=(live && g.Awake?g.EnemyY:c.Y-245)-54;
            if(!Visible(y))return;
            bool stunned=live && g.StunTime>0;
            bool lure=live && g.Echo>0 && !stunned;
            float target=live?(lure?g.EchoX:g.X):c.At(92);
            float turn=Clamp((target-x)/155,-1,1);
            float fade=stunned?SmoothStep(0,1,Min(g.StunTime,2.55f-g.StunTime)*5):0;
            float t=Quiet?0:time;
            float wave=t*4.7f;
            float bank=-turn*9+Sin(t*2.2f)*3;
            int hue=stunned?Cyan:lure?Violet:0xff485c;
            // Tapered two-joint wings. Only the armoured core can make contact.
            Light(x,y,142,104,0x130d31,.89f,-103);
            Light(x,y,121,88,hue,.47f,-111);
            for(int s=-1;s<=1;s+=2){
                float flap=bank*.58f+s*Lerp(23*Sin(wave+s*turn*.31f),-33,fade);
                Part(Prop.Fin,x+34*s,y,-149,s,1,flap);
                Part(Prop.Fluke,x+s*(34+44*Cos(flap*Deg2Rad)),y-s*44*Sin(flap*Deg2Rad),-145,s,1,
                    flap+s*(17*Sin(wave-.88f)-10));
            }
            Part(Prop.Ray,x,y,-202,1,1,bank+fade*154);
            if(stunned){
                for(int k=0;k<3;k++)Light(x+39*Cos(t*4+k*2.094f),y-57+6*Sin(t*4+k*2.094f),11,11,0xffe166,1,-272);
                Light(x,y,68,54,Cyan,.46f,-269,true);
            }else{
                float beat=Quiet?.5f:.5f+.5f*Sin(time*6);
                Light(x,y,70,52,hue,.45f+beat*.29f,-266,true);
                if(lure && !Quiet){
                    for(int k=0;k<5;k++){
                        float f=Repeat(time*1.7f+k*.2f,1);
                        Light(Lerp(x,g.EchoX,f),Lerp(y,g.EchoY-54,f),10,10,Violet,Sin(f*PI)*.88f,-121);
                    }
                }
            }
        }
        void Jelly(RunnerGame g,float x,float y,bool live){
            bool hot=live && g.PulseLive,charge=live && g.PulseWarning;
            float t=Quiet?0:time;
            float warning=charge?1-(g.PulsePeriod-g.PulsePhase)/.8f:0;
            float power=hot?1:warning;
            float bob=(1-power)*5*Sin(t*3);
            float head=y-13-power*15+bob;
            int hue=hot?0xff3852:charge?0xffbd44:0x6bffdc;
            Light(x,y,94,115,0x0d1334,.87f,-20);
            Light(x,y,84,103,hue,.32f+power*.34f,-25);
            // The bright moving rim reaches the damage footprint when the pulse fires.
            if(hot || charge){
                float r=Quiet?1:.68f+.32f*power;
                Light(x,y,60*r,92*r,hue,.96f,-140,true);
                if(hot && !Quiet){
                    float f=Repeat(g.PulsePhase*3,1);
                    Light(x,y,60+21*f,92+23*f,0xffb490,.86f*(1-f),-137,true);
                }
            }
            for(int k=-2;k<=2;k++){
                float sway=Sin(t*3+k*.8f);
                float length=.69f+power*(1.74f-Abs(k)*.21f);
                Part(Prop.Tendril,x+k*15,head+19,-65,1,length,k*6+sway*(14-power*8));
            }
            Part(Prop.Shell,x,head,-84,.84f+.16f*power+.06f*Sin(t*3),.74f+.25f*power-.07f*Sin(t*3),Sin(t*2)*5);
            Light(x,head+13,49,8,hue,.98f,-130);
            if(charge){
                Part(Prop.Hot,x,y-88,-92,7,19,0,6);
                Light(x,y-70,9,9,0xffe18e,1,-130);
            }
        }
        void Beast(RunnerGame g){
            var c=g.Room;
            if(!c.Beast || !g.Awake || c.World==4 && g.Written<88)return;
            float x=g.EnemyX,y=g.EnemyY-(c.World==2?37:54),t=g.LocalTime;
            if(g.Evolved && g.Garden && t<1.2f){
                float enter=SmoothStep(0,1,t/1.2f);
                Light(x,c.Y-7,48+21*enter,7,0xffb748,.73f);
                x+=c.Dir*(1-enter)*254;y-=(1-enter)*215;
            }
            bool down=g.StunTime>0;
            float beat=Quiet?0:Sin(t*8);
            float flap=down?-23:beat*30;
            if(g.Diving && !down){
                if(g.WingWarning)flap=32+beat*7;
                else if(g.DiveTicks>0)flap=-46;
                if(g.WingWarning){
                    float tx=c.At(g.WingU),ty=g.WingY-54;
                    float radius=49+Min(51,g.DiveTicks-24);
                    for(int s=-1;s<=1;s+=2){
                        Rope(Prop.Hot,tx+s*radius,ty-25,tx+s*radius,ty+25,5,-250);
                        Rope(Prop.Hot,tx+s*radius,ty+25,tx+s*(radius-18),ty+25,5,-250);
                    }
                    for(int k=1;k<8;k++){
                        float f=k*.125f;
                        Light(Lerp(x,tx,f),Lerp(y,ty,f),8,8,0xff592c,.85f,-243);
                    }
                }
            }
            if(!down){
                if(c.World==2){
                    // Spin the exposed wheels with the actual direction of travel.
                    float roll=Quiet?0:x*.079f;
                    for(int side=-1;side<=1;side+=2){
                        float hub=x+side*25;
                        Light(hub,y+26,14,14,0xff9e44,.82f,-240,true);
                        Light(hub+Cos(roll)*9,y+26+Sin(roll)*9,5,5,0xffefbd,.96f,-244);
                    }
                }else if(c.World==3)y+=beat*4;
                if(!Quiet && c.World!=4 && g.Echo>0){
                    float seek=Repeat(t*1.7f,1);
                    Light(Lerp(x,g.EchoX,seek),Lerp(y,g.EchoY-53,seek),13,10,Violet,Sin(seek*PI)*.8f,-103);
                }
            }
            if(c.World==3)for(int i=-1;i<=1;i+=2)
                Part(Prop.Feather,x+i*28,y,-154,i,1,i*flap);
            bool ram=g.InForge && (c.Form==7 || c.Form==9);
            if(ram && g.GuardAlert){
                float target=c.At(1200);
                Rope(Prop.Hot,x,y+13,target,y+13,3,-133);
                Light(x,y-34,64,46,0xff3824,Quiet?.8f:.69f+.3f*Sin(t*24),-250);
            }
            if(g.InForge && c.Form==8 && !down)
                for(int j=-1;j<=1;j+=2)Light(x+j*26,y+39,12,21+6*beat,0xffb330,.97f,-223);
            Part(c.World==2?(ram?Prop.Ram:Prop.Beetle):c.World==3?Prop.Owl:Prop.Wisp,x,y,-204,1,1,down?155:Sin(t*3)*6);
            Light(x,y,112,75,down?Cyan:0xff3077,.42f,-141);
            if(c.World==4 && !Quiet)for(int j=0;j<6;j++){
                var p=g.History[(g.Written-88-j*4+216)%216];
                if(p.Facing!=0)Light(p.X,p.Y-54,42,50,0xba4bff,.31f-j*.04f,-122);
            }
            if(down)for(int i=0;i<3;i++)Light(x+32*Cos(t*5+i*2.09f),y-57,9,9,0xffce58,.93f);
        }
        void DrawSkyline(RunnerGame g){
            if(g.Shelter>=0){
                float x=g.CoverX,y=g.Deck[g.Shelter].Y;
                if(!Visible(y))return;
                Part(Prop.Metal,x,y-79,94,153,158,0,30);
                for(int i=-1;i<=1;i+=2){
                    Part(Prop.Glow,x+72*i,y-80,66,6,146);
                    Rope(Prop.Glow,x+21*i,y-128,x,y-108,6,59);
                    Rope(Prop.Glow,x+21*i,y-109,x,y-89,6,59);
                }
                Light(x,y-55,114,118,g.Hidden?Cyan:0x3485ed,g.Hidden?.86f:.36f,-17);
                if(g.Hidden)for(int j=0;j<7;j++)Light(x,y-Repeat(j*22+time*61,149),106,7,Cyan,.66f,-340);
            }else if(g.HasCable && Visible(-155)){
                float a=g.Exit,b=g.Map.Spine[0],h=g.Deck[g.Map.Entry].Y-141;
                float px=a,py=h;
                for(int j=1;j<=8;j++){
                    float f=j/8f,x=Lerp(a,b,f),y=h-36*Sin(f*PI);
                    Rope(Prop.Metal,px,py,x,y,10,36);
                    Rope(Prop.Glow,px,py-3,x,y-3,3,13);
                    px=x;py=y;
                }
                for(int j=0;j<3;j++){
                    float f=Repeat(time*.57f+j/3f,1);
                    Light(Lerp(a,b,f),h-36*Sin(f*PI),23,13,Cyan,.82f,-30);
                }
                for(int k=0;k<2;k++){
                    float x=k==0?a:b;
                    Part(Prop.Metal,x,h+16,44,17,38,0,20);
                    Light(x,h,23,23,k==0?Violet:Cyan,.8f,-61);
                }
                float grip=g.ZipTicks>0?g.X:a,ry=g.ZipTicks>0?g.Y-141:h;
                Rope(Prop.Metal,grip,ry,grip,ry+31,7,-65);
                Part(Prop.Halo,grip,ry+30,-67,.46f,.46f);
            }
        }
        void Bubble(float x,float y,float r,float a,float z){
            Light(x,y,r,r,0x94f5ff,a,z,true);
            Light(x-r*.34f,y-r*.56f,r*.43f,r*.39f,0xeeffff,a*1.7f,z-1);
        }
        void Water(RunnerGame g,Vault.Chamber c){
            float t=time;
            // Flow ribbons move in world space. Sheltered bell pockets have no stream.
            for(int j=0;j<20;j++){
                float u=350+Repeat(j*197,960);
                float flow=c.Tide(u,g.LocalTime);
                if(Abs(flow)<6 || c.VerticalTide(u)!=0)continue;
                float f=Repeat(t*.68f+j*.21f,1);
                float x=c.At(u+(f-.5f)*flow),y=c.Y-83-j*83%390+5*Sin(t*2+j);
                float a=Sin(f*PI)*Min(.86f,Abs(flow)*.012f);
                Light(x,y,25,3,0x8cefff,a,-32);
                Light(x+Sign(flow)*c.Dir*14,y,6,5,0xe2ffff,a,-32);
            }
            float vent=c.VerticalTide(c.Form==6?600:1040);
            if(vent!=0)for(int j=0;j<19;j++){
                float f=Repeat(j*.41f+t*Abs(vent)/500,1);
                float x=c.At((vent<0?536:926)+j*51%(vent<0?144:230)+Sin(f*15+j)*7);
                float y=c.Y-42-500*(vent<0?f:1-f);
                Light(x,y,6,36,Cyan,.44f*Sin(f*PI),-21);
                Bubble(x,y+Sign(vent)*15,6+j%5,.8f*Sin(f*PI),-22);
            }
            for(int j=0;j<14;j++){
                float f=Repeat(j*.38f+t*(.106f+.032f*(j%3)),1);
                float u=86+j*487%1500;
                Bubble(c.At(u+10*Sin(j+f*13)),c.Y-560*f,5+j%5,.55f*Sin(f*PI),-85);
            }
            if(g.Respawn>0 || g.Transfer>0)return;
            // Sample actual travel, so the wake bends on turns and rises away after braking.
            for(int j=0;j<11;j++){
                float f=Repeat(j*.37f+t*1.6f,1);
                int age=1+(int)(f*33);
                if(g.Written<age)continue;
                var p=g.History[(g.Written-age)%g.History.Length];
                float a=(p.Dashing?1:p.Run)*Sin(f*PI);
                if(a<.06f)continue;
                Bubble(p.X-20*p.Turn+10*Sin(j*3+t*3),p.Y-55-f*51+j%4*6,5+f*5,a*.91f,-236);
            }
            if(g.Echo>0){
                float r=Repeat((3.6f-g.Echo)*.88f,1);
                Light(g.X,g.Y-59,72+215*r,72+215*r,0xadcdff,(1-r)*.5f,-44,true);
            }
        }
        void DrawDistrict(RunnerGame g,bool overview){
            var room=g.Room;float t=g.LocalTime;
            foreach(var c in g.Map.Rooms){
                if(!overview && c!=room && !(!g.InForge && g.Transfer>0 && c.Id==g.Section+1))continue;
                bool live=c==room;
                int y=c.Y,d=c.Dir;
                float end=c.At(1570);
                Solid(door,end,c.ExitHeight-70,27);
                bool ready=c.Id<g.Section || live && g.CompletedRoom;
                Light(end,c.ExitHeight-70,125,126,ready?Cyan:0xff735f,.55f,-52);
                for(int k=0;k<3;k++)Light(end+(k-1)*25,c.ExitHeight-146,11,11,g.Gems[c.Id*3+k].Taken?Cyan:0xffac3e,.94f);
                if(c.World==1){if(c.Beast)Manta(g,c,live);}
                else if(live)Beast(g);
                if(c.Id==g.Map.Rooms.Length-1 && !g.Bounty && (g.Secret || !overview)){
                    float bx=c.At(48),by=y-169+(Quiet?0:5*Sin(time*4));
                    for(int j=-1;j<=1;j++)Solid(crystal,bx+j*22,by+Abs(j)*18,-74,time*93+j*25);
                    Light(bx,by,88,83,0xffaa34,.48f);
                }
                if(c.World==1){
                    if(c.Form>0){
                        int s=c.LowReef?1:-1;
                        float rx=c.At(514),lip=c.ReefLip-s*54;
                        float len=c.LowReef?264:289;
                        Part(Prop.Reef,rx,lip+s*len*.5f,34,1,len/100);
                        Part(Prop.Coral,rx,lip+s*49,-9,1,s*.61f);
                        Part(Prop.Glow,rx,lip,-2,114,6,0,23);
                        if(live && c.BehindReef(g.Y) && Abs(g.U-514)<310){
                            float tip=lip-s*(35+(Quiet?0:7*Sin(time*4)));
                            for(int i=-1;i<=1;i+=2)Rope(Prop.Glow,rx+i*17,tip+s*14,rx,tip,6,-32);
                        }
                    }
                    for(int j=0;j<2;j++)if(j==1 || c.Twin){
                        bool shut=c.Id>g.Section || live && (g.RungBells&(1<<j))==0;
                        int x=c.At(c.Node(j)),h=y-c.Depth(j)-52;
                        bool near=shut && live && g.BellInReach && j==g.NextBell;
                        float scale=near?1.89f:1.64f;
                        Part(Prop.Halo,x,h,14,scale,scale,Quiet?0:time*18);
                        Light(x,h,104,104,shut?Violet:Cyan,.55f,-54);
                        if(near || !shut)Light(x,h,82,82,near?0xffefff:Cyan,.95f,-39,true);
                        if(!shut)continue;
                        float wall=x+d*153;
                        for(int k=0;k<12;k++){
                            float fy=y-29-k*46;
                            Light(wall,fy,17,60,Violet,.59f,-45);
                            Light(wall,fy,5,44,0xffdcff,.91f,-48);
                            Light(wall,fy+(Quiet?0:Repeat(time*75,46)),9,13,0xffeeff,.93f,-49);
                        }
                        Part(Prop.Metal,wall,y-553,35,26,48,0,33);
                    }
                    if(live && !overview){
                        if(!Quiet)Water(g,c);
                        if(c.Form==6 || c.Form==7){
                            float vx=c.At(c.Form==6?604:1040),s=c.Form==6?-1:1;
                            float vy=y-331+(Quiet?0:8*s*Sin(time*3));
                            for(int i=-1;i<=1;i+=2)
                                Rope(Prop.Glow,vx+i*14,vy-s*11,vx,vy,5,18);
                        }
                    }
                }else if(c.World==2){
                    if(g.InForge){
                        if(live)DrawFoundry(g,c);
                        else FoundryMap(g,c);
                        continue;
                    }
                    if(c.Hoist){
                        int x=c.At(c.Dock);
                        float h=g.Deck[c.Floor+1].Y;
                        for(int j=-1;j<=1;j+=2)Rope(Prop.Wire,x+j*84,y,x+j*84,y-c.Rise-155,10,58);
                        Part(Prop.Lift,x,h,-8);
                        Solid(pad,c.At(c.Pad),y,-45);
                        for(int j=-1;j<=1;j++)Light(c.At(c.Pad)+j*22,y-10,14,19,g.Powered?Cyan:Violet,.94f,-73);
                        Light(x,h-15,82,18,g.Powered?Cyan:Violet,.8f,-80);
                    }
                    int wheel=c.At(c.Wheel);
                    Part(Prop.Valve,wheel,y-c.Rise-61,-15,1,1,live && g.Cooled?time*94:0);
                    Light(wheel,y-c.Rise-61,78,81,live && g.Cooled?Cyan:0xff922c,.61f,-33);
                    for(int j=0;j<8;j++){
                        float x=c.At(1195+j*22),heat=live && g.Cooled?0:1;
                        Light(x,y-15,32,25+heat*(37+19*Sin(time*5+j)),heat>0?0xff4b16:Cyan,.91f,-48);
                    }
                    if(live && !g.Cooled){
                        float stop=c.At(1147+c.Offset);
                        Part(Prop.Hot,stop,y-c.Rise-38,-29,10,96,0,24);
                        for(int i=-1;i<=1;i+=2)Rope(Prop.Hot,stop-15,y-c.Rise-54+i*16,stop+15,y-c.Rise-54-i*16,7,-60);
                    }
                    if(c.Gap)for(int j=0;j<6;j++)Light(c.At(333+j*19),y+96,35,57+21*Sin(time*6+j),0xff4515,.92f,-46);
                    float belt=g.Deck[c.Floor].Surface==Surface.Left?-1:1;
                    for(int i=0;i<4;i++){
                        float u=79+i*89+Repeat(time*105*belt*d,89);
                        if(!c.Pit(u))Light(c.At(u),y,34,6,0xffd367,.87f,-90);
                    }
                }else if(c.World==3 && g.Garden){
                    GardenScene(g,c,live,overview);
                    continue;
                }else if(c.World==3){
                    Part(Prop.Flower,c.At(c.Spring),y-12,4,1.03f,1+.13f*Sin(time*5),time*9);
                    if(c.Form==1 || c.Form==4 || c.Form>=7)for(int i=0;i<14;i++){
                        float f=Repeat(i*.23f+time*.55f,1);
                        Light(c.At(410)+i%4*49,y-345*f,5,22,Cyan,Sin(f*PI)*.61f,-39);
                    }
                    if(c.Vine){
                        if(live && !g.Released){
                            float edge=c.At(c.Mid+134);
                            for(int j=0;j<5;j++)Light(edge,y-c.Rise-11-j*27,11,25,Violet,.71f,-62);
                        }
                        float px=c.At(1110),py=y-c.Rise-349;
                        Part(Prop.Flower,px,py,-19,.87f,.87f,time*-9);
                        if(live && g.VineTime>0){
                            float x=c.At(c.VineU(t)),ty=c.VineY(t)-111;
                            Rope(Prop.Beam,px,py,x,ty,12,5);
                            for(int i=1;i<5;i++)Part(Prop.Root,Lerp(px,x,i*.2f),Lerp(py,ty,i*.2f),-33,i%2==0?.45f:-.45f,.54f);
                            Part(Prop.Halo,x,ty,-36,.55f,.55f);
                            bool catchable=Abs(g.U-c.VineU(t))<155 && Abs(g.Y-c.VineY(t))<167;
                            Light(x,ty,57,58,catchable?Cyan:Violet,.85f,-52);
                            if(g.Grabbed && c.VineU(t)>1170){
                                for(int k=0;k<3;k++)Light(x+d*(51+k*20),ty+28-k*12,13,9,0xffdb72,.93f,-108);
                            }
                        }else Light(px,py,74,74,Violet,.72f);
                        Light(c.At(c.Mid),y-c.Rise,76,18,Violet,.92f,-55);
                    }
                }else{
                    if(c.LowerBridge)TimeSpan(c.At(340+c.Offset),y,d,live?g.Echo:0,false);
                    if(c.Flip){
                        Rune(c.At(c.Mid),y-64,-1);
                        Rune(c.At(1340),y-c.Rise+65,1);
                        if(c.UpperBridge)TimeSpan(c.At(926),y-c.Rise,d,live?g.Echo:0,true);
                    }
                }
                if(c.Pulse){
                    bool on=live && g.PulseLive;
                    int tone=on?0xff254d:live && g.PulseWarning?0xffb934:0x6bffe0;
                    float x=c.At(c.HazardX),h=c.HazardY;
                    if(c.World==1){Jelly(g,x,h-54,live);continue;}
                    if(c.World==2)Solid(piston,x,h-(on?1:165+Sin(t*4)*10),-29);
                    if(c.World==3)Part(Prop.Coral,x,h-23,-89,.91f,on?1:.35f);
                    if(c.World==4){
                        x=c.At(live?g.Pendulum:c.HazardX);
                        Rope(Prop.Wire,c.At(c.HazardX),h+240,x,h,7,13);Part(Prop.Valve,x,h,-66,1,1,t*190);
                    }
                    Light(x,h-(c.World==4?0:43),84,on?99:44,tone,.74f,-120);
                    for(int i=-1;i<=1;i++)Light(x+20*i,h-6,9,11,tone,.95f,-135);
                }
            }
            if(Quiet || room.World==1)return;
            for(int j=0;j<23;j++){
                float f=Repeat(j*.31f+time*.083f,1),x=bounds.x+Repeat(j*253+time*21,bounds.width);
                float y=bounds.y+bounds.height*(room.World==3?f:1-f);
                if(room.World==3 && j%4==0)Part(Prop.Petal,x,y,-177,.27f,.37f,j*31+time*89);
                else Light(x,y,4,room.World==2?10:5,room.World==1?Cyan:room.World==2?0xff9634:room.World==3?0xffc0dd:Violet,Sin(f*PI)*.73f,-116);
            }
        }
        void Rune(float x,float y,int dir){
            Part(Prop.Halo,x,y,4,1.17f,1.17f,time*23);
            for(int s=-1;s<=1;s+=2)Rope(Prop.Glow,x+s*19,y-dir*6,x,y+dir*14,7,-48);
            Light(x,y,80,81,dir>0?0xffc13e:Violet,.55f,-52);
        }
        void TimeSpan(float start,float y,int dir,float life,bool flip){
            float f=life>0?Clamp01((3.6f-life)*5):0;
            if(Quiet)f=life>0?1:0;
            for(int i=0;i<6;i++){
                float x=start+dir*(i+.5f)*53,dy=flip?-1:1;
                Part(Prop.Slab,x,y+dy*(1-f)*(66+14*Sin(i*5+time*2)),14,1,dy,(1-f)*Sin(i)*32);
                Light(x,y,32,8,life>0?life<.7f?0xffbd44:Cyan:Violet,.83f,-86);
            }
        }
    }
}
