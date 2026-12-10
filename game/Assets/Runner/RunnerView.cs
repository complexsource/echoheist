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
        enum Page { Home, Levels, Play, Pause, Result, Settings, Training, Records, Medals, Daily, Replace, Collection, Contracts, Controls }
        Page page, back;
        const string Preferences="echo.profile.1", Run="echo.run.1", Slot="echo.level.1";
        const float Width=1672, Height=941;
        float scale, left, top, changed, elapsed, saved, alert, toast, activity;
        string caption="", reward="";
        int pending, requested, stickId=-1, jumpId=-1, aim;
        Vector2 tap, baseAt, axis;
        bool click, down, restoring;
        bool Active => page==Page.Play || page==Page.Pause || page==Page.Result;
        bool HasSave => PlayerPrefs.HasKey(Run);
        float Size => profile.Large?1.14f:1;
        readonly float[] pressed=new float[3];
        readonly int[] tape=new int[HeistRules.TapeLimit], race=new int[HeistRules.TapeLimit];
        const string TapeKey="echo.tape.2";
        int frames, raceSize, raceFrame, tab, item, badgePage, focusVault, earned;
        bool eligible, faster;
        string guestTape;
        float turn;
        static readonly string[] Causes={"RESET","LOST IN THE PIT","CAUGHT BY PATROL","ELECTRIC ARC","CAUGHT IN PRESS","LASER GRID","TIME UP"};
        string BestTape=>"echo.fast.2."+game.Mode+"."+game.Level;
        bool Campaign=>!game.Daily && !game.Weekly;
        void Look(){
            art.Suit=profile.Suit;art.Armor=profile.Gear[1];art.Visor=profile.Gear[2];
            art.Trail=profile.Gear[3];art.Projection=profile.Gear[4];art.Emote=profile.Gear[5];
        }
        float Side(float x)=>profile.Mirror?Width-x:x;
        Vector2 ActionAt(int i)=>new Vector2(Side(HeistRules.ButtonX(i,profile.Large)-profile.Reach*44),HeistRules.ButtonY(i,profile.Large)-profile.Reach*36);
        float Radius(int i)=>HeistRules.ButtonRadius(i,profile.Large);
        Vector2 Pad => new Vector2(Side(134+profile.Reach*42),808-profile.Reach*36);
        Texture2D Decode(TextAsset image)
        {
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            if(!tex.LoadImage(image.bytes,true))throw new InvalidOperationException("Invalid backdrop");
            return tex;
        }
