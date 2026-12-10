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
        AudioClip[] sounds;
        AudioSource speaker;
        void InitSounds()
        {
            gameObject.AddComponent<AudioListener>();
            speaker=gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;
            sounds=new AudioClip[18];
            var rng=new System.Random(627);
            int[] lengths={113,120,214,305,155,225,410,72,298,54,69,380,252,147,83,175,320,245};
            float[] cutoff={.9f,.28f,.58f,.47f,.18f,.068f,.72f,.11f,.64f,.24f,.53f,.42f,.84f,.34f,.14f,.087f,.26f,.61f};
            for(int j=0;j<sounds.Length;j++)
            {
                float[] pcm=new float[24000*lengths[j]/1000];
                float lp=0,low=0;
                for(int i=0;i<pcm.Length;i++){
                    float a=(float)i/pcm.Length;
                    lp+=((float)rng.NextDouble()*2-1-lp)*cutoff[j]*(1-.75f*a);
                    low+=(lp-low)*cutoff[j]*.3f;
                    pcm[i]=(lp-low)*Mathf.Min(1,i*.02f)*(1-a)*(1-a)*.7f;
                }
                var s=AudioClip.Create(((RunnerGame.Effect)j).ToString(),pcm.Length,1,24000,false);
                s.SetData(pcm,0);sounds[j]=s;
            }
        }
        void DisposeSounds(){if(sounds!=null)foreach(var clip in sounds)Destroy(clip);}
#endif
        void Feedback(RunnerGame.Effect effect,float x,float y)
        {
            art.Burst(effect,x,y);
            bool buzz=!guide && profile.Buzz && (effect==RunnerGame.Effect.Hurt || effect==RunnerGame.Effect.Win);
#if UNITY_WEBGL && !UNITY_EDITOR
            bool light=!guide && profile.Buzz && (effect==RunnerGame.Effect.Dash || effect==RunnerGame.Effect.Echo || effect==RunnerGame.Effect.Sync);
            if(!guide || pace<2)EchoFeedback((int)effect,profile.Audio?1:0,buzz || light?1:0);
#else
            if(profile.Audio && (!guide || pace<2))speaker.PlayOneShot(sounds[(int)effect],effect==RunnerGame.Effect.Step || effect==RunnerGame.Effect.Rung?.22f:.83f);
            if(buzz && Application.isMobilePlatform)Handheld.Vibrate();
#endif
            if(effect==RunnerGame.Effect.Hurt) {alert=.42f;caption=Causes[game.DeathCause]+"    /    2s SHIELD";toast=1.65f;}
            if(effect==RunnerGame.Effect.Strike){caption="PATROL STUNNED";toast=.85f;}
            if(effect==RunnerGame.Effect.Sync){caption=game.Map.NeedsLink?"PADS LINKED    +300":"BRIDGE ACTIVE    +300";toast=1.5f;}
            if(effect==RunnerGame.Effect.Cache){caption="HIDDEN CACHE    +500";toast=1.3f;}
            if(effect==RunnerGame.Effect.Alarm){caption=game.Phase==2?"WARDEN    /    FINAL PURSUIT":"WARDEN    /    SPEED INCREASED";toast=1.4f;}
            if(effect==RunnerGame.Effect.Scan){caption=game.ScanResult>0?"SCANNER JAMMED    +350":"SCANNED    /    STEALTH LOST";toast=1.5f;}
            if(effect==RunnerGame.Effect.Open){caption=game.Open?"EXIT OPEN":"SWITCH ACTIVE";toast=1.25f;}
        }
    }
}
