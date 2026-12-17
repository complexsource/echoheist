using UnityEngine;
using static UnityEngine.Mathf;

namespace EchoHeist
{
    public sealed partial class RunnerView
    {
        static readonly Color Ice=RGB(0x63efff), Gold=RGB(0xffc251), Ink=RGB(0x071024),
            White=RGB(0xf5faff), Lilac=RGB(0xc8a3ff), Grey=RGB(0xb2c7e3), Slate=RGB(0x142945), Line=RGB(0x344e72);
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
            star.Apply(false,true);atlas=Decode(Resources.Load<TextAsset>("HeistIcons"));
            glyphs=new[]{(Texture2D)null,null,null,Bezel(0),Bezel(1),Bezel(2),Bezel(3),Bezel(4),Recharge()};
            glaze=Ramp(false);veil=Ramp(true);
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
            // Menus share a safe-area canvas. Keep long translations, names and scores
            // inside their own column, without measuring the live HUD each frame.
            if(page!=Page.Play && !style.wordWrap && !string.IsNullOrEmpty(s))
                size=FitLabel(style,s,size,w);
            style.fontSize=size;style.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            style.normal.textColor=c;GUI.Label(new Rect(x,y,w,h),s,style);
        }
        void Mid(float x,float y,float w,float h,string s,int size,Color c)=>Text(x,y,w,h,s,size,c,true);
        void Stars(float x,float y,int count,float d)
        {
            for(int i=0;i<3;i++) GUI.DrawTexture(new Rect(x+(i-1)*d*1.3f-d*.5f,y-d*.5f,d,d),star,ScaleMode.StretchToFill,true,0,i<count?Gold:RGB(0x6381a2),0,0);
        }
        bool Hit(float x,float y,float w,float h,bool quiet=false)
        {
            if(!click || !new Rect(x,y,w,h).Contains(tap))return false;
            click=false;if(!quiet)UiTick();return true;
        }
        bool Button(float x,float y,float w,float h,string title,bool hot=false,int size=37,int symbol=-1,bool quiet=false)
        {
            var hitbox=new Rect(x,y,w,h);
            float press=profile.Reduced || !hitbox.Contains(pressedPlace)?0:Clamp01(1-(Time.unscaledTime-pressedAt)*6);
            if(symbol<0){
                switch(title){
                    case "HOME":symbol=21;break;case "VAULTS":symbol=4;break;case "BACK":symbol=10;break;
                    case "RESTART":case "TRY AGAIN":symbol=19;break;
                    case "SETTINGS":symbol=7;break;
                    case "ACHIEVEMENTS":symbol=18;break;
                    case "LOCKER":symbol=8;break;
                    case "GUIDE":symbol=3;break;
                    case "NEXT VAULT":case "NEXT GUIDE":case "RETURN HOME":case "RESUME":case "ENTER VAULT":
                    case "MISSION DEBRIEF":case "START DAILY":case "START RELAY":case "NEXT LEG":symbol=3;break;
                }
            }
            float dip=press*5,curve=Min(25,h*.27f);
            y+=dip;
            Box(x,y+6-dip,w,h,hot?RGB(0xac5a25):Dim(Ink,.85f),curve);
            Box(x,y,w,h,hot?RGB(0xffdf8a):Color.Lerp(Line,Ice,press),curve);
            Panel(x+2,y+2,w-4,h-4,hot?Color.Lerp(Gold,White,press*.56f):Color.Lerp(RGB(0x10203b),Slate,press),curve-2);
            if(title!=activeCallsign)title=Nav(title);
            if(title.Length==0){
                if(symbol>=0)Mark(symbol,x+w*.5f,y+h*.5f,Min(w,h)*.32f,hot?Ink:Ice);
            }else{
                // Centre the complete icon + gap + label as one unit.
                float inset=Min(22,w*.075f),diameter=Min(48,h*.48f);
                float lead=symbol<0?0:diameter+Min(18,h*.20f);
                float available=w-inset*2-lead;
                size=FitLabel(display,title,size,available);
                if(symbol>=0){
                    float start=x+(w-lead-Min(available,LabelWidth(title,size)))*.5f;
                    Mark(symbol,start+diameter*.5f,y+h*.5f,diameter*.5f,hot?Ink:Ice);
                }
                display.fontSize=size;display.alignment=TextAnchor.MiddleCenter;
                display.normal.textColor=hot?Ink:White;
                GUI.Label(new Rect(x+inset+lead,y-2,available,h),title,display);
            }
            return Hit(hitbox.x,hitbox.y,w,h,quiet);
        }
        readonly GUIContent measure=new GUIContent();
        int FitLabel(GUIStyle style,string text,int size,float width){
            style.fontSize=size;measure.text=text;
            float natural=style.CalcSize(measure).x;
            if(natural<=width)return size;
            return Min(size,Max(18,FloorToInt(size*(width-4)/natural)));
        }
        float LabelWidth(string s,int size){display.fontSize=size;measure.text=s;return display.CalcSize(measure).x;}
        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(display==null) InitHud();
            if(page==Page.Result && game.Won && !profile.Reduced && Time.unscaledTime-changed<.65f){click=false;return;}
            var matrix=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(left,top,0),Quaternion.identity,new Vector3(scale,scale,1));
            if(!Active && page!=Page.Collection)GUI.DrawTexture(view,cover,ScaleMode.ScaleAndCrop);
            if(page!=Page.Play && page!=Page.Home && page!=Page.Collection)Box(view.x,view.y,view.width,view.height,Dim(Ink,page==Page.Result?.54f:Active?.76f:.88f));
            if(!Active && page!=Page.Home && page!=Page.Collection)GUI.DrawTexture(view,veil);
            if(!profile.Reduced && page!=Page.Play){
                float start=page==Page.Result && game.Won?.65f:0;
                float t=1-Clamp01((Time.unscaledTime-changed-start)*4.7f);
                float ease=t*t*(3-2*t);
                GUI.matrix*=Matrix4x4.Translate(new Vector3(0,22*ease,0));
            }
            if(hero && bootTime>0){
                float t=profile.Reduced?0:5f-bootTime;
                GUI.DrawTexture(view,cover,ScaleMode.ScaleAndCrop);
                Box(view.x,view.y,view.width,view.height,Dim(Ink,.74f));
                int pose=(int)(Max(0,t)*16/.74f)%16;
                GUI.DrawTextureWithTexCoords(new Rect(627,151,418,349),hero,new Rect(pose/16f,0,1/16f,1));
                Box(467,493,738,3,Mint,1);
                Mid(296,515,1080,146,"ECHO HEIST",116,White);
                Mid(409,680,854,54,"Opening the vault",32,Mint);
                GUI.matrix=matrix;return;
            }
            switch(page){
                case Page.Age: AgeScreen();break;
                case Page.Welcome: Welcome();break;
                case Page.Registration: RegistrationScreen();break;
                case Page.Google: GoogleScreen();break;
                case Page.Home: Home();break;
                case Page.Finale: Career();break;
                case Page.Club: Club();break;
                case Page.Arena: ArenaScreen();break;
                case Page.Daily: case Page.Contracts: Contracts();break;
                case Page.Controls: TouchSettings();break;
                case Page.Sound: SoundSettings();break;
                case Page.DataSettings: GameplayDataSettings();break;
                case Page.Inbox: InboxScreen();break;
                case Page.WalletShop: WalletScreen();break;
                case Page.Tournaments: TournamentScreen();break;
                case Page.Collection: Collection();break;
                case Page.Levels: Levels();break;
                case Page.Play:
                    PlayHud();
                    if(game.InForge && (game.Transfer>0 || game.DoorOpen>0))BlastDoors();
                    break;
                case Page.Settings: Settings();break;
                case Page.Training: Training();break;
                case Page.Records: Records();break;
                case Page.Medals: Medals();break;
                default: Overlay();break;
            }
            float fade=1-(Time.unscaledTime-changed)/.23f;
            if(page!=Page.Result && !profile.Reduced && fade>0){
                // Keep the fade independent of menu motion and the scaled safe-area canvas.
                GUI.matrix=Matrix4x4.identity;
                Box(0,0,Screen.width,Screen.height,Dim(Ink,fade*fade*.66f));
            }
            GUI.matrix=matrix;click=false;
        }
        void BlastDoors(){
            float k=(game.Transfer>0?RunnerGame.DoorTicks-game.Transfer:game.DoorOpen)/16f;
            k=SmoothStep(0,1,Clamp01(k));
            if(profile.Reduced){Box(view.x,view.y,view.width,view.height,Dim(Ink,k));return;}
            float h=.5f*view.height*k;
            for(int side=-1;side<=1;side+=2){
                float y=side<0?view.y:view.yMax-h;
                Box(view.x,y-1,view.width,h+2,RGB(0x121927));
                float lip=side<0?y+h:y;
                Box(view.x,lip+side*17-16,view.width,32,RGB(0x273244));
                Box(view.x,lip+side*6-2,view.width,4,Gold);
                for(int i=-4;i<=4;i++)
                    Bar(view.center.x+i*44,lip+side*20,20,13,-28,Gold);
            }
        }
        void Home()
        {
            GUI.DrawTexture(new Rect(view.x,view.y,978-view.x,view.height),veil,ScaleMode.StretchToFill,true,0,Dim(White,.83f),0,0);
            float offset=profile.Reduced?0:3*Sin(Time.unscaledTime*1.6f);
            var titleMatrix=GUI.matrix;
            var skew=Matrix4x4.identity;skew.m01=-.118f;skew.m03=52;
            GUI.matrix*=skew;
            for(int i=0;i<2;i++){
                float y=14+i*186+offset;
                string name=i==0?"ECHO":"HEIST";
                Text(82,y+14,688,266,name,247,Dim(Ink,.93f));
                Text(75,y+7,688,266,name,247,i==0?RGB(0x167b96):RGB(0xbd572c));
                Text(75,y,688,266,name,247,i==0?White:Gold);
            }
            GUI.matrix=titleMatrix;
            for(int j=0;j<3;j++)Bar(625+j*29,180,18,97,17,Dim(Ice,1-j*.31f));
            Motes();
            bool resume=HasSave,finished=profile.Complete && !HasSave;
            int n=resume?Clamp(PlayerPrefs.GetInt(Slot,1),1,Vault.Count):profile.Next;
            Box(105,480,552,73,Dim(Ink,.83f),18);
            Mark(13,144,517,23,Gold);
            Text(181,488,468,53,finished?profile.Perfect?"ALL "+CampaignBook.Goals+" OBJECTIVES COMPLETE":"CAMPAIGN CLEAR    /    "+profile.Progress+" OF "+CampaignBook.Goals:$"{n:00}    /    {Vault.Names[n-1].ToUpperInvariant()}",36,White);
            if(Button(107,578,549,101,finished?"MASTERY":resume?"RESUME HEIST":profile.Total>0?"PLAY NEXT":Joined?"START HEIST":"PLAY AS GUEST",true,48,3)){
                if(finished)Show(Page.Finale);else Select(n,resume);
            }
            if(Button(107,704,263,88,"VAULTS",false,37,4))Show(Page.Levels);
            if(Button(391,704,265,88,"DAILY HEIST",false,34,5))Show(Page.Daily);
            if(Button(107,813,263,88,"CREW",false,36,18))OpenClub();
            if(Button(391,813,265,88,"LOCKER",false,36,8))Show(Page.Collection);
            if(profile.Total>0 && (profile.LastPaid<Today || profile.GoalRewardDay<Today)){Dot(645,711,14,Ink);Dot(645,711,9,Gold);}
            if(Button(857,49,344,83,activeCallsign.Length>0?activeCallsign:profile.Title,false,activeCallsign.Length>15 || profile.Title.Length>15?25:32,18))Show(Page.Finale);
            if(Button(1040,704,480,88,"FIELD INBOX",false,30,5)){dispatchIndex=0;Show(Page.Inbox);}
            if(GooglePlayer?Button(1040,813,480,88,"MY ACCOUNT",false,32,17):GoogleButton(1040,813,480,88)){
                if(GooglePlayer)OpenClub(5);else EnterFlow(true);
            }
            if(Button(1217,49,214,83,profile.Total+" / "+CampaignBook.StarTotal,false,34,13))Show(Page.Medals);
            Panel(1448,49,135,83,Dim(Ink,.93f),22);Mark(7,1516,90,29,Ice);
            if(Hit(1448,49,135,83)){back=Page.Home;Show(Page.Settings);}
        }
        bool Header(string name,string info,Page destination,int actionsStart=1355)
        {
            int id=page==Page.Levels?4:page==Page.Daily?5:page==Page.Contracts?9:page==Page.Medals?18:page==Page.Records?6:page==Page.Collection?8:page==Page.Finale?13:page==Page.Controls?17:7;
            Panel(88,48,90,90,Slate,24);Mark(id,133,93,31,Mint);
            Text(206,39,actionsStart-230,103,Nav(name),75,White);
            Text(88,147,1496,48,Nav(info),30,Grey,false,true);
            if(Button(1355,51,229,84,"BACK")){Show(destination);return true;}return false;
        }
        const int RouteTop=297;
        static float NodeX(int i)=>i%2==0?157:196;
        float NodeY(int i)=>RouteTop+(VisibleVaultRows-1-i)*VaultRowStep+vaultScroll;
        void RouteList(){
            var list=DistrictList;
            Panel(list.x,list.y,list.width,list.height,RGB(0x10233d),24);
            bool animated=!profile.Reduced && !profile.Saver;
            float pulse=animated?.5f-.5f*Cos(Time.unscaledTime*3.4f):0;
            int count=Vault.Names.Length,goal=profile.Pursuit-1;
            // Rotate in canvas coordinates. IMGUI clips rotated rectangles in the
            // wrong space inside a scrolling group, so clip the endpoints first.
            list.y+=21;list.height-=42;
            for(int i=0;i<count-1;i++){
                float y=NodeY(i),x=NodeX(i),dx=NodeX(i+1)-x;
                float first=Clamp01((y-list.yMax)/VaultRowStep),last=Clamp01((y-list.y)/VaultRowStep);
                if(first>=last)continue;
                bool charged=profile.Stars[i]>0;
                float mid=(first+last)*.5f,span=(last-first)*Sqrt(dx*dx+VaultRowStep*VaultRowStep);
                Bar(x+dx*mid,y-VaultRowStep*mid,charged?8:6,span,Atan2(dx,VaultRowStep)*Rad2Deg,charged?Mint:RGB(0x486688));
                if(animated && (charged || i==goal || browsingPractice)){
                    float u=Repeat(Time.unscaledTime*.72f-i*.19f,1);
                    if(u<first || u>last)continue;
                    float px=x+u*dx,py=y-u*VaultRowStep;
                    Dot(px,py,11,Dim(Ice,.19f));Dot(px,py,5,charged?White:Ice);
                }
            }
            GUI.BeginGroup(list);
            for(int i=0;i<count;i++){
                float cy=NodeY(i)-list.y,y=cy-VaultRowHeight*.5f;
                if(y<=-VaultRowHeight || y>=list.height)continue;
                bool selected=i==focusVault,open=browsingPractice || i<profile.Unlocked;
                int stars=profile.Stars[i];
                Color hue=selected?Gold:stars>0?Mint:open?Ice:Grey;
                float x=NodeX(i)-list.x;
                if(selected)Dot(x,cy,44+6*pulse,Dim(hue,.17f-pulse*.09f));
                Dot(x,cy,39,Ink);Dot(x,cy,36,open || selected?hue:Line);
                if(!selected)Dot(x,cy,32,Ink);
                Mid(x-33,cy-32,66,61,(i+1).ToString("00"),37,selected?Ink:hue);
                const int card=164,right=623;
                Box(x+39,cy-2,card-x-39,4,selected?hue:Line);
                Box(card,y,right-card,VaultRowHeight,selected?Color.Lerp(Gold,RGB(0xffeba5),pulse*.55f):open?Line:RGB(0x203957),18);
                Panel(card+3,y+3,right-card-6,VaultRowHeight-6,selected?RGB(0x243d56):open?RGB(0x132945):Ink,16);
                int room=open?282:340;
                Text(card+21,y+9,room,47,Vault.Names[i].ToUpperInvariant(),34,open || selected?White:Grey);
                string state=!open?CampaignBook.Get(i+1).Target+"s "+Nav("TARGET"):Nav(stars>0?"CLEARED":i==goal?"CURRENT VAULT":"AVAILABLE");
                Mark(!open?20:stars>0?11:i==goal?29:3,card+35,y+78,14,hue);
                Text(card+58,y+58,room-32,40,state,25,hue);
                if(open)Stars(right-83,cy,stars,35);
                else Mark(12,right-50,cy,23,selected?Gold:Grey);
                if(list.Contains(tap) && Hit(list.x+6,list.y+y,right-6,VaultRowHeight))focusVault=i;
            }
            GUI.EndGroup();
            float thumb=list.height*VisibleVaultRows/count;
            Box(list.xMax-19,list.y,7,list.height,Line,4);
            Box(list.xMax-19,list.yMax-thumb-(list.height-thumb)*vaultScroll/VaultScrollLimit,7,thumb,Ice,4);
        }
        void RouteMetric(int x,int symbol,Color tint,string value){
            Mark(symbol,x+20,562,19,tint);
            Text(x+50,537,180,49,value,29,White);
        }
        void Levels()
        {
            if(mapVisible){MapPanel();return;}
            if(Header(browsingPractice?"PRACTICE":"VAULT NETWORK","",Page.Home,810))return;
            int current=CampaignBook.Get(focusVault+1).Region;
            int first=Clamp(current-2,0,Max(0,CampaignBook.Groups.Length-5));
            for(int j=0;j<5 && j+first<CampaignBook.Groups.Length;j++){
                int k=j+first;
                int[] group=CampaignBook.Groups[k];
                if(Button(88+j*301,145,289,55,Vault.DistrictNames[k].ToUpperInvariant(),current==k,28))
                    FocusRoute(group[Clamp(profile.Next-1-group[0],0,group.Length-1)]);
            }
            GUI.DrawTexture(new Rect(825,71,42,42),star,ScaleMode.StretchToFill,true,0,Gold,0,0);
            Text(876,58,128,65,profile.Total+" / "+CampaignBook.StarTotal,34,White);
            if(Button(1014,51,317,84,browsingPractice?"CAMPAIGN":"PRACTICE",browsingPractice,33,browsingPractice?4:19)){
                browsingPractice=!browsingPractice;
                FocusRoute(browsingPractice?focusVault:Min(focusVault,profile.Unlocked-1));
            }
            RouteList();
            int n=focusVault,id=HeistProfile.Slot(profile.Mode,n);
            var preview=PreviewVault(n);
            bool playable=browsingPractice || n<profile.Unlocked,paid=profile.Paid(n);
            Panel(766,212,818,554,Slate,24);
            Text(797,220,337,58,Vault.Names[n].ToUpperInvariant(),41,White);
            Mid(1146,224,185,51,Nav(CampaignBook.Places[n]<3?"INTRODUCTORY":CampaignBook.Places[n]<7?"ADVANCED":"EXPERT"),26,CampaignBook.Places[n]<3?Mint:CampaignBook.Places[n]<7?Ice:Lilac);
            Box(1337,235,2,30,Line);
            Mark(13,1363,250,18,Gold);
            Text(1391,222,166,54,profile.Credits.ToString("N0")+" CR",29,Gold);
            Box(787,282,776,248,Line,6);
            ShowMiniature(ClipWindow,preview,1);
            // The preview and its expand affordance open the same real guide.
            // Locked vaults can be inspected on the map but never entered here.
            Box(1487,295,62,55,Dim(Ink,.91f),12);
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                Box(1512+i*11,321+j*14,12,4,White,1);
                Box(1516+i*15,317+j*10,4,12,White,1);
            }
            bool expand=Hit(ClipWindow.x,ClipWindow.y,ClipWindow.width,ClipWindow.height);
            RouteMetric(803,13,Gold,preview.Gems.Length+" "+Nav("CRYSTALS"));
            RouteMetric(1051,20,Ice,CampaignBook.Get(n+1).Target+"s "+Nav("TARGET"));
            RouteMetric(1300,6,Mint,Nav("BEST")+"  "+(profile.Best[id]>0?profile.Best[id].ToString("N0"):"—"));
            Box(1031,548,2,28,Line);Box(1280,548,2,28,Line);
            Mark(paid?11:26,822,606,17,paid?Mint:Gold);
            Text(853,582,565,47,HeistProfile.Brief[n],31,White);
            Mid(1421,583,132,45,paid?Nav("CLEARED"):"+50 CR",27,paid?Mint:Gold);
            if(Button(790,642,204,99,"MAP",false,34,4) || expand && !playable){OpenAtlas(preview);return;}
            if(playable){
                if(Button(1009,642,225,99,"GUIDE",false,34,3) || expand){pace=1;StartRun(n+1,watch:true);return;}
                if(Button(1249,642,310,99,"PLAY",true,40,3)){
                    if(browsingPractice)StartRun(n+1,training:true);else Select(n+1);return;
                }
            }else{
                Mark(12,1060,691,22,Grey);
                Text(1101,644,448,95,"Clear vault "+n+" to unlock",32,Grey);
            }
            Modes(792);
        }
        void Modes(int y)
        {
            for(int i=0;i<3;i++){
                string t=Nav(HeistProfile.Modes[i]);
                if(page!=Page.Levels || !browsingPractice){
                    int lives=RunnerGame.StartingLives(i);
                    t+="    /    "+Nav(lives==1?"1 LIFE":lives+" LIVES");
                }
                if(Button(88+i*506,y,484,86,t,profile.Mode==i,34,15)){profile.Mode=i;SavePrefs();}
            }
        }
        void Settings()
        {
            if(Header("SETTINGS","Changes save on this device. Difficulty applies to the next heist.",back,699))return;
            if(Button(699,51,285,84,LanguageLabel(),false,30))ChangeLanguage();
            if(AdultSampling && Button(1002,51,329,84,"DATA SETTINGS",false,29,7)){dataReturn=Page.Settings;Show(Page.DataSettings);}
            for(int i=0;i<8;i++){
                bool on=i==0?profile.Audio:i==1?profile.Buzz:i==2?profile.Mirror:i==3?profile.Fixed:i==4?profile.Assist:i==5?profile.Large:i==6?profile.Saver:profile.Reduced;
                string t=i==0?"Game audio":i==1?(hasMotor?"Haptics":"Haptics unavailable"):i==2?"Left-handed actions":i==3?"Fixed joystick":i==4?"Auto-jump assist":i==5?"Larger buttons":i==6?"Battery saver  /  30 fps":"Reduce effects";
                int x=88+(i%2)*765,y=215+(i/2)*98;
                Panel(x,y,731,86,Dim(Slate,.92f),19);
                Mark(i==0?22:i==1?23:i==2?9:i==3?17:i==4?0:i==5?30:i==6?1:2,x+44,y+43,23,on?Mint:Grey);
                Text(x+89,y,485,86,Nav(t),32,White,false,true);
                Box(x+598,y+17,104,52,on?Mint:Line,26);
                Dot(x+(on?675:625),y+43,20,on?Ink:White);
                if(on)Mark(24,x+625,y+43,14,Ink);
                if(i==1 && !hasMotor){Box(x+578,y+8,139,70,Slate,12);Mid(x+578,y+8,139,70,"—",30,Grey);continue;}
                if(Hit(x,y,731,86,i<2)){
                    switch(i){
                        case 0:case 1:Master(i,!on);break;
                        case 2:profile.Mirror=!on;break;case 3:profile.Fixed=!on;break;
                        case 4:profile.Assist=!on;if(game!=null){game.AutoJump=!racing && !guide && playingCup==null && !echoDrill && (Campaign || practice) && (game.Mode==0 || profile.Assist);if(game.AutoJump && game.Mode>0)eligible=false;}break;
                        case 5:if(!profile.SetLarge(!on)){conflictUntil=Time.unscaledTime+2;Show(Page.Controls);return;}break;case 6:profile.Saver=!on;break;case 7:profile.Reduced=!on;break;
                    }
                    SavePrefs();art.Quiet=profile.Saver || profile.Reduced;
                }
            }
            if(Button(88,619,484,86,"TOUCH LAYOUT",false,34,17))Show(Page.Controls);
            if(Button(594,619,484,86,profile.Race?"BEST GHOST   /   ON":"BEST GHOST   /   OFF",profile.Race,32)){profile.Race=!profile.Race;if(back==Page.Pause && !guide && !racing && currentLayout==null)ResetRival();SavePrefs();}
            if(Button(1100,619,484,86,"HOW TO PLAY")) {requested=0;Show(Page.Training);}
            Modes(725);
            if(Button(88,831,484,78,profile.Wide?"WIDE CAMERA":"STANDARD CAMERA",profile.Wide,29)){profile.Wide=!profile.Wide;snap=true;SavePrefs();}
            if(Button(594,831,484,78,profile.Shake?"SHAKE   /   ON":"SHAKE   /   OFF",profile.Shake,29)){profile.Shake=!profile.Shake;SavePrefs();}
            if(Button(1100,831,484,78,"SOUND & HAPTICS",false,29,22))Show(Page.Sound);
        }
        void Training()
        {
            Text(92,44,1300,103,requested>0?"OPERATION DAYBREAK":"HOW TO PLAY",87,White);
            Text(96,147,1470,54,requested>0?"Steal back the city’s power. Collect every gold crystal and reach the glowing exit.":"Collect the crystals, activate amber pads and link violet pairs to unlock the exit.",33,Gold,false,true);
            string[] titles={"MOVE","CLIMB","JUMP","DASH","ECHO","SURVIVE"};
            string[] tips={"Drag the left side to run.\nRelease to brake.","Move up or down to grab a ladder.\nJump off or hold sideways to drop.","Hold Jump for more height.\nA quick tap clears small gaps.","Dash through patrols to stun them.\nWait for the button to refill.","Echo repeats your last 3.6 seconds.\nSplit up to link violet pads.","Avoid red traps and deep pits.\nA lower platform is a safe landing."};
            if(profile.Mirror)tips[0]=tips[0].Replace("left","right");
            for(int i=0;i<6;i++){
                int x=92+i%2*757, y=239+i/2*163;
                Panel(x,y,728,143,Dim(Slate,.94f),24);
                Mark(i==0?17:i==1?16:i==5?27:i-2,x+87,y+49,33,i==2?Mint:i==3?Blue:i==4?Lilac:Ice);
                Mid(x+5,y+81,164,45,titles[i],29,White);
                Text(x+182,y,539,140,tips[i],29,White,false,true);
            }
            if(!Input.touchSupported)Mid(90,714,1492,58,"KEYBOARD     /     WASD OR ARROWS     •     SPACE  JUMP     •     SHIFT  DASH     •     E  ECHO     •     P  PAUSE",29,Grey);
            if(requested==0 && Button(92,790,620,99,"WATCH ECHO DRILL",false,35)){StartEchoDrill(true);return;}
            if(Button(requested>0?472:736,790,requested>0?728:841,99,requested>0?"ENTER VAULT":"GOT IT",true,42)){
                profile.Trained=true;SavePrefs();
                if(requested>0)StartRun(requested,restoring);else Show(Page.Settings);
            }
        }
        int recordArchive;
        void Records()
        {
            if(Header("PERSONAL LEADERBOARD","Top five campaign scores on this device. Ties go to the faster escape.",Page.Home))return;
            for(int i=0;i<3;i++)if(Button(88+i*506,223,484,82,HeistProfile.Modes[i],aim==i))aim=i;
            bool old=profile.LegacyRuns?.Length==15 && profile.LegacyRoutes?.Length==15 && profile.LegacyMillis?.Length==15;
            if(recordArchive==1 && !profile.HasArchive || recordArchive==2 && !old)recordArchive=0;
            if(old || profile.HasArchive){
                int next=recordArchive==0 && profile.HasArchive?1:recordArchive!=2 && old?2:0;
                if(Button(89,790,353,91,next==1?"BUILD 34":next==2?"1.4 ARCHIVE":"CURRENT",recordArchive!=0,29))recordArchive=next;
                Mid(494,708,681,67,recordArchive==0?"":recordArchive==1?"BUILD 34 AND EARLIER":"1.4 ARCHIVE",29,Gold);
            }
            var runs=recordArchive==2?profile.LegacyRuns:recordArchive==1?profile.PriorRuns:profile.Runs;
            var routes=recordArchive==2?profile.LegacyRoutes:recordArchive==1?profile.PriorRoutes:profile.Routes;
            var millis=recordArchive==2?profile.LegacyMillis:recordArchive==1?profile.PriorMillis:profile.Millis;
            for(int i=0;i<5;i++){
                int j=aim*5+i, y=338+i*83;bool has=runs[j]>0 && routes[j]>0 && routes[j]<=Vault.Count;
                Panel(89,y,1491,73,has && i==0?RGB(0x4a3828):Dim(Slate,.81f),16);
                if(has)Mark(i==0?6:13,220,y+36,22,i==0?Gold:Ice);
                Mid(112,y,100,70,"0"+(i+1),36,i==0?Gold:Ice);
                if(has && recordArchive==0 && PlayerPrefs.HasKey(ReplayKey(routes[j],aim)) &&
                    Button(746,y+6,117,60,"BEST",false,23,3)){
                    pace=1;StartRun(routes[j],watch:true,personal:aim);return;
                }
                Text(260,y,473,70,has?Vault.Names[routes[j]-1]:"Finish a vault to rank here",32,has?White:Grey,false,true);
                if(has){Mid(880,y,270,70,(millis[j]/1000f).ToString("F2")+" s",36,White);Mid(1190,y,340,70,runs[j]+" PTS",39,Gold);}
            }
            if(Button(490,790,692,91,"ACHIEVEMENTS",true))Show(Page.Medals);
            if(Button(1210,790,366,91,"CREW RANKS"))OpenClub(1);
        }
        static readonly int[] BadgeMarks={13,27,1,2,20,5,6,18,28,26,4,11,2,9,27,16,20,17,5,26,9,13,8,6,6,13,9,11,20,2,27};
        void Medals()
        {
            if(Header("ACHIEVEMENTS",profile.Total+" / "+CampaignBook.StarTotal+" stars     •     "+profile.Clears+" escapes     •     "+profile.Clean+" clean runs     •     +15 credits per badge   /   Tap to pin",Page.Home))return;
            for(int row=0;row<8;row++){
                int i=badgePage*8+row;
                if(i>=HeistProfile.Badges.Length)break;
                int x=90+row%2*764,y=227+row/2*137;bool yes=(profile.Medals&(1<<i))!=0;
                Panel(x,y,724,122,profile.Pin==i+1?Line:Slate,22);
                if(profile.Pin==i+1)Box(x,y+19,6,84,Mint,3);
                if(yes && Hit(x,y,724,122)){profile.Pin=profile.Pin==i+1?0:i+1;SavePrefs();}
                Dot(x+65,y+61,43,Dim(Ink,.66f));
                Mark(yes?BadgeMarks[i]:12,x+65,y+61,yes?29:23,yes?Gold:Grey);
                int goal=i==7?30:i==10 || i==23?10:i==19?7:1;
                int count=yes?goal:i==7?profile.Total:i==10?HeistProfile.Bits(profile.Caches):i==19?profile.DailyClears:i==23?profile.Clean:0;
                string state=yes?(profile.Pin==i+1?"PINNED":"EARNED"):count>0?count+" / "+goal:"LOCKED";
                Text(x+124,y+5,424,52,HeistProfile.Badges[i].ToUpperInvariant(),34,yes?Gold:White);
                Mid(x+558,y+10,150,42,state,22,yes?Mint:Grey);
                Box(x+124,y+108,551,4,Line);
                if(count>0)Box(x+124,y+108,551*Clamp01(count/(float)goal),4,yes?Mint:Gold);
                Text(x+124,y+57,424,48,HeistProfile.Goals[i],27,Grey,false,true);
                Mid(x+558,y+57,150,48,yes?"15 CR":"+15 CR",23,yes?Mint:Gold);
            }
            if(badgePage==3){
                Panel(854,638,724,122,Slate,22);
                Text(884,654,660,87,profile.Relics+" relics    /    "+HeistProfile.Bits(profile.ToolsFound)+" of 9 powers    /    "+HeistProfile.Bits(profile.EchoArts)+" of 7 Echo skills",32,Mint,false,true);
            }
            for(int i=0;i<4;i++)if(Button(88+i*378,795,362,86,i==0?"BASICS":i==1?"MASTERY":i==2?"CHALLENGES":"SENTINELS",badgePage==i,32))badgePage=i;
        }
    }
}
