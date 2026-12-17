using System;
using static System.Math;

namespace EchoHeist
{
    public sealed partial class Vault
    {
        public sealed partial class Chamber
        {
            public bool Rungs=>Hoist && Form!=5 && Form!=8;
            public bool Duct(int level)=>Form==8 || Form==1 && (level!=21 || Edited);
            public int Machine(int level)=>Form==2?Dock:Duct(level)?Mid:Wheel-40;
            public bool Crucible(int level,int count)=>!Edited && level==30 && Id==count-1;
        }
    }
    public sealed partial class RunnerGame
    {
        // All coordinates are measured from the entrance, even on mirrored decks.
        // Timers are simulation state, so the guide, ghost and verifier see the
        // same hazard phase, contact window and cooldown on every device.
        public bool InForge=>RuleSet>=10 && District && Room.World==2;
        public const int DoorTicks=21;
        public int DoorOpen;
        public float Coolant,Skid,Valve,Scanner,ChargeU,ChargeSpeed;
        public bool OnRungs,Fuse,Flashed;

        public bool Core=>Room.Crucible(Level,Map.Rooms.Length);
        public bool HasRungs=>Room.Rungs;
        public bool LowDuct=>Room.Duct(Level);
        public bool HasDrone=>Room.Form==0 || Room.Form==9 || Core;
        public bool HasValve=>Room.Form==2 || Room.Form==5 || Core;
        public bool NeedsFuse=>Room.Beast && (Room.Form==4 || Room.Form==7 || Room.Form==9);
        public bool FoundryReady=>Cooled && (!NeedsFuse || Fuse);
        public int Station=>Room.Machine(Level);
        public float CoolingWindow=>(Mode==0?1.15f:Mode==2?-.28f:0)+(Room.Form==0?3.6f:Room.Form==2?3.15f:2.25f);
        public bool HammerDown=>Room.Pulse && PulseLive && Coolant<=0;
        public bool HammerWarning=>Room.Pulse && (PulseWarning && Coolant<=0 || Coolant>0 && Coolant<.56f &&
            (PulsePhase+Coolant)%PulsePeriod<.86f);
        public float MagnetPull=>-86-137*(float)Sin(LocalTime*3.8);
        public bool Venting=>Cooled && Coolant<=0 && HasHeat;
        public bool HasHeat=>HasDrone || HasValve || Room.Form==6 || LowDuct;
        public bool GuardAlert=>Scanner>0 && ChargeSpeed==0;
        public bool DroneRange=>HasDrone && Abs(U-Station)<=151 && Ground==Room.Floor+2;
        public bool ForgeEchoCue=>InForge && !Cooled && (DroneRange && (!Core || Valve>=1) ||
            Room.Hoist && !HasRungs && !Powered && Ground==Room.Floor+1);
        void ResetFoundry(){
            Coolant=Skid=Valve=Scanner=ChargeSpeed=0;
            ChargeU=1450;DoorOpen=0;OnRungs=Fuse=Flashed=Cooled=false;
        }
        bool CycleDoor(){
            if(DoorOpen>0)DoorOpen--;
            if(Transfer<=0)return false;
            // Run into the airlock on the floor. Swap rooms only behind the
            // closed shutter. Control returns as soon as the new deck appears.
            float travel=Min(5,Max(0,1580-U));
            X+=travel*Room.Dir;
            Stride+=travel*(float)PI/Max(Span,1);
            RunBlend=Gait=Approach(Gait,travel>0?1:0,.14f);
            if(--Transfer==0){
                Section++;ReturnToCheckpoint();Invincible=.75f;Respawn=0;
                SavedRow=Section;DoorOpen=DoorTicks;Burst(Effect.Secure);
            }
            return true;
        }
        void Quench(){
            Cooled=true;Coolant=CoolingWindow;Flashed=false;
            Burst(Effect.Quench);
        }
        void FoundryControls(Vault.Chamber c,ref float u,float dy,bool cast,bool jump){
            Skid=Dec(Skid);Coolant=Dec(Coolant);
            if(Coolant>0 && Coolant<.65f && !Flashed){
                Flashed=true;if(u<1350)Burst(Effect.Vent);
            }
            int floor=c.Floor;
            if(c.Hoist && !Powered && !NeedsInlet && !HasRungs && Ground==floor+1 &&
               Echo>0 && EchoDeck==floor && Abs(c.At(EchoX)-c.Pad)<69){
                Powered=true;Burst(Effect.Lift);
            }
            if(HasRungs && !Powered && !NeedsInlet && !jump && Dash<=0 && grabLock<=0 &&
                Abs(u-c.Dock)<85 && dy<-.24f && Y>=c.Y-c.Rise && Y<=c.Y+1){
                OnRungs=true;
            }
            if(OnRungs && (jump || Dash>0)){
                OnRungs=false;grabLock=.17f;coyote=.11f;
                if(jump)Jump();
            }
            if(OnRungs){
                Ground=-1;Jumping=false;Vx=Vy=0;LastClimb=dy;
                u=Approach(u,c.Dock,Step*650);
                float height=c.Y-Y;
                float next=ClampHeight(height-dy*Step*301,c.Rise);
                Stride+=Abs(next-height)*(float)PI/39;
                if((int)(height/57)!=(int)(next/57))Burst(Effect.Rung);
                Y=c.Y-next;
                if(next>=c.Rise || next==0 && dy>.1f){
                    OnRungs=false;Ground=floor+1;Powered=next>0;HoistY=next;RestoreChambers();
                    if(Powered)Burst(Effect.Clank);
                }
            }
            LadderBlend=Approach(LadderBlend,OnRungs?1:0,Step*13);
            if(c.Hoist && Powered && HoistY<c.Rise){
                HoistY=Approach(HoistY,c.Rise,Step*266);RestoreChambers();
                if(Ground==floor+1)Y=c.Y-HoistY;
            }
            bool deck=Ground==floor+2;
            if(!Cooled && HasValve && Valve<1){
                if(Ground>=0 && Abs(u-Station)<96 && dy>.28f){
                    Valve=Min(1,Valve+Step*(Core?2.4f:3.65f));
                    if(Valve>=1){
                        if(Core)Burst(Effect.Clank);else Quench();
                    }
                }else Valve=Max(0,Valve-Step*.48f);
            }
            if(LowDuct && deck && !Cooled && Abs(u-Station)<122 && dy>.26f && Skid<=0){
                Skid=.49f;Dash=0;Facing=c.Dir;Burst(Effect.Skid);
            }
            Slide=Approach(Slide,Skid>0?1:0,Step*13);
            if(HasDrone && cast && DroneRange && (!Core || Valve>=1))Quench();
            // Emergency spray remains reachable on both sides of a timed vent.
            if(Cooled && HasHeat && cast && Coolant<.85f && u>880)Quench();
            if(!Cooled && deck && u>=c.Mid && !HasDrone && !HasValve && !LowDuct && c.Form!=6)
                Cooled=true;
        }
        static float ClampHeight(float height,float rise)=>Max(0,Min(height,rise));
        void FoundryLimits(Vault.Chamber c,ref float u){
            float left=Powered && HoistY>0?c.Dock-78:35;
            float right=1637;
            if(c.Hoist && HoistY<c.Rise)right=c.Dock+59;
            else if(!Cooled){
                if(LowDuct && Skid>0 && Ground==c.Floor+2 && u>=Station+65)Quench();
                if(c.Form==6 && Dash>0 && Facing==c.Dir && Abs(u-Station)<56)Quench();
                if(!Cooled){
                    if(LowDuct && Skid<=0)right=Station-93;
                    else if(HasValve && Valve<1)right=Station+67;
                    else if(c.Form==6)right=Station-32;
                    else right=1106+c.Offset;
                }
            }
            // Stop at the lip until the middle crystal is safe. There is no
            // return jump from the bottom of the high casting platforms.
            if(!Gems[Section*3+1].Taken)right=Min(right,1106+c.Offset);
            if(c.Hoist && HoistY>=c.Rise && U>1130+c.Offset && Y>c.Y-c.Rise+1)left=1132+c.Offset;
            if(u>right || u<left){Vx=0;Dash=0;u=Max(left,Min(right,u));}
        }
        bool FoundryDanger(Vault.Chamber c,float u,float speed){
            bool immune=Invincible>0 || Dash>0;
            if(HammerDown && PulsePhase<Step)Emit?.Invoke(Effect.Clank,c.At(c.HazardX),c.HazardY);
            if(!immune && (HammerDown && Abs(u-c.HazardX)<53 && Abs(Y-c.HazardY)<104 ||
                Venting && Abs(u-1268)<65 && Y>c.Y-93)){
                DeathCause=4;Hurt(false);return true;
            }
            if(!c.Beast)return false;
            if(StunTime>0)return false;
            float t=LocalTime*speed;
            EnemyY=c.Y;
            if(c.Form==7 || c.Form==9){
                // Ram telegraphs a lane, rushes, then reverses to its charger.
                if(ChargeSpeed==0 && Scanner==0 && u>995 && u<1575){
                    Scanner=c.Form==9?.55f:.76f;Emit?.Invoke(Effect.Charge,EnemyX,EnemyY-44);
                }
                if(Scanner>0){
                    Scanner=Dec(Scanner);
                    if(Scanner<=0)ChargeSpeed=-497*speed;
                }
                ChargeU+=Step*ChargeSpeed;
                if(ChargeU<1200){ChargeU=1200;ChargeSpeed=145*speed;}
                if(ChargeU>=1450){ChargeU=1450;ChargeSpeed=0;}
                EnemyX=c.At(ChargeU);
            }else{
                EnemyX=c.At(1350+97*(float)Sin(t*2.55));
                if(c.Form==8)EnemyY-=Max(0,(float)Sin(t*3.1))*128;
            }
            bool decoy=Echo>0 && Abs(EchoX-EnemyX)<72 && Abs(EchoY-EnemyY)<81;
            if(!decoy && (Abs(X-EnemyX)>62 || Abs(Y-EnemyY)>(Dash>0?112:81)))return false;
            if(decoy || Dash>0){
                StunTime=2.8f;Fuse=true;Scanner=ChargeSpeed=0;ChargeU=1450;
                if((Defeated&(1<<Section))==0){
                    Defeated|=1<<Section;Stuns++;Score+=100;if(decoy){Lures++;Score+=50;}
                }
                Emit?.Invoke(Effect.Strike,EnemyX,EnemyY-48);
            }else if(!immune){DeathCause=2;Hurt(false);return true;}
            return false;
        }
        string FoundryPrompt(){
            var c=Room;
            if(Venting && U<1334)return "Jump the flames or cast Echo to cool them.";
            if(CompletedRoom)return c.Dir>0?"Gate live. Run right.":"Gate live. Run left.";
            if(c.Gap && U<440)return AutoJump?"Run toward the gap for an assisted jump.":"Jump over the break in the belt.";
            if(c.Hoist && !Powered){
                if(HasRungs)return OnRungs?"Keep holding Up to reach the catwalk.":"Move to the yellow ladder. Hold Up to climb.";
                if(U<c.Dock-101)return "Run across violet. Stop on the lift.";
                if(Echo>0)return "Your Echo must cross violet while you ride.";
                return HasCrossing(c.Floor,c.At(c.Pad))?"Tap Echo on the lift to replay the violet switch.":"Return to violet, then tap Echo on the lift.";
            }
            if(!Cooled && HasValve && Valve<1)return "Hold Down at the wheel until it turns blue.";
            if(HammerDown && U<c.HazardX+54)return LowDuct?"Wait for the hood to rise, then slide.":"Wait for the press to rise, or dash through.";
            if(!Cooled && HasDrone)return EchoCooldown>0?"Stay by the drone until Echo recharges.":"Tap Echo beside the blue drone to cool the jets.";
            if(!Cooled && LowDuct)return HammerWarning?"Wait for green, then hold Down to slide.":"Hold Down beside the striped hood to slide.";
            if(!Cooled && c.Form==6)return "Dash through the magnetic coil.";
            if(U>=1090+c.Offset && !Gems[Section*3+1].Taken)return "Land on the catwalk for the middle crystal.";
            if(NeedsFuse && !Fuse)return GuardAlert?"Ram charging! Dash into it for the fuse.":"Dash into the red bot to power the gate.";
            if(Missing>=0 && U>c.At(Gems[Missing].X)+60)return c.Dir>0?"Return left for the crystal.":"Return right for the crystal.";
            if(c.Beast && StunTime<=0)return "Jump the sentry or dash to stun it.";
            return "Follow the crystals to the gate.";
        }
    }
}
