using System;
using static System.Math;
using A=EchoHeist.ActionKey;

namespace EchoHeist
{
    // All encounter state, including the delayed shadow and the attack clock,
    // advances on input ticks only. A suspended run can resume inside a puzzle.
    public sealed partial class RunnerGame
    {
        public readonly bool Authored;
        readonly Chapter directed;
        public Chapter Chapter=>directed??CampaignBook.Get(Level);
        public bool Evolved=>RuleSet>=CampaignBook.Revision && Authored;
        public int Target=>Evolved?Chapter.Target:Vault.Par[Level-1];
        public int PassageIndex,PassageTick,PhaseStep,PhaseAge,Charges,AbilityTime,StrikeTime,GuardTime,
            TrialPoints,RoomsSolved,TrialSecrets,PowerMask,CounterMask,TrialMisses,LastBeat,DriftTicks;
        public bool Inside,Latched,Carrying,Stashed,Underpass,HighRoute,TrialOpen;
        public float Mechanism,Cargo,StrikeX,StrikeY,PrevU,BossAim,BossAltitude;
        public int Resonance,Encore,Parried,SentinelAim;
        // The vault and passage IDs choose the path itself. The safe entry,
        // station and landing shelves keep the exact same world coordinates.
        public int Motif=>(Level*11+PassageIndex*7)%50;
        public int RareU=>977+Motif%5*49;
        public float RareY=>126+((Motif/5)%5)*14;
        public bool RareLive=>Underpass && Stashed && Resonance==1 && Encore>0;
        public bool SealCounter=>Seal>0 && (Parried&StarIndex)!=0;
        public bool EchoPulse=>Inside && !Underpass && TrialOpen && Seal>0 && Mode>0 && !SealCounter && PhaseAge>=180 && Along<PortalU-30;
        public int EncoreAge=>(PhaseAge-180)%(Mode==2?150:188);
        public int EncoreDelay=>Mode==2?53:78;
        public bool Aftershock=>EchoPulse && EncoreAge<=EncoreDelay;
        public float WatchRange=>Zone==1?74:Zone==2?130:Zone==3?94:Zone==4?85:63;
        public string Tactic=>Zone==0?"Dash through the lock-on.":Zone==1?"Change depth to dodge the wave.":Zone==2?"Jump the blast or cool the furnace.":Zone==3?"Jump clear of the talons.":"Cast Echo at the plate or move clear.";
        public bool Defending=>Zone==0?Dash>0:Zone==1?Abs(Height-BossAltitude)>=93:
            Zone==2?Height>=98 || Suppressed:Zone==3?Height>=90:Partner;
        void AnswerStrike(float aim,bool primary){
            if(Abs(Along-aim)>=WatchRange)return;
            if(!Defending){TrialHit();return;}
            if(!primary || SealCounter)return;
            Parried|=StarIndex;TrialPoints+=80;Score+=80;
            Burst(Effect.Reflect);
        }
        // Counting the time after the gate opens avoids attacks while learning
        // an objective. One opportunity to parry per seal, never repeat points.
        void PursuitPulse(){
            if(!EchoPulse)return;
            if(EncoreAge==0){SentinelAim=(int)Along;BossAltitude=Height;Burst(Effect.Sight);}
            if(EncoreAge==EncoreDelay)AnswerStrike(SentinelAim,false);
        }
        public Beat Beat=>Chapter.Rooms[PassageIndex];
        public A TaskKey=>Beat.Action;
        public int Seal=>Evolved && Chapter.Boss?Max(0,PassageIndex+4-Chapter.Rooms.Length):0;
        public int RouteDirection=>District?-Room.Dir:(PassageIndex&1)==0?1:-1;
        public float Axis(float p)=>RouteDirection==1?p:1672-p;
        public float Along=>Axis(X);
        public float PassageBase=>District?Room.Y-90:Deck[Map.Roof].Y;
        public float Horizon=>PassageBase-RiseAt(Along);
        // Keep landings flat. Vary the approach and return gradients independently.
        public int ProfileKey=>(Level*3+PassageIndex*5+Zone)%9;
        public float RiseAt(float u){
            if(Underpass)return 0;
            float a=Min(1,Max(0,(u-155)/290));
            float b=Min(1,Max(0,(u-754)/400));
            float u1=a,u2=Max(0,Min(1,(u-1370)/220));
            float ridge=4*u1*(1-u1)*(22+Motif%10*3)*(Motif%2==0?1:-1);
            float ledge=4*u2*(1-u2)*(8+Motif/10*3)*(Motif%3==0?-1:1);
            return (ProfileKey%3-1)*86*a+(ProfileKey/3-1)*96*b+ridge+ledge;
        }
        public float FloorAt(float u)=>PassageBase-RiseAt(u);
        public int BossCountdown=>!TrialOpen || Seal==0 || PhaseAge<5?0:TellTicks+5-PhaseAge;
        public bool BossTarget=>BossCountdown>0;
        public float SkyWind=>Zone==3 && Seal>0 && TrialOpen?(Seal==2?-65:74):0;
        public float FerryU=>StationX+172+87*(float)Sin(Mechanism*.043f+PassageIndex);
        public bool PinDeck=>Gear==Gift.Pin && !PlatformRide;
        public bool OnFerry=>PinDeck && Abs(Along-FerryU)<=86;
        public int TravelHeight=>ProfileKey%2==0?125:95;
        public float Height=>Horizon-Y;
        public int StationX=>468+((Level*7+PassageIndex*3)%9)*23;
        public int FarX=>StationX+360+(Level%4)*22;
        public int PortalU=>1502;
        public bool OnStation=>Abs(Along-StationX)<=91;
        public bool OnReceiver=>Abs(Along-FarX)<=85;
        public bool HasLoft=>PassageIndex==(Level-1)%Chapter.Rooms.Length;
        public bool Wet=>Inside && Zone==1;
        public bool PlatformRide=>TaskKey==A.Ride || TaskKey==A.Lift || TaskKey==A.Train;
        public float LiftFraction=>Min(1,PhaseAge/(TaskKey==A.Lift?92f:115f));
        public float FloatU=>StationX+(FarX-StationX)*(.5f-.5f*(float)Cos(PI*LiftFraction));
        public float LiftTop=>TaskKey==A.Lift?222*Min(1,LiftFraction*1.7f):TaskKey==A.Train?65:88+124*(float)Sin(PI*LiftFraction);
        public bool Marked=>StrikeTime>0;
        public int TellTicks=>(Mode==0?84:Mode==1?64:49)+(StageIndex<4?9:0);
        public int PulseTicks=>Mode==2?126:Mode==1?158:185;
        public int PulseAge=>(int)Mechanism%PulseTicks;
        public int BeamX=>1200+22*(Level%4);
        public float TrapU=>Beat.Danger==Threat.Rush?BeamX+94*(float)Cos(PulseAge*PI*2/PulseTicks):BeamX;
        public bool Sweeping=>Beat.Danger!=Threat.Clear && PulseAge>PulseTicks*(Mode==0?.68:Mode==1?.56:.43);
        public bool Telegraph=>!Sweeping && PulseAge>PulseTicks*(Mode==0?.68:Mode==1?.56:.43)-38;
        public bool ToolReady=>Charges>0;
        public Gift Gear=>Beat.Power;
        public bool EchoStation=>TaskKey==A.Anchor||TaskKey==A.Lure||TaskKey==A.Sync||TaskKey==A.Scout||
            TaskKey==A.Cool||TaskKey==A.Rewind||TaskKey==A.Resonate||TaskKey==A.Gale||TaskKey==A.Shadow;
        public bool TargetStrike=>TaskKey==A.DiveBird||TaskKey==A.Wave||TaskKey==A.Hound||TaskKey==A.Break||TaskKey==A.Boil;
        public bool UnderRoof=>TaskKey==A.Slide||TaskKey==A.Flood;
        public bool UseHigh=>TaskKey==A.Jump||TaskKey==A.Float||TaskKey==A.Seed;
        public bool Window=>(int)Mechanism%144<(Mode==2?49:Mode==1?68:90);
        public bool Machine=>TaskKey==A.Prism || TaskKey==A.Stamp || TaskKey==A.Eclipse || TaskKey==A.Reflect;
        public bool FirstNoteHigh=>(Level+PassageIndex+(Mode==2?1:0))%2==0;
        public bool CueUp=>PhaseStep==0?FirstNoteHigh:!FirstNoteHigh;
        public float EchoU=>Axis(EchoX);
        public bool Partner=>Echo>0 && Abs(EchoU-StationX)<98;
        public bool OldShadow=>Written>=88 && (TaskKey==A.Mirror||TaskKey==A.Shadow);
        public Trace ShadowPose=>History[Max(0,Written-88)%History.Length];
        public bool EscapeRoute=>TrialOpen && Height>105 && Along>FarX-32;
        public bool LastRoom=>PassageIndex==Chapter.Rooms.Length-1;
        public bool TrialShelter=>Beat.Danger==Threat.Scan && Gear==Gift.Veil && AbilityTime>0;
        public string TrialHint(){
            if(RareLive)return Wet?"Bonus pearl! Swim through the second ring.":"Bonus relic! Leap through the second ring.";
            if(Underpass)return Stashed?"Follow the gold arch back to the route.":"Climb to the hidden relic. Jump or swim up.";
            if(TrialOpen){
                if(Aftershock)return "Second strike! Leave the marked area.";
                if(BossTarget && Abs(Along-BossAim)<144)return Tactic;
                if(SealCounter && PhaseAge<TellTicks+60)return "Perfect counter   +80   ·   Escape through the arch.";
                if(Along>BeamX+105)return RouteDirection>0?"Exit through the right arch.":"Exit through the left arch.";
                if(Beat.Danger==Threat.Clear)return "Gate open. Take the high route for extra points.";
                if(Beat.Danger==Threat.Scan)return "Pass in shadow, lure the scanner or dash through.";
                if(Beat.Danger==Threat.Crush)return "Watch the piston. Cross when it lifts.";
                if(Beat.Danger==Threat.Rush)return "Jump the charger or dash through it.";
                if(Beat.Danger==Threat.Sweep)return "Clear the sweep. Jump, swim up or wait.";
                return "Wait for the beam to fold or dash through it.";
            }
            if(Along<270 && HasLoft && !Stashed)return "Hold Down and back for a hidden gallery.";
            if(TaskKey==A.Scout)return Latched?"The lens follows Echo. Reach the second plate.":"Cast Echo at the nest to draw the scout away.";
            if(TargetStrike)return Marked?"Leave the marked spot. Let it hit the seal!":"Stand on the cracked seal to bait a strike.";
            if(Machine){
                if(TaskKey==A.Reflect)return "At the mirror, tap Echo when the rings meet.";
                if(TaskKey==A.Eclipse)return "Cross the moon disc during the eclipse.";
                if(TaskKey==A.Prism)return "Hold Up under the prism when the rings meet.";
                return "Hold Down while the press is aligned.";
            }
            if(PlatformRide)return Latched?"Stay aboard or leap onto the high landing.":"Hold Up on the moving platform to launch.";
            if(UseHigh)return Wet?"Swim through the floating seed.":"Jump through the high seed. Tap again to leap.";
            if(UnderRoof)return Wet?"Dive to the floor switch. Hold Down.":"Hold Down to slide under the shutter.";
            switch(TaskKey){
            case A.Chord:return CueUp?"Push Up at the chime.":"Pull Down at the chime.";
            case A.Anchor:case A.Sync:case A.Scout:case A.Lure:case A.Shadow:
                return Latched?"Meet the far pad while your copy holds the first.":"Cast Echo on the violet plate, then run ahead.";
            case A.Mirror:return "Visit the first plate. Meet your shadow at the second.";
            case A.Push:return "Push the core into its socket. Stay low.";
            case A.Relay:return Carrying?"Deliver the core to the matching socket.":"Hold Down to pick up the core.";
            case A.Cool:return "Call the coolant bot with Echo. Cross in its spray.";
            case A.Rewind:return "Echo at the broken span rewinds its fragments.";
            case A.Resonate:return "Pulse Echo by the bell to send a sound wave.";
            case A.Gale:return "Echo at the wind rune. Turn the gale on Nightwing.";
            case A.Flip:return Latched?"Follow the ceiling. Down at the sun rune.":"Press Up at the moon rune to invert.";
            case A.Veil:return "Stay concealed or duck under the scanner.";
            case A.Dive:return "Dive through the current near the blue floor.";
            case A.Dash:return "Dash through the marked battery.";
            default:return "Hold Down at the lever to reverse the belt.";
            }
        }

