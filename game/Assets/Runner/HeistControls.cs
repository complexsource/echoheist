using UnityEngine;
using static UnityEngine.Mathf;

namespace ShadowRunner
{
    public sealed partial class RunnerView
    {
        Texture2D[] glyphs;
        readonly float[] readyAt={-10,-10,-10};
        // Baking the joystick, bezels and the 32 recharge states once keeps a cooldown
        // to one extra draw, regardless of how full it is.
        static Texture2D Bezel(int kind)
        {
            const int size=160;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[size*size];
            Color accent=kind==0?Gold:kind==2?Lilac:Ice;
            for(int j=0;j<size;j++)for(int i=0;i<size;i++){
                float u=(i-79.5f)/79f,v=(j-79.5f)/79f,d=Sqrt(u*u+v*v);
                float a=Abs(u),b=Abs(v),hi=Max(a,b),lo=Min(a,b);
                Color c=Color.Lerp(Ink,accent,.06f+.085f*(1-d)+.044f*v);
                if(kind==3){
                    c=Color.Lerp(Ink,Slate,.23f+.52f*(1-d));
                    if(d>.967f)c=Color.Lerp(Slate,Ice,.68f);
                    if(lo<.16f && Abs(hi+.84f*lo-.84f)<.047f)c=White;
                    if(d>.52f && d<.54f)c=Color.Lerp(Slate,Ice,.23f);
                }
                else if(kind==4){
                    c=Color.Lerp(Slate,Ice,.125f+.20f*v+.12f*(1-d));
                    if(d>.88f || d<.2f)c=Ice;
                }
                else if(kind==5){
                    // Two lobes and a tapered point for a legible heart at small sizes.
                    float x=u*1.12f,y=(v+.02f)*1.14f,q=x*x+y*y-1;
                    c=Dim(White,Clamp01(.5f-(q*q*q-x*x*y*y*y)*200));
                }
                else{
                    if(d>.92f)c=Dim(accent,.37f);
                    if(d>.944f)c=Color.Lerp(accent,White,.15f+.135f*v);
                    if(d>.825f && d<.846f)c=Color.Lerp(c,accent,.44f);
                    if(d<.825f)c=Color.Lerp(c,accent,.065f+.14f*Max(0,v));
                }
                if(kind!=5)c.a=Clamp01((1-d)*75);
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
        // Signed distance strokes, rasterized once and shared by the tutorial and HUD.
        static Texture2D Glyph(int i)
        {
            const int N=128;
            var tex=new Texture2D(N,N,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[N*N];
            for(int y=0;y<N;y++)for(int x=0;x<N;x++){
                float d=1000;
                float Stroke(float ax,float ay,float bx,float by,float r){
                    float u=bx-ax,v=by-ay;
                    float t=Clamp01(((x-ax)*u+(y-ay)*v)/Max(1,u*u+v*v));
                    float a=x-ax-t*u,b=y-ay-t*v;
                    return Sqrt(a*a+b*b)-r;
                }
                void Line(float ax,float ay,float bx,float by,float r){d=Min(d,Stroke(ax,ay,bx,by,r));}
                float alpha=1;
                if(i==0){
                    Line(65,29,65,29,12);Line(62,52,51,77,10);
                    Line(62,51,83,44,6);Line(83,44,95,18,6);
                    Line(58,52,36,56,6);Line(36,56,23,72,6);
                    Line(53,76,79,69,7);Line(79,69,90,89,7);
                    Line(51,77,39,96,7);Line(39,96,18,94,7);
                    Line(63,103,80,103,3);Line(55,114,101,114,3);
                }else if(i==1){
                    Line(89,31,89,31,12);Line(73,51,49,76,10);
                    Line(72,51,49,42,6);Line(49,42,34,50,6);
                    Line(69,52,85,67,6);Line(85,67,107,51,6);
                    Line(49,76,77,82,7);Line(77,82,64,106,7);
                    Line(49,76,32,94,7);Line(32,94,12,94,7);
                    Line(13,62,36,62,3); Line(6,75,24,75,3);Line(31,26,63,26,3);
                }else{
                    for(int k=0;k<3;k++){
                        float u=31+23*k;
                        float outer=Stroke(u-9,65,u+9,65,26);
                        if(outer>4)continue;
                        d=outer;alpha=.31f+.345f*k;
                        if(k==2){
                            Line(u-17,48,u-24,28,4);
                            Line(u-24,28,u-24,28,6);
                            d=Max(d,-Stroke(u-4,65,u+13,65,16));
                            Line(u-3,62,u-3,68,3.5f);Line(u+13,62,u+13,68,3.5f);
                        }
                    }
                }
                pixels[(N-1-y)*N+x]=new Color(1,1,1,alpha*Clamp01(.6f-d));
            }
            tex.SetPixels32(pixels);tex.Apply(true,true);return tex;
        }
        void Icon(int i,float x,float y,float r,Color color){
            GUI.DrawTexture(new Rect(x-r,y-r,r*2,r*2),glyphs[i],ScaleMode.StretchToFill,true,0,color,0,0);
        }
        void Controls(bool preview)
        {
            var player=preview?new Vector2(-1000,-1000):new Vector2(game.X,game.Y-55);
            var normal=GUI.color;
            float alpha=.55f+.19f*profile.Opacity;
            float r=91*Size;
            Vector2 p=stickId==-1?Pad:new Vector2(Clamp(baseAt.x,r,Width-r),Clamp(baseAt.y,r,Height-r));
            GUI.color=Dim(normal,alpha*((p-player).magnitude<r+63?.25f:stickId==-1?.65f:1));
            Icon(6,p.x,p.y,r,White);
            var knob=p+axis*r*.56f;
            Icon(7,knob.x,knob.y,r*.35f,White);
            for(int i=0;i<3;i++){
                float cd=preview || i==0?0:i==1?game.DashCooldown/RunnerGame.DashWait:game.EchoCooldown/RunnerGame.EchoWait;
                float pulse=profile.Reduced || preview?0:Clamp01(1-(Time.unscaledTime-pressed[i])*5);
                p=ActionAt(i);r=Radius(i)*(1-.085f*pulse);
                Color accent=i==0?Gold:i==1?Ice:Lilac;
                GUI.color=Dim(normal,alpha*((p-player).magnitude<r+51?.28f:1));
                float ready=profile.Reduced || preview?0:Clamp01(1-(Time.unscaledTime-readyAt[i])*3.6f);
                float flash=Max(pulse,ready*.85f);
                if(flash>0)Dot(p.x,p.y,r+17*(1-flash),Dim(accent,flash*.66f));
                Icon(i+3,p.x,p.y,r,cd>0?RGB(0x778399):White);
                Icon(i,p.x,p.y,r*.75f,cd>0?Dim(White,.48f):White);
                if(cd>0){
                    int k=Clamp(FloorToInt(32*(1-cd)),0,31);
                    GUI.color*=accent;
                    GUI.DrawTextureWithTexCoords(new Rect(p.x-r,p.y-r,2*r,2*r),glyphs[9],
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
