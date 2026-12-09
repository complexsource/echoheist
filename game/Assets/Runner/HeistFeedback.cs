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
            sounds=new AudioClip[9];
            var rng=new System.Random(627);
            int[] lengths={113,120,214,305,155,225,410,72,298};
            float[] cutoff={.9f,.28f,.58f,.47f,.18f,.068f,.72f,.11f,.64f};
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
            bool buzz=profile.Buzz && (effect==RunnerGame.Effect.Hurt || effect==RunnerGame.Effect.Win);
#if UNITY_WEBGL && !UNITY_EDITOR
            EchoFeedback((int)effect,profile.Audio?1:0,buzz?1:0);
#else
            if(profile.Audio)speaker.PlayOneShot(sounds[(int)effect]);
            if(buzz && Application.isMobilePlatform)Handheld.Vibrate();
#endif
            if(effect==RunnerGame.Effect.Hurt) {alert=.42f;caption="HIT   /   2s SHIELD";toast=1.65f;}
            if(effect==RunnerGame.Effect.Strike){caption="PATROL STUNNED";toast=.85f;}
            if(effect==RunnerGame.Effect.Open){caption=game.Open?"EXIT OPEN":"SWITCH ACTIVE";toast=1.25f;}
        }
    }
}
