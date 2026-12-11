using System.Runtime.InteropServices;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ShadowRunner
{
    public sealed partial class RunnerView
    {
        const int Tap=22,Slide=23,RunFoot=24,PatrolFoot=25,TrailAir=26,Electric=27,Over=28,Prize=29,Drop=30,Crusher=31;
        const int SelectPulse=1,PushOff=2,Contact=3,BurstPulse=4,CopyPulse=5,Collect=6,Impact=7,Damage=8,Success=9,RewardPulse=10;
        const string MixKey="echo.mix.1.";
        readonly int[] levels={3,2,2};
        static readonly string[] MixLabels={"Effects","Environment","Haptic strength"};
        static readonly string[] MixSteps={"OFF","LOW","MEDIUM","HIGH"};
        static readonly float[] MixGain={0,.32f,.62f,1};
        bool lostFocus,appPaused,hasMotor,feedbackReady;
        float nextPulse,lastTap=-1,lastFoot=-1;
        bool AwakeAudio=>!lostFocus && !appPaused;
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int EchoBank(byte[] bytes,int size);
        [DllImport("__Internal")] static extern void EchoMix(int enabled,int bed,float gain);
        [DllImport("__Internal")] static extern void EchoFeedback(int effect,float gain,float rate,float pan,int pulse,int strength,float delay);
#else
        AudioClip[] sounds;
        readonly AudioSource[] channels=new AudioSource[10];
        AudioSource bed;
        int nextChannel;
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void EchoImpact(int kind,int strength);
#elif UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaClass hapticDevice;
        AndroidJavaObject hostActivity;
#endif
        AudioSource Voice(){
            var voice=gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;voice.spatialBlend=0;voice.dopplerLevel=0;
            return voice;
        }
        void Pulse(int kind){
#if UNITY_IOS && !UNITY_EDITOR
            EchoImpact(kind,levels[2]);
#elif UNITY_ANDROID && !UNITY_EDITOR
            if(hapticDevice!=null && hostActivity!=null)hapticDevice.CallStatic("feedback",hostActivity,kind,levels[2]);
#endif
        }
#endif
        void InitSounds(){
            for(int i=0;i<3;i++)levels[i]=Clamp(PlayerPrefs.GetInt(MixKey+i,levels[i]),0,3);
            var asset=Resources.Load<TextAsset>("HeistSounds");
            if(!asset)return;
            var bytes=asset.bytes;
            Resources.UnloadAsset(asset);
#if UNITY_WEBGL && !UNITY_EDITOR
            hasMotor=EchoBank(bytes,bytes.Length)!=0;
#else
            gameObject.AddComponent<AudioListener>();
            for(int i=0;i<channels.Length;i++)channels[i]=Voice();
            bed=Voice();bed.loop=true;
            using(var reader=new System.IO.BinaryReader(new System.IO.MemoryStream(bytes))){
                int hz=reader.ReadInt32(),count=reader.ReadInt32();
                sounds=new AudioClip[count];
                for(int i=0;i<count;i++){
                    int length=reader.ReadInt32();
                    var pcm=new float[length];
                    for(int j=0;j<length;j++)pcm[j]=reader.ReadInt16()/32768f;
                    sounds[i]=AudioClip.Create("Foley "+i,length,1,hz,false);
                    sounds[i].SetData(pcm,0);
                }
            }
            hasMotor=SystemInfo.supportsVibration;
#if UNITY_ANDROID && !UNITY_EDITOR
            using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                hostActivity=unity.GetStatic<AndroidJavaObject>("currentActivity");
            hapticDevice=new AndroidJavaClass("com.complexsource.echoheist.CrewDevice");
#endif
#endif
            feedbackReady=true;
        }
        void DisposeSounds(){
            feedbackReady=false;
#if !UNITY_WEBGL || UNITY_EDITOR
            if(sounds!=null)foreach(var clip in sounds)Destroy(clip);
#if UNITY_ANDROID && !UNITY_EDITOR
            hapticDevice?.Dispose();hostActivity?.Dispose();
#endif
#endif
        }
        void RefreshMix(){
            if(!feedbackReady)return;
            bool enabled=AwakeAudio && profile.Audio;
            int air=theme==1 || theme==2?33:32;
            float volume=enabled && (page==Page.Play || page==Page.Sound)?.14f*MixGain[levels[1]]:0;
#if UNITY_WEBGL && !UNITY_EDITOR
            EchoMix(enabled?1:0,air,volume);
#else
            if(!enabled || page==Page.Pause || levels[0]==0)foreach(var v in channels)v.Stop();
            if(!AwakeAudio || !profile.Buzz || levels[2]==0 || page==Page.Pause)Pulse(0);
            if(volume==0){bed.Stop();return;}
            if(bed.clip!=sounds[air]){bed.Stop();bed.clip=sounds[air];}
            bed.volume=volume;
            if(!bed.isPlaying)bed.Play();
#endif
        }
        void PlayCue(int cue,float gain,int pulse=0,float delay=0,float pan=0,float rate=1){
            if(!feedbackReady || !AwakeAudio)return;
            float now=Time.unscaledTime;
            if(!hasMotor || !profile.Buzz || levels[2]==0 || (now<nextPulse && pulse<Impact && pulse!=BurstPulse && pulse!=CopyPulse))pulse=0;
            if(pulse!=0)nextPulse=now+(pulse==SelectPulse?.045f:pulse==Collect?.125f:pulse>=Impact?.21f:.085f);
            gain=profile.Audio?gain*MixGain[levels[0]]:0;
            if(gain<=0 && pulse==0)return;
#if UNITY_WEBGL && !UNITY_EDITOR
            EchoFeedback(cue,gain,rate,pan,pulse,levels[2],delay);
#else
            if(pulse!=0)Pulse(pulse);
            if(gain<=0)return;
            var v=channels[nextChannel++%channels.Length];
            v.Stop();v.panStereo=pan;v.volume=gain;v.pitch=rate;v.clip=sounds[cue];
            if(delay==0)v.Play();else v.PlayDelayed(delay);
#endif
        }
        void UiTick(){
            if(Time.unscaledTime-lastTap<.055f)return;
            lastTap=Time.unscaledTime;
            PlayCue(Tap,.47f,SelectPulse);
        }
        void NavigateSound(){if(Time.unscaledTime-lastTap<.18f)PlayCue(Slide,.22f);}
        void SoundSettings(){
            if(Header("SOUND & HAPTICS","Select a level to preview it. These settings stay on this device.",Page.Settings))return;
            for(int i=0;i<3;i++){
                int y=231+i*168;
                Panel(88,y,1496,146,Dim(Slate,.94f),24);
                Mark(i==2?23:22,153,y+73,31,i==2?Lilac:Mint);
                Text(213,y,464,146,MixLabels[i],42,White);
                if(i==2 && !hasMotor){Mid(670,y,869,146,"Unavailable on this device or browser",32,Grey);continue;}
                for(int j=0;j<=3;j++){
                    bool active=(i==2?profile.Buzz:profile.Audio)?levels[i]==j:j==0;
                    if(!Button(672+j*221,y+28,205,90,MixSteps[j],active,32,-1,true))continue;
                    levels[i]=j;PlayerPrefs.SetInt(MixKey+i,j);
                    if(i==2)profile.Buzz=j>0;else if(j>0 || levels[0]+levels[1]==0)profile.Audio=j>0;
                    SavePrefs();RefreshMix();
                    if(j>0 && i!=1){nextPulse=0;PlayCue(i==2?3:0,i==2?0:.77f,i==2?CopyPulse:0);}
                }
            }
            Mid(88,754,1496,67,"Environment previews the current vault’s air and machinery.",32,Grey);
            if(Button(567,834,538,82,"TEST EFFECTS",false,32,22,true))PlayCue(2,.8f,BurstPulse);
        }
        void Master(int which,bool on){
            if(which==0){
                profile.Audio=on;
                if(on && levels[0]+levels[1]==0){levels[0]=3;PlayerPrefs.SetInt(MixKey+0,3);}
            }else{
                profile.Buzz=on;
                if(on && levels[2]==0){levels[2]=2;PlayerPrefs.SetInt(MixKey+2,2);}
            }
            RefreshMix();
            if(on){nextPulse=0;PlayCue(Tap,which==0?.65f:0,which==1?Contact:0);}
        }
        RunnerGame.Bot audibleBot;
        int botStep,trapState;
        float echoTravel,lastEchoX,lastEchoY,nextBot;
        void ResetNearby(){audibleBot=null;trapState=0;echoTravel=0;nextBot=0;lastFoot=-1;}
        void NearbySounds(){
            if(!profile.Audio || levels[0]==0 || !game.Playing || game.Respawn>0 || guide && pace>1)return;
            float nearest=360;
            RunnerGame.Bot moving=null;
            foreach(var bot in game.Bots){
                float d=Abs(bot.X-game.X)+Abs(bot.Y-game.Y)*1.6f;
                if(bot.Stun<=0 && d<nearest && (Abs(bot.Speed)>10 || bot.Ladder>=0)){nearest=d;moving=bot;}
            }
            if(moving!=null){
                int step=FloorToInt(moving.Stride/PI);
                if(moving==audibleBot && step!=botStep && game.Clock>=nextBot){
                    PlayCue(PatrolFoot,.25f*(1-nearest/360),pan:(moving.X-game.X)/480);
                    nextBot=game.Clock+.16f;
                }
                botStep=step;
            }
            audibleBot=moving;
            if(game.Echo>0){
                echoTravel+=Abs(game.EchoX-lastEchoX)+Abs(game.EchoY-lastEchoY);
                if(echoTravel>=102){echoTravel=0;PlayCue(TrailAir,.19f,pan:Clamp((game.EchoX-game.X)/520,-.7f,.7f));}
                lastEchoX=game.EchoX;lastEchoY=game.EchoY;
            }
            int mask=0,index=1;
            foreach(var t in game.Map.Traps){
                if(game.Danger(t)==2 && Abs(game.X-t.X)<290 && Abs(game.Y-game.Deck[t.Deck].Y)<130){
                    mask|=index;
                    if((trapState&index)==0)PlayCue(t.Type==Hazard.Press?Crusher:Electric,.35f,pan:(t.X-game.X)/480f);
                }
                index<<=1;
            }
            trapState=mask;
        }
        static readonly int[] PulseFor={Collect,PushOff,BurstPulse,CopyPulse,Impact,Damage,Success,Contact,Collect,0,0,RewardPulse,RewardPulse,0,0,0,0,0,RewardPulse,Collect,RewardPulse,RewardPulse};
        // The simulation reserves Land for strong impacts. Catch low hops on the exact
        // simulation tick without changing the replay, ladder exits or fall recovery.
        bool heavyContact;
        void AdvancePlayer(int input){
            bool descending=game.Ground<0 && game.Climbing<0 && game.Vy>135;
            heavyContact=false;
            bool lesson=FirstSplit;
            HeistRules.Apply(game,input);
            if(lesson && game.LessonSolved){
                caption="Linked! Move to the ladder and push down."; toast=2.6f;
                PlayCue((int)RunnerGame.Effect.Sync,.65f,PushOff);
            }
            if(!descending || heavyContact || game.Ground<0 || game.Respawn>0 || game.Failed || game.Won || guide && pace>1)return;
            lastFoot=Time.unscaledTime;
            PlayCue((int)RunnerGame.Effect.Land,.32f,guide?0:PushOff,rate:1.13f);
        }
        void EventCue(RunnerGame.Effect effect,float x){
            if(guide && pace>1)return;
            int id=(int)effect,pulse=guide?0:PulseFor[id];
            float gain=.72f,rate=1,now=Time.unscaledTime;
            switch(effect){
                case RunnerGame.Effect.Step:
                    if(now-lastFoot<.067f)return;
                    if(Abs(game.TravelSpeed)>245)id=RunFoot;
                    gain=id==RunFoot?.31f:.23f;rate=game.FootSide==0?.96f:1.04f;
                    if(game.Ground>=0){
                        var mat=game.Deck[game.Ground].Surface;
                        if(mat==Surface.Ice){rate*=1.31f;gain*=.74f;}
                        else if(mat==Surface.Rail)rate*=1.16f;
                        else if(mat==Surface.Left || mat==Surface.Right)rate*=.83f;
                    }
                    lastFoot=now;break;
                case RunnerGame.Effect.Rung:gain=.31f;rate=game.LastClimb<0?1.05f:.94f;break;
                case RunnerGame.Effect.Echo:lastEchoX=game.X;lastEchoY=game.Y;echoTravel=0;break;
                case RunnerGame.Effect.Land:heavyContact=true;gain=Clamp(game.Vy/1200f,.4f,.8f);lastFoot=now;break;
                case RunnerGame.Effect.Hurt:
                    if(game.DeathCause==1)id=Drop;
                    else if(game.DeathCause>=3)id=game.DeathCause==4?Crusher:Electric;
                    gain=.92f;break;
                case RunnerGame.Effect.Turn:gain=.24f;break;
                case RunnerGame.Effect.Pickup:gain=.62f;break;
            }
            PlayCue(id,gain,pulse,0,Clamp((x-game.X)/700,-.65f,.65f),rate);
        }
        void Feedback(RunnerGame.Effect effect,float x,float y)
        {
            art.Burst(effect,x,y);
            if(effect==RunnerGame.Effect.Pickup)Award(Bonus[game.Chain-1],x,y,Gold);
            if(effect==RunnerGame.Effect.Cache)Award("+500",x,y,Mint);
            if(effect==RunnerGame.Effect.Sync)Award(game.Ascending?"+200":"+300",x,y,Lilac);
            if(effect==RunnerGame.Effect.Open && !game.Open)Award("+150",x,y,Gold);
            EventCue(effect,x);
            if(effect==RunnerGame.Effect.Ascent){caption=game.SideExit?"CACHE ROUTE    /    CLIMB UP":"GATE ONLINE    /    CLIMB UP";toast=2f;}
            if(effect==RunnerGame.Effect.Secure){caption="CHECKPOINT SAVED";toast=1.05f;}
            if(effect==RunnerGame.Effect.Bounty){caption="ROOFTOP STASH    +750";toast=1.4f;}
            if(effect==RunnerGame.Effect.Express){caption="ECHO LADDER ONLINE    +250";toast=1.45f;}
            if(effect==RunnerGame.Effect.Hurt) {alert=.42f;caption=Causes[game.DeathCause]+"    /    2s SHIELD";toast=1.65f;}
            if(effect==RunnerGame.Effect.Strike){caption="PATROL STUNNED";toast=.85f;}
            if(effect==RunnerGame.Effect.Sync){caption=game.Ascending?"RELAY ONLINE    +200":game.Map.NeedsLink?"PADS LINKED    +300":"BRIDGE ACTIVE    +300";toast=1.5f;}
            if(effect==RunnerGame.Effect.Cache){caption=game.RuleSet>=7?"CACHE +500    /    BLUE EXIT WHEN CLEAR":"HIDDEN CACHE    +500";toast=2f;}
            if(effect==RunnerGame.Effect.Alarm){caption=game.Phase==2?"WARDEN    /    FINAL PURSUIT":"WARDEN    /    SPEED INCREASED";toast=1.4f;}
            if(effect==RunnerGame.Effect.Scan){caption=game.ScanResult>0?"SCANNER JAMMED    +350":"SCANNED    /    STEALTH LOST";toast=1.5f;}
            if(effect==RunnerGame.Effect.Open){caption=game.Open?game.CacheReady?"GATE + BLUE SHORTCUT OPEN":"ASCENT GATE READY":"SWITCH ACTIVE";toast=1.25f;}
        }
    }
}
