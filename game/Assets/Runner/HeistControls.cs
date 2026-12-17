using UnityEngine;
using static UnityEngine.Mathf;

namespace EchoHeist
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
            var before=GUI.color;
            GUI.color*=color;
            GUI.DrawTextureWithTexCoords(new Rect(x-r,y-r,r*2,r*2),glyphs[i],new Rect(0,0,1,1));
            GUI.color=before;
        }
        // Project the animated body, not only the feet. Never move a captured touch or its hit area.
        float Clearance(Vector2 p,float r,Vector2 feet,float zoom){
            bool bay=game.InBay;
            float dx=Max(0,Abs(p.x-feet.x)-(bay?78:45)*zoom);
            float dy=Max(0,Abs(p.y-feet.y+(bay?75:58)*zoom)-(bay?76:67)*zoom);
            float clear=SmoothStep(.065f,1,(Sqrt(dx*dx+dy*dy)-r)/76);
            if(!bay)return clear;
            var c=game.Room;
            // Fade the bezel, never move the hit area under a held finger.
            float Cover(float x,float y,float radius){
                float space=Vector2.Distance(p,Project(x,y))-r-radius*zoom;
                return SmoothStep(.28f,1,(space+40)/86);
            }
            clear=Min(clear,Cover(c.At(1570),c.Y-70,65));
            if(c.Pulse)clear=Min(clear,Cover(c.At(c.HazardX),c.HazardY-54,65));
            if(c.Beast && game.Awake)clear=Min(clear,Cover(game.EnemyX,game.EnemyY-54,68));
            if(game.NextBell>=0)clear=Min(clear,Cover(c.At(c.Node(game.NextBell)),c.Y-c.Depth(game.NextBell)-54,56));
            return clear;
        }
        void ControlDot(float x,float y,float radius,Color color){
            Dot(x,y,radius,Dim(color,color.a*GUI.color.a));
        }
        void Controls(bool preview)
        {
            var feet=preview?Vector2.zero:Project(game.X+game.AlignX,game.Y);
            float zoom=preview?1:view.height/lens.height;
            var normal=GUI.color;
            float r=StickRadius;
            Vector2 p=stickId==-1?Pad:new Vector2(Clamp(baseAt.x,r-extraX,Width+extraX-r),Clamp(baseAt.y,124+r,Height+extraY-r));
            float alpha=profile.Touch[1]*.01f;
            if(preview)Selection(0,p,r);
            GUI.color=Dim(normal,alpha*(preview?1:Clearance(p,r,feet,zoom)));
            Icon(6,p.x,p.y,r,White);
            if(stickId!=-1 && !preview && axis!=Vector2.zero){
                Vector2 arrow=p+axis.normalized*r*.82f;
                ControlDot(arrow.x,arrow.y,r*.16f,Dim(Mint,.36f));ControlDot(arrow.x,arrow.y,r*.055f,Mint);
            }
            var knob=p+(preview?Vector2.zero:knobVector)*r*.56f;
            Icon(7,knob.x,knob.y,r*.395f,White);
            for(int i=0;i<3;i++){
                float cd=preview || i==0?0:i==1?game.DashCooldown/game.Map.DashDelay:game.EchoCooldown/game.Map.EchoDelay;
                float pulse=profile.Reduced || preview?0:Clamp01(1-(Time.unscaledTime-pressed[i])*5);
                p=ActionAt(i);r=Radius(i)*(1-.085f*pulse);
                Color accent=i==0?Mint:i==1?Blue:Lilac;
                alpha=profile.Touch[5*(i+1)+1]*.01f;
                GUI.color=normal;
                if(preview)Selection(i+1,p,r);
                GUI.color=Dim(normal,alpha*(preview?1:Clearance(p,r,feet,zoom)));
                float ready=profile.Reduced || preview?0:Clamp01(1-(Time.unscaledTime-readyAt[i])*3.6f);
                float flash=Max(pulse,ready*.85f);
                if(i==0 && jumpId!=-1 && !preview)flash=Max(.42f,flash);
                bool sonar=i==2 && !preview && game.AtLock;
                if(sonar)GUI.color=Dim(normal,alpha*Max(.83f,Clearance(p,r,feet,zoom)));
                if(!preview && game.Inside && !game.TrialOpen && (i==0 && game.UseHigh ||
                    i==2 && (game.EchoStation || game.TaskKey==ActionKey.Reflect && game.Window) && game.OnStation ||
                    i==1 && game.TaskKey==ActionKey.Dash && game.OnStation))flash=Max(flash,.84f);
                if(i==0 && !preview && game.LaunchWindow)flash=Max(flash,.82f);
                if(i==2 && !preview && (game.CanCastLink || FirstSplit && game.LessonReady ||
                    (game.BellInReach || game.ForgeEchoCue) && game.EchoCooldown<=0 ||
                    game.Garden && (game.BloomReady || game.BloomReach) && game.EchoCooldown<=0 ||
                    !game.Garden && game.District && game.Room.World==3 && game.Room.Vine && !game.Released &&
                    game.Ground==game.Room.Floor+1 && game.VineTime<=0 && game.EchoCooldown<=0))
                    flash=Max(flash,profile.Reduced || profile.Saver?.56f:.68f+.22f*Sin(Time.unscaledTime*6));
                if(i==1 && !preview && game.InForge && cd<=0 &&
                    (game.NeedsFuse && !game.Fuse && Abs(game.X-game.EnemyX)<250 ||
                     game.Room.Form==6 && !game.Cooled && Abs(game.U-game.Station)<185))
                    flash=Max(flash,.66f);
                if(flash>0){
                    ControlDot(p.x,p.y,r+17*(1-flash),Dim(accent,flash*.66f));
                    if(!profile.Reduced && !profile.Saver && pulse>0){
                        for(int k=-1;k<=1;k++){
                            float d=r*(1.02f+.32f*(1-pulse)),a=k*.31f+(i==1?0:-PI*.5f);
                            ControlDot(p.x+Cos(a)*d,p.y+Sin(a)*d,3+3*pulse,Dim(accent,pulse));
                        }
                    }
                }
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
        int selectedControl,layoutId=-1,slider=-1;
        float conflictUntil;
        Vector2 dragOffset;
        static readonly string[] ControlNames={"MOVE","JUMP","DASH","ECHO"};
        static readonly int[] MinValue={80,30,50}, MaxValue={135,100,150};
        Color Highlight(int i)=>i==0?Ice:i==1?Mint:i==2?Blue:Lilac;
        void Selection(int i,Vector2 p,float r){
            if(selectedControl!=i)return;
            float radius=r+11+(profile.Reduced?0:2*Sin(Time.unscaledTime*4));
            for(int k=0;k<8;k++){
                float a=k*PI*.25f;
                Dot(p.x+Cos(a)*radius,p.y+Sin(a)*radius,5,Highlight(i));
            }
        }
        void EndLayoutEdit(){
            if(layoutId==-1)return;
            layoutId=-1;slider=-1;SavePrefs();
        }
        bool EditTouch(int id,Vector2 p,bool start,bool end){
            if(start && layoutId==-1){
                int hit=ControlHit(p,0);
                if(hit>=0){
                    selectedControl=hit;dragOffset=ControlAt(hit)-p;
                    slider=-1;layoutId=id;UiTick();
                }else if(p.x>=555 && p.x<=1117 && p.y>=446 && p.y<791){
                    slider=Clamp((int)((p.y-446)/115),0,2);
                    layoutId=id;
                }
            }
            if(id!=layoutId)return layoutId!=-1;
            int i=selectedControl,n=i*5;
            var values=profile.Touch;
            if(slider<0){
                var v=p+dragOffset;
                float x=Side(v.x);
                if(!profile.TryLayout(i,values[n],RoundToInt((i==0?x:Width-x)+extraX),RoundToInt(v.y-extraY)))
                    conflictUntil=Time.unscaledTime+.9f;
            }else{
                int value=RoundToInt(Lerp(MinValue[slider],MaxValue[slider],InverseLerp(600,1072,p.x))/5)*5;
                if(slider==0){
                    if(!profile.TryLayout(i,value,values[n+3],values[n+4]))conflictUntil=Time.unscaledTime+.9f;
                    else profile.Large=false;
                }else values[n+slider]=value;
            }
            if(end)EndLayoutEdit();
            return true;
        }
        void TouchSettings()
        {
            if(Header("TOUCH LAYOUT","Drag any control to move it. Select a control to tune it. Changes save automatically.",Page.Settings))return;
            for(int i=0;i<4;i++){
                if(Button(88+i*378,216,362,83,ControlNames[i],selectedControl==i,36,i==0?17:i-1))selectedControl=i;
            }
            var color=Highlight(selectedControl);
            Panel(548,327,576,591,Dim(Ink,.96f),30);
            if(Button(572,349,256,72,"FIXED",profile.Fixed,31)){profile.Fixed=true;SavePrefs();}
            if(Button(844,349,256,72,"DYNAMIC",!profile.Fixed,31)){profile.Fixed=false;SavePrefs();}
            for(int k=0;k<3;k++){
                int val=profile.Touch[selectedControl*5+k];
                float y=446+115*k;
                string name=k==0?"SIZE":k==1?"OPACITY":selectedControl==0?"SENSITIVITY":"TOUCH AREA";
                Text(589,y,330,49,name,33,White);
                Mid(968,y,123,49,val+"%",33,color);
                float x=600+472*InverseLerp(MinValue[k],MaxValue[k],val);
                Box(600,y+70,472,12,Line,6);Box(600,y+70,x-600,12,color,6);
                Dot(x,y+76,k==slider?28:23,color);Dot(x,y+76,10,Ink);
            }
            if(Button(577,812,518,76,"RESET LAYOUT",false,31,19)){
                profile.InitTouch(true);selectedControl=0;conflictUntil=0;SavePrefs();
            }
            for(int side=0;side<2;side++){
                float x=side==0?-extraX:1140;
                Box(x+10,330,510+extraX,592+extraY,Dim(Blue,.055f),30);
                for(int j=1;j<=3;j++)for(int k=1;k<=4;k++)
                    Dot(x+(535+extraX)*j/4,326+(606+extraY)*k/5,3,Dim(White,.19f));
            }
            Controls(true);
            if(Time.unscaledTime<conflictUntil){
                Box(477,140,719,62,Ink,20);Mid(477,140,719,62,"Move the buttons farther apart first.",31,Coral);
            }
        }
    }
}
