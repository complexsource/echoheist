using System;
using static System.Math;

namespace EchoHeist
{
    public sealed partial class RunnerGame
    {
        // Public tick state is part of a suspended run. No frame time, RNG or
        // renderer hooks determine a strike, including on the replay server.
        public int WatchTicks,LockTicks,Deflections,Afterglow,LocksSeen;
        public float MarkX,MarkY;
        public bool Reflected,StoredGuard,Escaped,Exposed;
        public int Zone=>Evolved?Chapter.Region:(Level-1)/10;
        public int StageIndex=>Evolved?CampaignBook.Places[Level-1]:(Level-1)%10;
        public bool Sentinel=>RuleSet>=11 && !Map.Custom && !All;
        public bool Finale=>Evolved?Chapter.Boss:StageIndex==9 && !Map.Custom && RuleSet>=11;
        public int Armour=>Evolved && Finale?Min(3,Chapter.Rooms.Length-RoomsSolved):3-Min(3,Count*3/Gems.Length);
        public int Windup=>115-StageIndex*3-Mode*7-(Finale?(3-Armour)*5:0);
        public int AttackDelay=>(District?100-StageIndex*4:293-StageIndex*15)-Mode*6-(Finale?(3-Armour)*7:0);
        public bool WarningOnly=>StageIndex<2 || Mode==0 && StageIndex<5;
        // The locked footprint stays put. Only its countdown changes.
        public float RadiusX=>Zone==0?48:Zone==1?96:Zone==2?118:Zone==3?72:64;
        public float RadiusY=>Zone==0?120:Zone==1?96:Zone==2?58:Zone==3?95:78;
        public bool InMark(float x,float y){
            float a=Abs(x-MarkX)/RadiusX,b=Abs(y-MarkY)/RadiusY;
            return Zone==1?a*a+b*b<=1:Zone==3?a+b<=1:a<=1 && b<=1;
        }
        public static readonly string[] Wardens={"THE WATCH","LEVIATHAN","BRASS KING","NIGHTWING","THE MIRROR"};
        public static readonly string[] Evade={
            "Move out of the beam or cast Echo.",
            "Swim outside the pulse or ring a bell.",
            "Jump the blast or stay under coolant.",
            "Leap away or catch the vine.",
            "Change planes or escape your shadow."};
        public bool SafeFromMark=>Dash>0 || Hidden || Invincible>0 ||
            Zone==2 && Coolant>0 || Zone==3 && Grabbed ||
            Zone==4 && GateTime>0;
        void Battery(){
            LockTicks=0;WatchTicks=0;Afterglow=26;Reflected=true;Deflections++;Exposed=false;
            StoredGuard=true;
            Emit?.Invoke(Effect.Reflect,MarkX,MarkY);
        }
        // Resolve after both movement and contacts. No hits on a transfer,
        // protected spawn, newly won run, or the last crystal.
        void Watch(int casts){
            if(Afterglow>0)Afterglow--;
            if(!Sentinel || !District && (OnLink || Lift>=0 && !Ascending) || Transfer>0 || Respawn>0 || Failed || Won){
                LockTicks=WatchTicks=0;return;
            }
            if(LockTicks==0){
                if(Count==0 || ++WatchTicks<AttackDelay)return;
                WatchTicks=0;LocksSeen++;
                MarkX=X;MarkY=Y;Escaped=false;LockTicks=Windup;
                // The mirror targets an earlier pose. Backtracking is risky.
                if(Zone==4 && Written>=48){
                    var past=History[(Written-48)%History.Length];
                    MarkX=past.X;MarkY=past.Y;
                }
                Emit?.Invoke(Effect.Sight,MarkX,MarkY);
            }
            // Cast on the tell or lead a recorded double through the target.
            if(Replays!=casts || Echo>0 && InMark(EchoX,EchoY)){Battery();return;}
            if(!InMark(X,Y) && Zone!=4)Escaped=true;
            if(--LockTicks>0)return;
            if(InMark(X,Y) && SafeFromMark){Battery();return;}
            Reflected=false;Afterglow=16;
            Emit?.Invoke(Effect.Surge,MarkX,MarkY);
            if(Escaped || !InMark(X,Y)){Exposed=false;return;}
            if(!WarningOnly){
                if(StoredGuard){StoredGuard=false;Reflected=true;return;}
                if(!Exposed){Exposed=true;return;}
                DeathCause=7;Hurt(false);
            }
        }
    }
}
