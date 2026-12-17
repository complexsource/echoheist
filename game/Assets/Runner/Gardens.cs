using System;
using static System.Math;

namespace EchoHeist
{
    public sealed partial class RunnerGame
    {
        // Only authored crossings use these objectives. Edited plans and stored
        // ghosts retain the rules with which their routes were recorded.
        public bool Garden=>RuleSet>=12 && Zone==3 && District && !Room.Edited;
        public int Ferry;
        public bool Skiff=>Garden && (Room.Form==4 || Room.Form==8);
        public bool Stem=>Garden && (Room.Form==6 || Room.Form==9);
        public float Perch=>GardenFloor-81;
        public float SkiffU=>Room.Spring+31+(Room.Mid-110-Room.Spring-31)*Voyage;
        public float Voyage=>.5f-.5f*(float)Cos(PI*Ferry/98f);
        public float SkiffY=>Room.Y-Room.Rise*Voyage-(Room.Form==8?158:44)*(float)Sin(PI*Voyage);
        public int SwingTicks,Notes,LeafTicks,WindTicks,DiveTicks;
        public float ReachU,ReachY,ClimbHeight,Sway,Pull,WingU,WingY;
        public bool LeapQueued,PetalStep,Seeded;
        public bool BloomReady=>Garden && Transfer==0 && Room.Vine && !Released && !Grabbed &&
            Gems[Section*3+1].Taken && Ground==Room.Floor+1;
        public bool Temple=>Garden && Level==40 && Section==Map.Rooms.Length-1;
        public bool HighBell=>Garden && (Room.Form==6 || Room.Form==9 || Temple);
        public bool LowBell=>Garden && (Room.Form==8 || Room.Form==9 || Temple);
        public bool NeedHigh=>HighBell && (Notes&1)==0 && (!Temple || (Notes&2)!=0);
        public bool NeedLow=>LowBell && (Notes&2)==0 && (!HighBell || Temple || (Notes&1)!=0);
        public bool BellDone=>!NeedHigh && !NeedLow;
        public bool LaunchWindow=>Garden && Grabbed && BellDone && U>=1136;
        public bool Lantern=>Garden && Room.Form==5;
        public bool Orchard=>Garden && Room.Form==7;
        public bool Kite=>Garden && Room.Form==1 && Level!=31;
        public bool NeedsPetals=>(Kite || Lantern) && !Seeded;
        public bool Lotus=>Garden && Room.Form==3;
        public bool PoweredFlower=>Garden && (Kite || Lantern || Lotus) && Seeded;
        public bool ThornOpen=>Garden && (Seeded || StunTime>0 && Orchard);
        public bool Thorns=>Garden && Room.Pulse && !Grabbed && !ThornOpen && PulseLive;
        public bool Diving=>Garden && (Room.Form==8 || Room.Form==9 || Temple);
        public bool InGust=>Garden && (Kite || Room.Form==4 || Room.Form>=7) && U>365 && U<607;
        public bool WingWarning=>Diving && DiveTicks>24;
        public float Tether=>Min(1,SwingTicks/12f);
        public float GardenFloor=>Room.Y-Room.Rise;
        public bool BloomReach=>Garden && Ground<0 && !Grabbed && !Released && Room.Vine &&
            Abs(U-Room.Mid)<175 && Y<GardenFloor+24 && Vy>=0;

