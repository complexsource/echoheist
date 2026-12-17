using System;
using System.IO;
using EchoHeist;

static class FoundryTests
{
    static void Check(bool pass,string reason){
        if(!pass)throw new Exception("Ember Works: "+reason);
    }
    static void Tick(RunnerGame g,float x=0,float y=0,bool dash=false,bool echo=false,bool jump=false){
        g.Tick(g.Room.Dir*x,y,jump,dash,echo);
    }
    static RunnerGame Start(int level,int station,int deck=0){
        var g=new RunnerGame(level){Playing=true};
        var c=g.Room;
        g.Ground=deck;g.X=c.At(station);g.Y=g.Deck[deck].Y;
        return g;
    }
    public static void Verify(string[] guides){
        var tape=new int[HeistRules.TapeLimit];
        var old=File.ReadAllLines("tests/Runner.Tests/ember-v9.txt");
        int gates=0,stairs=0,slides=0,charges=0,quenches=0;
        for(int n=21;n<=30;n++){
            var legacy=new RunnerGame(n){RuleSet=9};
            int len=HeistRules.Decode(old[n-21],tape);
            for(int i=0;i<len;i++)HeistRules.Apply(legacy,tape[i]);
            Check(legacy.Won && legacy.Stars==3 && legacy.ReceiptTotal==legacy.Score,"legacy "+n);
            var run=new RunnerGame(n);
            len=HeistRules.Decode(guides[n-1],tape);
            run.Emit=(fx,x,y)=>{
                if(run.Inside)return; // The workshop and passage use separate mechanisms.
                if(fx==RunnerGame.Effect.Shutter)gates++;
                if(fx==RunnerGame.Effect.Rung)stairs++;
                if(fx==RunnerGame.Effect.Skid)slides++;
                if(fx==RunnerGame.Effect.Charge)charges++;
                if(fx==RunnerGame.Effect.Quench)quenches++;
            };
            for(int i=0;i<len;i++){
                int from=run.Section;
                HeistRules.Apply(run,tape[i]);
                if(run.Transfer>0 || from!=run.Section){
                    Check(run.Ground>=0 && run.Y==run.Room.Y && run.Swim==0,"airborne transfer "+n);
                    if(from!=run.Section)Check(run.DoorOpen==RunnerGame.DoorTicks && run.U==92,"door spawn "+n);
                }
            }
            Check(run.Won && run.FoundryReady && run.Missing==-1,"incomplete machine "+n);
            if(n==30)Check(run.Core && run.Valve==1 && run.Cooled,"core sequence");
        }
        Check(gates==31 && stairs==38 && slides==7 && charges==4 && quenches==27,$"missing actions {gates} {stairs} {slides} {charges} {quenches}");
        // Deliberately waste the first spray, then recover without a restart.
        var g=Start(21,1085,2);
        for(int i=0;i<40;i++)Tick(g,1);
        Check(!g.Cooled && g.U<=1106 && g.ForgeEchoCue,"bypassed cooling drone");
        Tick(g,echo:true);
        Check(g.Cooled && g.Coolant>0 && !g.Venting,"drone activation");
        for(int i=0;i<230;i++)Tick(g);
        Check(g.Venting && g.Flashed,"spray timeout");
        Tick(g,echo:true);
        Check(!g.Venting && g.Coolant>1,"expired spray retry");
        g=Start(21,1268,3);g.Gems[1].Taken=true;
        g.Cooled=true;Tick(g);
        Check(g.Hits==1 && g.DeathCause==4 && !g.Cooled && g.U==92,"live heat and reset");
        g=Start(22,284);g.AutoJump=true;
        for(int i=0;i<60;i++)Tick(g,1);
        Check(g.Jumps==1 && g.U>442 && g.Hits==0 && g.Ground>=0,"assist at the belt");
        g=Start(22,761,2);
        for(int i=0;i<24;i++)Tick(g,1);
        Check(!g.Cooled && g.U<g.Station,"ran through low shield");
        for(int i=0;i<19;i++)Tick(g,1,1);
        Check(g.Slide>.9f && g.Cooled && g.U>g.Station,"mirrored slide");
        g=Start(23,518,1);
        for(int i=0;i<5;i++)Tick(g,0,1);
        Check(!g.Cooled && g.Valve>0,"valve instant");
        for(int i=0;i<16;i++)Tick(g,0,1);
        Check(g.Cooled && g.Valve==1 && !g.HammerDown,"valve did not stop press");
        g=Start(24,596,1);g.Gems[0].Taken=true;
        for(int i=0;i<21;i++)Tick(g,0,-1);
        Check(g.OnRungs && g.LadderBlend>.95f,"climb");
        float at=g.Y;
        for(int i=0;i<12;i++)Tick(g);
        Check(g.OnRungs && g.Y==at,"ladder hold");
        Tick(g,jump:true);
        Check(!g.OnRungs && g.Vy<0 && g.Jumps==1,"ladder jump");
        g=Start(25,1350,3);
        g.Cooled=true;
        for(int i=0;i<3;i++)g.Gems[i].Taken=true;
        Check(!g.CompletedRoom,"sentry bypass");
        Tick(g,1,dash:true);
        Check(g.Fuse && g.CompletedRoom && g.Stuns==1,"sentry fuse");
        // The lip in front of the timed hood must remain safe for at least
        // one full press cycle. The next slide has to be a deliberate input.
        g=Start(29,681,2);
        g.Powered=true;g.HoistY=g.Room.Rise;g.Gems[0].Taken=true;g.RestoreDeck();
        for(int i=0;i<250;i++)Tick(g,1);
        Check(g.Hits==0 && g.U<=g.Station-93 && !g.Cooled,"safe pocket");
        // A missed pickup must not strand the runner below a one-way drop.
        g=Start(24,1120,2);
        g.Powered=true;g.HoistY=g.Room.Rise;g.Gems[0].Taken=true;g.RestoreDeck();
        for(int i=0;i<25;i++)Tick(g,1);
        Check(g.Ground==2 && g.U<1130+g.Room.Offset && !g.Gems[1].Taken,"middle gem safeguard");
        for(int i=0;i<22;i++)Tick(g,-1);
        Check(g.Gems[1].Taken,"return path to middle gem");
        g=Start(27,830,2);
        g.Powered=true;g.HoistY=g.Room.Rise;g.Gems[0].Taken=true;g.RestoreDeck();
        for(int i=0;i<20;i++)Tick(g,1);
        Check(!g.Cooled && g.U<=g.Station-32,"coil bypass");
        for(int i=0;i<8;i++)Tick(g,1,dash:i==0);
        Check(g.Cooled && g.Coolant>0,"coil dash");
        g=Start(28,1411,3);g.ChargeU=1450;g.Powered=true;g.HoistY=g.Room.Rise;g.RestoreDeck();
        g.Gems[1].Taken=true;g.Cooled=true;
        Tick(g,1,dash:true);
        Check(g.Stuns==1 && g.Fuse,"ram battery");
        // A second attempt cannot farm the same guard's points.
        Check(g.Recover(true) && !g.Fuse && g.Defeated==1,"ram recovery");
        g.Respawn=0;g.X=g.Room.At(1411);g.Y=g.Room.Y;g.Ground=3;
        g.Powered=g.Cooled=true;g.HoistY=g.Room.Rise;g.RestoreDeck();
        Tick(g,1,dash:true);
        Check(g.Fuse && g.Stuns==1 && g.ReceiptTotal==g.Score,"duplicate guard score");
        Console.WriteLine($"PASS foundry: {gates} grounded transfers, {stairs} rungs, {slides} slides, {charges} charges, {quenches} quenches, pressure, expiry, resets, all 10 version 9 routes");
    }
}
