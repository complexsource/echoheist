using UnityEngine;
using static UnityEngine.Mathf;

namespace ShadowRunner
{
    public sealed partial class RunnerView
    {
        static readonly Color Ice=RGB(0x67f4f7), Gold=RGB(0xffc34c), Ink=RGB(0x071329),
            White=RGB(0xf5faff), Lilac=RGB(0xc6a0ff), Grey=RGB(0xacc1df), Slate=RGB(0x1d3354), Line=RGB(0x395378);
        static Color RGB(int code)=>RunnerMesh.RGB(code);
        static Color Dim(Color c,float a){c.a=a;return c;}
        GUIStyle display,body;
        Texture2D star;

        void InitHud()
        {
            display=new GUIStyle{font=Resources.Load<Font>("BarlowCondensed-Bold"),clipping=TextClipping.Clip};
            body=new GUIStyle{font=Resources.Load<Font>("Barlow-SemiBold"),clipping=TextClipping.Clip};
            star=new Texture2D(64,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {
                var p=new Vector2(x-31.5f,y-31.5f);
                float a=Abs(Repeat(Atan2(p.x,p.y)+PI/5,2*PI/5)-PI/5);
                star.SetPixel(x,y,Dim(Color.white,Clamp01(32-p.magnitude*(Cos(a)+1.92f*Sin(a)))));
            }
            star.Apply(false,true);glyphs=new[]{Glyph(0),Glyph(1),Glyph(2),Bezel(0),Bezel(1),Bezel(2),Bezel(3),Bezel(4),Bezel(5),Recharge()};
        }
        static void Box(float x,float y,float w,float h,Color c,float r=0)=>
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,r);
        static void Dot(float x,float y,float r,Color c)=>Box(x-r,y-r,r*2,r*2,c,r);
        static void Bar(float x,float y,float w,float h,float deg,Color c){
            var m=GUI.matrix;
            GUI.matrix=m*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,deg),Vector3.one);
            Box(-w/2,-h/2,w,h,c,h*.15f);GUI.matrix=m;
        }
        void Text(float x,float y,float w,float h,string s,int size,Color c,bool center=false,bool regular=false)
        {
            var style=regular?body:display;
            style.fontSize=size;style.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            style.normal.textColor=c;GUI.Label(new Rect(x,y,w,h),s,style);
        }
        void Mid(float x,float y,float w,float h,string s,int size,Color c)=>Text(x,y,w,h,s,size,c,true);
        void Stars(float x,float y,int count,float d)
        {
            for(int i=0;i<3;i++) GUI.DrawTexture(new Rect(x+(i-1)*d*1.3f-d*.5f,y-d*.5f,d,d),star,ScaleMode.StretchToFill,true,0,i<count?Gold:Line,0,0);
        }
        bool Hit(float x,float y,float w,float h)
        {
            if(!click || !new Rect(x,y,w,h).Contains(tap))return false;
            click=false;return true;
        }
        bool Button(float x,float y,float w,float h,string title,bool hot=false,int size=37)
        {
            Box(x,y+6,w,h,hot?RGB(0xb56c20):Dim(Ink,.88f),18);
            Box(x,y,w,h,hot?Gold:Line,18);
            if(!hot)Box(x+2,y+2,w-4,h-4,Dim(Ink,.72f),16);
            Mid(x,y-2,w,h,title,size,hot?Ink:White);return Hit(x,y,w,h);
        }
        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(display==null) InitHud();
            if(page==Page.Result && game.Won && !profile.Reduced && Time.unscaledTime-changed<.65f){click=false;return;}
            var matrix=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(left,top,0),Quaternion.identity,new Vector3(scale,scale,1));
            if(!Active && page!=Page.Collection)GUI.DrawTexture(new Rect(0,0,Width,Height),cover);
            if(page!=Page.Play && page!=Page.Home && page!=Page.Collection)Box(0,0,Width,Height,Dim(Ink,page==Page.Result?.54f:Active?.76f:.88f));
            switch(page){
                case Page.Home: Home();break;
                case Page.Finale: Career();break;
                case Page.Daily: case Page.Contracts: Contracts();break;
                case Page.Controls: TouchSettings();break;
                case Page.Collection: Collection();break;
                case Page.Levels: Levels();break;
                case Page.Play: PlayHud();break;
                case Page.Settings: Settings();break;
                case Page.Training: Training();break;
                case Page.Records: Records();break;
                case Page.Medals: Medals();break;
                default: Overlay();break;
            }
            float fade=1-(Time.unscaledTime-changed)/.23f;
            if(page!=Page.Result && !profile.Reduced && fade>0)Box(0,0,Width,Height,Dim(Ink,fade*.65f));
            GUI.matrix=matrix;click=false;
        }
        void Home()
        {
            for(int i=0;i<3;i++)Bar(123+i*23,102,38,13,-64,i==2?Gold:Ice);
            Text(199,70,540,64,"V A U L T    D I V I S I O N",25,Ice,false,true);
            float offset=profile.Reduced?0:3*Sin(Time.unscaledTime*1.6f);
            for(int i=0;i<2;i++){
                float y=91+i*166+offset;
                string name=i==0?"ECHO":"HEIST";
                Text(98,y+9,704,242,name,225,Dim(Ink,.77f));
                Text(91,y,705,242,name,225,i==0?White:Gold);
            }
            Motes();
            bool resume=HasSave,finished=profile.Complete && !HasSave;
            int n=resume?Clamp(PlayerPrefs.GetInt(Slot,1),1,10):profile.Next;
            Text(108,496,682,53,finished?profile.Perfect?"ALL 50 OBJECTIVES COMPLETE":"CAMPAIGN CLEAR    /    "+profile.Progress+" OF 50":$"VAULT {n:00}    /    {Vault.Names[n-1].ToUpperInvariant()}",32,White,false,true);
            if(Button(107,578,549,101,finished?"MASTERY":resume?"RESUME HEIST":profile.Total>0?"PLAY NEXT":"START HEIST",true,48)){
                if(finished)Show(Page.Finale);else Select(n,resume);
            }
            if(Button(107,703,263,82,"VAULTS"))Show(Page.Levels);
            if(Button(391,703,265,82,"DAILY HEIST"))Show(Page.Daily);
            if(Button(107,810,263,77,"RECORDS",false,33)){aim=profile.Mode;Show(Page.Records);}
            if(Button(391,810,265,77,"SETTINGS",false,33)){back=Page.Home;Show(Page.Settings);}
            if(Button(1262,802,338,85,"LOCKER    /    "+profile.Credits,false,35))Show(Page.Collection);
            if(Button(944,802,298,85,"WEEKLY RELAY",false,34))Show(Page.Contracts);
            if(profile.LastPaid<Today)Dot(632,720,9,Gold);
            Box(963,46,396,81,Dim(Ink,.87f),28);
            Mid(971,43,380,81,profile.Title,profile.Title.Length>17?29:36,Ice);
            if(Hit(963,46,396,81))Show(Page.Finale);
            Box(1374,46,230,81,Dim(Ink,.87f),41);
            GUI.DrawTexture(new Rect(1404,62,48,48),star,ScaleMode.StretchToFill,true,0,Gold,0,0);
            Mid(1454,42,126,81,profile.Total+" / 30",42,White);
            if(Hit(1374,46,230,81))Show(Page.Medals);
        }
        bool Header(string name,string info,Page destination)
        {
            Text(87,42,1220,99,name,84,White);Text(91,149,1450,48,info,31,Ice,false,true);
            if(Button(1355,61,222,84,"BACK")){Show(destination);return true;}return false;
        }
        void Levels()
        {
            if(Header(browsingPractice?"PRACTICE":"VAULT NETWORK",browsingPractice?"Try any vault with unlimited lives or take over a route guide. Your save stays safe.":"Earn stars for escaping, beating the target and taking no damage. Contracts pay 50 credits.",Page.Home))return;
            if(Button(1014,61,315,84,browsingPractice?"CAMPAIGN":"PRACTICE",browsingPractice,33)){
                browsingPractice=!browsingPractice;focusVault=Min(focusVault,profile.Unlocked-1);
            }
            for(int j=0;j<9;j++){
                float px=220+(j<5?j:9-j)*307,py=j<5?300:480;
                if(j==4)Box(px-3,py,6,180,profile.Unlocked>5?Ice:Line);
                else Box(px-(j>4?307:0),py,307,6,j+1<profile.Unlocked?Ice:Line);
            }
            for(int i=0;i<10;i++)
            {
                int x=220+(i<5?i:9-i)*307,y=i<5?300:480;
                bool open=browsingPractice || i<profile.Unlocked, active=i==focusVault;
                Color tint=i<3?Ice:i<6?Gold:Lilac;
                if(active)Dot(x,y,65+(profile.Reduced?0:Sin(Time.unscaledTime*3)*5),Dim(tint,.27f));
                Dot(x,y,53,active?Gold:open?tint:Line);Dot(x,y,48,active?Gold:Ink);
                Mid(x-60,y-45,120,86,(i+1).ToString("00"),48,active?Ink:open?tint:Grey);
                Stars(x,y+63,profile.Stars[i],25);
                Mid(x-149,y+79,298,42,Vault.Names[i].ToUpperInvariant(),30,open?White:Grey);
                if(open && Hit(x-128,y-61,256,172))focusVault=i;
            }
            int n=focusVault,id=profile.Mode*10+n;
            Box(86,613,1498,143,Slate,22);
            Blueprint(n,99,620,259);
            int flag=1<<n;
            bool complete=(profile.Contracts&flag)!=0;
            Text(376,622,744,57,(complete?"DONE    /    ":"")+HeistProfile.Brief[n],33,complete?Ice:White);
            Text(376,677,740,57,loot[n]+" GEMS   /   "+Vault.Par[n]+"s   /   "+(profile.Best[id]==0?"NO BEST":(profile.Times[id]*.001f).ToString("F2")+"s BEST")+"   /   CACHE "+((profile.Caches&flag)!=0?"FOUND":"HIDDEN"),28,Ice);
            if(Button(1085,636,194,90,"GUIDE",false,32)){pace=1;StartRun(n+1,watch:true);return;}
            if(Button(1293,636,269,90,(browsingPractice?"TRY ":"PLAY ")+(n+1).ToString("00"),true)){
                if(browsingPractice)StartRun(n+1,training:true);else Select(n+1);
            }
            Modes(774);
        }
        void Modes(int y)
        {
            for(int i=0;i<3;i++){
                string t=HeistProfile.Modes[i]+(page==Page.Levels && browsingPractice?"    /    UNLIMITED":i==0?"    /    UNLIMITED":i==1?"    /    3 LIVES":"    /    1 LIFE");
                if(Button(85+i*511,y,480,94,t,profile.Mode==i,34)){profile.Mode=i;SavePrefs();}
            }
        }
        void Settings()
        {
            if(Header("SETTINGS","Applies immediately. Difficulty changes on your next heist.",back))return;
            for(int i=0;i<8;i++){
                bool on=i==0?profile.Audio:i==1?profile.Buzz:i==2?profile.Mirror:i==3?profile.Fixed:i==4?profile.Assist:i==5?profile.Large:i==6?profile.Saver:profile.Reduced;
                string t=i==0?"Sound effects":i==1?"Haptics if supported":i==2?"Left-handed actions":i==3?"Fixed joystick":i==4?"Auto-jump assist":i==5?"Larger buttons":i==6?"Battery saver  /  30 fps":"Reduce effects";
                int x=88+(i%2)*762,y=220+(i/2)*100;
                Box(x,y,731,86,Dim(Slate,.92f),15);Text(x+28,y,510,86,t,32,White,false,true);
                Box(x+575,y+15,124,56,on?Ice:Line,27);
                Mid(x+575,y+12,124,56,on?"ON":"OFF",31,on?Ink:White);
                if(Hit(x,y,731,86)){
                    switch(i){
                        case 0:profile.Audio=!on;break;case 1:profile.Buzz=!on;break;
                        case 2:profile.Mirror=!on;break;case 3:profile.Fixed=!on;break;
                        case 4:profile.Assist=!on;if(game!=null){game.AutoJump=!guide && (Campaign || practice) && (game.Mode==0 || profile.Assist);if(game.AutoJump && game.Mode>0)eligible=false;}break;
                        case 5:profile.Large=!on;break;case 6:profile.Saver=!on;break;case 7:profile.Reduced=!on;break;
                    }
                    SavePrefs();art.Quiet=profile.Saver || profile.Reduced;
                }
            }
            if(Button(88,635,731,89,"TOUCH LAYOUT  /  BEST GHOST",false,34))Show(Page.Controls);
            if(Button(850,635,731,89,"HOW TO PLAY")) {requested=0;Show(Page.Training);}
            Modes(763);
            Mid(81,864,1510,50,"Relaxed always assists jumps. Assisted Normal and Expert runs do not save ghosts.",29,Grey);
        }
        void Training()
        {
            Text(92,44,1300,103,requested>0?"OPERATION DAYBREAK":"HOW TO PLAY",87,White);
            Text(96,147,1470,54,requested>0?"Steal back the city’s power. Collect every gold crystal and reach the glowing exit.":"Collect the crystals, activate amber pads and link violet pairs to unlock the exit.",33,Gold,false,true);
            string[] titles={"MOVE","CLIMB","JUMP","DASH","ECHO","SURVIVE"};
            string[] tips={"Drag the left side to run.\nRelease to brake.","Push up or down near a ladder.\nJump to let go early.","Hold Jump for more height.\nA quick tap clears small gaps.","Dash through patrols to stun them.\nWait for the button to refill.","Echo repeats your last 3.6 seconds.\nSplit up to link violet pads.","Avoid red traps and deep pits.\nA lower platform is a safe landing."};
            if(profile.Mirror)tips[0]=tips[0].Replace("left","right");
            for(int i=0;i<6;i++){
                int x=92+i%2*757, y=239+i/2*163;
                Box(x,y,728,143,Dim(Slate,.94f),18);
                if(i>=2 && i<=4)Icon(i-2,x+87,y+71,54,i==2?Gold:i==3?Ice:Lilac);
                else Text(x+22,y+1,154,134,titles[i],38,Ice);
                Text(x+182,y,539,140,tips[i],29,White,false,true);
            }
            Mid(90,714,1492,58,"KEYBOARD     /     WASD OR ARROWS     •     SPACE  JUMP     •     SHIFT  DASH     •     E  ECHO     •     P  PAUSE",29,Grey);
            if(Button(502,790,667,99,requested>0?"ENTER VAULT":"GOT IT",true,42)){
                profile.Trained=true;SavePrefs();
                if(requested>0)StartRun(requested,restoring);else Show(Page.Settings);
            }
        }
        void Records()
        {
            if(Header("PERSONAL LEADERBOARD","Top five campaign scores on this device. Ties go to the faster escape.",Page.Home))return;
            for(int i=0;i<3;i++)if(Button(89+i*505,223,478,81,HeistProfile.Modes[i],aim==i))aim=i;
            for(int i=0;i<5;i++){
                int j=aim*5+i, y=338+i*83;bool has=profile.Runs[j]>0;
                Box(89,y,1491,73,Dim(Slate,.81f),13);
                Mid(112,y,100,70,"0"+(i+1),36,i==0?Gold:Ice);
                Text(260,y,600,70,has?Vault.Names[profile.Routes[j]-1]:"Open slot",32,has?White:Grey,false,true);
                if(has){Mid(880,y,270,70,(profile.Millis[j]/1000f).ToString("F2")+" s",36,White);Mid(1190,y,340,70,profile.Runs[j]+" PTS",39,Gold);}
            }
            if(Button(490,790,692,91,"ACHIEVEMENTS",true))Show(Page.Medals);
            if(Local && Button(1210,790,366,91,"LOCAL HUB"))OpenLocal();
        }
        void Medals()
        {
            if(Header("ACHIEVEMENTS",profile.Total+" / 30 stars     •     "+profile.Clears+" escapes     •     "+profile.Clean+" clean runs     •     Tap a badge to pin it",Page.Home))return;
            for(int row=0;row<8;row++){
                int i=badgePage*8+row;
                int x=90+row%2*764,y=227+row/2*137;bool yes=(profile.Medals&(1<<i))!=0;
                Box(x,y,724,122,profile.Pin==i+1?Line:Slate,17);
                if(yes && Hit(x,y,724,122)){profile.Pin=profile.Pin==i+1?0:i+1;SavePrefs();}
                GUI.DrawTexture(new Rect(x+28,y+26,69,69),star,ScaleMode.StretchToFill,true,0,yes?Gold:Line,0,0);
                Text(x+128,y+7,580,58,HeistProfile.Badges[i].ToUpperInvariant(),42,yes?Gold:White);
                Text(x+128,y+63,580,43,HeistProfile.Goals[i],29,Grey,false,true);
            }
            for(int i=0;i<3;i++)if(Button(126+i*482,795,448,84,i==0?"BASICS":i==1?"MASTERY":"CHALLENGES",badgePage==i,34))badgePage=i;
        }
    }
}
