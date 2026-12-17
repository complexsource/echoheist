using System;
using EchoHeist;
using static System.Math;

static class TideglassTests
{
    static void Check(bool ok,string title){
        if(!ok)throw new Exception("Tideglass: "+title);
    }
    static RunnerGame Room(char plan,bool jelly=false,bool ray=false){
        return new RunnerGame(11,1,false,new VaultLayout{
            format=2,plan=plan.ToString(),pulses=jelly?1:0,patrols=ray?1:0});
    }
    static void Tick(RunnerGame g,ref HeistRules.SwimControl pad,float x=0,float y=0,int cmd=0,bool held=false){
        HeistRules.Apply(g,pad.Sample(g,x,y,cmd,held));
    }
    public static void Run(){
        var g=new RunnerGame(11);
        var pad=new HeistRules.SwimControl();
        Check(g.InBay && g.Swim==1 && !new RunnerGame(21).InBay,"spawn pose and scope");
        Check(HeistRules.SwimControl.Pressure(.1f)==0 && HeistRules.SwimControl.Pressure(.9f)==1,"thumb travel");
        for(int n=0;n<90;n++)Tick(g,ref pad);
        Check(!g.Playing && g.Clock==0,"idle must not start the countdown");
        float floor=g.Y;
        for(int n=0;n<50;n++)Tick(g,ref pad,cmd:n==0?1:0);
        Check(floor-g.Y>36 && floor-g.Y<125 && g.Vy==0,"tap stroke and neutral buoyancy");
        for(int n=0;n<38;n++)Tick(g,ref pad,held:true);
        Check(g.Lean<-.9f && g.RunBlend>.9f && g.Y<floor-240,"vertical swim pose");
        for(int n=0;n<50;n++)Tick(g,ref pad,held:true);
        Check(g.Y==floor-482 && g.RunBlend<.05f,"ceiling stops the stroke");
        for(int n=0;n<21;n++)Tick(g,ref pad,y:1,held:true);
        Check(g.Y>floor-420 && g.Lean>.85f,"manual dive overrides rise");
        Tick(g,ref pad,cmd:4);
        Check(g.Double.Swim==1 && g.Double.Facing==1,"underwater Echo pose");
        for(int n=0;n<60;n++)Tick(g,ref pad);
        Check(g.RunBlend<.001f && Abs(g.Lean)<.001f,"settle to tread");
        foreach(char form in "bBcCdDeEfFgGhHiIjJ"){
            foreach(int direction in new[]{-1,1}){
                g=Room(form);pad=default;
                var c=g.Room;
                if(c.Twin)g.RungBells=1; // The reef sits beyond the first lock.
                // Start just inside the blocked depth on each side of each formation.
                g.X=c.At(514-90*direction);
                g.Y=c.ReefLip+(c.LowReef?66:-66);
                for(int n=0;n<80;n++)Tick(g,ref pad,c.Dir*direction);
                Check((g.U-514)*direction>60,"reefs in both directions "+form+" / "+direction);
            }
        }
        g=Room('A');pad=default;
        g.X=g.Room.At(g.Room.Mid);g.Y=g.Room.Y-g.Room.Depth(1);
        Check(g.BellInReach,"mirrored bell");
        for(int n=0;n<45;n++)Tick(g,ref pad,-1);
        Check(g.U==g.Room.Mid+153 && g.BellInReach && g.RunBlend<.05f,"aligned barrier must remain operable");
        for(int n=0;n<25;n++)Tick(g,ref pad,1);
        Check(g.BellInReach,"swim back into sonar radius");
        Tick(g,ref pad,cmd:4);
        Check(g.RungBells==2 && !g.BellInReach,"sonar unlock");
        g=Room('b',jelly:true);pad=default;
        g.RungBells=2;
        g.X=g.Room.At(g.Room.HazardX);g.Y=g.Room.HazardY;
        g.LocalTime=g.PulsePeriod-.37f-.42f;
        Check(g.PulseWarning && !g.PulseLive,"advance warning");
        for(int n=0;n<18;n++)Tick(g,ref pad,held:false,cmd:n==0?4:0);
        Check(g.Hits==0 && g.PulseWarning,"telegraph safe window");
        for(int n=0;n<12;n++)Tick(g,ref pad);
        Check(g.Hits==1,"sting at discharge");
        g=Room('F',ray:true);pad=default;
        g.RungBells=2;
        g.X=g.Room.At(1325);g.Y=g.Room.Y-245;
        Tick(g,ref pad,-1,cmd:2);
        Check(g.StunTime>0 && g.Stuns==1 && g.Hits==0,"dash stuns manta");
        g=new RunnerGame(11);pad=default;
        for(int i=0;i<3;i++)g.Gems[i].Taken=true;
        g.Count=3;g.RungBells=2;g.X=1510;g.Y=g.Room.Y-135;
        Tick(g,ref pad,1);
        Check(g.Inside,"passage entry");
        for(int i=0;i<600 && g.Inside;i++)HeistRules.Apply(g,DistrictGuide.Cross(g));
        Check(g.Transfer==45,"gate entry");
        for(int n=0;n<45;n++){
            float px=g.X,py=g.Y;
            Tick(g,ref pad,-1,cmd:1,held:true);
            Check(Abs(g.X-px)<12 && Abs(g.Y-py)<30 && g.Swim==1,"continuous upward transfer");
        }
        Check(g.Section==1 && g.X==g.Room.At(92) && g.Y==g.Room.Y && g.Facing==g.Room.Dir,"gate exit");
        Tick(g,ref pad);
        Check(g.Vy==0 && g.Vx==0,"no buffered kick after transfer");
        foreach(int n in new[]{11,12,13,14,15,16,17,18,19,20}){
            g=new RunnerGame(n);
            foreach(var room in g.Map.Rooms){
                g.Section=room.Id;
                g.Recover(true);
                Check(g.Swim==1 && g.RunBlend==0 && g.Lean==0 && !g.Awake,"underwater respawn");
                for(int k=0;k<360;k++){
                    g.LocalTime=k*RunnerGame.Step;
                    Check(!(g.PulseLive && g.PulseWarning),"unambiguous pulse states");
                }
            }
        }
        g=new RunnerGame(11);pad=default;
        var mirror=new RunnerGame(11);
        long start=GC.GetAllocatedBytesForCurrentThread();
        for(int n=0;n<3600;n++){
            int word=pad.Sample(g,n%121<60?1:-1,n%161<80?.5f:-.5f,n%130==0?1:0,n%177<13);
            HeistRules.Apply(g,word);HeistRules.Apply(mirror,word);
            if(g.X!=mirror.X || g.Y!=mirror.Y || g.Stride!=mirror.Stride || g.Score!=mirror.Score)
                throw new Exception("Swim tape diverged");
        }
        Check(GC.GetAllocatedBytesForCurrentThread()==start,"swim input allocation");
        Console.WriteLine("PASS Tideglass control, float, dive, wall, 36 reef approaches, sonar, jelly, manta and 3600 replay ticks");
    }
}
