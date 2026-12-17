using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Reflection;
using EchoHeist;
using static System.Math;

static class DistrictTests
{
    internal static RunnerGame Reload(RunnerGame g){
        // Match the public, mutable field contract of the Unity resume path.
        var copy=new RunnerGame(g.Level,g.Mode);
        var opts=new JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true};
        foreach(var f in typeof(RunnerGame).GetFields(BindingFlags.Public|BindingFlags.Instance)){
            if(f.IsInitOnly || f.Name=="Emit")continue;
            string data=JsonSerializer.Serialize(f.GetValue(g),f.FieldType,opts);
            f.SetValue(copy,JsonSerializer.Deserialize(data,f.FieldType,opts));
        }
        copy.RestoreDeck();
        return copy;
    }
    static void Safety(){
        int rooms=0,rides=0,covers=0;
        var old=new RunnerGame(1){RuleSet=7,Ascending=true};
        old.X=old.Exit;old.Ground=old.Map.Entry;old.Y=old.Deck[old.Ground].Y;
        old.Tick(0,-1,false,true,false);
        if(old.ZipTicks!=0)throw new Exception("Previous replay changed");
        foreach(int level in new[]{11,21,31,41,50}){
            var route=new VaultLayout{format=2,plan="jAb",pulses=1,patrols=2};
            var g=new RunnerGame(level,1,false,route);
            if(g.Map.Rooms.Length!=3 || !g.Room.Pulse || g.Room.Beast || g.Room.Form!=9 ||
               !g.Map.Rooms[1].Beast || g.Map.Rooms[1].Dir!=-1 || g.Map.Rooms[1].Pulse)throw new Exception("Edited crossing");
            route.pulses=8;
            try{new RunnerGame(level,1,false,route);throw new Exception("Mask overflow");}catch(ArgumentException){}
        }
        long used=0;
        for(int n=1;n<=10;n++){
            var g=new RunnerGame(n);
            if(g.Shelter>=0){
                g.Ground=g.Shelter;g.X=g.CoverX;g.Y=g.Deck[g.Ground].Y;
                g.Tick(0,1,false,false,true);
                if(!g.Hidden)throw new Exception("Shelter missing "+n);
                g.Tick(0,0,false,false,false);
                if(g.Hidden)throw new Exception("Stuck in shelter "+n);
                covers++;
            }
            g=new RunnerGame(n){Ascending=true};
            if(!g.HasCable){
                if(n!=1 && n!=2 && n!=8 && n!=10)throw new Exception("Lost skyline cable "+n);
                continue;
            }
            g.X=g.Exit;g.Ground=g.Map.Entry;g.Y=g.Deck[g.Ground].Y;
            for(int j=0;j<48;j++)g.Tick(0,-1,false,j==0,false);
            if(g.ZipTicks!=0 || g.X!=g.Map.Spine[0] || g.Ground!=g.Map.Entry || g.Dashes!=1)
                throw new Exception("Skyline cable "+n);
            rides++;
        }
        var rng=new Random(2901);
        for(int n=11;n<=50;n++){
            var g=new RunnerGame(n);
            foreach(var c in g.Map.Rooms){
                g.Inside=false;g.Section=c.Id;
                if(!g.Recover(true) || g.X!=c.At(92) || g.Y!=c.Y || g.Ground!=c.Floor || g.Grabbed ||
                   g.Inverted!=0 || g.HoistY!=0 || g.Written!=0)throw new Exception("Checkpoint "+Trace(g));
                rooms++;
                long start=GC.GetAllocatedBytesForCurrentThread();
                for(int j=0;j<1200;j++){
                    g.Tick(j%230<180?c.Dir:-c.Dir,rng.Next(-1,2),j%47==0,j%125==0,j%223==0,j%62<45);
                    if(!float.IsFinite(g.Y) || !(g.X>=34 && g.X<=1638) || g.Ground>=g.Deck.Length || g.Count>g.Gems.Length)
                        throw new Exception("Invalid state "+Trace(g));
                }
                used+=GC.GetAllocatedBytesForCurrentThread()-start;
            }
        }
        if(used!=0)throw new Exception("Tick memory "+used);
        Console.WriteLine($"PASS {covers} shelters, {rides} cable rides, {rooms} room recoveries, {rooms*1200} seeded stress frames, {used} bytes allocated in loops");
    }
    static string Trace(RunnerGame g)=>$"v{g.Level} r{g.Section} floor {g.Ground} u{g.U:F0} y{g.Y-g.Room.Y:F0} missing {g.Missing} t{g.Clock:F1} hit {g.DeathCause} {g.Prompt()}";
    public static void Validate(string[] guides){
        TideglassTests.Run();
        GardenTests.Verify(guides);
        FlowTests.Run(guides);
        var sparse=new HeistProfile{Best=new int[30],Unlocked=2};
        sparse.Best[10]=3456;
        if(!sparse.Valid || sparse.Best.Length!=150 || sparse.Best[10]!=3456 || sparse.Unlocked!=2)
            throw new Exception("Compact legacy save migration");
        var mixed=new HeistProfile{Best=new int[30]};
        mixed.Stars[49]=3;
        if(mixed.Valid)throw new Exception("Inconsistent legacy profile accepted");
        var profile=new HeistProfile{Stars=Enumerable.Repeat(3,10).ToArray(),Best=new int[30],Times=new int[30],
            Unlocked=10,Caches=1023,Contracts=1023,Credits=177};
        profile.Best[29]=999;
        if(!profile.Valid || profile.Unlocked!=11 || profile.Best[29]!=999 || profile.Credits!=177 ||
            !profile.Own(5,3) || profile.Perfect || profile.Next!=11)throw new Exception("10-vault profile migration");
        if(Vault.Names.Distinct().Count()!=50 || guides.Distinct().Count()!=50)throw new Exception("Duplicate guide or vault");
        int fails=0;
        for(int n=11;n<=Vault.Count;n++)for(int m=0;m<3;m++){
            var tape=m==1?guides[n-1]:DistrictGuide.Record(n,m);
            if(tape==null){Console.WriteLine("No route for mode "+m);fails++;continue;}
            int[] input=new int[HeistRules.TapeLimit];int length=HeistRules.Decode(tape,input);
            var g=new RunnerGame(n,m);
            int branches=0;RunnerGame resumed=null;
            for(int i=0;i<length;i++){
                if(g.Won || g.Failed)throw new Exception("Extra frames "+Trace(g));
                if(i==length/2)resumed=Reload(g);
                HeistRules.Apply(g,input[i]);branches|=1<<g.Section;
                if(resumed!=null){
                    HeistRules.Apply(resumed,input[i]);
                    if(resumed.X!=g.X || resumed.Y!=g.Y || resumed.Score!=g.Score || resumed.Won!=g.Won)
                        throw new Exception("Resume divergence "+Trace(g));
                }
            }
            if(!g.Open||!g.Won||g.Hits!=0||g.Stars!=3||!HeistProfile.Mission(g)||!g.Secret||
               branches!=(1<<g.Map.Rooms.Length)-1||g.ReceiptTotal!=g.Score)throw new Exception(Trace(g));
            profile.Record(g);
            int credits=profile.Credits,medals=profile.Medals;
            profile.Record(g);
            if(!profile.Valid||credits+15*HeistProfile.Bits(profile.Medals^medals)!=profile.Credits || profile.Best[HeistProfile.Slot(m,n-1)]!=g.Score)
                throw new Exception("Reward, record or mask error "+Trace(g));
        }
        if(fails!=0||!profile.Perfect||profile.Total!=150||profile.Progress!=250||profile.Next!=50||profile.Best[29]!=999)
            throw new Exception(fails+" missing difficulty paths or mastery error");
        Safety();
        Console.WriteLine("PASS 120 district routes across all difficulties, old profile upgrade, receipts and all 250 objectives");
    }
    public static void Generate(){
        var path="game/Assets/Runner/Resources/HeistRoutes.txt";
        var lines=File.ReadAllLines(path).Take(10).ToList();
        for(int n=11;n<=Vault.Count;n++)lines.Add(DistrictGuide.Record(n,1));
        if(lines.Any(string.IsNullOrEmpty))throw new Exception("Routes incomplete");
        File.WriteAllText(path,string.Join("\n",lines)+"\n");
        Console.WriteLine("Recorded "+lines.Count+" verified plays.");
    }
    public static void GenerateGardens(){
        var path="game/Assets/Runner/Resources/HeistRoutes.txt";
        var lines=File.ReadAllLines(path).ToList();
        for(int n=31;n<=40;n++)lines[n-1]=DistrictGuide.Record(n,1);
        if(lines.Any(string.IsNullOrEmpty))throw new Exception("Routes incomplete");
        File.WriteAllText(path,string.Join("\n",lines)+"\n");
        Console.WriteLine("Recorded "+lines.Count+" verified plays.");
    }
}
