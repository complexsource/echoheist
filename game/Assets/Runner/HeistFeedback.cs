using System.Runtime.InteropServices;
using UnityEngine;

namespace ShadowRunner
{
    public sealed partial class RunnerView
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void EchoFeedback(int effect,int sound,int vibrate);
        void InitSounds(){}
        void DisposeSounds(){}
#else
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void EchoImpact(int intensity);
#endif
        AudioClip[] sounds;
        AudioSource speaker;
        void InitSounds()
        {
            gameObject.AddComponent<AudioListener>();
            speaker=gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;
            sounds=new AudioClip[19];
            var rng=new System.Random(627);
            int[] lengths={113,120,214,305,155,225,410,72,298,54,69,380,252,147,83,175,320,245,48};
            float[] cutoff={.9f,.28f,.58f,.47f,.18f,.068f,.72f,.11f,.64f,.24f,.53f,.42f,.84f,.34f,.14f,.087f,.26f,.61f,.49f};
            for(int j=0;j<sounds.Length;j++)
            {
                float[] pcm=new float[24000*lengths[j]/1000];
                float lp=0,low=0;
                for(int i=0;i<pcm.Length;i++){
                    float a=(float)i/pcm.Length;
                    lp+=((float)rng.NextDouble()*2-1-lp)*cutoff[j]*(1-.75f*a);
                    low+=(lp-low)*cutoff[j]*.3f;
                    float envelope=(1-a)*(1-a);
                    if(j==2 || j==3)envelope=Mathf.Sin(a*Mathf.PI)*(1-a);
                    if(j==7 || j==9)envelope*=.5f+.5f*Mathf.Exp(-a*10);
                    pcm[i]=(lp-low)*Mathf.Min(1,i*.04f)*envelope*.69f;
                }
                var s=AudioClip.Create(((RunnerGame.Effect)j).ToString(),pcm.Length,1,24000,false);
                s.SetData(pcm,0);sounds[j]=s;
            }
        }
        void DisposeSounds(){if(sounds!=null)foreach(var clip in sounds)Destroy(clip);}
#endif
        float lastTap=-1;
        void UiTick(){
            if(!profile.Audio || Time.unscaledTime-lastTap<.055f)return;
            lastTap=Time.unscaledTime;
#if UNITY_WEBGL && !UNITY_EDITOR
            EchoFeedback(18,1,0);
#else
            speaker.PlayOneShot(sounds[18],.32f);
#endif
        }
        void Feedback(RunnerGame.Effect effect,float x,float y)
        {
            art.Burst(effect,x,y);
            if(effect==RunnerGame.Effect.Pickup)Award(Bonus[game.Chain-1],x,y,Gold);
            if(effect==RunnerGame.Effect.Cache)Award("+500",x,y,Mint);
            if(effect==RunnerGame.Effect.Sync)Award(game.Ascending?"+200":"+300",x,y,Lilac);
            if(effect==RunnerGame.Effect.Open && !game.Open)Award("+150",x,y,Gold);
            int sound=(int)effect>=18?effect==RunnerGame.Effect.Bounty?12:effect==RunnerGame.Effect.Secure?7:11:(int)effect;
            bool buzz=!guide && profile.Buzz && (effect==RunnerGame.Effect.Hurt || effect==RunnerGame.Effect.Win);
            bool light=!guide && profile.Buzz && (effect==RunnerGame.Effect.Dash || effect==RunnerGame.Effect.Echo || effect==RunnerGame.Effect.Sync);
#if UNITY_WEBGL && !UNITY_EDITOR
            if(!guide || pace<2)EchoFeedback(sound,profile.Audio?1:0,buzz || light?1:0);
#else
            if(profile.Audio && (!guide || pace<2))speaker.PlayOneShot(sounds[sound],effect==RunnerGame.Effect.Step || effect==RunnerGame.Effect.Rung?.22f:.83f);
#if UNITY_IOS && !UNITY_EDITOR
            if(buzz || light)EchoImpact(buzz?2:effect==RunnerGame.Effect.Sync?1:0);
#elif UNITY_ANDROID && !UNITY_EDITOR
            if(buzz || light){
                int kind=buzz?0:3;
                using(var java=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using(var owner=java.GetStatic<AndroidJavaObject>("currentActivity"))
                    owner.Call("runOnUiThread",new AndroidJavaRunnable(()=>{
                        using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                        using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
                        using(var window=activity.Call<AndroidJavaObject>("getWindow"))
                        using(var view=window.Call<AndroidJavaObject>("getDecorView"))
                            view.Call<bool>("performHapticFeedback",kind);
                    }));
            }
#endif
#endif
            if(effect==RunnerGame.Effect.Ascent){caption="GATE ONLINE    /    CLIMB UP";toast=2f;}
            if(effect==RunnerGame.Effect.Secure){caption="CHECKPOINT SAVED";toast=1.05f;}
            if(effect==RunnerGame.Effect.Bounty){caption="ROOFTOP STASH    +750";toast=1.4f;}
            if(effect==RunnerGame.Effect.Express){caption="ECHO LADDER ONLINE    +250";toast=1.45f;}
            if(effect==RunnerGame.Effect.Hurt) {alert=.42f;caption=Causes[game.DeathCause]+"    /    2s SHIELD";toast=1.65f;}
            if(effect==RunnerGame.Effect.Strike){caption="PATROL STUNNED";toast=.85f;}
            if(effect==RunnerGame.Effect.Sync){caption=game.Ascending?"RELAY ONLINE    +200":game.Map.NeedsLink?"PADS LINKED    +300":"BRIDGE ACTIVE    +300";toast=1.5f;}
            if(effect==RunnerGame.Effect.Cache){caption="HIDDEN CACHE    +500";toast=1.3f;}
            if(effect==RunnerGame.Effect.Alarm){caption=game.Phase==2?"WARDEN    /    FINAL PURSUIT":"WARDEN    /    SPEED INCREASED";toast=1.4f;}
            if(effect==RunnerGame.Effect.Scan){caption=game.ScanResult>0?"SCANNER JAMMED    +350":"SCANNED    /    STEALTH LOST";toast=1.5f;}
            if(effect==RunnerGame.Effect.Open){caption=game.Open?"ASCENT GATE READY":"SWITCH ACTIVE";toast=1.25f;}
        }
    }
}
