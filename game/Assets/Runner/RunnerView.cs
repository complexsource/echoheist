using System.Runtime.InteropServices;
using UnityEngine;

namespace ShadowRunner
{
    public sealed class RunnerView : MonoBehaviour
    {
        public TextAsset Skyline, Molten;
        readonly Texture2D[] sets=new Texture2D[2];
        public Shader Alloy, Backdrop, Halo;
        RunnerArt art;
        RunnerGame game;
        bool paused;
        float accumulator;
        int pending;
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int RunnerRead();
        [DllImport("__Internal")] static extern void RunnerHud(int level,int score,int count,int state,float dash,float echo,int hits,float elapsed,int chain,int stars);
        [DllImport("__Internal")] static extern void RunnerFx(int effect);
#endif
        void Awake()
        {
            Application.targetFrameRate=60;
            var cam=gameObject.AddComponent<Camera>();
            cam.transform.position=new Vector3(836,-470.5f,-2000);
            cam.orthographic=true;
            cam.orthographicSize=470.5f;
            cam.nearClipPlane=5; cam.farClipPlane=2900;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.025f,.035f,.074f);
            cam.allowHDR=false;
            QualitySettings.antiAliasing=2;
            art=new RunnerArt(cam,this);
            Load(1);
        }
        void Load(int level)
        {
            paused=false; accumulator=0; pending=0;
            game=new RunnerGame(level); game.Emit=OnEffect;
            if(sets[level-1]==null)
            {
                var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
                tex.wrapMode=TextureWrapMode.Clamp;
                tex.filterMode=FilterMode.Bilinear;
                if(!tex.LoadImage((level==1?Skyline:Molten).bytes,true))
                    throw new System.InvalidOperationException("Cannot decode the stage artwork.");
                sets[level-1]=tex;
            }
            art.SetLevel(sets[level-1],level);
        }
        void OnEffect(RunnerGame.Effect effect,float x,float y)
        {
            art.Burst(effect,x,y);
#if UNITY_WEBGL && !UNITY_EDITOR
            RunnerFx((int)effect);
#endif
            if(effect==RunnerGame.Effect.Win)
                Debug.Log($"Shadow Runner {game.Level} clear: {game.Count} crystals, {game.Score} points, {game.Hits} hits.");
        }
        void OnDestroy()
        {
            art?.Dispose();
            foreach(var tex in sets) if(tex!=null) Destroy(tex);
        }
        void OnApplicationFocus(bool focus) { if(!focus && game!=null && game.Playing && !game.Won) paused=true; }
        void Update()
        {
            float dx=0,dy=0;
            int input=0;
#if UNITY_WEBGL && !UNITY_EDITOR
            int raw=RunnerRead();
            dx=((raw&255)-127)/127f;
            dy=(((raw>>8)&255)-127)/127f;
            input=raw>>16;
#else
            if(Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) dx=-1;
            if(Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) dx=1;
            if(Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) dy=1;
            if(Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) dy=-1;
            if(Input.GetKeyDown(KeyCode.Space)) input|=1;
            if(Input.GetKeyDown(KeyCode.LeftShift)) input|=2;
            if(Input.GetKeyDown(KeyCode.E)) input|=4;
            if(Input.GetKeyDown(KeyCode.Escape)) input|=8;
            if(Input.GetKeyDown(KeyCode.R)) input|=16;
            if(Input.GetKeyDown(KeyCode.Alpha1)) input|=32;
            if(Input.GetKeyDown(KeyCode.Alpha2)) input|=64;
#endif
            if((input&96)!=0) Load((input&32)!=0?1:2);
            else if((input&16)!=0) Load(game.Level);
            else if((input&128)!=0 && !game.Won && game.Playing) paused=true;
            else if((input&8)!=0 && !game.Won) paused=!paused;
            float dt=paused?0:Mathf.Min(Time.unscaledDeltaTime,.12f);
            if(!paused && !game.Won)
            {
                pending|=input&7;
                accumulator+=dt;
                while(accumulator>=RunnerGame.Step)
                {
                    accumulator-=RunnerGame.Step;
                    game.Tick(dx,dy,(pending&1)!=0,(pending&2)!=0,(pending&4)!=0);
                    pending=0;
                }
            }
            else pending=0;
            art.Render(game,dt);
#if UNITY_WEBGL && !UNITY_EDITOR
            RunnerHud(game.Level,game.Score,game.Count,game.Won?3:paused?2:game.Playing?1:0,
                game.DashCooldown/RunnerGame.DashWait,game.EchoCooldown/RunnerGame.EchoWait,
                game.Hits,game.Clock,game.Chain,game.Stars);
#endif
        }
#if !UNITY_WEBGL || UNITY_EDITOR
        void OnGUI()
        {
            GUI.Label(new Rect(15,12,640,40),$"{(game.Level==1?"SKYLINE RELAY":"MOLTEN VAULT")}    {game.Count}/{game.Gems.Length}  |  {game.Score} pts    Arrows / Space jump / Shift dash / E echo / R retry / 1 or 2");
            if(paused || game.Won) GUI.Box(new Rect(Screen.width/2-125,80,250,46),paused?"Paused • Esc to resume":"Complete • 1 / 2 to play again");
        }
#endif
    }
}
