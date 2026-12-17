using UnityEngine;
using static UnityEngine.Mathf;

namespace EchoHeist
{
    internal sealed partial class RunnerArt
    {
        void GardenScene(RunnerGame g,Vault.Chamber c,bool live,bool overview){
            float t=Quiet?0:g.LocalTime,y=c.Y,mid=y-c.Rise,root=c.At(c.Spring);
            int d=c.Dir;
            // Painted silhouettes behind the running surface. Foreground light
            // and motion belong to objects the player can actually interact with.
            for(int j=0;j<3;j++){
                float x=c.At(j==0?c.Spring+46:j==1?c.Mid+92:1360);
                float h=(j==0?y:j==1?mid:c.ExitHeight)+49;
                if(j==1 && g.Panels[c.Floor+1]<0)continue;
                Part(Prop.Root,x,h,17,.85f*d,.77f,-d*(59+6*Sin(t*1.6f+j)));
                if(!overview)Part(Prop.Flower,x+d*29,h+49,10,.29f,.29f,t*11+j*34);
            }
            if(c.Form==4 || c.Form==8){
                float x=live?c.At(g.SkiffU):c.At(c.Spring+31);
                float h=live?g.SkiffY:y;
                for(int i=-1;i<=1;i+=2)
                    Part(Prop.Leaf,x+i*71,h+41,14,i*.98f,.85f,i*(16+Sin(t*22)*19));
                Part(Prop.Scarab,x,h+32,-52,d,1);
                Light(x,h+58,81,32,0x50ff98,.61f,-29);
                if(live && !Quiet && g.Ferry>0 && g.Ferry<98)for(int i=0;i<6;i++){
                    float f=Repeat(i/6f+t*1.7f,1);
                    Light(x+d*(i%2*76-38-52*f),h+54+f*42,9-6*f,12-7*f,Cyan,1-f,-63);
                }
            }else if(c.Form==6 || c.Form==9){
                float top=mid-81,end=c.At(c.Mid-95);
                Rope(Prop.Beam,root,y,root,top,22,15);
                for(int j=0;j<7;j++){
                    float py=Lerp(y,top,j/7f),side=j%2==0?1:-1;
                    Part(Prop.Leaf,root+side*16,py,6,side*.57f,.64f,side*12);
                    Light(root,py-6,11,7,Cyan,.89f,-54);
                }
                Rope(Prop.Beam,root,top+13,end,top+13,19,9);
                for(int j=0;j<6;j++)
                    Part(Prop.Leaf,Lerp(root,end,j*.2f),top+10,-41,d,.97f,2*Sin(t*4+j));
                if(live && g.Ground==c.Floor)GardenArrow(root,y-117,-1,Cyan);
            }else{
                float open=live && !Quiet?1-.29f*Clamp01((g.WindTicks-25)*.15f):1;
                Part(Prop.Flower,root,y-11,1,1.04f,open+.08f*Sin(t*5),Sin(t*2)*9);
                Light(root,y-25,68,55,0xff73c6,.58f,-80);
                if(!overview && c.Form==1)for(int j=0;j<12;j++){
                    float f=Repeat(j*.27f+t*.62f,1);
                    float x=c.At(393+j%4*51)+13*Sin(t*3+j);
                    Light(x,y-340*f,7,37,Cyan,.69f*Sin(f*PI),-61);
                    if(j%3==0)Part(Prop.Petal,x,y-340*f,-64,.58f,.68f,90+28*Sin(t*5+j));
                }
            }
            if(!live || overview){
                if(c.Vine)Part(Prop.Bud,c.At(1085),mid-252,10,.92f,.92f);
                return;
            }
            if(g.Kite || g.Lantern || g.Lotus){
                float x=c.At(c.Mid),f=g.Seeded?1:Clamp01(g.LeafTicks/(g.Lantern?12f:9f));
                Part(Prop.Flower,x,mid+6,-57,1.42f,.44f+f*.19f);
                if(g.Lantern && !g.Seeded)GardenArrow(x,mid-146,1,0xffc34f);
                if(g.Lotus && g.PetalStep)Part(Prop.Petal,g.X,g.Y+8,-175,d*1.16f,.77f,Sin(t*12)*17);
                if(g.Lotus && g.Panels[c.Floor+1]>0)
                    Light(x,mid+7,260*Clamp01(g.Panels[c.Floor+1]/2.1f),12,0xff774e,.92f,-91);
                if(!g.Lotus)for(int i=0;i<3;i++){
                    float px=c.At(1030+c.Offset*.5f+i*51);
                    Part(Prop.Leaf,px,mid+53+23*(1-f),-42,d*.59f,.76f,(1-f)*57*d);
                    Light(px,mid+45,34,9,g.Seeded?Cyan:0xffae4f,.83f,-75);
                }
            }
            if(c.Pulse){
                float x=c.At(c.HazardX),h=c.HazardY;
                float reach=g.Thorns?1:g.ThornOpen?.08f:g.PulseWarning?.43f:.23f;
                int hue=g.Thorns?0xff254d:g.PulseWarning && !g.ThornOpen?0xffbf3e:Cyan;
                Part(Prop.Briar,x,h,-82,1,reach);
                Part(Prop.Briar,x,h,-81,1,-reach);
                Light(x,h,103,41+94*reach,hue,.69f,-93);
                if(g.Orchard && !g.ThornOpen)Part(Prop.Halo,x,h,-108,1.31f,1.31f,t*18);
                if(g.Lantern)for(int j=-1;j<=1;j++){
                    float lx=x+j*77,ly=h-143-Abs(j)*36+6*Sin(t*3+j);
                    Rope(Prop.Wire,lx,ly-77,lx,ly,3,12);
                    Part(Prop.Chime,lx,ly,-82,.88f,.88f,8*Sin(t*3+j));
                    Light(lx,ly,44,49,hue,.82f,-117);
                }
            }
            if(c.Vine)BloomArt(g,c,mid,t);
            if(Quiet)return;
            if(g.Glide>.05f || g.Transfer>0)for(int j=0;j<7;j++){
                float f=Repeat(t*1.94f+j*.142f,1);
                float x=g.X-g.Facing*(18+f*116),h=g.Y-24+Sin(f*PI*2+j)*24+f*33;
                Part(Prop.Petal,x,h,-217,.49f*(1-f),.49f,360*f);
            }
        }
        void GardenArrow(float x,float y,int side,int color){
            for(int i=-1;i<=1;i+=2)for(int j=0;j<5;j++)
                Light(x+i*(4+j*5),y-side*j*5,12,11,color,.97f,-375);
        }
        static float CrownOffset(int facing,float swing)=>facing*(4-29*swing);
        // Join each stirrup to the animated wrist, including during a climb.
        void HandLines(Matrix4x4 rig,float x,float y,int facing,RunnerGame.Trace motion){
            float top=x+CrownOffset(facing,motion.Swing),py=y-162;
            float grow=SmoothStep(0,1,motion.Hang);
            for(int i=0;i<2;i++){
                var hand=(rig*pose[7+i*5]).MultiplyPoint3x4(new Vector3(0,-19,0));
                float side=(i==0?1:-1)*facing;
                float joint=top+side*41*grow;
                float h=py+30*grow;
                Rope(Prop.Beam,top,py,joint,h,5,-281);
                Rope(Prop.Glow,joint,h,Lerp(joint,hand.x,grow),Lerp(h,-hand.y,grow),3,-288);
                if(grow>.7f)Light(hand.x,-hand.y,17,17,Cyan,.68f,-359);
            }
        }
        void BloomArt(RunnerGame g,Vault.Chamber c,float mid,float t){
            float px=c.At(1085),py=mid-281;
            float wave=Sin(t*4),scale=g.Grabbed?1.06f:g.Released?.58f:.9f+.055f*wave;
            Part(Prop.Bud,px,py,2,scale,scale,12*wave);
            Light(px,py,123,104,g.Released?Cyan:Violet,.66f,-71);
            float x=c.At(c.Mid);
            if(!g.Released && g.Panels[c.Floor+1]>=0){
                Part(Prop.Bud,x,mid+6,-56,1.53f,.46f);
                Light(x,mid-9,121,47,Violet,.88f,-68);
                if(!g.Grabbed){
                    for(int i=0;i<5;i++){
                        float s=Repeat(i*.2f+t*.68f,1);
                        Light(Lerp(x,px,s),Lerp(mid-41,py,s)-55*Sin(s*PI),11,11,Violet,.89f,-56);
                    }
                    if(g.BloomReady)Part(Prop.Halo,x,mid-154,-83,.53f,.53f,t*30);
                }
            }
            if(!g.Grabbed && !(g.Released && g.Hang>0))return;
            float reach=SmoothStep(0,1,g.Tether)*(g.Released?g.Hang:1);
            float tipX=Lerp(px,g.X+CrownOffset(c.Dir,g.Sway),reach);
            float tipY=Lerp(py,g.Y-162,reach);
            float ax=px,ay=py;
            for(int k=1;k<=6;k++){
                float f=k/6f;
                float bx=Lerp(px,tipX,f)+16*Sin(f*PI)*(1-reach);
                float by=Lerp(py,tipY,f);
                Rope(Prop.Beam,ax,ay,bx,by,11,-56);
                Rope(Prop.Glow,ax-2,ay,bx-2,by,3,-74);
                if(k%2==0 && k<6)Part(Prop.Leaf,bx,by,-78,k==2?.42f:-.42f,.48f,k==2?32:-32);
                ax=bx;ay=by;
            }
            Part(Prop.Halo,tipX,tipY,-233,.55f,.55f);
            Light(tipX,tipY,53,51,g.LaunchWindow?0xffcb4a:Violet,.93f,-286);
            if(!g.Grabbed)return;
            if(g.NeedHigh || g.NeedLow){
                int side=g.NeedHigh?-1:1;
                float bx=g.X+75*c.Dir,by=g.Y-97+side*34;
                Part(Prop.Chime,bx,by,-145,1,1,12*wave);
                GardenArrow(bx,by+side*(46+4*wave),side,g.NeedHigh?0xffd048:Cyan);
            }else{
                for(int j=0;j<5;j++){
                    float f=j*.25f;
                    Light(c.At(1136+f*177),mid-85-51*Sin(f*PI),13,13,0xffc13e,g.LaunchWindow?.95f:.51f,-93);
                }
                if(g.LaunchWindow)for(int j=0;j<5;j++)
                    Light(g.X+c.Dir*(62+13*j),g.Y-73-Sin(j*.55f)*29,13,12,0xffce5a,.96f,-375);
            }
        }
    }
}
