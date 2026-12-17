using System;

namespace EchoHeist
{
    public enum Gift { None,Speed,Leap,Guard,Veil,Lens,Pin,Anchor,Burst,Frost }
    public enum Threat { Clear,Scan,Sweep,Rush,Beam,Crush }
    public enum ActionKey { Jump,Anchor,Train,Sync,Lift,Lure,Push,Reverse,Stamp,Veil,Break,Ride,Rewind,Relay,Hound,Reflect,Dive,Resonate,Prism,Chord,Flood,Slide,Dash,Seed,Float,Mirror,Flip,Wave,Cool,Boil,Scout,DiveBird,Gale,Shadow,Eclipse }
    public readonly struct Beat {
        public readonly ActionKey Action;
        public readonly Threat Danger;
        public readonly Gift Power;
        public readonly string Name;
        public Beat(ActionKey action,Threat danger,Gift power,string name){
            Action=action;Danger=danger;Power=power;Name=name;
        }
    }
    public sealed class Chapter {
        public readonly int Id,Region,Target;
        public readonly bool Boss;
        public readonly Beat[] Rooms;
        public Chapter(int id,int region,int target,bool boss,params Beat[] rooms){
            Id=id;Region=region;Target=target;Boss=boss;Rooms=rooms;
        }
    }
    // IDs are append-only. Order within a district and finale status are metadata.
    public static class CampaignBook {
        public const int Revision=13;
        public static readonly string[] Gear={"","Slipstream","Petal leap","Guard shell","Light veil","Time lens","Gravity pin","Echo anchor","Current burst","Frost core"};
        public static readonly Chapter[] Entries={
            new Chapter(1,0,42,false,
                new Beat(ActionKey.Jump,Threat.Clear,Gift.Leap,"Balcony line")),
            new Chapter(2,0,52,false,
                new Beat(ActionKey.Anchor,Threat.Scan,Gift.Veil,"Night switch")),
            new Chapter(3,0,62,false,
                new Beat(ActionKey.Train,Threat.Sweep,Gift.Speed,"Last departure"),
                new Beat(ActionKey.Sync,Threat.Scan,Gift.Anchor,"Signal box")),
            new Chapter(4,0,71,false,
                new Beat(ActionKey.Lift,Threat.Sweep,Gift.Lens,"Freight lift"),
                new Beat(ActionKey.Lure,Threat.Rush,Gift.Guard,"Service bay")),
            new Chapter(5,0,76,false,
                new Beat(ActionKey.Push,Threat.Sweep,Gift.Speed,"Ice battery"),
                new Beat(ActionKey.Jump,Threat.Beam,Gift.Leap,"Frost arc")),
            new Chapter(6,0,84,false,
                new Beat(ActionKey.Reverse,Threat.Crush,Gift.Pin,"Belt controls"),
                new Beat(ActionKey.Stamp,Threat.Beam,Gift.Lens,"Drop forge")),
            new Chapter(7,0,94,false,
                new Beat(ActionKey.Veil,Threat.Scan,Gift.Veil,"Quiet steps"),
                new Beat(ActionKey.Lure,Threat.Beam,Gift.Anchor,"False alarm"),
                new Beat(ActionKey.Sync,Threat.Sweep,Gift.Speed,"Split shutter")),
            new Chapter(8,0,104,false,
                new Beat(ActionKey.Break,Threat.Crush,Gift.Guard,"Fault line"),
                new Beat(ActionKey.Ride,Threat.Rush,Gift.Leap,"Debris raft"),
                new Beat(ActionKey.Rewind,Threat.Beam,Gift.Lens,"Repair bay")),
            new Chapter(9,0,112,false,
                new Beat(ActionKey.Anchor,Threat.Sweep,Gift.Anchor,"West alarm"),
                new Beat(ActionKey.Relay,Threat.Scan,Gift.Veil,"East alarm"),
                new Beat(ActionKey.Train,Threat.Beam,Gift.Speed,"Last cable")),
            new Chapter(10,0,128,true,
                new Beat(ActionKey.Hound,Threat.Rush,Gift.Guard,"Watchdog"),
                new Beat(ActionKey.Sync,Threat.Scan,Gift.Anchor,"Twin alarms"),
                new Beat(ActionKey.Reflect,Threat.Beam,Gift.Lens,"The Watch")),
            new Chapter(11,1,34,false,
                new Beat(ActionKey.Dive,Threat.Clear,Gift.Burst,"Drift school"),
                new Beat(ActionKey.Resonate,Threat.Sweep,Gift.Anchor,"Pearl bell")),
            new Chapter(12,1,36,false,
                new Beat(ActionKey.Prism,Threat.Clear,Gift.Lens,"Pearl mirror"),
                new Beat(ActionKey.Lift,Threat.Scan,Gift.Burst,"Breathing pocket")),
            new Chapter(13,1,42,false,
                new Beat(ActionKey.Dive,Threat.Sweep,Gift.Burst,"Stone lip"),
                new Beat(ActionKey.Reverse,Threat.Rush,Gift.Speed,"Underflow"),
                new Beat(ActionKey.Ride,Threat.Clear,Gift.Leap,"Tidal lift")),
            new Chapter(14,1,46,false,
                new Beat(ActionKey.Resonate,Threat.Clear,Gift.Pin,"Shell call"),
                new Beat(ActionKey.Chord,Threat.Sweep,Gift.Anchor,"Second voice"),
                new Beat(ActionKey.Sync,Threat.Beam,Gift.Burst,"Confluence")),
            new Chapter(15,1,54,false,
                new Beat(ActionKey.Flood,Threat.Sweep,Gift.Burst,"Ballast"),
                new Beat(ActionKey.Train,Threat.Scan,Gift.Veil,"Sunken carriage"),
                new Beat(ActionKey.Slide,Threat.Beam,Gift.Speed,"Tunnel ribs"),
                new Beat(ActionKey.Dash,Threat.Sweep,Gift.Guard,"Tendril field")),
            new Chapter(16,1,57,false,
                new Beat(ActionKey.Lure,Threat.Rush,Gift.Anchor,"Manta lure"),
                new Beat(ActionKey.Dive,Threat.Scan,Gift.Veil,"Thin wake"),
                new Beat(ActionKey.Ride,Threat.Sweep,Gift.Burst,"Channel drift"),
                new Beat(ActionKey.Jump,Threat.Beam,Gift.Leap,"Reef cache")),
            new Chapter(17,1,65,false,
                new Beat(ActionKey.Lift,Threat.Clear,Gift.Burst,"Bubble well"),
                new Beat(ActionKey.Seed,Threat.Beam,Gift.Leap,"Coral nursery"),
                new Beat(ActionKey.Reverse,Threat.Sweep,Gift.Pin,"Sun shaft"),
                new Beat(ActionKey.Dive,Threat.Rush,Gift.Guard,"Kelp maze"),
                new Beat(ActionKey.Resonate,Threat.Scan,Gift.Veil,"Crown chamber")),
            new Chapter(18,1,69,false,
                new Beat(ActionKey.Anchor,Threat.Rush,Gift.Anchor,"Stone shelter"),
                new Beat(ActionKey.Float,Threat.Sweep,Gift.Burst,"Pressure buoy"),
                new Beat(ActionKey.Reverse,Threat.Beam,Gift.Pin,"Backwash"),
                new Beat(ActionKey.Dive,Threat.Beam,Gift.Burst,"Jet stream"),
                new Beat(ActionKey.Ride,Threat.Scan,Gift.Speed,"Surge crest")),
            new Chapter(19,1,83,false,
                new Beat(ActionKey.Mirror,Threat.Sweep,Gift.Lens,"False bubbles"),
                new Beat(ActionKey.Resonate,Threat.Rush,Gift.Anchor,"Sound wall"),
                new Beat(ActionKey.Dive,Threat.Scan,Gift.Burst,"Glass tunnel"),
                new Beat(ActionKey.Lure,Threat.Scan,Gift.Veil,"Ghost shoal"),
                new Beat(ActionKey.Chord,Threat.Beam,Gift.Pin,"Coral chorus"),
                new Beat(ActionKey.Flip,Threat.Sweep,Gift.Leap,"Surface breach")),
            new Chapter(20,1,100,true,
                new Beat(ActionKey.Dive,Threat.Rush,Gift.Burst,"Blue trench"),
                new Beat(ActionKey.Flood,Threat.Beam,Gift.Guard,"Abandoned hull"),
                new Beat(ActionKey.Resonate,Threat.Scan,Gift.Lens,"Deep call"),
                new Beat(ActionKey.Reverse,Threat.Crush,Gift.Pin,"Back channel"),
                new Beat(ActionKey.Wave,Threat.Sweep,Gift.Anchor,"Wreck breaker"),
                new Beat(ActionKey.Dive,Threat.Beam,Gift.Burst,"Breach"),
                new Beat(ActionKey.Chord,Threat.Rush,Gift.Lens,"Leviathan")),
            new Chapter(21,2,31,false,
                new Beat(ActionKey.Cool,Threat.Clear,Gift.Frost,"Service jet"),
                new Beat(ActionKey.Lift,Threat.Beam,Gift.Guard,"Pressure hatch")),
            new Chapter(22,2,32,false,
                new Beat(ActionKey.Jump,Threat.Clear,Gift.Leap,"Broken belt"),
                new Beat(ActionKey.Slide,Threat.Sweep,Gift.Speed,"Low baffle")),
            new Chapter(23,2,39,false,
                new Beat(ActionKey.Stamp,Threat.Clear,Gift.Lens,"Press timing"),
                new Beat(ActionKey.Push,Threat.Beam,Gift.Frost,"Hot ingot"),
                new Beat(ActionKey.Ride,Threat.Crush,Gift.Pin,"Molten channel")),
            new Chapter(24,2,46,false,
                new Beat(ActionKey.Lift,Threat.Sweep,Gift.Speed,"Ore cage"),
                new Beat(ActionKey.Anchor,Threat.Crush,Gift.Anchor,"Counterweight"),
                new Beat(ActionKey.Slide,Threat.Scan,Gift.Veil,"Venting duct")),
            new Chapter(25,2,51,false,
                new Beat(ActionKey.Lure,Threat.Scan,Gift.Anchor,"Charge rail"),
                new Beat(ActionKey.Dash,Threat.Rush,Gift.Guard,"Core theft"),
                new Beat(ActionKey.Relay,Threat.Beam,Gift.Frost,"Live outlet"),
                new Beat(ActionKey.Lift,Threat.Crush,Gift.Leap,"Maintenance lift")),
            new Chapter(26,2,55,false,
                new Beat(ActionKey.Chord,Threat.Clear,Gift.Lens,"Steam whistle"),
                new Beat(ActionKey.Lift,Threat.Crush,Gift.Frost,"Rising piston"),
                new Beat(ActionKey.Resonate,Threat.Beam,Gift.Anchor,"Silent vent"),
                new Beat(ActionKey.Ride,Threat.Rush,Gift.Speed,"Chimney")),
            new Chapter(27,2,62,false,
                new Beat(ActionKey.Reverse,Threat.Scan,Gift.Pin,"Change polarity"),
                new Beat(ActionKey.Push,Threat.Crush,Gift.Guard,"Iron shield"),
                new Beat(ActionKey.Ride,Threat.Beam,Gift.Lens,"Crane hook"),
                new Beat(ActionKey.Stamp,Threat.Rush,Gift.Frost,"Arc ground"),
                new Beat(ActionKey.Jump,Threat.Sweep,Gift.Leap,"Coil tower")),
            new Chapter(28,2,68,false,
                new Beat(ActionKey.Break,Threat.Rush,Gift.Guard,"Cracked wall"),
                new Beat(ActionKey.Slide,Threat.Crush,Gift.Speed,"Service pit"),
                new Beat(ActionKey.Lure,Threat.Beam,Gift.Anchor,"Ram return"),
                new Beat(ActionKey.Dash,Threat.Scan,Gift.Veil,"Anvil run"),
                new Beat(ActionKey.Cool,Threat.Sweep,Gift.Frost,"Hammer lock")),
            new Chapter(29,2,79,false,
                new Beat(ActionKey.Cool,Threat.Crush,Gift.Frost,"Coolant split"),
                new Beat(ActionKey.Reverse,Threat.Beam,Gift.Pin,"Mould switch"),
                new Beat(ActionKey.Stamp,Threat.Sweep,Gift.Lens,"Tool steel"),
                new Beat(ActionKey.Push,Threat.Rush,Gift.Speed,"Cast delivery"),
                new Beat(ActionKey.Lift,Threat.Scan,Gift.Veil,"Forklift"),
                new Beat(ActionKey.Sync,Threat.Beam,Gift.Anchor,"Twin valves")),
            new Chapter(30,2,104,true,
                new Beat(ActionKey.Stamp,Threat.Crush,Gift.Lens,"Blast cap"),
                new Beat(ActionKey.Dash,Threat.Rush,Gift.Guard,"Oxide shield"),
                new Beat(ActionKey.Reverse,Threat.Sweep,Gift.Pin,"Magnet recoil"),
                new Beat(ActionKey.Slide,Threat.Scan,Gift.Speed,"Steam shroud"),
                new Beat(ActionKey.Boil,Threat.Beam,Gift.Frost,"Brass armour"),
                new Beat(ActionKey.Break,Threat.Crush,Gift.Anchor,"Hammer fracture"),
                new Beat(ActionKey.Cool,Threat.Rush,Gift.Frost,"Brass King")),
            new Chapter(31,3,32,false,
                new Beat(ActionKey.Seed,Threat.Clear,Gift.Leap,"Seed flight"),
                new Beat(ActionKey.Jump,Threat.Clear,Gift.Speed,"Morning breeze")),
            new Chapter(32,3,37,false,
                new Beat(ActionKey.Lift,Threat.Clear,Gift.Leap,"Kite tail"),
                new Beat(ActionKey.Reverse,Threat.Sweep,Gift.Pin,"Wind vane")),
            new Chapter(33,3,44,false,
                new Beat(ActionKey.Anchor,Threat.Clear,Gift.Anchor,"Lantern wick"),
                new Beat(ActionKey.Jump,Threat.Sweep,Gift.Leap,"Long swing"),
                new Beat(ActionKey.Seed,Threat.Beam,Gift.Speed,"Tea light")),
            new Chapter(34,3,48,false,
                new Beat(ActionKey.Float,Threat.Beam,Gift.Leap,"Shade lily"),
                new Beat(ActionKey.Jump,Threat.Crush,Gift.Leap,"Twin petals"),
                new Beat(ActionKey.Ride,Threat.Sweep,Gift.Pin,"Falling leaf")),
            new Chapter(35,3,55,false,
                new Beat(ActionKey.Scout,Threat.Clear,Gift.Anchor,"Nest lookout"),
                new Beat(ActionKey.Lure,Threat.Scan,Gift.Veil,"False trail"),
                new Beat(ActionKey.Ride,Threat.Rush,Gift.Leap,"Green ferry"),
                new Beat(ActionKey.Jump,Threat.Scan,Gift.Speed,"High branch")),
            new Chapter(36,3,60,false,
                new Beat(ActionKey.Push,Threat.Sweep,Gift.Guard,"Seed sacks"),
                new Beat(ActionKey.Lift,Threat.Crush,Gift.Pin,"Stall hoist"),
                new Beat(ActionKey.Anchor,Threat.Beam,Gift.Anchor,"Lantern weight"),
                new Beat(ActionKey.Slide,Threat.Scan,Gift.Speed,"Silk awnings")),
            new Chapter(37,3,68,false,
                new Beat(ActionKey.Chord,Threat.Clear,Gift.Anchor,"First call"),
                new Beat(ActionKey.Resonate,Threat.Sweep,Gift.Lens,"Sun chime"),
                new Beat(ActionKey.Ride,Threat.Beam,Gift.Leap,"Pollen raft"),
                new Beat(ActionKey.Lift,Threat.Rush,Gift.Pin,"Clock tower"),
                new Beat(ActionKey.Sync,Threat.Scan,Gift.Veil,"Echo choir")),
            new Chapter(38,3,72,false,
                new Beat(ActionKey.Prism,Threat.Sweep,Gift.Lens,"Glass petal"),
                new Beat(ActionKey.Seed,Threat.Scan,Gift.Leap,"Hedge maze"),
                new Beat(ActionKey.Break,Threat.Rush,Gift.Guard,"Glass cutter"),
                new Beat(ActionKey.Slide,Threat.Beam,Gift.Speed,"Thorn fan"),
                new Beat(ActionKey.Reverse,Threat.Crush,Gift.Pin,"Sun tracker")),
            new Chapter(39,3,85,false,
                new Beat(ActionKey.DiveBird,Threat.Sweep,Gift.Anchor,"Seedpod"),
                new Beat(ActionKey.Lift,Threat.Rush,Gift.Leap,"Nest thermal"),
                new Beat(ActionKey.Veil,Threat.Scan,Gift.Veil,"Silent branch"),
                new Beat(ActionKey.Lure,Threat.Crush,Gift.Guard,"Decoy flight"),
                new Beat(ActionKey.Ride,Threat.Beam,Gift.Pin,"Thorn basket"),
                new Beat(ActionKey.Chord,Threat.Sweep,Gift.Lens,"Moon song")),
            new Chapter(40,3,108,true,
                new Beat(ActionKey.Lift,Threat.Beam,Gift.Leap,"Cloud stair"),
                new Beat(ActionKey.Scout,Threat.Scan,Gift.Veil,"Night watch"),
                new Beat(ActionKey.Ride,Threat.Rush,Gift.Pin,"Storm ferry"),
                new Beat(ActionKey.Prism,Threat.Sweep,Gift.Lens,"Temple mirror"),
                new Beat(ActionKey.DiveBird,Threat.Crush,Gift.Anchor,"Feather seal"),
                new Beat(ActionKey.Chord,Threat.Beam,Gift.Leap,"Reverse bells"),
                new Beat(ActionKey.Gale,Threat.Rush,Gift.Anchor,"Nightwing")),
            new Chapter(41,4,39,false,
                new Beat(ActionKey.Rewind,Threat.Clear,Gift.Lens,"Broken span"),
                new Beat(ActionKey.Ride,Threat.Sweep,Gift.Pin,"Return journey")),
            new Chapter(42,4,42,false,
                new Beat(ActionKey.Flip,Threat.Clear,Gift.Pin,"Moon gate"),
                new Beat(ActionKey.Push,Threat.Beam,Gift.Speed,"Sun weight")),
            new Chapter(43,4,52,false,
                new Beat(ActionKey.Ride,Threat.Clear,Gift.Pin,"Orbit rail"),
                new Beat(ActionKey.Train,Threat.Rush,Gift.Speed,"Inner ring"),
                new Beat(ActionKey.Slide,Threat.Sweep,Gift.Lens,"Minute hand")),
            new Chapter(44,4,56,false,
                new Beat(ActionKey.Mirror,Threat.Clear,Gift.Lens,"Afterimage"),
                new Beat(ActionKey.Shadow,Threat.Scan,Gift.Anchor,"Mirror latch"),
                new Beat(ActionKey.Sync,Threat.Sweep,Gift.Speed,"Mirror gate")),
            new Chapter(45,4,62,false,
                new Beat(ActionKey.Prism,Threat.Clear,Gift.Pin,"Starlight"),
                new Beat(ActionKey.Slide,Threat.Sweep,Gift.Lens,"Pendulum shelter"),
                new Beat(ActionKey.Prism,Threat.Beam,Gift.Guard,"North lens"),
                new Beat(ActionKey.Reflect,Threat.Scan,Gift.Anchor,"Star chart")),
            new Chapter(46,4,72,false,
                new Beat(ActionKey.Eclipse,Threat.Clear,Gift.Veil,"Sun cycle"),
                new Beat(ActionKey.Jump,Threat.Beam,Gift.Leap,"Cold stars"),
                new Beat(ActionKey.Veil,Threat.Rush,Gift.Veil,"Dark passage"),
                new Beat(ActionKey.Lift,Threat.Scan,Gift.Pin,"Lamplighter")),
            new Chapter(47,4,81,false,
                new Beat(ActionKey.Chord,Threat.Sweep,Gift.Anchor,"Solar code"),
                new Beat(ActionKey.Flip,Threat.Beam,Gift.Pin,"Lunar arch"),
                new Beat(ActionKey.Sync,Threat.Rush,Gift.Speed,"Double act"),
                new Beat(ActionKey.Mirror,Threat.Scan,Gift.Veil,"Crossed galleries"),
                new Beat(ActionKey.Shadow,Threat.Crush,Gift.Lens,"Conjunction")),
            new Chapter(48,4,90,false,
                new Beat(ActionKey.Break,Threat.Crush,Gift.Guard,"Clock fracture"),
                new Beat(ActionKey.Rewind,Threat.Beam,Gift.Lens,"Restore cog"),
                new Beat(ActionKey.Reverse,Threat.Rush,Gift.Speed,"Reverse train"),
                new Beat(ActionKey.Push,Threat.Scan,Gift.Pin,"Gear slot"),
                new Beat(ActionKey.Ride,Threat.Sweep,Gift.Leap,"Loose hand")),
            new Chapter(49,4,104,false,
                new Beat(ActionKey.Eclipse,Threat.Scan,Gift.Veil,"Keeper patrol"),
                new Beat(ActionKey.Flip,Threat.Sweep,Gift.Leap,"Spiral"),
                new Beat(ActionKey.Lift,Threat.Crush,Gift.Pin,"Gravity lock"),
                new Beat(ActionKey.Lure,Threat.Rush,Gift.Anchor,"Cut the weight"),
                new Beat(ActionKey.Ride,Threat.Beam,Gift.Lens,"Released lift"),
                new Beat(ActionKey.Slide,Threat.Crush,Gift.Speed,"Closing roof")),
            new Chapter(50,4,122,true,
                new Beat(ActionKey.Mirror,Threat.Beam,Gift.Anchor,"Teach the Mirror"),
                new Beat(ActionKey.Flip,Threat.Scan,Gift.Pin,"Opposite sky"),
                new Beat(ActionKey.Rewind,Threat.Crush,Gift.Lens,"Seventh hour"),
                new Beat(ActionKey.Eclipse,Threat.Sweep,Gift.Leap,"Black dawn"),
                new Beat(ActionKey.Shadow,Threat.Rush,Gift.Veil,"First seal"),
                new Beat(ActionKey.Reflect,Threat.Beam,Gift.Guard,"Broken hand"),
                new Beat(ActionKey.Sync,Threat.Crush,Gift.Anchor,"The Mirror"))
        };
        public static Chapter Get(int id)=>Entries[id-1];
        public static readonly int[] Places=new int[Entries.Length];
        public static readonly int[] Finals;
        public static readonly int[][] Groups;
        public static int StarTotal=>Entries.Length*3;
        public static int Goals=>Entries.Length*5;
        public static string RoomId(int id,int index)=>id+"."+(index+1);
        static CampaignBook(){
            int size=0;
            foreach(var row in Entries)size=Math.Max(size,row.Region+1);
            int[] counts=new int[size];Finals=new int[size];Groups=new int[size][];
            for(int j=0;j<size;j++)Finals[j]=-1;
            for(int i=0;i<Entries.Length;i++){
                var row=Entries[i];
                if(row.Id!=i+1 || row.Rooms.Length==0 || row.Rooms.Length>30 || row.Target<=0 || row.Target>160)
                    throw new InvalidOperationException("Invalid vault sequence");
                Places[i]=counts[row.Region]++;
                if(row.Boss){
                    if(Finals[row.Region]!=-1 || row.Rooms.Length<3)throw new InvalidOperationException("Invalid finale");
                    Finals[row.Region]=i;
                }
            }
            for(int j=0;j<size;j++)Groups[j]=new int[counts[j]];
            for(int n=0;n<Entries.Length;n++)Groups[Entries[n].Region][Places[n]]=n;
        }
    }
}
