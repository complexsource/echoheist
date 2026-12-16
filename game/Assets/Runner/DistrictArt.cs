using UnityEngine;
using static UnityEngine.Mathf;

namespace EchoHeist
{
    internal sealed partial class RunnerArt
    {
        // Unit scenery reused by both the live camera and route cameras. Only
        // moving parts need an individual transform. Static decks batch per room.
        enum Prop { Beam,Wire,Metal,Glow,Hot,Eye,Petal,Feather,Root,Halo,Valve,Flower,Slab,Coral,Ray,Owl,Beetle,Wisp,Hound,Leg,Fin,Shell,Lift,Reed,Count }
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
                    case Prop.Petal:
                        Orb(0,0,0,24,11,8,0xff87c4,0,.18f);Orb(3,3,-4,17,6,5,0xffbcce);break;
                    case Prop.Feather:case Prop.Fin:
                        for(int j=0;j<4;j++){
                            Orb(43-j*3,12-j*7,1+j,50-j*5,10,7,type==Prop.Fin?0x3092be:0x553578,23-j*7);
                            Orb(70-j*5,21-j*10,-4,18-j,5,5,type==Prop.Fin?0x5efaff:0xff8a44,23-j*7,.32f);
                        }break;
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
                    case Prop.Ray:case Prop.Owl:case Prop.Beetle:case Prop.Wisp:
                        bool owl=type==Prop.Owl,ray=type==Prop.Ray,bug=type==Prop.Beetle;
                        int hue=owl?0x5f337e:ray?0x35529c:bug?0xcd4526:0x5b449e;
                        Orb(0,0,0,ray?55:43,owl?47:bug?29:35,29,hue);
                        Orb(0,-8,-13,ray?42:31,owl?34:21,19,owl?0xdba279:ray?0x8ddce9:0x242040);
                        for(int s=-1;s<=1;s+=2){
                            if(owl || bug)Orb(s*28,25,0,11,27,8,hue,-s*34);
                            Orb(s*18,5,-26,19,18,12,coal);
                            Orb(s*17,5,-38,10,11,5,owl?brass:coral,0,.95f);
                            Orb(s*17,5,-41,4,8,3,0xfff3c4,0,.85f);
                            if(bug)for(int k=0;k<3;k++)m.Bar(s*(22+k*11),-24+k*3,3,8,29,8,0x54243b,s*27);
                        }
                        if(owl)Orb(0,-7,-34,6,11,7,brass);
                        if(ray)Orb(-63,9,10,55,5,7,0x48aff8,-15,.33f);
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
                        Orb(0,0,0,37,28,21,0xb53397);Orb(0,6,-4,32,23,19,0xfa6cac,0,.24f);
                        for(int j=-2;j<=2;j++)m.Bar(j*14,-28,-4,5,33-j*j*2,6,coral,7*j,.72f);
                        for(int j=-1;j<=1;j+=2)Orb(j*10,1,-24,4,7,3,0xfff7e1,0,.96f);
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
        void Hound(RunnerGame.Bot b){
            int dir=b.Dir;
            for(int s=-1;s<=1;s+=2)for(int k=-1;k<=1;k+=2){
                float p=Sin(b.Stride)*s*k;
                Part(Prop.Leg,b.X+s*24,b.Y-35-7*Max(0,p),-212+k*14,dir,b.Stun>0?.45f:1,p*29);
            }
            Part(Prop.Hound,b.X,b.Y+(b.Stun>0?18:3*Cos(b.Stride*2)),-216,dir,1,dir*Sin(b.Stride*2)*3);
        }
        void Beast(RunnerGame g){
            var c=g.Room;
            if(!c.Beast || !g.Awake || c.World==4 && g.Written<88)return;
            float x=g.EnemyX,y=g.EnemyY-(c.World==2?37:54),t=g.LocalTime;
            bool down=g.StunTime>0;
            float flap=down?-23:Sin(t*(c.World==1?4.8f:8))*30;
            if(c.World==1||c.World==3)for(int i=-1;i<=1;i+=2)
                Part(c.World==1?Prop.Fin:Prop.Feather,x+i*28,y,-154,i,1,i*flap);
            Part(c.World==1?Prop.Ray:c.World==2?Prop.Beetle:c.World==3?Prop.Owl:Prop.Wisp,x,y,-204,1,1,down?155:Sin(t*3)*6);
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
            }else if(!g.Map.Custom && g.Ascending && Visible(-155)){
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
                Part(Prop.Halo,g.ZipTicks>0?g.X:a,g.ZipTicks>0?g.Y-137:h,3,.51f,.51f);
            }
        }
        void DrawDistrict(RunnerGame g,bool overview){
            var room=g.Room;float t=g.LocalTime;
            foreach(var c in g.Map.Rooms){
                if(!overview && c!=room && !(g.Transfer>0 && c.Id==g.Section+1))continue;
                bool live=c==room;
                int y=c.Y,d=c.Dir;
                float end=c.At(1570);
                Solid(door,end,c.ExitHeight-70,27);
                bool ready=c.Id<g.Section || live && g.CompletedRoom;
                Light(end,c.ExitHeight-70,125,126,ready?Cyan:0xff735f,.55f,-52);
                for(int k=0;k<3;k++)Light(end+(k-1)*25,c.ExitHeight-146,11,11,g.Gems[c.Id*3+k].Taken?Cyan:0xffac3e,.94f);
                if(live)Beast(g);
                if(c.Id==g.Map.Rooms.Length-1 && !g.Bounty && (g.Secret || !overview)){
                    float bx=c.At(58),by=y-169+5*Sin(time*4);
                    for(int j=-1;j<=1;j++)Solid(crystal,bx+j*22,by+Abs(j)*18,-74,time*93+j*25);
                    Light(bx,by,88,83,0xffaa34,.48f);
                }
                if(c.World==1){
                    if(c.Form>0){
                        bool low=c.Depth(0)>c.Depth(1);int top=low?y-210:y-247;
                        Part(Prop.Metal,c.At(514),top+(low?110:-150),34,108,low?220:300,0,42);
                        Part(Prop.Coral,c.At(514),top+(low?37:-39),-9,1,low?.62f:-.62f);
                        Part(Prop.Glow,c.At(514),top,-2,119,6,0,51);
                    }
                    for(int j=0;j<2;j++)if(j==1 || c.Twin){
                        bool shut=live && (g.RungBells&(1<<j))==0;
                        int x=c.At(c.Node(j)),h=y-c.Depth(j)-52;
                        Part(Prop.Halo,x,h,14,1.64f,1.64f,time*18);
                        Light(x,h,104,104,shut?Violet:Cyan,.63f,-54);
                        if(!shut)continue;
                        for(int k=0;k<=10;k++)Light(x+d*153,y-k*48-25,12,46,Violet,.65f,-45);
                        Part(Prop.Metal,x+d*153,y-533,35,26,67,0,33);
                    }
                    if(live && g.Echo>0){
                        float radius=Repeat(t*215,260);
                        for(int j=0;j<42;j++)Light(g.X+radius*Cos(j*PI/21),g.Y-56+radius*Sin(j*PI/21),7,7,0x7bdfff,1-radius/270);
                    }
                }else if(c.World==2){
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
                            float x=c.At(c.VineU(t)),ty=c.VineY(t)-119;
                            Rope(Prop.Beam,px,py,x,ty,12,5);
                            for(int i=1;i<5;i++)Part(Prop.Root,Lerp(px,x,i*.2f),Lerp(py,ty,i*.2f),-33,i%2==0?.45f:-.45f,.54f);
                            Part(Prop.Halo,x,ty,-36,.55f,.55f);
                            Light(x,ty,57,58,Cyan,.85f,-52);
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
                    int tone=on?0xff254d:live && g.PulsePhase>(g.Mode==0?3.6f:g.Mode==2?2:2.65f)?0xffb934:0x6bffe0;
                    float x=c.At(c.HazardX),h=c.HazardY;
                    if(c.World==1)Part(Prop.Shell,x,h-59,-48,1,on?1:.69f,Sin(t*2)*15);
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
            if(Quiet)return;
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
