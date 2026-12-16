using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Reflection;
using EchoHeist;
using static System.Math;

static class DistrictTests
{
    // Generate honest controller input. This recorder has no access to Unity,
    // checkpoints, debug commands or any method that can advance a goal.
    static int Pilot(RunnerGame g,int delay){
        var c=g.Room;
        float u=g.U, dx=1,dy=0;
        int cmd=0;bool hold=false;
        float brake(float t)=>Clamp((t-u)/46,-1f,1f);
        bool active=g.Level!=18 && g.Dash<=0 && g.DashCooldown<=0;
        if(c.Floor==g.Map.CacheDeck && !g.Secret)return HeistRules.Pack(-c.Dir,0,0,false);
        if(g.Transfer>0 || g.LocalTime<delay*.05f && g.LocalTime>0)return HeistRules.Pack(0,0,0,false);
        switch(c.World){
        case 1:
            int j=0;
            while(j<3 && g.Gems[g.Section*3+j].Taken && (!g.Bell(j)||(g.RungBells&(1<<j))!=0))j++;
            int tx=j==3?1580:c.Node(j), ty=j==3?c.Y:c.Y-c.Depth(j);
            if(j==2 && c.Form==7 && u<c.HazardX+70)ty=c.Y-358;
            if(j==1 && u<576 && c.Form>0)ty=c.Depth(0)>c.Depth(1)?Min(ty,c.Y-253):Max(ty,c.Y-181);
            dx=brake(tx);dy=Clamp((ty-g.Y)/51,-1f,1f);
            if(j<3 && g.Bell(j) && Abs(g.Y-ty)<85 && Abs(u-tx)<85 && g.EchoCooldown<=0)cmd=4;
            if(c.Pulse && u>976 && u<1088 && active && c.Form!=7 && dx>.6f)cmd=2;
            if(c.Beast && active && c.Form!=7 && Abs(g.X-g.EnemyX)<140 && Abs(g.Y-g.EnemyY)<142 && dx>.7f)cmd=2;
            break;
        case 2:
            if(c.Gap && u>=234 && u<321 && g.Ground==c.Floor){cmd=1;hold=true;}
            if(c.Hoist && g.HoistY<c.Rise){
                dx=brake(c.Dock);if(g.Ground==c.Floor+1 && !g.Powered && Abs(u-c.Dock)<28 && g.EchoCooldown<=0)cmd=4;
            }else if(!g.Cooled){
                dx=brake(c.Wheel);if(Abs(u-c.Wheel)<60)dy=1;
                if(c.Pulse && active && u>=c.HazardX-104 && u<c.HazardX)cmd=2;
            }
            if(c.Beast && u>1140 && active && c.At(g.EnemyX)>u && c.At(g.EnemyX)-u<106)cmd=2;
            break;
        case 3:
            if(!g.Gems[g.Section*3+1].Taken){
                dx=brake(c.Mid);hold=g.Ground<0 && u<c.Mid-98;
            }else if(c.Vine && !g.Released){
                dx=brake(c.Mid+80);
                if(g.Grabbed){
                    dx=1;
                    if(c.VineU(g.LocalTime)>1210-(delay%5)*26){cmd=1;hold=true;}
                }else if(g.VineTime<=0)cmd=4;
                else dy=-1;
            }else{
                if(!c.Vine && g.Ground==c.Floor+1 && u>c.Mid+43)cmd=1;
                hold=true;
            }
            if(c.Pulse && g.Ground<0 && !g.Grabbed && u>c.HazardX-144 && u<c.HazardX && active && cmd==0 && delay%2==1)cmd=2;
            if(c.Beast && g.Ground<0 && u>1000 && !g.Grabbed && cmd==0 && active && Abs(g.X-g.EnemyX)<124)cmd=2;
            break;
        case 4:
            if(c.LowerBridge && u>227 && u<330+c.Offset && g.Echo<=0)cmd=4;
            if(c.Flip && !g.Over){
                if(g.Inverted==0){
                    dx=brake(c.Mid);if(Abs(c.Mid-u)<39 && g.Gems[g.Section*3+1].Taken)dy=-1;
                }else if(g.Ground<0)dx=0;
                else if(c.UpperBridge && g.Echo<1.1f && u<=951){
                    dx=0;if(g.EchoCooldown<=0)cmd=4;
                }else if(u>=1260){dy=1;dx=0;}
                else if(c.Pulse && active && u>=956 && u<1172)cmd=2;
            }
            break;
        }
        return HeistRules.Pack(dx*c.Dir,dy,cmd,hold);
    }
    static RunnerGame Reload(RunnerGame g){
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
            g=new RunnerGame(n){Ascending=true};g.X=g.Exit;g.Ground=g.Map.Entry;g.Y=g.Deck[g.Ground].Y;
            for(int j=0;j<48;j++)g.Tick(0,-1,false,j==0,false);
            if(g.ZipTicks!=0 || g.X!=g.Map.Spine[0] || g.Ground!=g.Map.Entry || g.Dashes!=1)
                throw new Exception("Skyline cable "+n);
            rides++;
        }
        var rng=new Random(2901);
        for(int n=11;n<=50;n++){
            var g=new RunnerGame(n);
            foreach(var c in g.Map.Rooms){
                g.Section=c.Id;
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
    static string Record(int level,int mode){
        int[] input=new int[HeistRules.TapeLimit];string reason="";
        var delays=new int[8];
        for(int retry=0;retry<240;retry++){
            var g=new RunnerGame(level,mode);
            int i=0;
            while(!g.Won && !g.Failed && g.Hits==0 && g.Clock<g.Deadline && i<input.Length){
                int step=Pilot(g,delays[g.Section]);input[i++]=step;HeistRules.Apply(g,step);
            }
            if(g.Won && g.Stars==3 && g.Secret && HeistProfile.Mission(g) && g.Score==g.ReceiptTotal)
                return HeistRules.Encode(input,i);
            if(retry==0)reason=Trace(g);
            if(++delays[g.Section]>48)break;
        }
        Console.WriteLine(reason);return null;
    }
    public static void Validate(string[] guides){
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
            var tape=m==1?guides[n-1]:Record(n,m);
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
        for(int n=11;n<=Vault.Count;n++)lines.Add(Record(n,1));
        if(lines.Any(string.IsNullOrEmpty))throw new Exception("Routes incomplete");
        File.WriteAllText(path,string.Join("\n",lines)+"\n");
        Console.WriteLine("Recorded "+lines.Count+" verified plays.");
    }
}