        void ResetGarden(){
            Ferry=SwingTicks=Notes=LeafTicks=WindTicks=DiveTicks=0;OnRungs=false;
            ReachU=ReachY=ClimbHeight=Sway=Pull=WingU=WingY=0;
            LeapQueued=PetalStep=Seeded=false;
        }
        string GardenPrompt(){
            if(Grabbed){
                if(NeedHigh)return "Hold Up to climb and ring the sun bell.";
                if(NeedLow)return "Pull Down to ring the moon bell.";
                if(LeapQueued)return "Jump queued. Launching at the gold arc.";
                return LaunchWindow?"Jump now. Steer toward the gate.":"Tap Jump to launch on the next gold arc.";
            }
            if(WingWarning)return "Move off the target or dash through the owl.";
            if(Stem && !Grabbed && U<Room.Mid-155)return OnRungs?"Keep climbing or jump off toward the island.":Ground==Room.Floor+3?"Run on the high branch to the centre flower.":"Push Up at the striped stem to climb.";
            if(Skiff && Ground==Room.Floor+3)return "Ride the scarab. Jump to dodge a dive.";
            if(Skiff && Ground==Room.Floor)return "Walk onto the green scarab to cross.";
            if(Kite && !Seeded && Ground==Room.Floor)return "Run over the bloom, then hold Jump in the petals.";
            if(U<Room.Spring+50 && Ground==Room.Floor)return "Run over the pink bloom. Hold Jump to glide.";
            if(InGust && Kite && !Seeded)return "Hold Jump in the rising petals to charge the kite.";
            if(!Gems[Section*3+1].Taken)return "Land on the centre flower for the crystal.";
            if(Kite && !Seeded)return "Hold Jump to raise the leaf bridge.";
            if(Lantern && !Seeded && Ground==Room.Floor+1)return "Hold Down to close the thorns and lift the bridge.";
            if(Room.Vine && !Released){
                if(!BloomReady)return "Land on the violet bloom to catch the vine.";
                if(EchoCooldown>0)return "Stay on the bloom. Echo is recharging.";
                return "Tap violet Echo to catch the vine.";
            }
            if(Lotus && PetalStep)return "Tap Jump again for a second leap.";
            if(Lotus && Ground==Room.Floor+1)return "Jump from the fading lotus. Jump again in the air.";
            if(Room.Pulse && !ThornOpen && U<Room.HazardX+42)
                return Orchard?"Dash through the glass bud to shatter it.":"Dash through the red thorns or wait for blue.";
            if(U>1450 && Missing>=0)return Room.Dir>0?"Return left for the marked crystal.":"Return right for the marked crystal.";
            if(CompletedRoom)return Room.Dir>0?"Enter the gate on the right.":"Enter the gate on the left.";
            return PoweredFlower?"Cross the leaf bridge to the gate.":"Jump and glide to the gate.";
        }
        void OpenPetals(){
            if(Seeded)return;
            Seeded=true;Burst(Effect.Chime);
        }
        // The fourth deck was unused in vine chambers. Rebuild it from public
        // tick state on load, never from a visual transform or wall clock.
        void RestoreBranch(){
            if(!Stem && !Skiff)return;
            var c=Room;
            float x=c.At(Skiff?SkiffU:(c.Spring+c.Mid-95)*.5f);
            float half=Skiff?99:(c.Mid-95-c.Spring)*.5f+45;
            Deck[c.Floor+3]=new Floor(x-half,x+half,Skiff?SkiffY:Perch);
        }
        void BranchInput(Vault.Chamber c,ref float u,float dy,bool jump,ref float belt){
            RestoreBranch();
            int branch=c.Floor+3;
            if(Skiff){
                // A rider who jumps back to the dock can board again.
                if(Ground==c.Floor && Ferry>0){Ferry=0;RestoreBranch();}
                if(Ground==c.Floor && u>=c.Spring-13 && !NeedsInlet && Ferry==0){
                    Ground=branch;Burst(Effect.Pluck);
                }
                if(Ferry<98 && (Ground==branch || Ferry>0)){
                    float before=SkiffU;
                    Ferry++;RestoreBranch();
                    if(Ground==branch){
                        u+=SkiffU-before;Y=SkiffY;belt=(SkiffU-before)*c.Dir/Step;
                        if(Ferry==98){Ground=c.Floor+1;Burst(Effect.Chime);}
                    }
                }
                return;
            }
            if(!OnRungs && dy<-.26f && !NeedsInlet && !jump && grabLock<=0 && Dash<=0 &&
               Abs(u-c.Spring)<78 && Y>=Perch+6 && Y<=c.Y+42){
                OnRungs=true;Ground=-1;Vx=Vy=0;Glide=0;Burst(Effect.Pluck);
            }
            if(OnRungs && (jump || Dash>0)){
                OnRungs=false;grabLock=.23f;coyote=.12f;
            }
            if(OnRungs){
                u=Approach(u,c.Spring,Step*475);
                float before=Y;
                Y=Max(Perch,Min(c.Y,Y+dy*Step*312));
                Stride+=Abs(Y-before)*(float)PI/44;
                if((int)((c.Y-before)/51)!=(int)((c.Y-Y)/51))Burst(Effect.Rung);
                if(Y<=Perch || Y>=c.Y && dy>0){
                    Ground=Y<=Perch?branch:c.Floor;OnRungs=false;grabLock=.17f;
                }
            }
            LadderBlend=Approach(LadderBlend,OnRungs?1:0,.15f);
        }
        void GardenInput(Vault.Chamber c,ref float u,float dy,bool jump,bool held,bool cast,ref float belt){
            if(Skiff || Stem)BranchInput(c,ref u,dy,jump,ref belt);
            if(!Grabbed){
                Sway=Approach(Sway,0,.11f);
                Pull=Approach(Pull,0,.18f);
            }
            if(WindTicks>0)WindTicks--;
            if(Kite && !Seeded){
                if(held && (InGust && Ground<0 || Ground==c.Floor+1 || LeafTicks>0 && u>=c.Mid-170)){
                    if(++LeafTicks>=9)OpenPetals();
                }else LeafTicks=Max(0,LeafTicks-1);
            }
            if(Lantern && !Seeded && Ground==c.Floor+1){
                LeafTicks=dy>.26f?LeafTicks+1:Max(0,LeafTicks-2);
                if(LeafTicks>=12)OpenPetals();
            }
            if(Lotus){
                if(Ground==c.Floor+1)PetalStep=true;
                if(PetalStep && Ground<0 && jumpBuffer>0 && Vy>-400){
                    Vy=-562;Dash=0;Jumps++;Jumping=true;jumpBuffer=coyote=0;
                    PetalStep=false;Burst(Effect.Petal);
                }
                if(Ground>=0 && Ground!=c.Floor+1)PetalStep=false;
            }
            // Cast during the approach or on the island. The vine grows to the
            // courier; no dependency on the phase of a distant swinging hook.
            if(cast && c.Vine && !Released && !Grabbed)GripBuffer=84;
            else GripBuffer=Max(0,GripBuffer-1);
            if(BloomReady && GripBuffer>0){
                Grabbed=true;GripBuffer=0;Ground=-1;Dash=Vy=Vx=0;
                ReachU=u;ReachY=Y;SwingTicks=0;VineTime=6;
                Facing=c.Dir;LeapQueued=false;jumpBuffer=coyote=0;Landing=Glide=0;
                Burst(Effect.Blossom);
            }
            if(!Grabbed)return;
            int age=++SwingTicks;
            VineTime=Max(.6f,VineTime);
            if(jump && age>1)LeapQueued=true;
            jumpBuffer=coyote=0;
            // Ease from the actual grip point into an arc. Follow-up swings use
            // a constant radius. The free hand and legs follow rope travel.
            const int reach=11,half=65;
            int swing=Max(0,age-reach);
            float t=(float)Cos(PI*(swing%(half*2))/half);
            float start=Min(1,swing/(float)half);
            float centre=(ReachU+1316)*.5f;
            float oldHeight=ClimbHeight;
            if(age>reach && Abs(dy)>.24f)
                ClimbHeight=Max(-52,Min(96,ClimbHeight-dy*Step*236));
            if((int)(oldHeight/32)!=(int)(ClimbHeight/32))Burst(Effect.Rung);
            Pull=Approach(Pull,oldHeight==ClimbHeight?0:(float)Sin(ClimbHeight*.082f),.2f);
            Sway=Approach(Sway,-t,.08f);
            u=centre-(centre-ReachU)*t;
            float height=ReachY-(1-t)*21-38*(1-t*t)-ClimbHeight;
            Y=Min(GardenFloor+Max(0,u-c.Mid-130)*.28f,height);
            if(NeedHigh && ClimbHeight>=72){Notes|=1;Burst(Effect.Chime);}
            else if(NeedLow && ClimbHeight<=-34){Notes|=2;Burst(Effect.Chime);}
            if(age==reach)Burst(Effect.Pluck);
            if(LeapQueued && BellDone && u>=1136){
                // An intentional jump always works, even on the return arc.
                Released=Jumping=true;Grabbed=LeapQueued=false;VineTime=0;
                Vy=-455;Vx=c.Dir*(400+65*(float)Sin(start*PI));Facing=c.Dir;
                Jumps++;WindTicks=42;Burst(Effect.Jump);
            }
        }
        float PetalWind(float u){
            if(Ground>=0)return 0;
            if(Room.Form==6 && u<Room.Mid)return Room.Dir*(-37+44*(float)Sin(LocalTime*3.4));
            if(Kite && Seeded && u<Room.Mid-90)return Room.Dir*152;
            return 0;
        }
        void GardenEnemy(Vault.Chamber c,float speed,bool lured){
            if(StunTime>0){DiveTicks=0;return;}
            float u=c.At(EnemyX),t=LocalTime*speed;
            if(Diving){
                // Mark a single point. The talons cannot steer during a dive.
                if(DiveTicks==0 && U>448 && U<1390 && !Grabbed){
                    DiveTicks=Mode==0?91:Mode==1?79:69;
                    WingU=lured?c.At(EchoX):U;WingY=lured?EchoY:Y;
                    Emit?.Invoke(Effect.Swoop,c.At(WingU),WingY-58);
                }
                if(DiveTicks>0 && DiveTicks<=24){
                    EnemyX=c.At(u+(WingU-u)/DiveTicks);
                    EnemyY+=(WingY-EnemyY)/DiveTicks;
                    if(--DiveTicks==0)DiveTicks=-106;
                    return;
                }
                if(DiveTicks>0)DiveTicks--;
                else if(DiveTicks<0)DiveTicks++;
            }
            float nest=c.Form==4?1010:1250;
            float target=Diving && DiveTicks>0?WingU:lured?c.At(EchoX):nest+183*(float)Cos(2.8*t);
            float high=Diving?c.Y-440:c.Y-272+104*(float)Sin(t*3.1);
            EnemyX=c.At(Approach(u,target,Step*speed*(Diving?490:332)));
            EnemyY=Approach(EnemyY,lured && !Diving?EchoY:high,Step*speed*365);
        }
    }
}
