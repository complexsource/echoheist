using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Scripting;
using static UnityEngine.Mathf;

namespace ShadowRunner
{
    public sealed partial class RunnerView : MonoBehaviour
    {
        public TextAsset Skyline, Molten, Cover, Transit, Arctic, Orbital;
        public Shader Alloy, Backdrop, Halo;
        Camera cam;
        Texture2D cover, stage;
        int theme=-1;
        RunnerArt art;
        RunnerGame game;
        HeistProfile profile;
        enum Page { Home, Levels, Play, Pause, Result, Settings, Training, Records, Medals, Daily, Replace, Collection, Contracts, Controls, Finale }
        Page page, back;
        const string Preferences="echo.profile.1", Run="echo.run.1", Slot="echo.level.1";
        const float Width=1672, Height=941;
        float scale, left, top, changed, elapsed, saved, alert, toast, activity;
        string caption="", reward="";
        int pending, requested, stickId=-1, jumpId=-1, aim;
        Vector2 tap, baseAt, axis;
        HeistRules.Stick stick;
        HeistRules.ActionQueue queued;
        bool practice, browsingPractice, guide, newMission;
        int pace=1, dragId=-1, guideSize, guideTick;
        string[] guides;
        float spin, lastDrag;
        static readonly float[] Speeds={.5f,1,2,4};
        static readonly string[] SpeedNames={"0.5x","1x","2x","4x"};
        float lastSaveClock;
        float lastDash, lastEcho;
        bool click, down, restoring;
        bool Active => page==Page.Play || page==Page.Pause || page==Page.Result;
        bool HasSave => PlayerPrefs.HasKey(Run);
        Rect view;
        float extraX,extraY;
        Vector2 rawStick;
        float StickRadius=>profile.ControlRadius(0);
        readonly float[] pressed=new float[3];
        readonly int[] tape=new int[HeistRules.TapeLimit], race=new int[HeistRules.TapeLimit];
        const string TapeKey="echo.tape.5";
        int frames, raceSize, raceFrame, tab, item, badgePage, focusVault, earned;
        bool eligible, faster;
        string guestTape;
        float turn;
        static readonly string[] Causes={"RESET","LOST IN THE PIT","CAUGHT BY PATROL","ELECTRIC ARC","CAUGHT IN PRESS","LASER GRID","TIME UP"};
        string BestTape=>"echo.fast.5."+game.Mode+"."+game.Level;
        bool Campaign=>!practice && !game.Daily && !game.Weekly;
        void Look(){
            art.Suit=profile.Suit;art.Armor=profile.Gear[1];art.Visor=profile.Gear[2];
            art.Trail=profile.Gear[3];art.Projection=profile.Gear[4];art.Emote=profile.Gear[5];
        }
        float Side(float x)=>profile.Mirror?Width-x:x;
        Vector2 ControlAt(int i){
            float x=profile.Touch[i*5+3]-extraX;
            return new Vector2(Side(i==0?x:Width-x),profile.Touch[i*5+4]+extraY);
        }
        Vector2 ActionAt(int i)=>ControlAt(i+1);
        float Radius(int i)=>profile.ControlRadius(i+1);
        Vector2 Pad=>ControlAt(0);
        int ControlHit(Vector2 p,int first){
            int found=-1;float best=float.MaxValue;
            for(int i=first;i<4;i++){
                float dist=Vector2.Distance(p,ControlAt(i)),edge=dist-profile.ControlRadius(i);
                if(dist<=profile.HitRadius(i) && edge<best){found=i;best=edge;}
            }
            return found;
        }
        Texture2D Decode(TextAsset image)
        {
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            if(!tex.LoadImage(image.bytes,true))throw new InvalidOperationException("Invalid backdrop");
            return tex;
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern float EchoInset(int edge);
        [DllImport("__Internal")] static extern void EchoReport(int page,int level,int score,int count,int x,int y,int flags,int lives);
        void LateUpdate()
        {
            EchoReport((int)page,game?.Level??0,game?.Score??0,game?.Count??0,(int)(game?.X??0),(int)(game?.Y??0),
                  game==null?0:(art.Rival!=null?16:0)|(game.Echo>0?1:0)|(game.DashCooldown>0?2:0)|(game.Climbing>=0?4:0)|(game.Ground<0?8:0),game?.Lives??0);
        }
#endif
        void Awake()
        {
            profile=new HeistProfile();
            try { JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Preferences,"{}"),profile); }
            catch(ArgumentException){ profile=new HeistProfile(); }
            if(!profile.Valid) profile=new HeistProfile();
            profile.InitTouch();
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Screen.fullScreen=true;
            Screen.autorotateToPortrait=Screen.autorotateToPortraitUpsideDown=false;
            Screen.autorotateToLandscapeLeft=Screen.autorotateToLandscapeRight=true;
            Screen.orientation=ScreenOrientation.AutoRotation;
#endif
            cam=gameObject.AddComponent<Camera>();
            cam.transform.position=new Vector3(836,-470.5f,-2000);cam.orthographic=true;cam.orthographicSize=470.5f;
            cam.nearClipPlane=5;cam.farClipPlane=2900;cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.025f,.035f,.074f);cam.allowHDR=false;
            useGUILayout=false;
            QualitySettings.vSyncCount=0;QualitySettings.antiAliasing=2;
            art=new RunnerArt(cam,this); cover=Decode(Cover);
            Input.multiTouchEnabled=true;
            InitSounds(); Fit(); Show(Page.Home);
        }
        void Fit()
        {
            float w=Screen.width,h=Screen.height;
            if(w<1 || h<1)return;
            Rect s=Screen.safeArea;
#if UNITY_WEBGL && !UNITY_EDITOR
            s=Rect.MinMaxRect(w*EchoInset(0),h*EchoInset(3),w*(1-EchoInset(2)),h*(1-EchoInset(1)));
#endif
            if(s.width<1 || s.height<1)s=new Rect(0,0,w,h);
            float fit=Min(s.width/Width,s.height/Height);
            float origin=s.center.x-Width*fit*.5f, start=h-s.center.y-Height*fit*.5f;
            float dx=Max(0,(s.width/fit-Width)*.5f),dy=Max(0,(s.height/fit-Height)*.5f);
            if(scale==fit && dx==extraX && dy==extraY && origin==left && start==top && Approximately(view.width*scale,w) && Approximately(view.height*scale,h))return;
            left=origin;top=start;scale=fit;
            view=new Rect(-left/fit,-top/fit,w/fit,h/fit);
            extraX=dx;extraY=dy;
            // Only the interaction bounds are inset. The orthographic frustum spans every pixel.
            cam.rect=new Rect(0,0,1,1);
            cam.orthographicSize=view.height*.5f;cam.aspect=w/h;
            cam.transform.position=new Vector3(view.center.x,-view.center.y,-2000);
            art.Resize(view);
            stickId=jumpId=-1;stick=default;axis=rawStick=knobVector=Vector2.zero;pending=0;queued=default;
            EndLayoutEdit();
        }
        void Show(Page target)
        {
            if(target==Page.Home || target==Page.Levels)guestTape=null;
            page=target; changed=Time.unscaledTime; click=down=false;pending=0;stickId=jumpId=-1;
            EndLayoutEdit();axis=rawStick=knobVector=Vector2.zero;stick=default;queued=default;elapsed=0;
            Application.targetFrameRate=profile.Saver || page!=Page.Play ? 30:60;
            art.Quiet=profile.Saver || profile.Reduced; Look();
            dragId=-1;
            if(target==Page.Collection){item=profile.Equipped(tab);turn=spin=0;}
            if(target==Page.Levels){browsingPractice=false;focusVault=profile.Pursuit-1;}
            if(target==Page.Medals)badgePage=0;
        }
        void SavePrefs(){ PlayerPrefs.SetString(Preferences,JsonUtility.ToJson(profile)); PlayerPrefs.Save(); }
        void Store()
        {
            if(game==null || !Campaign || game.Won || game.Failed)return;
            lastSaveClock=game.Clock;
            PlayerPrefs.SetInt(Slot,game.Level);
            PlayerPrefs.SetString(TapeKey,eligible?HeistRules.Encode(tape,frames):"");
            PlayerPrefs.SetString(Run,JsonUtility.ToJson(game));PlayerPrefs.Save();saved=Time.unscaledTime;
        }
        void Forget(){PlayerPrefs.DeleteKey(TapeKey);PlayerPrefs.DeleteKey(Run);PlayerPrefs.DeleteKey(Slot);}
        void StartRun(int level,bool resume=false,bool timed=false,int relay=-1,bool training=false,bool watch=false)
        {
            guide=watch;
            practice=training || watch;
            newMission=false;
            if(watch){
                if(guides==null)guides=Resources.Load<TextAsset>("HeistRoutes").text.Trim().Split('\n');
                guideSize=HeistRules.Decode(guides[level-1],race);
                guideTick=0;
                if(guideSize==0)guide=false;
            }
            game=new RunnerGame(level,guide || timed || relay>=0?1:profile.Mode,timed){Weekly=relay>=0,Leg=relay};
            if(resume) {
                try {
                    JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Run),game);
                    if(level==2 && game.Panels?.Length==5)Array.Resize(ref game.Panels,game.Deck.Length);
                    if(game.Level!=level || game.Weekly || game.Won || game.Failed || game.Daily || game.checkpoint<0 || game.checkpoint>=game.Deck.Length ||
                      game.Written<0 || game.Read<0 || game.Read>game.ReplayEnd || game.ReplayEnd>game.Written ||
                      game.Ground< -1 || game.Climbing< -1 || game.Gems?.Length!=game.Map.Gems.Count ||
                      game.History?.Length!=216 || game.Bots?.Length!=game.Map.Bots.Count ||
                      game.Panels?.Length!=game.Deck.Length || game.Ground>=game.Deck.Length ||
                      game.Climbing>=game.Ladders.Length || game.Mode<0 || game.Mode>2)throw new ArgumentException();
                    game.RestoreDeck();
                } catch(ArgumentException) { game=new RunnerGame(level,profile.Mode); resume=false; }
            }
            if(practice)game.Lives=-1;
            game.Day=HeistProfile.Today;game.AutoJump=!guide && (practice || Campaign) && (profile.Assist || game.Mode==0); game.Emit=Feedback;
            frames=resume?HeistRules.Decode(PlayerPrefs.GetString(TapeKey,""),tape):0;
            eligible=(!resume || !game.Playing || frames>0) && (!game.AutoJump || game.Mode==0);
            raceFrame=0;art.Rival=null;art.Victory=0;
            raceSize=!guide && (practice || Campaign) && (guestTape!=null || profile.Race)?HeistRules.Decode(guestTape??PlayerPrefs.GetString(BestTape,""),race):0;
            guestTape=null;
            if(raceSize>0){
                art.Rival=new RunnerGame(level,game.Mode);
                while(raceFrame<frames && raceFrame<raceSize)HeistRules.Apply(art.Rival,race[raceFrame++]);
            }
            if(theme!=game.Map.Theme)
            {
                theme=game.Map.Theme; if(stage!=null)Destroy(stage);
                stage=Decode(theme==0?Skyline:theme==1?Transit:theme==2?Molten:theme==3?Arctic:Orbital);
            }
            art.SetLevel(stage,game);
            reward="";alert=toast=0;activity=0;
            lastDash=lastEcho=0;
            for(int k=0;k<3;k++)pressed[k]=-10;
            ResetReadouts();
            if(Campaign)Store();
            Show(Page.Play);
        }
        void Select(int n,bool resume=false)
        {
            requested=n;restoring=resume;
            if(!resume && HasSave) {Show(Page.Replace);return;}
            if(!profile.Trained) {back=page;Show(Page.Training);return;}
            StartRun(n,resume);
        }
        [Preserve] public void Suspend()
        {
            if(page==Page.Play) { Store(); Show(Page.Pause); }
        }
        void OnApplicationFocus(bool focus){if(!focus)Suspend();}
        void OnApplicationPause(bool pause){if(pause)Suspend();}
        void OnApplicationQuit(){ if(page==Page.Play)Store(); }
        void OnDestroy(){foreach(var diagram in diagrams)if(diagram)Destroy(diagram);if(glyphs!=null)foreach(var glyph in glyphs)if(glyph)Destroy(glyph);if(atlas)Destroy(atlas);if(glaze)Destroy(glaze);if(veil)Destroy(veil);if(star)Destroy(star);art?.Dispose();if(cover)Destroy(cover);if(stage)Destroy(stage);DisposeSounds();}
        void Finish()
        {
            if(practice){earned=0;faster=false;reward=guide?"GUIDE COMPLETE    /    TRY THIS ROUTE IN PRACTICE":"PRACTICE COMPLETE    /    NO RECORDS SAVED";Show(Page.Result);return;}
            if(Campaign)Forget();
            int old=profile.Credits, badges=profile.Medals, owned=profile.Owned;
            int best=profile.Times[game.Mode*10+game.Level-1];
            faster=game.Won && Campaign && (best==0 || RoundToInt(game.Clock*1000)<best);
            if(game.Won){
                if(eligible && frames>0){
                    var packed=HeistRules.Encode(tape,frames);
                    int raceBest=PlayerPrefs.GetInt(BestTape+".time",int.MaxValue);
                    if(Campaign && packed.Length<=18000 && game.Clock*1000<raceBest){
                        PlayerPrefs.SetString(BestTape,packed);PlayerPrefs.SetInt(BestTape+".time",RoundToInt(game.Clock*1000));
                    }
                    ReportRace(packed);
                }
                int before=profile.Contracts;
                profile.Record(game);
                newMission=before!=profile.Contracts;
            }
            earned=profile.Credits-old;
            reward=!game.Won?"":newMission?"CONTRACT COMPLETE    /    +50 CR INCLUDED":owned!=profile.Owned?"DAILY GEAR UNLOCKED":game.Weekly && game.Leg==2?"RELAY COMPLETE    /    "+profile.WeeklyPoints+" PTS":
                game.Daily && HeistRules.Meets(game,HeistRules.Challenge(game.Day))?"DAILY BONUS    +500 PTS":"";
            if(reward=="" && badges!=profile.Medals)
                for(int i=0;i<24;i++)if(((badges^profile.Medals)&(1<<i))!=0){reward="BADGE    /    "+HeistProfile.Badges[i].ToUpperInvariant();break;}
            SavePrefs();Show(Page.Result);
        }
        Vector2 Point(Vector2 p)=>new Vector2((p.x-left)/scale,(Screen.height-p.y-top)/scale);
        void Finger(int id,Vector2 p,bool start,bool end)
        {
            if(page==Page.Controls && EditTouch(id,p,start,end))return;
            if(end && id==dragId)dragId=-1;
            if(page==Page.Collection && !end){
                if(start && p.x>470 && p.x<1160 && p.y>225 && p.y<691){dragId=id;lastDrag=p.x;}
                if(id==dragId){spin+=(p.x-lastDrag)*.56f;lastDrag=p.x;return;}
            }
            if(end){ if(stickId==id){stickId=-1;axis=rawStick=Vector2.zero;stick=default;} if(jumpId==id)jumpId=-1;return; }
            if(start)
            {
                pressedAt=Time.unscaledTime;pressedPlace=p;
                if(page!=Page.Play || guide || p.y<108-extraY && p.x>1535+extraX){tap=p;click=true;return;}
                int hit=ControlHit(p,1);
                if(hit>0){
                    int index=hit-1;pressed[index]=Time.unscaledTime;pending|=1<<index;
                    if(index==0)jumpId=id;
                    return;
                }
                if(stickId!=-1 || Side(p.x)>744 || p.y<314)return;
                Vector2 offset=p-Pad;
                if(profile.Fixed && offset.magnitude>StickRadius+24)return;
                stickId=id;
                float d=offset.magnitude/StickRadius;
                // Preserve a direct tap on an arrow. Other floating starts always begin neutral.
                bool arrow=d>.70f && d<1.04f && Min(Abs(offset.x),Abs(offset.y))<StickRadius*.19f;
                baseAt=profile.Fixed || arrow?Pad:p;
            }
            if(id!=stickId)return;
            float reach=StickRadius*.74f*100/profile.Touch[2];
            Vector2 input=(p-baseAt)/reach;
            if(!profile.Fixed && input.sqrMagnitude>1.21f){
                input=input.normalized*1.1f;
                baseAt=p-input*reach;
            }
            rawStick=Vector2.ClampMagnitude(input,1);
            stick.Move(input.x,input.y,game.Climbing>=0);
            axis=new Vector2(stick.X,stick.Y);
        }
        void Update()
        {
            Fit();click=false;
            int touches=Input.touchCount;
            for(int i=0;i<touches;i++){
                var t=Input.GetTouch(i);
                Finger(t.fingerId,Point(t.position),t.phase==TouchPhase.Began,t.phase==TouchPhase.Ended || t.phase==TouchPhase.Canceled);
            }
            if(touches==0){
                if(layoutId>=0)EndLayoutEdit();
                if(stickId>=0)Finger(stickId,default,false,true);
                if(jumpId>=0)jumpId=-1;
            }
            if(touches==0 && (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0)))
                Finger(-2,Point(Input.mousePosition),Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0));
            Vector2 knobTarget=axis==Vector2.zero?Vector2.zero:rawStick;
            knobVector=profile.Reduced?knobTarget:Vector2.MoveTowards(knobVector,knobTarget,Time.unscaledDeltaTime*(knobTarget==Vector2.zero?13:30));
            if(Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape)){
                if(page==Page.Pause)Show(Page.Play);else if(page==Page.Play)Suspend();else if(page==Page.Settings || page==Page.Training)Show(back);
                else if(page==Page.Controls)Show(Page.Settings);else Show(Page.Home);
            }
            if(page==Page.Collection){
                if(!profile.Reduced && spin==0)turn+=Time.unscaledDeltaTime;
                art.Victory=tab==5?1:0;
                art.Preview(835,682,spin-31+Sin(turn)*28,3.03f,Time.unscaledDeltaTime,!profile.Reduced && tab!=5);
            }
            if(!Active)return;
            art.Victory=page==Page.Result && game.Won?Time.unscaledTime-changed:0;
            float dt=page==Page.Play?Min(Time.unscaledDeltaTime,.12f):0;
            if(page==Page.Play)
            {
                float x=axis.x,y=axis.y;
                if(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow))x=-1;
                if(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow))x=1;
                if(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow))y=-1;
                if(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow))y=1;
                if(Input.GetKeyDown(KeyCode.Space))pending|=1;
                if(Input.GetKeyDown(KeyCode.LeftShift)||Input.GetKeyDown(KeyCode.RightShift))pending|=2;
                if(Input.GetKeyDown(KeyCode.E))pending|=4;
                down=jumpId!=-1 || Input.GetKey(KeyCode.Space);
                elapsed+=dt*(guide?Speeds[pace]:1);alert-=dt;toast-=dt;
                if(game.Playing)activity+=dt;
                if(game.Respawn>0){queued=default;pending=0;}
                // Prioritize an intentional jump on a simultaneous two-finger press.
                if((pending&3)==3 && game.DashCooldown<=0)pending&=~2;
                while(elapsed>=RunnerGame.Step && !game.Won && !game.Failed){
                    elapsed-=RunnerGame.Step;
                    if(guide){
                        if(guideTick>=guideSize){
                            // A stale guide can only fall back to unranked play.
                            TakeOver();break;
                        }
                        int sample=race[guideTick++];
                        for(int i=0;i<3;i++)if((sample&(1<<(16+i)))!=0)pressed[i]=Time.unscaledTime;
                        HeistRules.Apply(game,sample);
                        continue;
                    }
                    int actions=queued.Consume(pending,game.DashCooldown,game.EchoCooldown);
                    // Jump wins over a simultaneous ladder swipe, including when leaving a rung.
                    float steer=x;
                    if(game.Climbing>=0 && (actions&1)!=0 && Abs(steer)<.17f && Abs(rawStick.x)>.32f)steer=rawStick.x;
                    int input=HeistRules.Pack(steer,(actions&1)!=0?0:y,actions,down);
                    HeistRules.Apply(game,input);
                    if(game.Playing){
                        if(frames<tape.Length)tape[frames++]=input;else eligible=false;
                        if(raceFrame<raceSize)HeistRules.Apply(art.Rival,race[raceFrame++]);
                        else art.Rival=null;
                    }
                    pending=0;
                }
                if(guide)pending=0;
                if(lastDash>0 && game.DashCooldown<=0)readyAt[1]=Time.unscaledTime;
                if(lastEcho>0 && game.EchoCooldown<=0)readyAt[2]=Time.unscaledTime;
                lastDash=game.DashCooldown;lastEcho=game.EchoCooldown;
                if(game.Won || game.Failed)Finish();
                else if(game.Playing && Campaign && game.Clock!=lastSaveClock && Time.unscaledTime-saved>6 &&
                    (game.Ground>=0 && Abs(game.Vx)<1 || Time.unscaledTime-saved>12))Store();
            }
            art.Render(game,page==Page.Result && game.Won?Time.unscaledDeltaTime:dt);
        }
        void TakeOver()
        {
            guide=false;practice=true;game.Lives=-1;
            pending=0;elapsed=0;queued=default;axis=default;
            game.AutoJump=profile.Assist;
            ResetReadouts();caption="YOUR TURN    /    UNLIMITED LIVES";toast=2;
        }
    }
}