        void BeginPassage(){
            Inside=true;PassageIndex=District?Section:RoomsSolved;
            Stashed=(SecretMask&StarIndex)!=0;
            RestartPassage();
            Burst(Effect.Open);
        }
        void RestartPassage(){
            PassageTick=PhaseStep=PhaseAge=StrikeTime=AbilityTime=Charges=GuardTime=DriftTicks=0;
            Swim=Roll=0;Hidden=false;Mechanism=0;TrialOpen=Latched=Carrying=HighRoute=Underpass=false;
            LockTicks=WatchTicks=Afterglow=0;
            Dash=Echo=DashCooldown=EchoCooldown=Invincible=GateTime=0;
            AirBlend=Glide=Hang=Sway=Slide=Roll=Lean=Gait=RunBlend=BoostBlend=LadderBlend=AlignX=0;
            Written=Read=ReplayEnd=Inverted=0;OnRungs=Grabbed=false;
            coyote=jumpBuffer=0;X=Axis(145);Y=Horizon;Vx=Vy=0;Ground=0;Climbing=-1;
            Facing=RouteDirection;TurnFace=Facing;Cargo=StationX;Swim=Wet?1:0;
            LastBeat=-1;Respawn=0;Resonance=Encore=0;SentinelAim=-260;
        }
        void PassGate(){
            if(TrialOpen)return;
            TrialOpen=true;Latched=Carrying=false;PhaseAge=0;
            if((PaidSeals&StarIndex)==0){
                PaidSeals|=StarIndex;Score+=Seal>0?250:100;TrialPoints+=Seal>0?250:100;
            }
            if(Seal>0)Burst(Effect.Reflect);
            else Burst(Effect.Chime);
        }
        void FinishPassage(){
            RoomsSolved++;
            if(!District && !LastRoom){BeginPassage();return;}
            Inside=false;Written=Read=ReplayEnd=0;Echo=Dash=Invincible=0;
            Y=Horizon;Vx=Vy=0;Ground=District?Room.Floor+2:Map.Roof;
            if(District){
                X=Room.At(1570);Y=Room.ExitHeight;
                Relay();
            }else{
                X=Map.Beacon;Won=true;Score+=ClearPoints;Burst(Effect.Win);
            }
        }
        void UseTool(int ticks){
            Charges=0;AbilityTime=ticks;
            PowerMask|=1<<((int)Gear-1);Burst(Effect.Petal);
        }
        void TrialHit(){
            if(Invincible>0 || Dash>0 || TrialShelter)return;
            if(GuardTime>0){GuardTime=AbilityTime=0;Invincible=1;ShieldSaves++;Burst(Effect.Reflect);return;}
            DeathCause=Seal>0?7:2;TrialMisses++;Hurt(false);
        }
        void TrialCast(){
            Echo=3.6f;EchoCooldown=1.1f;Replays++;
            Read=Max(0,Written-History.Length);ReplayEnd=Written;Double=Capture();

            bool anchor=OnStation && EchoStation || ToolReady && Gear==Gift.Anchor;
            if(anchor && ToolReady && Gear==Gift.Anchor)UseTool(180);
            if(anchor){Read=ReplayEnd;Echo=3;Double.X=OnStation?Axis(StationX):X;}
            EchoX=Double.X;EchoY=Double.Y;Burst(Effect.Echo);
            if(!OnStation || TrialOpen)return;
            if(EchoStation || TaskKey==A.Reflect && Window){
                Latched=true;PhaseAge=0;
                if(TaskKey==A.Cool || TaskKey==A.Rewind || TaskKey==A.Resonate || TaskKey==A.Gale || TaskKey==A.Reflect){
                    if(TaskKey==A.Cool && ToolReady && Gear==Gift.Frost)UseTool(240);
                    Burst(TaskKey==A.Cool?Effect.Quench:Effect.Sync);
                }else Burst(Effect.Pluck);
            }
        }
        public int PaidSeals,HighMask,SecretMask;
        public float PowerFraction=>Min(1,AbilityTime/(Gear==Gift.Guard?480f:Gear==Gift.Pin?240f:Gear==Gift.Burst?48f:
            Gear==Gift.Anchor || Gear==Gift.Veil?180f:Gear==Gift.Leap?27f:Gear==Gift.Frost?216f:120f));
        public bool Suppressed=>AbilityTime>0 && (Gear==Gift.Pin||Gear==Gift.Frost||Gear==Gift.Burst);
        public bool RingTask=>TaskKey==A.Resonate||TaskKey==A.Rewind||TaskKey==A.Gale||TaskKey==A.Cool||TaskKey==A.Reflect;
        public float Signal=>StationX+Min(1,PhaseAge/(TaskKey==A.Rewind?72f:46f))*(FarX-StationX);
        public bool ClosedBarrier=>!TrialOpen && !Latched && !TargetStrike && TaskKey!=A.Mirror && TaskKey!=A.Push && !Carrying;
        public int Tide=>StationX-150;
        public int ExitHeight=>70+((Level+PassageIndex*2)%4)*20;
        public bool Balcony=>Height>=ExitHeight-2 && Along>=BeamX-94 && Along<=BeamX+137;
        public int StarIndex=>1<<PassageIndex;
        void Objective(float dy){
            if(TrialOpen)return;
            if(TargetStrike){
                if(!Marked && OnStation && Height<110){
                    StrikeX=Along;StrikeY=Height;StrikeTime=TellTicks;
                    Burst(TaskKey==A.DiveBird?Effect.Swoop:Effect.Sight);
                }
                if(Marked && --StrikeTime==0){
                    if(Abs(Along-StrikeX)<103 && Abs(Height-StrikeY)<109 && Dash<=0){TrialHit();return;}
                    PassGate();
                }
                return;
            }
            if(PlatformRide){
                if(!Latched && OnStation && dy<-.35f){Latched=true;PhaseAge=0;Burst(Effect.Lift);}
                if(Latched){
                    if(PhaseAge<8 || Ground>=0){
                        X=Axis(FloatU);Y=Horizon-LiftTop;Vx=Vy=0;Ground=0;
                    }
                    if(LiftFraction>=1)PassGate();
                }
                return;
            }
            if(RingTask){
                if(Latched && Signal>=FarX){CounterMask|=1<<(TaskKey==A.Cool?4:TaskKey==A.Rewind?2:TaskKey==A.Resonate?3:TaskKey==A.Gale?5:6);PassGate();}
                return;
            }
            if(EchoStation){
                if(Echo<=0)Latched=false;
                if(Partner && Latched && OnReceiver){
                    CounterMask|=TaskKey==A.Scout||TaskKey==A.Lure?2:1;
                    if((TaskKey==A.Scout||TaskKey==A.Lure) && (PaidSeals&StarIndex)==0){Lures++;Score+=50;}
                    PassGate();
                }
                return;
            }
            if(UseHigh){
                if(OnStation && Height>=96)PassGate();
            }else if(UnderRoof || TaskKey==A.Dive || TaskKey==A.Reverse){
                if(OnStation && dy>.35f && Height<55)PassGate();
            }else switch(TaskKey){
            case A.Mirror:
                if(OnStation && !Latched){Latched=true;PhaseAge=0;}
                if(OnReceiver && OldShadow && Abs(Axis(ShadowPose.X)-StationX)<=104)PassGate();
                else if(Latched && PhaseAge>120 && !OnStation)Latched=false;
                break;
            case A.Prism:case A.Stamp:case A.Eclipse:
                if(OnStation && Window && (TaskKey==A.Eclipse || (TaskKey==A.Prism?dy<-.35f:dy>.35f)))PassGate();
                break;
            case A.Veil:
                if(OnStation && (dy>.35f||TrialShelter||Dash>0))PassGate();
                break;
            case A.Dash:
                if(OnStation && Dash>0)PassGate();
                break;
            case A.Flip:
                if(OnStation && dy<-.35f && !Latched){
                    Latched=true;Inverted=1;PhaseAge=0;Burst(Effect.Turn);
                }
                if(Latched && OnReceiver && dy>.35f){Inverted=0;PassGate();}
                break;
            case A.Push:
                if(Height<70 && Along>=Cargo-55){
                    X=Axis(Min(FarX-55,Along));Cargo=Max(Cargo,Along+55);
                    if(Cargo>=FarX-2)PassGate();
                }
                break;
            case A.Relay:
                if(OnStation && dy>.35f && !Carrying){Carrying=true;Burst(Effect.Charge);}
                if(Carrying && OnReceiver)PassGate();
                break;
            case A.Chord:
                if(OnStation && (CueUp?dy<-.35f:dy>.35f)){
                    Burst(Effect.Chime);PhaseAge=0;
                    if(++PhaseStep==2)PassGate();
                }
                break;
            }
        }