#if UNITY_WEBGL && !UNITY_EDITOR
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
            cam=gameObject.AddComponent<Camera>();
            cam.transform.position=new Vector3(836,-470.5f,-2000);cam.orthographic=true;cam.orthographicSize=470.5f;
            cam.nearClipPlane=5;cam.farClipPlane=2900;cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.025f,.035f,.074f);cam.allowHDR=false;
            QualitySettings.vSyncCount=0;QualitySettings.antiAliasing=2;
            art=new RunnerArt(cam,this); cover=Decode(Cover);
            Input.multiTouchEnabled=true;
            InitSounds(); Fit(); Show(Page.Home);
        }
        void Fit()
        {
            Rect s=Screen.safeArea;
            scale=Min(s.width/Width,s.height/Height);
            if(scale<=0)scale=1;
            left=s.center.x-Width*scale/2;top=Screen.height-s.center.y-Height*scale/2;
            var rect=new Rect(left,s.center.y-Height*scale/2,Width*scale,Height*scale);
            if(cam.pixelRect!=rect)cam.pixelRect=rect;
        }
        void Show(Page target)
        {
            if(target==Page.Home || target==Page.Levels)guestTape=null;
            page=target; changed=Time.unscaledTime; click=down=false;pending=0;stickId=jumpId=-1;
            axis=Vector2.zero;elapsed=0;
            Application.targetFrameRate=profile.Saver || page!=Page.Play ? 30:60;
            art.Quiet=profile.Saver || profile.Reduced; Look();
            if(target==Page.Collection){item=profile.Equipped(tab);turn=0;}
            if(target==Page.Levels)focusVault=profile.Next-1;
            if(target==Page.Medals)badgePage=0;
        }
        void SavePrefs(){ PlayerPrefs.SetString(Preferences,JsonUtility.ToJson(profile)); PlayerPrefs.Save(); }
        void Store()
        {
            if(game==null || !Campaign || game.Won || game.Failed)return;
            PlayerPrefs.SetInt(Slot,game.Level);
            PlayerPrefs.SetString(TapeKey,eligible?HeistRules.Encode(tape,frames):"");
            PlayerPrefs.SetString(Run,JsonUtility.ToJson(game));PlayerPrefs.Save();saved=Time.unscaledTime;
        }
        void Forget(){PlayerPrefs.DeleteKey(TapeKey);PlayerPrefs.DeleteKey(Run);PlayerPrefs.DeleteKey(Slot);}
        void StartRun(int level,bool resume=false,bool timed=false,int relay=-1)
        {
            game=new RunnerGame(level,timed || relay>=0?1:profile.Mode,timed){Weekly=relay>=0,Leg=relay};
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
            game.Day=HeistProfile.Today;game.AutoJump=Campaign && (profile.Assist || game.Mode==0); game.Emit=Feedback;
            frames=resume?HeistRules.Decode(PlayerPrefs.GetString(TapeKey,""),tape):0;
            eligible=(!resume || !game.Playing || frames>0) && (!game.AutoJump || game.Mode==0);
            raceFrame=0;art.Rival=null;art.Victory=0;
            raceSize=Campaign && (guestTape!=null || profile.Race)?HeistRules.Decode(guestTape??PlayerPrefs.GetString(BestTape,""),race):0;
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
        void OnDestroy(){if(glyphs!=null)foreach(var glyph in glyphs)if(glyph)Destroy(glyph);if(star)Destroy(star);art?.Dispose();if(cover)Destroy(cover);if(stage)Destroy(stage);DisposeSounds();}
        void Finish()
        {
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
                profile.Record(game);
            }
            earned=profile.Credits-old;
            reward=owned!=profile.Owned?"DAILY GEAR UNLOCKED":game.Weekly && game.Leg==2?"RELAY COMPLETE    /    "+profile.WeeklyPoints+" PTS":
                game.Daily && HeistRules.Meets(game,HeistRules.Challenge(game.Day))?"DAILY BONUS    +500 PTS":"";
            if(reward=="" && badges!=profile.Medals)
                for(int i=0;i<24;i++)if(((badges^profile.Medals)&(1<<i))!=0){reward="BADGE    /    "+HeistProfile.Badges[i].ToUpperInvariant();break;}
            SavePrefs();Show(Page.Result);
        }
        Vector2 Point(Vector2 p)=>new Vector2((p.x-left)/scale,(Screen.height-p.y-top)/scale);
        void Finger(int id,Vector2 p,bool start,bool end)
        {
            if(end){ if(stickId==id){stickId=-1;axis=Vector2.zero;} if(jumpId==id)jumpId=-1;return; }
            if(start)
            {
                if(page!=Page.Play || p.y<108 && p.x>1535){tap=p;click=true;return;}
                if(p.x<0 || p.x>Width || p.y<0 || p.y>Height)return;
                if(Side(p.x)<740 && p.y>345 && stickId<0){stickId=id;baseAt=profile.Fixed?Pad:p;}
                else for(int i=0;i<3;i++)
                    if((p-ActionAt(i)).magnitude<HeistRules.Target(i,profile.Large)){pressed[i]=Time.unscaledTime;pending|=1<<i;if(i==0)jumpId=id;break;}
            }
            if(id!=stickId)return;
            var d=(p-baseAt)/((102-profile.Sensitivity*16)*Size);
            if(!profile.Fixed && d.magnitude>1.45f)baseAt=p-d.normalized*(130*Size);
            axis=Vector2.ClampMagnitude(d,1);
            if(Abs(axis.x)<.16f)axis.x=0;
            if(Abs(axis.y)<.25f)axis.y=0;
            if(Abs(axis.y)>Abs(axis.x)*1.45f)axis.x=0;
            if(Abs(axis.x)>Abs(axis.y)*1.3f)axis.y=0;
        }
        void Update()
        {
            Fit();click=false;
            int touches=Input.touchCount;
            for(int i=0;i<touches;i++){
                var t=Input.GetTouch(i);
                Finger(t.fingerId,Point(t.position),t.phase==TouchPhase.Began,t.phase==TouchPhase.Ended || t.phase==TouchPhase.Canceled);
            }
            if(touches==0 && (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0)))
                Finger(-2,Point(Input.mousePosition),Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0));
            if(Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape)){
                if(page==Page.Pause)Show(Page.Play);else if(page==Page.Play)Suspend();else if(page==Page.Settings || page==Page.Training)Show(back);
                else if(page==Page.Controls)Show(Page.Settings);else Show(Page.Home);
            }
            if(page==Page.Collection){
                if(!profile.Reduced)turn+=Time.unscaledDeltaTime;
                art.Victory=tab==5?1:0;
                art.Preview(835,682,-31+Sin(turn)*28,3.03f,Time.unscaledDeltaTime,!profile.Reduced && tab!=5);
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
                elapsed+=dt;alert-=dt;toast-=dt;
                if(game.Playing)activity+=dt;
                while(elapsed>=RunnerGame.Step){
                    elapsed-=RunnerGame.Step;
                    int input=HeistRules.Pack(x,y,pending,down);
                    HeistRules.Apply(game,input);
                    if(game.Playing){
                        if(frames<tape.Length)tape[frames++]=input;else eligible=false;
                        if(raceFrame<raceSize)HeistRules.Apply(art.Rival,race[raceFrame++]);
                        else art.Rival=null;
                    }
                    pending=0;
                }
                if(game.Won || game.Failed)Finish();
                else if(game.Playing && Campaign && Time.unscaledTime-saved>6)Store();
            }
            art.Render(game,page==Page.Result && game.Won?Time.unscaledDeltaTime:dt);
        }
    }
}
