using System.Runtime.InteropServices;
using UnityEngine;
using static UnityEngine.Mathf;

namespace EchoHeist
{
    public sealed partial class RunnerView
    {
        const int Tap=22,Slide=23,RunFoot=24,PatrolFoot=25,TrailAir=26,Electric=27,Over=28,Prize=29,Drop=30,Crusher=31;
        const int SelectPulse=1,PushOff=2,Contact=3,BurstPulse=4,CopyPulse=5,Collect=6,Impact=7,Damage=8,Success=9,RewardPulse=10;
        const string MixKey="echo.mix.1.";
        readonly int[] levels={3,2,2,2};
        int desiredScore=-1;
        float scoreGain;
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void EchoScore(int index,float gain);
        bool scoreDucked;
        void TickScore(){
            bool duck=game!=null && page==Page.Play && game.Inside && (game.Marked || game.BossTarget || game.Aftershock);
            if(scoreDucked==duck)return;
            scoreDucked=duck;EchoScore(desiredScore,scoreGain*(duck?.52f:1));
        }
#else
        AudioSource scoreVoice;
        int loadedScore=-1;
        void TickScore(){
            if(!scoreVoice)return;
            bool switching=loadedScore!=desiredScore;
            float target=switching?0:scoreGain*(game!=null && game.Inside && (game.Marked || game.BossTarget || game.Aftershock)?.52f:1);
            scoreVoice.volume=MoveTowards(scoreVoice.volume,target,Time.unscaledDeltaTime*.95f);
            if(scoreVoice.volume>0){if(!switching && scoreVoice.clip && !scoreVoice.isPlaying)scoreVoice.Play();return;}
            if(switching){
                scoreVoice.Stop();
                var previous=scoreVoice.clip;
                scoreVoice.clip=desiredScore<0?null:Resources.Load<AudioClip>("VaultMusic"+(desiredScore+1));
                loadedScore=desiredScore;
                if(previous && previous!=scoreVoice.clip)Resources.UnloadAsset(previous);
            }
            if(scoreVoice.clip && scoreGain>0 && !scoreVoice.isPlaying)scoreVoice.Play();
            else if(scoreGain==0 && scoreVoice.isPlaying)scoreVoice.Pause();
        }
#endif
        static readonly string[] MixLabels={"Effects","Environment","Haptic strength","Music"};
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
            for(int i=0;i<levels.Length;i++)levels[i]=Clamp(PlayerPrefs.GetInt(MixKey+i,levels[i]),0,3);
#if !UNITY_WEBGL || UNITY_EDITOR
            scoreVoice=gameObject.AddComponent<AudioSource>();
            scoreVoice.loop=true;scoreVoice.playOnAwake=false;scoreVoice.spatialBlend=0;scoreVoice.volume=0;
            gameObject.AddComponent<AudioListener>();
#endif
            var asset=Resources.Load<TextAsset>("HeistSounds");
            if(!asset)return;
            var bytes=asset.bytes;
            Resources.UnloadAsset(asset);
#if UNITY_WEBGL && !UNITY_EDITOR
            hasMotor=EchoBank(bytes,bytes.Length)!=0;
#else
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
            if(scoreVoice && scoreVoice.clip){var clip=scoreVoice.clip;scoreVoice.Stop();scoreVoice.clip=null;Resources.UnloadAsset(clip);}
            if(sounds!=null)foreach(var clip in sounds)Destroy(clip);
#if UNITY_ANDROID && !UNITY_EDITOR
            hapticDevice?.Dispose();hostActivity?.Dispose();
#endif
#endif
        }
        void RefreshMix(){
            if(!feedbackReady)return;
            bool enabled=AwakeAudio && profile.Audio;
            bool scorePage=page==Page.Play || page==Page.Sound;
            desiredScore=scorePage && enabled && levels[3]>0?(game!=null && game.Evolved?game.Zone%5:((game?.Level??1)-1)%5):-1;
            scoreGain=desiredScore>=0?.42f*MixGain[levels[3]]:0;
#if UNITY_WEBGL && !UNITY_EDITOR
            scoreDucked=false;EchoScore(desiredScore,scoreGain);
#else
            if(!enabled){scoreVoice.Stop();scoreVoice.volume=0;}
#endif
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
            for(int i=0;i<levels.Length;i++){
                int y=205+i*133;
                Panel(88,y,1496,119,Dim(Slate,.94f),24);
                Mark(i==2?23:22,153,y+60,31,i==2?Lilac:Mint);
                Text(213,y,464,119,MixLabels[i],42,White);
                if(i==2 && !hasMotor){Mid(670,y,869,119,"Unavailable on this device or browser",32,Grey);continue;}
                for(int j=0;j<=3;j++){
                    bool active=(i==2?profile.Buzz:profile.Audio)?levels[i]==j:j==0;
                    if(!Button(672+j*221,y+19,205,80,MixSteps[j],active,32,-1,true))continue;
                    levels[i]=j;PlayerPrefs.SetInt(MixKey+i,j);
                    if(i==2)profile.Buzz=j>0;else if(j>0 || levels[0]+levels[1]+levels[3]==0)profile.Audio=j>0;
                    SavePrefs();RefreshMix();
                    if(j>0 && i!=1 && i!=3){nextPulse=0;PlayCue(i==2?3:0,i==2?0:.77f,i==2?CopyPulse:0);}
                }
            }
            Mid(88,754,1496,67,"Environment previews the current vault’s air and machinery.",32,Grey);
            if(Button(567,834,538,82,"TEST EFFECTS",false,32,22,true))PlayCue(2,.8f,BurstPulse);
        }
        void Master(int which,bool on){
            if(which==0){
                profile.Audio=on;
                if(on && levels[0]+levels[1]+levels[3]==0){levels[0]=3;PlayerPrefs.SetInt(MixKey+0,3);}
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
            if(game.District && !game.InBay && game.Transfer==0){
                var room=game.Room;
                float dx=room.At(room.World==4?game.Pendulum:room.HazardX)-game.X;
                if(room.Pulse && !game.ThornOpen && game.PulseWarning && Abs(dx)<356 && Abs(room.HazardY-game.Y)<205){
                    mask|=8;
                    if((trapState&8)==0)PlayCue(room.World==2?Crusher:Electric,.29f,pan:dx/490,rate:1.18f);
                }
                if(game.Garden?game.LaunchWindow:game.Grabbed && room.VineU(game.LocalTime)>1170){
                    mask|=16;
                    if((trapState&16)==0)PlayCue(Tap,.31f,rate:1.32f);
                }
                if(room.Beast && game.Awake && game.StunTime<=0 && Abs(game.EnemyX-game.X)<253 &&
                    Abs(game.EnemyY-game.Y)<142 && game.Clock>=nextBot){
                    PlayCue(room.World==2?PatrolFoot:TrailAir,.26f,pan:(game.EnemyX-game.X)/415,rate:room.World==3?1.26f:.82f);
                    nextBot=game.Clock+(room.World==2?.33f:.67f);
                }
            }
            if(game.InBay && game.Transfer==0){
                var c=game.Room;
                float dx=c.At(c.HazardX)-game.X;
                if(c.Pulse && game.PulseWarning && Abs(dx)<374 && Abs(c.HazardY-game.Y)<220){
                    mask|=1;
                    if((trapState&1)==0)PlayCue(Electric,.29f,pan:dx/515,rate:1.19f);
                }
                if(game.BellInReach && game.EchoCooldown<=0){
                    mask|=2;
                    if((trapState&2)==0)PlayCue(Tap,.25f,rate:1.29f);
                }
                if(c.Beast && game.StunTime<=0 && game.Echo<=0 && Abs(game.X-game.EnemyX)<225 &&
                    Abs(game.Y-game.EnemyY)<131){
                    mask|=4;
                    if((trapState&4)==0)PlayCue(TrailAir,.42f,pan:(game.EnemyX-game.X)/350,rate:.72f);
                }
            }
            foreach(var t in game.Map.Traps){
                if(game.Danger(t)==2 && Abs(game.X-t.X)<290 && Abs(game.Y-game.Deck[t.Deck].Y)<130){
                    mask|=index;
                    if((trapState&index)==0)PlayCue(t.Type==Hazard.Press?Crusher:Electric,.35f,pan:(t.X-game.X)/480f);
                }
                index<<=1;
            }
            trapState=mask;
        }
        static readonly int[] PulseFor={Collect,PushOff,BurstPulse,CopyPulse,Impact,Damage,Success,Contact,Collect,0,0,RewardPulse,RewardPulse,0,0,0,0,0,RewardPulse,Collect,RewardPulse,RewardPulse,Contact,CopyPulse,0,Impact,PushOff,SelectPulse,SelectPulse,RewardPulse,0,0,Contact,RewardPulse,SelectPulse,0};
        // The simulation reserves Land for strong impacts. Catch low hops on the exact
        // simulation tick without changing the replay, ladder exits or fall recovery.
        bool heavyContact;
        void AdvancePlayer(int input){
            int oldLadder=game.Climbing,previousSecond=CeilToInt(game.Clock);
            bool descending=game.Ground<0 && game.Climbing<0 && game.Vy>135;
            heavyContact=false;
            bool lesson=FirstSplit;
            bool sliding=game.Slide>.1f,riding=game.ZipTicks>0;
            HeistRules.Apply(game,input);
            if((!sliding && game.Slide>.1f || !riding && game.ZipTicks>0) && (!guide || pace<=1))
                PlayCue(TrailAir,.37f,rate:game.ZipTicks>0?.79f:1.12f);
            if(game.Daily && !game.Failed && game.Clock>=game.Deadline-5 && CeilToInt(game.Clock)!=previousSecond)
                PlayCue(Tap,.46f,rate:1.15f+(5-Max(0,game.Deadline-game.Clock))*.07f);
            if(oldLadder<0 && game.Climbing>=0 && (!guide || pace<=1))
                PlayCue((int)RunnerGame.Effect.Rung,.55f,guide?0:Contact,rate:.79f);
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
                    if(game.Slide>.15f || now-lastFoot<.067f)return;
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
                case RunnerGame.Effect.Land:heavyContact=true;gain=Clamp(Abs(game.Vy)/1200f,.4f,.8f);lastFoot=now;break;
                case RunnerGame.Effect.Hurt:
                    if(game.DeathCause==1)id=Drop;
                    else if(game.DeathCause>=3)id=game.DeathCause==4?Crusher:Electric;
                    gain=.92f;break;
                // Layer the same bank on native and WebGL. New events must
                // never be used as clip indices (22+ are reserved for UI).
                case RunnerGame.Effect.Shutter:
                    PlayCue(Slide,.44f,0,rate:.67f);
                    id=Crusher;gain=.43f;rate=.77f;break;
                case RunnerGame.Effect.Quench:
                    PlayCue(TrailAir,.67f,0,rate:.79f);
                    id=(int)RunnerGame.Effect.Sync;rate=1.27f;gain=.46f;break;
                case RunnerGame.Effect.Vent:id=TrailAir;gain=.62f;rate=1.42f;break;
                case RunnerGame.Effect.Clank:id=Crusher;gain=.51f;rate=1.28f;break;
                case RunnerGame.Effect.Skid:id=Slide;gain=.62f;rate=.83f;break;
                case RunnerGame.Effect.Sight:id=(int)RunnerGame.Effect.Alert;rate=.81f+game.Zone*.14f;gain=.41f;break;
                case RunnerGame.Effect.Reflect:
                    PlayCue(TrailAir,.36f,0,rate:1.27f);
                    id=(int)RunnerGame.Effect.Sync;rate=1.27f;gain=.57f;break;
                case RunnerGame.Effect.Surge:id=Electric;gain=.31f;rate=.72f+game.Zone*.08f;break;
                case RunnerGame.Effect.Blossom:
                    PlayCue(TrailAir,.27f,rate:.81f);
                    id=(int)RunnerGame.Effect.Sync;rate=1.17f;gain=.35f;break;
                case RunnerGame.Effect.Pluck:id=(int)RunnerGame.Effect.Rung;rate=.73f;gain=.56f;break;
                case RunnerGame.Effect.Chime:
                    PlayCue((int)RunnerGame.Effect.Pickup,.39f,0,.084f,rate:1.5f);
                    id=(int)RunnerGame.Effect.Open;rate=(game.Notes&2)!=0?.89f:1.14f;gain=.49f;break;
                case RunnerGame.Effect.Swoop:
                    PlayCue(TrailAir,.38f,0,.09f,rate:.74f);
                    id=(int)RunnerGame.Effect.Alert;rate=.74f;gain=.42f;break;
                case RunnerGame.Effect.Petal:id=TrailAir;rate=1.42f;gain=.53f;break;
                case RunnerGame.Effect.Charge:id=(int)RunnerGame.Effect.Alarm;rate=1.35f;gain=.49f;break;
                case RunnerGame.Effect.Turn:gain=.24f;break;
                case RunnerGame.Effect.Pickup:gain=.62f;rate=1+.047f*(game.Chain-1);break;
            }
            if(game.Inside){
                if(effect==RunnerGame.Effect.Chime){
                    rate=game.TrialOpen?1.2f:game.PhaseStep==1?.89f:1.08f;
                    if(game.TrialOpen && game.PhaseAge==0)PlayCue((int)RunnerGame.Effect.Pickup,.36f,0,.13f,rate:1.55f);
                }
                if(effect==RunnerGame.Effect.Petal && !guide)pulse=CopyPulse;
                if(effect==RunnerGame.Effect.Swoop && !guide)pulse=Impact;
                if(effect==RunnerGame.Effect.Reflect && game.Seal>0)
                    PlayCue((int)RunnerGame.Effect.Open,.44f,0,.16f,rate:.77f+game.Seal*.12f);
            }
            PlayCue(id,gain,pulse,0,Clamp((x-game.X)/700,-.65f,.65f),rate);
        }
        void Feedback(RunnerGame.Effect effect,float x,float y)
        {
            art.Burst(effect,x,y);
            if(game.Inside){
                EventCue(effect,x);
                if(effect==RunnerGame.Effect.Open && game.Seal>0 && (!guide || pace==1)){
                    PlayCue(TrailAir,.37f,rate:.75f+game.Zone*.11f);
                    PlayCue((int)RunnerGame.Effect.Sync,.27f,0,.17f,rate:.73f+game.Seal*.17f);
                }
                if(effect==RunnerGame.Effect.Chime && game.Underpass && game.Resonance==2)Award("+150",x,y,Gold);
                if(effect==RunnerGame.Effect.Reflect && game.SealCounter && game.PhaseAge==game.TellTicks+5)Award("+80",x,y,Gold);
                if(effect==RunnerGame.Effect.Bounty)Award("+425",x,y,Gold);
                if(effect==RunnerGame.Effect.Chime && game.TrialOpen && game.HighRoute)Award("+75",x,y,Gold);
                if(game.TrialOpen && game.PhaseAge==0)Award(game.Seal>0?"+250":"+100",x,y,Mint);
                return;
            }
            if(effect==RunnerGame.Effect.Pickup)Award(Bonus[game.Chain-1],x,y,Gold);
            if(effect==RunnerGame.Effect.Cache)Award("+500",x,y,Mint);
            if(effect==RunnerGame.Effect.Sync)Award(game.Ascending?"+200":"+300",x,y,Lilac);
            if(!game.District && effect==RunnerGame.Effect.Open && !game.Open)Award("+150",x,y,Gold);
            EventCue(effect,x);
            if(effect==RunnerGame.Effect.Reflect){caption=Nav("ECHO SHIELD READY");toast=1;}
            if(effect==RunnerGame.Effect.Ascent){caption=game.SideExit?"CACHE ROUTE    /    CLIMB UP":"GATE ONLINE    /    CLIMB UP";toast=2f;}
            if(effect==RunnerGame.Effect.Secure){caption="CHECKPOINT SAVED";toast=1.05f;}
            if(effect==RunnerGame.Effect.Bounty){caption="ROOFTOP STASH    +750";toast=1.4f;}
            if(effect==RunnerGame.Effect.Express){caption="ECHO LADDER ONLINE    +250";toast=1.45f;}
            if(effect==RunnerGame.Effect.Hurt) {alert=.42f;caption=Causes[game.DeathCause]+"    /    2s SHIELD";toast=1.65f;}
            if(effect==RunnerGame.Effect.Strike){caption="PATROL STUNNED";toast=.85f;}
            if(effect==RunnerGame.Effect.Sync){caption=game.Ascending?"RELAY ONLINE    +200":game.Map.NeedsLink?"PADS LINKED    +300":"BRIDGE ACTIVE    +300";toast=1.5f;}
            if(effect==RunnerGame.Effect.Cache){caption=!game.District && game.RuleSet>=7?"CACHE +500    /    BLUE EXIT WHEN CLEAR":"HIDDEN CACHE    +500";toast=2f;}
            if(effect==RunnerGame.Effect.Alarm){caption=game.Phase==2?"WARDEN    /    FINAL PURSUIT":"WARDEN    /    SPEED INCREASED";toast=1.4f;}
            if(effect==RunnerGame.Effect.Scan){caption=game.ScanResult>0?"SCANNER JAMMED    +350":"SCANNED    /    STEALTH LOST";toast=1.5f;}
            if(effect==RunnerGame.Effect.Open){caption=game.District?game.Transfer>0 || game.Won?"SECTOR CLEAR   +150":game.Room.World==1?"BELL RESONATING":"SLAG COOLED":game.Open?game.CacheReady?"GATE + BLUE SHORTCUT OPEN":"ASCENT GATE READY":"SWITCH ACTIVE";toast=1.25f;}
        }
    }
}