        void PassageInput(float dx,float dy,bool jump,bool dash,bool echo,bool held){
            if(Daily && Clock>Deadline){DeathCause=6;Failed=true;return;}
            PassageTick++;PhaseAge++;PrevU=Along;
            Invincible=Dec(Invincible);Dash=Dec(Dash);DashCooldown=Dec(DashCooldown);
            Echo=Dec(Echo);EchoCooldown=Dec(EchoCooldown);Landing=Dec(Landing);FootTimer=Dec(FootTimer);
            Pop=Dec(Pop);ChainTime=Dec(ChainTime);if(ChainTime<=0)Chain=0;
            if(AbilityTime>0)AbilityTime--;
            if(Gear==Gift.Speed && dx*RouteDirection<.2f)AbilityTime=0;
            if(GuardTime>0)GuardTime--;
            if(!Suppressed)Mechanism+=AbilityTime>0 && Gear==Gift.Lens?.5f:1;
            if(Abs(dx)>.16f)Facing=dx>0?1:-1;
            if(Along<214 && HasLoft && !Underpass && !Stashed && dy>.4f && dx*RouteDirection<-.5f){
                if(++DriftTicks==12){Underpass=true;X=Axis(150);Vx=0;Y=Horizon;Burst(Effect.Open);}
            }else DriftTicks=0;
            if(!Underpass && Gear!=Gift.None && Along>=216 && LastBeat<0){
                LastBeat=PassageTick;Charges=1;Burst(Effect.Chime);
                if(Gear==Gift.Guard){GuardTime=480;StoredGuard=false;UseTool(480);}
                if(Gear==Gift.Speed)UseTool(120);
            }
            if(ToolReady && Gear==Gift.Lens && Along>=StationX-100)UseTool(120);
            if(ToolReady && Gear==Gift.Veil && Along>=StationX-128)UseTool(180);
            if(ToolReady && Gear==Gift.Pin && dy<-.45f && Along>=StationX-105)UseTool(240);
            if(echo && EchoCooldown<=0 && !Underpass)TrialCast();
            if(Echo>0 && Read<ReplayEnd){
                Double=History[Read++%History.Length];EchoX=Double.X;EchoY=Double.Y;
            }
            if(dash && DashCooldown<=0 && !Underpass){
                if(ToolReady && (Gear==Gift.Frost||Gear==Gift.Burst))UseTool(Gear==Gift.Burst?48:216);
                if(Gear==Gift.Veil)AbilityTime=0;
                Dashes++;Dash=AbilityTime>0 && Gear==Gift.Burst?.24f:.15f;DashCooldown=.8f;Burst(Effect.Dash);
            }
            float speed=Carrying?338:AbilityTime>0 && Gear==Gift.Speed?494:Wet?400:412;
            if(TaskKey==A.Reverse && Along>Tide && Along<FarX)speed+=TrialOpen?92:-104;
            float vx=Approach(Vx,speed*dx+SkyWind*RouteDirection,Step*(Wet?2250:Ground<0?2400:3850));
            Vx=Dash>0?Facing*980:vx;
            float u=Max(48,Min(1590,Along+Vx*RouteDirection*Step));
            if(!TrialOpen && !Underpass)u=Min(u,ClosedBarrier?StationX+63:FarX+60);
            if(Underpass && !Stashed)u=Min(u,856);
            float drop=FloorAt(u)-Horizon;
            X=Axis(u);
            if(Ground>=0 || Wet)Y+=drop;
            float top=Horizon;
            if(!Underpass && OnFerry && Height>=TravelHeight-4 && dy<.42f && Vy>=0)
                top-=TravelHeight;
            if(!Underpass && TrialOpen && !Wet && Balcony && dy<.42f)top-=ExitHeight;
            if(Inverted>0){Y=Approach(Y,Horizon-292,16);Vy=0;Ground=0;}
            else if(Wet){
                Vy=Approach(Vy,dy*348-10,Step*2600);
                if(jump){Vy=-580;Burst(Effect.Surge);}
                Y=Min(Horizon,Max(Horizon-334,Y+Vy*Step));Ground=Y>=Horizon?0:-1;
            }else{
                coyote=Ground>=0?.1f:Dec(coyote);
                jumpBuffer=jump?.13f:Dec(jumpBuffer);
                bool air=jump && coyote<=0 && ToolReady && Gear==Gift.Leap;
                if((jumpBuffer>0 && coyote>0 || air) && !(PlatformRide && Latched && PhaseAge<10)){
                    if(air)UseTool(27);
                    Vy=air?-634:-760;jumpBuffer=coyote=0;Ground=-1;Jumps++;Burst(Effect.Jump);
                }
                if(!held && Vy< -369)Vy=-369;
                Vy=Min(840,Vy+Step*1760);
                Y+=Vy*Step;
                if(Y>=top){
                    if(Ground<0 && ToolReady && Gear==Gift.Leap)Charges=0;
                    if(Ground<0 && Vy>300){Impact=Min(1,Vy/750);Landing=.13f;Burst(Effect.Land);}
                    Ground=0;Vy=0;Y=top;
                }else Ground=-1;
            }
            if(Underpass){
                if(Along>=685 && Height>=98 && !Stashed){
                    Stashed=true;SecretMask|=StarIndex;TrialSecrets++;TrialPoints+=425;Score+=425;Burst(Effect.Bounty);
                    Resonance=1;Encore=Mode==2?150:Mode==1?184:224;
                }
                if(RareLive){
                    if(Abs(Along-RareU)<68 && Abs(Height-RareY)<54){
                        Encore=0;Resonance=2;TrialPoints+=150;Score+=150;Burst(Effect.Chime);
                    }else Encore--;
                }
                if(Along>=PortalU || Along<64 && PassageTick>28){
                    Underpass=false;X=Axis(156);Vx=Vy=0;Y=Horizon;DriftTicks=0;Burst(Effect.Open);
                }
            }else{
                Objective(dy);
                if(Respawn>0||Failed)return;
                if(TrialOpen){
                    if(Seal>0 && PhaseAge==5){
                        BossAim=Along;BossAltitude=Height;
                        Burst(Zone==3?Effect.Swoop:Effect.Sight);
                    }
                    if(Seal>0 && PhaseAge==5+TellTicks)AnswerStrike(BossAim,true);
                    if(Respawn>0||Failed)return;
                    PursuitPulse();
                    if(Respawn>0||Failed)return;
                    if(!HighRoute && Height>=ExitHeight && Abs(Along-BeamX)<=88){
                        HighRoute=true;
                        if((HighMask&StarIndex)==0){HighMask|=StarIndex;Score+=75;TrialPoints+=75;Burst(Effect.Chime);}
                    }
                    if(Sweeping && !Suppressed && Abs(Along-TrapU)<(Beat.Danger==Threat.Rush?48:54) &&
                        Height<(Beat.Danger==Threat.Crush?ExitHeight:Min(ExitHeight,72)))TrialHit();
                    if(Respawn>0||Failed)return;
                    if(Along>=PortalU){FinishPassage();return;}
                }
            }
            float distance=Abs(Along-PrevU);
            // Drive the swim stroke from displacement even while off the floor.
            TravelSpeed=Wet?Min(440,distance*60+Abs(Vy)*.34f):
                Ground<0 || Dash>0 || PlatformRide && Latched?0:Min(560,distance*60);
            if(Wet){
                Swim=1;Lean=Approach(Lean,Max(-.85f,Min(.85f,-Vy/460)),Step*5.6f);
                Stride=(Stride+Step*(2.7f+TravelSpeed*.015f))%(2*(float)PI);
            }
            if(TravelSpeed>10 && !Wet){
                float before=Stride;Stride=(Stride+distance*(float)PI/HeistRules.StepLength(TravelSpeed))%(float)(2*PI);
                if((int)(before/PI)!=(int)(Stride/PI) && FootTimer<=0){FootTimer=.09f;FootSide^=1;Burst(Effect.Step);}
            }
            Roll=Approach(Roll,Inverted!=0?180:0,Step*620);
            Gait=Approach(Gait,TravelSpeed>10?1:0,Step*15);
            TurnFace=Approach(TurnFace,Facing,Step*21);
            Slide=Approach(Slide,dy>.4f && !Wet && Ground>=0?1:0,Step*12);
            RunBlend=Approach(RunBlend,Min(1,TravelSpeed/425),Step*8);
            AirBlend=Approach(AirBlend,Ground<0?1:0,Step*15);
            FootLoad=Approach(FootLoad,Landing>0?Impact:0,Step*16);
            BoostBlend=Approach(BoostBlend,Dash>0?1:0,Step*19);
            History[Written++%History.Length]=Capture();
        }
    }
}
