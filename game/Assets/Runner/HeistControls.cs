using UnityEngine;
using static UnityEngine.Mathf;

namespace ShadowRunner
{
    public sealed partial class RunnerView
    {
        Texture2D[] glyphs;
        Texture2D atlas,glaze,veil;
        Vector2 knobVector;
        float pressedAt=-9;
        Vector2 pressedPlace;
        static readonly Color Mint=RGB(0x50f5ce), Coral=RGB(0xff727d), Blue=RGB(0x63bdff);
        static Texture2D Ramp(bool horizontal){
            int n=96;
            var tint=new Texture2D(horizontal?n:1,horizontal?1:n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<n;i++){
                float a=i/(n-1f);
                tint.SetPixel(horizontal?i:0,horizontal?0:i,horizontal?Dim(Ink,1-SmoothStep(0,1,a)):Dim(White,a*a));
            }
            tint.Apply(false,true);return tint;
        }
        void Mark(int id,float x,float y,float r,Color tint){
            Color before=GUI.color;
            GUI.color*=tint;
            GUI.DrawTextureWithTexCoords(new Rect(x-r,y-r,r*2,r*2),atlas,new Rect(id%8*.125f,(3-id/8)*.25f,.125f,.25f));
            GUI.color=before;
        }
        void Panel(float x,float y,float w,float h,Color c,float r=18){
            Box(x,y,w,h,c,r);
            GUI.DrawTexture(new Rect(x,y,w,h),glaze,ScaleMode.StretchToFill,true,0,Dim(White,.055f),0,r);
        }
        readonly float[] readyAt={-10,-10,-10};
        // Baking the joystick, bezels and the 32 recharge states once keeps a cooldown
        // to one extra draw, regardless of how full it is.
        static Texture2D Bezel(int kind)
        {
            const int size=160;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[size*size];
            Color accent=kind==0?Mint:kind==2?Lilac:Blue;
            for(int j=0;j<size;j++)for(int i=0;i<size;i++){
                float u=(i-79.5f)/79f,v=(j-79.5f)/79f,d=Sqrt(u*u+v*v);
                float a=Abs(u),b=Abs(v),hi=Max(a,b),lo=Min(a,b);
                Color c=Color.Lerp(Ink,accent,.06f+.085f*(1-d)+.044f*v);
                float sector=Abs(Repeat(Atan2(u,v)*2/PI+.5f,1)-.5f);
                if(kind==3){
                    c=Dim(Color.Lerp(Ink,Blue,d*.15f),.86f);
                    if(d>.959f)c=Dim(Ice,.59f);
                    if(d>.53f && d<.552f)c=Line;
                    if(d>.56f && d<.93f && sector<.13f)c=Color.Lerp(c,Blue,.18f);
                    if(lo<.14f && Abs(hi+.83f*lo-.854f)<.045f)c=White;
                }else if(kind==4){
                    c=Color.Lerp(RGB(0x0d4264),Mint,.21f+.26f*v+.23f*(1-d));
                    if(d>.893f)c=Ice;
                    if(d<.24f)c=White;
                }else{
                    float shine=Clamp01(.46f+v*.55f-u*.16f);
                    c=Color.Lerp(Ink,accent,.125f+.21f*shine+.08f*(1-d));
                    if(d>.78f)c=Color.Lerp(c,accent,.19f);
                    if(d>.821f)c=Color.Lerp(Ink,accent,.10f);
                    if(d>.865f && d<.957f && sector>.035f)c=Color.Lerp(accent,White,.04f+.35f*shine);
                    if(d>.977f)c=Color.Lerp(Ink,accent,.62f);
                    if(d>.774f && d<.793f)c=Color.Lerp(c,White,.27f*shine);
                }
                c.a*=Clamp01((1-d)*75);
                pixels[j*size+i]=c;
            }
            tex.SetPixels32(pixels);tex.Apply(true,true);return tex;
        }
        static Texture2D Recharge()
        {
            const int n=96;
            var tex=new Texture2D(n*8,n*4,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[n*n*32];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float u=x-47.5f,v=y-47.5f;
                float a=Clamp01(2.9f-Abs(Sqrt(u*u+v*v)-44));
                if(a==0)continue;
                int start=FloorToInt(Repeat(Atan2(u,v)/(2*PI),1)*32);
                for(int k=start;k<32;k++)pixels[(k/8*n+y)*n*8+k%8*n+x]=new Color(1,1,1,a);
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);return tex;
        }
        void Icon(int i,float x,float y,float r,Color color){
            if(i<3 || i==8){Mark(i==8?15:i,x,y,r,color);return;}
            GUI.DrawTexture(new Rect(x-r,y-r,r*2,r*2),glyphs[i],ScaleMode.StretchToFill,true,0,color,0,0);
        }
        void Controls(bool preview)
        {
            var player=preview?new Vector2(-1000,-1000):new Vector2(game.X,game.Y-55);
            var normal=GUI.color;
            float alpha=.55f+.19f*profile.Opacity;
            float r=96*Size;
            Vector2 p=stickId==-1?Pad:new Vector2(Clamp(baseAt.x,r,Width-r),Clamp(baseAt.y,r,Height-r));
            GUI.color=Dim(normal,alpha*((p-player).magnitude<r+63?.25f:stickId==-1?.65f:1));
            Icon(6,p.x,p.y,r,White);
            var knob=p+(preview?Vector2.zero:knobVector)*r*.56f;
            Icon(7,knob.x,knob.y,r*.395f,White);
            for(int i=0;i<3;i++){
                float cd=preview || i==0?0:i==1?game.DashCooldown/RunnerGame.DashWait:game.EchoCooldown/RunnerGame.EchoWait;
                float pulse=profile.Reduced || preview?0:Clamp01(1-(Time.unscaledTime-pressed[i])*5);
                p=ActionAt(i);r=Radius(i)*(1-.085f*pulse);
                Color accent=i==0?Mint:i==1?Blue:Lilac;
                GUI.color=Dim(normal,alpha*((p-player).magnitude<r+51?.28f:1));
                float ready=profile.Reduced || preview?0:Clamp01(1-(Time.unscaledTime-readyAt[i])*3.6f);
                float flash=Max(pulse,ready*.85f);
                if(i==0 && jumpId!=-1 && !preview)flash=Max(.42f,flash);
                if(flash>0)Dot(p.x,p.y,r+17*(1-flash),Dim(accent,flash*.66f));
                Icon(i+3,p.x,p.y,r,cd>0?RGB(0x778399):White);
                float move=profile.Reduced?0:Sin(pulse*PI)*r*.12f;
                Icon(i,p.x+(i==1?move:0),p.y-(i==0?move:0),r*(.65f+flash*.04f),cd>0?Dim(White,.48f):White);
                if(cd>0){
                    int k=Clamp(FloorToInt(32*(1-cd)),0,31);
                    GUI.color*=accent;
                    GUI.DrawTextureWithTexCoords(new Rect(p.x-r,p.y-r,2*r,2*r),glyphs[8],
                        new Rect(k%8*.125f,k/8*.25f,.125f,.25f));
                }
            }
            GUI.color=normal;
        }
        void TouchSettings()
        {
            if(Header("TOUCH LAYOUT","Move both clusters inward for a shorter reach. Changes save immediately.",Page.Settings))return;
            for(int i=0;i<3;i++){
                float y=243+116*i;
                Text(232,y,355,88,i==0?"THUMB REACH":i==1?"OPACITY":"STICK RESPONSE",37,White);
                int selected=i==0?profile.Reach:i==1?profile.Opacity:profile.Sensitivity;
                for(int k=0;k<3;k++){
                    string label=i==0?(k==0?"EDGE":k==1?"INSET":"CENTER"):i==1?(k==0?"55%":k==1?"74%":"93%"):(k==0?"SOFT":k==1?"NORMAL":"QUICK");
                    if(Button(602+278*k,y,251,82,label,selected==k,32)){
                        if(i==0)profile.Reach=k;else if(i==1)profile.Opacity=k;else profile.Sensitivity=k;
                        SavePrefs();
                    }
                }
            }
            if(Button(506,706,660,86,profile.Race?"RACE MY BEST    /    ON":"RACE MY BEST    /    OFF",profile.Race,34)){
                profile.Race=!profile.Race;SavePrefs();
            }
            Mid(440,800,790,65,"A mint ghost follows your fastest unassisted route.",30,Grey);
            Controls(true);
        }
    }
}
