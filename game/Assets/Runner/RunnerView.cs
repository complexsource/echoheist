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
        enum Page { Home, Levels, Play, Pause, Result, Settings, Training, Records, Medals, Daily, Replace }
        Page page, back;
        const string Preferences="echo.profile.1", Run="echo.run.1", Slot="echo.level.1";
        const float Width=1672, Height=941;
        float scale, left, top, changed, elapsed, saved, alert, toast, activity;
        string caption="", reward="";
        int pending, requested, stickId=-1, jumpId=-1, daily, aim;
        Vector2 tap, baseAt, axis;
        bool click, down, restoring;
        bool Active => page==Page.Play || page==Page.Pause || page==Page.Result;
        bool HasSave => PlayerPrefs.HasKey(Run);
        float Size => profile.Large?1.18f:1;
        float Side(float x)=>profile.Mirror?Width-x:x;
        Vector2 ActionAt(int i)=>new Vector2(Side(i==0?1542:i==1?1342:1490),i==0?808:i==1?837:609);
        float Radius(int i)=>(i==0?96:76)*Size;
        Vector2 Pad => new Vector2(Side(151),793);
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
            if(page==Page.Play || Time.unscaledTime-changed<.5f)
                EchoReport((int)page,game?.Level??0,game?.Score??0,game?.Count??0,(int)(game?.X??0),(int)(game?.Y??0),
                  game==null?0:(game.Echo>0?1:0)|(game.DashCooldown>0?2:0)|(game.Climbing>=0?4:0)|(game.Ground<0?8:0),game?.Lives??0);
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
            page=target; changed=Time.unscaledTime; click=down=false;pending=0;stickId=jumpId=-1;
            axis=Vector2.zero;elapsed=0;
            Application.targetFrameRate=profile.Saver || page!=Page.Play ? 30:60;
            art.Quiet=profile.Saver || profile.Reduced; art.Suit=profile.Suit;
        }
        void SavePrefs(){ PlayerPrefs.SetString(Preferences,JsonUtility.ToJson(profile)); PlayerPrefs.Save(); }
        void Store()
        {
            if(game==null || game.Daily || game.Won || game.Failed)return;
            PlayerPrefs.SetInt(Slot,game.Level);
            PlayerPrefs.SetString(Run,JsonUtility.ToJson(game));PlayerPrefs.Save();saved=Time.unscaledTime;
        }
        void Forget(){PlayerPrefs.DeleteKey(Run);PlayerPrefs.DeleteKey(Slot);}
        void StartRun(int level,bool resume=false,bool timed=false)
        {
            game=new RunnerGame(level,timed?1:profile.Mode,timed);
            if(resume) {
                try {
                    JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Run),game);
                    if(game.Won || game.Failed || game.Daily || game.checkpoint<0 || game.checkpoint>=game.Deck.Length ||
                      game.Written<0 || game.Read<0 || game.Read>game.ReplayEnd || game.ReplayEnd>game.Written ||
                      game.Ground< -1 || game.Climbing< -1 || game.Gems?.Length!=game.Map.Gems.Count ||
                      game.History?.Length!=216 || game.Bots?.Length!=game.Map.Bots.Count ||
                      game.Panels?.Length!=game.Deck.Length || game.Ground>=game.Deck.Length ||
                      game.Climbing>=game.Ladders.Length || game.Mode<0 || game.Mode>2)throw new ArgumentException();
                    game.RestoreDeck();
                } catch(ArgumentException) { game=new RunnerGame(level,profile.Mode); resume=false; }
            }
            game.Day=HeistProfile.Today;game.AutoJump=!timed && (profile.Assist || game.Mode==0); game.Emit=Feedback;
            if(theme!=game.Map.Theme)
            {
                theme=game.Map.Theme; if(stage!=null)Destroy(stage);
                stage=Decode(theme==0?Skyline:theme==1?Transit:theme==2?Molten:theme==3?Arctic:Orbital);
            }
            art.SetLevel(stage,game);
            reward="";alert=toast=0;activity=0;
            if(!timed)Store();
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
        void OnDestroy(){if(star)Destroy(star);art?.Dispose();if(cover)Destroy(cover);if(stage)Destroy(stage);DisposeSounds();}
        void Finish()
        {
            if(!game.Daily)Forget();
            int old=profile.Suits, badges=profile.Medals;
            if(game.Won)profile.Record(game);
            if(profile.Suits>old)reward="NEW SUIT COLOR   /   SELECT IT IN SETTINGS";
            else if(badges!=profile.Medals)
                for(int i=0;i<8;i++)if(((badges^profile.Medals)&(1<<i))!=0){reward="BADGE   /   "+HeistProfile.Badges[i].ToUpperInvariant();break;}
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
                    if((p-ActionAt(i)).magnitude<Radius(i)+15){pending|=1<<i;if(i==0)jumpId=id;break;}
            }
            if(id!=stickId)return;
            var d=(p-baseAt)/(95*Size);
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
                else Show(Page.Home);
            }
            if(!Active)return;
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
                    game.Tick(x,y,(pending&1)!=0,(pending&2)!=0,(pending&4)!=0,down);
                    pending=0;
                }
                if(game.Won || game.Failed)Finish();
                else if(game.Playing && !game.Daily && Time.unscaledTime-saved>6)Store();
            }
            art.Render(game,dt);
        }
    }
}
