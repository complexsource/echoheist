using System;
using EchoHeist;
using System.Linq;
using static System.Math;

if(args.Contains("--record-districts")){DistrictTests.Generate();return;}
if(args.Contains("--record-gardens")){DistrictTests.GenerateGardens();return;}
RunnerGame g=null;
int trial=0;
bool save=false;
int length=0;
var input=new int[HeistRules.TapeLimit];
var profile=new HeistProfile();
void Check(bool ok,string reason)
{
    if(!ok) throw new Exception($"{reason}, level {g.Level} x {g.X:F0} y {g.Y:F0} deck {g.Ground}, gems {g.Count}, hits {g.Hits}, time {g.Clock:F1}");
}
void Step(float dx=0,float dy=0,bool jump=false,bool dash=false,bool echo=false,bool held=true) {
    if(!save){g.Tick(dx,dy,jump,dash,echo,held);return;}
    int word=HeistRules.Pack(dx,dy,(jump?1:0)|(dash?2:0)|(echo?4:0),held);
    HeistRules.Apply(g,word);
    if(g.Playing)input[length++]=word;
}
void Walk(int target,bool jump=false)
{
    for(int i=0;i<480 && !g.Won && !g.Failed;i++)
    {
        float d=target-g.X;
        if(Abs(d)<13 && Abs(g.Vx)<125 && g.Ground>=0) return;
        bool ice=g.Ground>=0 && g.Deck[g.Ground].Surface==Surface.Ice;
        float correction=g.Ground<0?.083f:ice?.133f:.064f;
        float dx=Clamp((d-g.Vx*correction)/(ice?51:34),-1,1);
        bool danger=false;
        foreach(var b in g.Bots) if(Abs(g.X-b.X)<(100+(trial%6)*20) && Abs(g.Y-b.Y)<95 && b.Stun<=0) danger=true;
        foreach(var t in g.Map.Traps) if(g.Danger(t)==2 && Abs(g.X-t.X)<100 && g.Ground==t.Deck) danger=true;
        bool dash=trial%4!=0 && danger && Abs(d)>245 && g.DashCooldown<=0 && g.Ground>=0 && g.Deck[g.Ground].Covers(g.X+Sign(dx)*308);
        Step(dx,0,jump && i==0 || danger && !dash && g.Ground>=0 && Abs(d)>65+trial%5*20,dash,danger);
    }
    Check(g.Won,"Could not walk to "+target);
}
void Ladder(int x,int to,int direction)
{
    Walk(x);
    for(int n=0;n<250 && g.Ground!=to;n++) Step(0,direction);
    Check(g.Ground==to || g.Won,"Could not use ladder at "+x);
}
void Roof(){
    Check(g.Ascending,"Missing access");
    int first=g.Map.Entry;
    for(int row=0;row<g.Map.Rows;row++){
        int target=first+row+(row>0 && g.Map.Rows>1?1:0);
        Ladder(row==0?g.Exit:g.Map.Spine[row-1],target,-1);
        if(g.Failed)throw new Exception("Fatal arrival");
        // Approach the relay before taking the next ladder.
        if(g.Ground==g.Map.Relay)Walk(g.Map.RelayX);
    }
    Walk(g.Map.Beacon);
}
void Dock()
{
    for(int n=0;n<460 && !(g.Clock%7.2f>=6.35f && g.Clock%7.2f<=6.56f);n++) Step();
}
void Sync()
{
    Walk(g.Map.LinkA);
    for(int i=0;i<305 && (g.EchoCooldown>0 || i<210);i++)Step();
    Step(0,0,false,false,true);
    Walk(g.Map.LinkB);
    for(int k=0;k<205 && !g.Linked;k++)Step();
    Check(g.Linked,"Echo link failed");
}
void Verify()
{
    foreach(var gem in g.Gems) Check(gem.Taken,"Missed "+gem.X+" on deck "+gem.Floor);
    Check(g.Open && g.Won && g.Stars>=1 && g.Score>=500,"Did not exit with all gems");
    save=false;
    string tape=HeistRules.Encode(input,length);
    var output=new int[input.Length];
    var ghost=new RunnerGame(g.Level,g.Mode);
    Check(HeistRules.Decode(tape,output)==length,"Input decode");
    for(int j=0;j<length;j++){
        Check(!ghost.Won && !ghost.Failed && input[j]==output[j],"Tape ended early");
        HeistRules.Apply(ghost,output[j]);
    }
    Check(ghost.Won && ghost.Score==g.Score && ghost.Clock==g.Clock && ghost.Hits==g.Hits && ghost.Linked==g.Linked,"Race diverged");
    var path=Environment.GetEnvironmentVariable("ECHO_TEST_TAPES");
    if(!string.IsNullOrEmpty(path))System.IO.File.WriteAllText(System.IO.Path.Combine(path,g.Level+".tape"),tape);
    int score=g.Score;
    for(int i=0;i<12;i++) Step(-1,0,true,true,true);
    Check(g.Score==score,"Repeat reward");
    Check(g.Score==g.ReceiptTotal,"Incorrect score after hits");
    profile.Record(g);
    Check(profile.Valid && profile.Stars[g.Level-1]==g.Stars && profile.Best[9+g.Level]==g.Score,"Campaign score or stars");
    Console.WriteLine($"PASS level {g.Level}, {g.Count} gems, {g.Score} points, {g.Hits} hits, {g.Clock:F2} s");
}
g=new RunnerGame(1);
for(int i=0;i<240;i++) Step();
Check(!g.Playing && g.Clock==0,"Timer started without input");
for(int i=0;i<38;i++) Step(1);
Check(g.Y>426 && g.X>630,"Manual gap drop");
g=new RunnerGame(1,0);
Walk(1020);
Check(g.Ground==3 && g.Count>0,"Optional gap assistance");
Walk(1500); Ladder(1538,5,-1); Walk(1560); Check(!g.Won,"Early exit");
g=new RunnerGame(1);
float anchor=g.X;Step(-1);
for(int i=0;i<80;i++)Step(-1);
Step(1,0,false,true,true);
Check(Abs(g.EchoX-anchor)<.01 && g.Echo>0 && g.Dash>0,"Replay or dash");
float cooldown=g.DashCooldown;
Step(1,0,false,true,true);
Check(g.DashCooldown<cooldown && g.EchoCooldown<RunnerGame.EchoWait,"Cooldown bypass");
for(int i=0;i<2;i++){
    g=new RunnerGame(1);
    for(int j=0;j<21;j++) Step(0,0,j==0,false,false,i==1);
    Check(i==1?g.Y<310:g.Y>375,"Variable jump");
}
foreach(int mode in new[]{0,1,2}){
    g=new RunnerGame(4,mode); int lives=mode==2?1:3;
    for(int j=0;j<lives;j++){
        for(int k=0;k<30;k++) Step();
        g.Y=925;g.Ground=-1;Step(1);
        Check(g.Hits==j+1,"Fall count");
    }
    Check(g.Failed==(mode!=0),"Life rules");
}
g=new RunnerGame(2);g.Playing=true;g.Bots[1].X=490;
for(int j=0;j<220;j++) Step();
Check(g.Bots[1].Deck!=3 || g.Bots[1].Ladder>=0,"Hunter never left its floor");
g=new RunnerGame(7,1,true);g.Playing=true;g.Clock=g.Deadline;Step();Check(g.Failed,"Daily expiry");
g=new RunnerGame(1);
g.X=g.Deck[g.Ground].R-1;g.Vx=420;
Step(1);for(int j=0;j<4;j++)Step(1);
Check(g.Ground<0 && g.Vy>0,"Walked off deck");
Step(1,0,true);Check(g.Vy<0,"Coyote jump");
g=new RunnerGame(2);g.Ground=-1;g.Y=746;g.Vy=205;
Step(0,0,true);for(int i=0;i<8;i++)Step();
Check(g.Vy<0,"Buffered jump on touchdown");
g=new RunnerGame(1);g.Ground=0;g.X=1050;g.Y=g.Deck[0].Y;
Step(1,0,false,true);
Check(g.Stuns==1 && g.Bots[0].Paid && g.Hits==0,"Dash hit");
int pay=g.Score;
g.Bots[0].Stun=0;g.Bots[0].X=g.X;Step();
Check(g.Stuns==1 && g.Score==pay,"Stun farming");
g=new RunnerGame(1);
for(int i=0;i<300;i++) Step(i%40<20?-1:1);
var history=(RunnerGame.Trace[])g.History.Clone();
int begin=g.Written;
for(int i=0;i<216;i++){
    Step(0,0,false,false,i==0);
    var pos=history[(begin+i)%216];
    Check(pos.Boost==g.Double.Boost && pos.Lean==g.Double.Lean && pos.Beat==g.Double.Beat && pos.Load==g.Double.Load && pos.Stride==g.Double.Stride && pos.Speed==g.Double.Speed && pos.Facing==g.Double.Facing && pos.Turn==g.Double.Turn && pos.Air==g.Double.Air && pos.Offset==g.Double.Offset && pos.Gait==g.Double.Gait && pos.Brake==g.Double.Brake,"Replay pose");
    Check(Abs(pos.X-g.EchoX)<.01f && Abs(pos.Y-g.EchoY)<.01f,"Echo diverged on frame "+i);
}
Console.WriteLine("PASS input buffer, leap assist, replay, cooldowns, AI, checkpoint lives, daily timeout.");
for(int level=1;level<=10;level++)
{
    if(args.Length>0 && level!=int.Parse(args[0])) continue;
    // Pin a successful fixed route so a regression can't silently choose a different path.
    trial=new[]{0,0,0,3,2,8,1,0,2,9}[level-1];
    {
    save=true;length=0;g=new RunnerGame(level,1);
    if(args.Length>0 && level!=int.Parse(args[0])) continue;
    foreach(var l in g.Ladders) Check(g.Deck[l.Top].Covers(l.X) && g.Deck[l.Bottom].Covers(l.X) && g.Deck[l.Bottom].Y>g.Deck[l.Top].Y,"Ladder disconnected");
    foreach(var gem in g.Gems)Check(g.Deck[gem.Floor].Covers(gem.X),"Gem outside deck");
    void Up(int x,int floor)=>Ladder(x,floor,-1);
    void Down(int x,int floor)=>Ladder(x,floor,1);
    void W(int x)=>Walk(x);
    void J(int x)=>Walk(x,true);
    for(int k=0;k<trial*7%156;k++) Step(0,-.2f);
    switch(level){
        case 1: W(312);Down(427,1);Down(650,0); W(390); W(1190); Up(650,1);Up(900,3);W(1490);Up(1538,5);break;
        case 2: W(1320);Up(1458,2);W(1110);Down(1005,0);Up(658,1);W(170);Up(470,3);W(983);break;
        case 3: W(1350);Up(1460,2);W(1500);Up(1416,4);W(877);Down(762,1);W(1120);Up(332,3);W(433);Up(255,5);W(145);Sync();break;
        case 4: W(591);Dock();J(823);Check(g.Ground==6,"Lift boarding");for(int i=0;i<400 && g.Y>330;i++)Step();
            Check(g.Ground==6 && g.Y<490,"Lift travel");Dock();W(1010);Step(1,0,false,true,true);W(1180); W(1410);Up(1281,3);W(1180);Up(1539,5);W(1270);
            Down(1539,3);Down(1281,1);W(1060);Dock();W(824);Dock();W(469);Up(444,2);W(526);W(238);Up(309,4);W(355);break;
        case 5: W(1360);Up(1490,2);W(1107);Down(1205,0);Up(789,1);W(214);Up(552,3);W(447);W(803);J(1181);W(1069);J(721);Up(377,4);W(130);W(754);J(1078);break;
        case 6: W(1310);Up(1480,3);W(1015);J(743);W(145);Up(235,4);W(130);W(690);J(1139);W(1174);J(1460);W(1389);J(1110);Up(1160,6);W(635);break;
        case 7: W(1200);Up(1440,2);W(1480);W(1000);Down(937,0);Up(583,1);W(310);Up(430,3);W(177);W(1260);Up(1204,6);W(1506);Sync();W(154);break;
        case 8: W(808);J(1230);Up(1500,3);W(1402);J(1110);W(280);Up(363,4);W(264);W(649);J(1023);W(1450);Up(1100,8);W(1300);W(131);if(g.Ground!=6) {W(365);Up(363,4);Up(245,6);W(134);}W(430);J(773);W(1270);if(g.Ground!=8)Up(1100,8);break;
        case 9: W(628);J(870);W(1352);Up(1465,2);W(1526);W(1032);J(803);Down(799,0);W(752);J(522);Up(352,1);W(464);Up(220,3);W(1440);Up(1328,7);W(1014);J(730);W(131);Sync();W(719);J(1020);break;
        case 10:W(740);J(1330);Up(1490,3);W(1520);J(1243);W(1069);W(119);Up(173,4);W(620);J(956);W(1030);J(1381);Up(1322,8);W(1532);Sync();W(142);break;
    }
    if(level==2){Up(1120,4);}
    W(g.Exit);
        trial=new[]{0,0,0,0,0,1,1,1,3,4}[level-1];
        if(level==10) for(int i=0;i<36;i++)Step();
        Roof();Verify();
    }
}
if(args.Length==0){
    var prior=new HeistProfile { Clears=2,Unlocked=4,Credits=180 };
    prior.Best[10]=3333;prior.Times[10]=24500;prior.Runs[5]=3333;prior.Routes[5]=1;prior.Millis[5]=24500;
    prior.NewSeason();prior.NewSeason();
    Check(prior.Valid && prior.Unlocked==4 && prior.Credits==180 && prior.LegacyRuns[5]==3333 && prior.LegacyTimes[10]==24500 && prior.Runs[5]==0,"Migration overwrote campaign or archived races");
    int ladders=0,express=0;
    for(int n=1;n<=10;n++){
        foreach(int dir in new[]{-1,1})foreach(bool dash in new[]{true,false}){
            g=new RunnerGame(n){Invincible=60};
            int deck=dir<0?g.Map.LeftFloor:g.Map.RightFloor;
            g.Ground=deck;g.Y=g.Deck[deck].Y;g.X=dir<0?145:1527;
            for(int frame=0;frame<140;frame++)Step(dir,0,false,frame==0 && dash);
            Check(g.Ground==deck && g.Falls==0 && g.X==(dir<0?g.Map.Left:g.Map.Right),"Perimeter leaked");
            Step(-dir);Check(g.Vx*dir<0,"Wall held the player");
        }
        g=new RunnerGame(n);
        var m=g.Map;
        Check(!g.CanClimb(m.BaseLadders) && !g.Solid(m.Entry),"Unpowered gate");
        g.Panels=new float[m.BaseDecks];Array.Resize(ref g.Bots,m.BaseBots);g.Upgrade();
        Check(g.Bots.Length==m.Bots.Count && g.Panels.Length==g.Deck.Length,"Legacy resume");
        for(int j=m.BaseLadders;j<m.CacheLadder;j++){
            g=new RunnerGame(n){Ascending=true,Express=true,Invincible=20};
            var a=g.Ladders[j];g.Ground=a.Bottom;g.X=a.X;g.Y=g.Deck[a.Bottom].Y;
            for(int f=0;f<105 && g.Ground!=a.Top;f++)Step(0,-1);
            Check(g.Ground==a.Top,"Rooftop ladder "+j);ladders++;
        }
        if(m.Bypass>=0){
            g=new RunnerGame(n){Ascending=true,Invincible=20,Ground=m.Entry};
            g.X=g.Ladders[m.Bypass].X;g.Y=g.Deck[m.Entry].Y;
            Check(!g.CanClimb(m.Bypass),"Unpowered express ladder");
            Step(.25f);Step(0,0,false,false,true);
            Check(g.Express && g.Echo>0 && g.CanClimb(m.Bypass),"Replay did not unlock express ladder");
            express++;
        }
        g=new RunnerGame(n){Ascending=true,Invincible=20,Ground=m.Stash,X=m.StashX};
        g.Y=g.Deck[m.Stash].Y;Step(.15f);int loot=g.Score;Step();
        Check(g.Bounty && loot>=750 && g.Score==loot,"Bonus stash paid twice");
        g=new RunnerGame(n){Ascending=true,Ground=m.Entry,Invincible=5};g.X=824;g.Y=g.Deck[m.Entry].Y;Step(.2f);
        Check(g.checkpoint==m.Entry,"Missing upper checkpoint");
        g.Y=m.Bottom+8;g.Ground=-1;Step();
        Check(g.Ground==m.Entry && g.Hits==1 && g.Falls==1 && g.Respawn>0,"Checkpoint recovery");
    }
    Check(express==8,"Missing express routes");
    int cachePaths=0;
    for(int level=1;level<=10;level++){
        for(int mode=0;mode<3;mode++){
            var m=new Vault(level);
            for(int i=m.CacheLadder;i<m.Ladders.Count;i++){
                var l=m.Ladders[i];
                // A grounded directional grab reaches 63 units each way. Keep
                // both mouths distinct, including ladders between different rows.
                for(int j=0;j<i;j++){
                    var other=m.Ladders[j];
                    if(m.Deck[l.Bottom].Y<=m.Deck[other.Top].Y || m.Deck[other.Bottom].Y<=m.Deck[l.Top].Y)continue;
                    Check(Abs(other.X-l.X)>=126,"Overlapping ladder grabs "+level+"/"+i+"/"+j);
                }
                g=new RunnerGame(level,mode){Invincible=40,Ground=l.Bottom,Ascending=i>m.CacheLadder,Linked=true};
                g.X=l.X;g.Y=g.Deck[l.Bottom].Y;
                Check(!g.CanClimb(i),"Early cache ladder");
                g.Secret=true;
                Check(!g.CanClimb(i),"Bypassed gem requirement");
                g.Count=g.Gems.Length;g.Switches=(1<<m.Plates.Count)-1;
                g.RuleSet=6;Check(!g.CanClimb(i),"Changed restored v6 route");
                g.RuleSet=HeistRules.Version;Check(g.CanClimb(i),"Missing shortcut");
                for(int f=0;f<120 && g.Ground!=l.Top;f++)Step(0,-1);
                Check(g.Ascending && g.Ground==l.Top,"Cache ladder climb "+level+"/"+i);
                Check(i!=m.CacheLadder || g.SideExit && g.Score>=250,"Missing entry reward");
                Check(m.Relay<0 || g.Charged || !g.SummitReady,"Shortcut bypassed rooftop relay");
                cachePaths++;
            }
        }
    }
    Check(cachePaths==60,"Cache routes in all difficulty modes");
    Console.WriteLine("PASS 10 alternate escapes and 10 extra rooftop routes in all modes, original gates retained");
    Console.WriteLine($"PASS 40 wall run/dash cases, {ladders} rooftop climbs, {express} Echo shortcuts, stashes, checkpoints, score and save migration");
    int maintenance=0;
    for(int level=1;level<=10;level++){
        g=new RunnerGame(level);
        for(int j=g.Map.PatrolRoutes;j<g.Map.BaseLadders;j++){
            maintenance++;
            var ladder=g.Ladders[j];
            g=new RunnerGame(level){Invincible=12};g.X=ladder.X;g.Ground=ladder.Bottom;g.Y=g.Deck[g.Ground].Y;
            for(int i=0;i<95 && g.Ground!=ladder.Top;i++)Step(0,-1);
            Check(g.Ground==ladder.Top,"Teal ladder ascent");
            for(int i=0;i<95 && g.Ground!=ladder.Bottom;i++)Step(0,1);
            Check(g.Ground==ladder.Bottom,"Teal ladder descent");
            foreach(var bot in g.Bots)Check(bot.Ladder<g.Map.PatrolRoutes,"Private shortcut used by bot");
        }
    }
    Check(maintenance==8,"Missing escape routes");
    g=new RunnerGame(2);g.X=297;
    for(int i=0;i<31;i++)Step(0,-1);
    Check(g.Climbing>=0 && g.Y<606,"Ladder exit setup");
    Step(1,0);Check(g.Climbing<0 && g.Ground==1 && g.Vx>0,"Horizontal top dismount");
    g=new RunnerGame(1);
    Step(1,0,false,true);Check(g.BoostBlend>0 && g.BoostBlend<1,"Dash hard cut");
    for(int j=0;j<5;j++)Step(1);
    Check(g.Capture().Boost==1 && g.Capture().Beat==g.Clock,"Dash animation phase");
    for(int j=0;j<20;j++)Step();
    Check(g.BoostBlend==0,"Dash failed to release");
    var goals=new System.Collections.Generic.HashSet<int>();
    for(int i=0;i<550;i++){
        int task=HeistRules.Challenge(i);
        goals.Add(task);
        if(task==7)Check(new Vault(HeistRules.DailyVault(i)).Bots.Count>=2,"Impossible daily target");
    }
    Check(goals.Count==11,"Daily variety");
    Console.WriteLine("PASS eight maintenance ladders, dismount, special pose timing and 11 daily goals");
    Check(profile.Unlocked==11 && profile.Clears==10 && profile.Total>=20 && profile.Suits==4 && (profile.Medals&64)!=0,"Campaign unlocks");
    for(int j=6;j<10;j++)Check(profile.Runs[j-1]>=profile.Runs[j] && profile.Runs[j]>0,"Score ranking");
    var career=new HeistProfile{Trained=true};
    string project=System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory,"../../../../../"));
    var guides=System.IO.File.ReadAllLines(System.IO.Path.Combine(project,"game/Assets/Runner/Resources/HeistRoutes.txt"));
    var outputDirectory=Environment.GetEnvironmentVariable("ECHO_TEST_TAPES");
    void Snapshot(string name){
        if(!string.IsNullOrEmpty(outputDirectory))System.IO.File.WriteAllText(System.IO.Path.Combine(outputDirectory,name+".json"),
            System.Text.Json.JsonSerializer.Serialize(career,new System.Text.Json.JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true}));
    }
    void Replay(int level,string source,int difficulty=1,int day=-1,int leg=-1){
        int size=HeistRules.Decode(source,input);
        g=new RunnerGame(level,difficulty,day>=0 && leg<0){Weekly=leg>=0,Day=day,Leg=leg};
        for(int i=0;i<size;i++){
            Check(!g.Won && !g.Failed,"Extra guide input");
            HeistRules.Apply(g,input[i]);
        }
        Check(g.Won && g.Open && g.Stars==3,"Unplayable route");
        Check(g.ReceiptTotal==g.Score,"Itemized score mismatch");
        career.Record(g);
        Check(career.Valid,"The campaign could not be saved");
    }
    Check(guides.Length==Vault.Count && !career.Complete,"Guide count");
    for(int i=0;i<guides.Length;i++){
        Check(career.Next==i+1 && career.Unlocked==i+1,"Next route");
        Replay(i+1,guides[i]);
        Check(HeistProfile.Mission(g),"Guide missed its contract");
        int initial=career.Credits;
        if(i==0){career.Record(g);Check(career.Credits==initial,"Duplicate mission reward");}
        Console.WriteLine($"GUIDE {i+1} / {g.Score} / {g.Count} / {g.Clock:F2}s");
    }
    Check(career.Complete && career.Total==150 && career.Contracts==HeistProfile.Full && career.Pursuit==2 && career.Own(2,4) && career.Own(4,4) && !career.Own(5,3),"Campaign ending");
    Snapshot("campaign-clear");
    foreach(string line in System.IO.File.ReadAllLines(System.IO.Path.Combine(project,"tests/Runner.Tests/cache-routes.txt"))){
        var parts=line.Split(' ');
        Replay(int.Parse(parts[0]),parts[1]);
        Check(g.Secret,"Cache unreachable");
    }
    Check(career.Perfect && career.Progress==250 && career.Rank=="PHANTOM" && career.Own(5,3),"Mastery route");
    Snapshot("campaign-perfect");
    DistrictTests.Validate(guides);
    FoundryTests.Verify(guides);
    SentinelTests.Verify();
    SentinelTests.RouteReport(guides,outputDirectory,project);
    Check(career.Equip(5,3) && career.Equip(4,4) && career.Equip(2,4),"Campaign cosmetics");
    career.SaveLook();career.Equip(5,0);career.Equip(2,0);
    Check(career.Recall() && career.Equipped(5)==3 && career.Equipped(2)==4 && career.Valid,"Favorite look");
    var exercised=new bool[3,10];
    int routes=0;
    foreach(string line in System.IO.File.ReadAllLines(System.IO.Path.Combine(project,"tests/Runner.Tests/difficulty-routes.txt"))){
        var parts=line.Split(' ');
        int mode=int.Parse(parts[0]),level=int.Parse(parts[1]);
        Check((mode==0 || mode==2) && !exercised[mode,level-1],"Duplicate alternate route");
        exercised[mode,level-1]=true;routes++;
        Replay(level,parts[2],mode);
        Check(g.Lives==(mode==2?1:5) && career.Times[10*mode+level-1]>0,"Alternate difficulty record");
    }
    Check(routes==20,"Missing difficulty routes");
    for(int day=20;day<30;day++)Replay(HeistRules.DailyVault(day),guides[HeistRules.DailyVault(day)-1],1,day);
    for(int leg=0;leg<3;leg++){
        int n=HeistRules.WeeklyVault(HeistProfile.WeekOf(30),leg);
        Replay(n,guides[n-1],1,30,leg);
    }
    for(int slot=0;slot<6;slot++)Check(career.Equip(slot,1),"Loadout reward");
    Check(career.Valid && career.Perfect && career.Leg==3 && career.DailyClears==10,"Event progression");
    for(int badge=0;badge<24;badge++)Check((career.Medals&(1<<badge))!=0,"Missing badge "+HeistProfile.Badges[badge]);
    Console.WriteLine("PASS three stars on 30 vault/difficulty pairs, 24 achievements, all daily maps and a weekly relay");
    // From a fresh spawn, clear each vault via the new ladder. No edits to
    // the player, clock, patrols, inventory or invulnerability are permitted.
    var escapes=new System.Collections.Generic.List<object>();
    foreach(string route in System.IO.File.ReadAllLines(System.IO.Path.Combine(project,"tests/Runner.Tests/escape-routes.txt"))){
        var p=route.Split(' ');
        int vault=int.Parse(p[0]),size=HeistRules.Decode(p[1],input);
        g=new RunnerGame(vault);
        var reached=new bool[g.Ladders.Length-g.Map.CacheLadder];
        for(int i=0;i<size;i++){
            Check(!g.Won && !g.Failed,"Extra shortcut input");
            HeistRules.Apply(g,input[i]);
            if(g.Climbing>=g.Map.CacheLadder)reached[g.Climbing-g.Map.CacheLadder]=true;
        }
        Check(g.Level==escapes.Count+1 && g.Won && g.CacheReady && g.SideExit && g.SummitReady &&
            g.Hits==0 && g.Stars==3 && g.ReceiptTotal==g.Score && Array.TrueForAll(reached,b=>b),"Incomplete alternate escape");
        escapes.Add(new {level=vault,mode=1,kind="campaign",version=HeistRules.Version,tape=p[1],
            points=g.Score,ms=(int)Round(g.Clock*1000)});
    }
    Check(escapes.Count==10,"Missing side route");
    if(!string.IsNullOrEmpty(outputDirectory))
        System.IO.File.WriteAllText(System.IO.Path.Combine(outputDirectory,"escapes.json"),
            System.Text.Json.JsonSerializer.Serialize(escapes));
    Console.WriteLine("PASS 10 clean full runs from spawn through every new ladder and required relay to the roof");
    // Play the least common multiple of fifty vaults and eleven rotating goals.
    // Use production inputs throughout, including the no-Dash and lure routes.
    var paths=new System.Collections.Generic.List<string>[Vault.Count];
    for(int i=0;i<paths.Length;i++)paths[i]=new System.Collections.Generic.List<string>{guides[i]};
    foreach(string file in new[]{"cache-routes","daily-routes","difficulty-routes"})
        foreach(string line in System.IO.File.ReadAllLines(System.IO.Path.Combine(project,"tests/Runner.Tests",file+".txt"))){
            var p=line.Split(' ');
            paths[int.Parse(p[^2])-1].Add(p[^1]);
        }
    var partial=new HeistProfile{Week=159,Leg=2,WeeklyPoints=500,Credits=32};
    Check(partial.Valid && partial.Leg==0 && partial.WeeklyPoints==0 && partial.Credits==32,"Previous relay partial");
    var paidWeek=new HeistProfile{Week=159,Leg=3,WeeklyPoints=750,Credits=182};
    Check(paidWeek.Valid && paidWeek.Leg==3 && paidWeek.WeeklyPoints==750 && paidWeek.Credits==182,"Previous relay complete");
    for(int k=0;k<4;k++){
        var seen=new bool[Vault.Count];
        for(int day=0;day<Vault.Count;day++){
            int v=k==0?HeistRules.DailyVault(day):HeistRules.WeeklyVault(day,k-1);
            Check(!seen[v-1],"Duplicate in rotation");
            seen[v-1]=true;
        }
    }
    var events=new HeistProfile{Trained=true};
    int perfectDays=0;
    for(int day=880;day<1430;day++){
        int vault=HeistRules.DailyVault(day),task=HeistRules.Challenge(day);
        bool achieved=false;
        foreach(string tape in paths[vault-1]){
            int size=HeistRules.Decode(tape,input);
            g=new RunnerGame(vault,1,true){Day=day};
            for(int i=0;i<size && !g.Failed && !g.Won;i++)HeistRules.Apply(g,input[i]);
            if(!g.Won || g.Hits!=0 || g.Stars!=3 || g.Clock>g.Deadline || !HeistRules.Meets(g,task))continue;
            Check(g.Open && g.Score==g.ReceiptTotal && !g.Failed && !g.Continued,"Daily receipt");
            var control=new RunnerGame(vault);
            for(int i=0;i<size && !control.Failed && !control.Won;i++)HeistRules.Apply(control,input[i]);
            Check(control.Won && g.Score==control.Score+500,"Missing or duplicate daily bonus");
            events.Record(g);
            int paid=events.Credits,stamp=events.Stamp,badges=events.Medals;
            events.Record(g);
            // The tenth clean escape can earn an independent achievement on a retry.
            int medals=System.Numerics.BitOperations.PopCount((uint)(events.Medals^badges));
            Check(events.Valid && events.Credits==paid+15*medals && events.Stamp==stamp &&
                events.DailyClears==day-879 && events.LastPaid==day,"Repeat daily payment");
            achieved=true;
            perfectDays++;
            break;
        }
        Check(achieved,"Daily goal unreachable in vault "+vault+" on day "+day+" / "+HeistRules.Tasks[task]);
    }
    Console.WriteLine($"PASS all 550 daily combinations within deadline with earned bonus, {perfectDays} clean three-star clears");
    for(int week=160;week<210;week++){
        int points=0,day=week*7-2;
        for(int leg=0;leg<3;leg++){
            int vault=HeistRules.WeeklyVault(week,leg);
            int size=HeistRules.Decode(guides[vault-1],input);
            g=new RunnerGame(vault){Weekly=true,Day=day,Leg=leg};
            for(int i=0;i<size;i++)HeistRules.Apply(g,input[i]);
            Check(g.Won && g.Stars==3 && g.Score==g.ReceiptTotal,"Relay route");
            points+=g.Score;
            events.Record(g);
            int paid=events.Credits;
            events.Record(g);
            Check(events.Week==week && events.Leg==leg+1 && events.WeeklyPoints==points &&
                events.Credits==paid && events.Valid && events.Unlocked==1,"Duplicate relay or campaign credit");
        }
    }
    Console.WriteLine("PASS all 50 weekly schedules, 150 legs, repeated claims and reset points");
    foreach(int level in new[]{5,8,10}){
        g=new RunnerGame(level){Playing=true,Invincible=10};
        g.Ground=g.ScanDeck;g.Y=g.Deck[g.Ground].Y;g.X=g.ScanX;Step(1,0,false,true);
        Check(g.ScanResult==1 && g.Score>=350,"Dash did not jam scanner");
        g=new RunnerGame(level){Playing=true,Invincible=10};
        g.Ground=g.ScanDeck;g.Y=g.Deck[g.Ground].Y;
        for(int i=0;i<31;i++){g.X=g.ScanX;Step();}
        Check(g.ScanResult==-1 && g.Detected && g.Hits==0,"Scanner alarm");
    }
    Console.WriteLine("PASS 50 three-star guides, 250 objectives, bonus cache routes, scanner and favorite outfit");
    var daily=new HeistProfile();
    g=new RunnerGame(8,1,true){ Won=true,Day=21,Score=777 };
    daily.Record(g);g.Score=11;daily.Record(g);
    Check(daily.Unlocked==1 && daily.Total==0 && daily.Contracts==0 && daily.DailyClears==1 && daily.DailyBest==777,"Daily isolation");
    int credits=daily.Credits;
    daily.Record(g);Check(daily.Credits==credits && daily.Stamp==1,"Duplicate reward");
    for(int i=1;i<7;i++){g.Day+=2;daily.Record(g);}
    Check(daily.Stamp==0 && daily.Own(0,4) && daily.Own(1,4) && daily.Own(3,2),"Daily gear");
    Check(!daily.Equip(0,1) && !daily.Equip(10,0) && daily.Equip(1,1),"Gear eligibility");
    credits=daily.Credits;
    Check(daily.Equip(1,1) && daily.Credits==credits && daily.Valid,"Repeat purchase");
    for(int leg=0;leg<3;leg++){
        g=new RunnerGame(HeistRules.WeeklyVault(6,leg)){Weekly=true,Day=41,Leg=leg,Won=true,Score=400};
        daily.Record(g);daily.Record(g);
        Check(daily.Leg==leg+1 && daily.WeeklyPoints==400*(leg+1) && daily.Unlocked==1,"Relay leg isolation");
    }
    Check(daily.Credits>=credits+150 && daily.Own(3,4) && daily.Valid,"Relay payout");
    foreach(bool large in new[]{true,false})for(int inset=0;inset<3;inset++){
        var layout=new HeistProfile{Large=large,Reach=inset};
        layout.InitTouch();
        Check(layout.TouchValid() && layout.ControlRadius(0)>=128,"Legacy control migration");
        Check(!layout.TryLayout(1,100,layout.Touch[13],layout.Touch[14]),"Overlapping controls");
        var layoutRandom=new Random(inset);
        for(int layoutTrial=0;layoutTrial<800;layoutTrial++){
            int key=layoutRandom.Next(4);
            layout.TryLayout(key,layoutRandom.Next(80,136),layoutRandom.Next(-430,900),layoutRandom.Next(150,1200));
            Check(layout.TouchValid(),"Out-of-bounds drag");
        }
        layout.Touch[5]=-500;layout.InitTouch();
        Check(layout.TouchValid(),"Invalid control repair");
        layout.InitTouch(true);
        Check(layout.Touch[0]==100 && layout.Touch[2]==100 && layout.TouchValid(),"Reset");
    }
    Console.WriteLine("PASS legacy layouts, 4800 size and position edits, overlap guards and reset");
    for(int span=38;span<=82;span++)for(int d=0;d<40;d++){
        HeistRules.Sole((float)PI*d/span,span,1,out var x,out var y,out _);
        Check(Abs(x+d-20)<.001 && y==0,"Support foot drift");
    }
    var stick=new HeistRules.Stick();
    stick.Move(.07f,.11f,false);Check(stick.X==0 && stick.Y==0,"Idle stick");
    stick.Move(.21f,.04f,false);Check(stick.X>.17f && stick.X<.32f && stick.Y==0,"Low speed");
    stick.Move(.95f,.85f,false);Check(stick.X==1 && stick.Y==0,"Run bias");
    stick.Move(.53f,.93f,false);Check(stick.X==0 && stick.Y==1,"Intentional climb");
    stick.Move(.8f,.78f,true);Check(stick.X==0 && stick.Y>.7f,"Rung hold");
    stick.Move(-1,.04f,false);Check(stick.X==-1 && stick.Y==0,"Reverse");
    stick.Move(.05f,-.03f,false);Check(stick.X==0 && stick.Y==0,"Release");
    var buffer=new HeistRules.ActionQueue();
    Check(buffer.Consume(7,.12f,.12f)==1,"Early activation");
    for(int i=1;i<=8;i++){
        float cd=.12f-i*RunnerGame.Step;
        Check(buffer.Consume(0,cd,cd)==(i==7?6:0),"Buffered tap must fire exactly once");
    }
    Check(buffer.Consume(6,.13f,.14f)==0 && buffer.Consume(0,0,0)==0,"Tap too early");
    for(int sign=-1;sign<=1;sign+=2)for(int j=-4;j<=4;j++)for(int d=0;d<31;d++){
        float phase=(j*2+(sign<0?1:0)+d/31f)*(float)PI;
        HeistRules.Rung(phase,sign,out var height,out var reach);
        Check(Abs(height-d-9)<.001 && Abs(reach-15)<.001,"Support boot drift on rung");
    }
    Check(HeistRules.StepLength(441)==82 && HeistRules.StepLength(20)==40,"Stride range");
    g=new RunnerGame(2);g.X=263;
    Step(0,-1);
    Check(g.Climbing>=0 && Abs(g.AlignX)>0 && g.LadderBlend<1,"Ladder entry");
    for(int j=0;j<6;j++)Step(0,-1);
    Check(g.AlignX==0 && g.LadderBlend==1,"Ladder alignment");
    Step(0,0,true);
    Check(g.Climbing<0 && g.Vy<0 && g.AirBlend>0 && g.AirBlend<1,"Vault from ladder");
    for(int direction=-1;direction<=1;direction+=2){
        g=new RunnerGame(2){X=297,Invincible=5};
        for(int j=0;j<16;j++)Step(0,-1);
        Step(direction,0,true);
        for(int j=0;j<14;j++)Step(0,-1);
        Check(g.Climbing<0 && g.Vy<0,"Held up recaptured a ladder jump");
        g=new RunnerGame(2){X=297,Invincible=5};
        for(int j=0;j<19;j++)Step(0,-1);
        for(int j=0;j<6;j++)Step(direction,0);
        Check(g.Climbing>=0,"Released on a brief sideways twitch");
        for(int j=0;j<9;j++)Step(direction,0);
        Check(g.Climbing<0 && g.Ground<0 && g.Vy>0 && g.Vx*direction>0,"Mid-rung drop");
        for(int j=0;j<24;j++)Step(direction,0);
        Check(g.Ground==0 && g.Climbing<0,"Landing after side exit");
        g=new RunnerGame(2){X=297+direction*61,Invincible=5}; Step(0,-1);
        Check(g.Climbing==0,"Edge of ladder approach");
        for(int j=0;j<12;j++)Step(0,-1);
        Step(0,0,true);for(int j=0;j<7;j++)Step(0,0,false,false,false,false);
        Step(0,-1);
        Check(g.Climbing==0 && g.Vy==0,"Deliberate regrab after release");
    }
    g=new RunnerGame(2){X=297,Invincible=5};Step(0,-1,true);
    Check(g.Climbing<0 && g.Jumping && g.Vy<0,"Jump has priority at ladder base");
    g=new RunnerGame(2){X=297,Y=660,Ground=-1,Vy=530,Invincible=5};
    Step(0,1); Check(g.Climbing==0 && g.Vy==0,"Falling catch");
    g.Panels[1]=-.5f;Step(0,-1);
    Check(g.Climbing<0 && g.Vy>0,"Invisible ladder after support loss");
    foreach(int direction in new[]{-1,1}){
        g=new RunnerGame(2);
        var ladder=g.Ladders[0];
        g.X=ladder.X;g.Y=(g.Deck[ladder.Top].Y+g.Deck[ladder.Bottom].Y)/2;
        g.Ground=-1;g.Facing=-1;g.TurnFace=-1;
        Step(.25f,direction);
        Check(g.Climbing==0 && g.LadderLook==-1,"Airborne ladder catch keeps approach facing");
        for(int tick=0;tick<180 && g.Climbing>=0;tick++)Step(0,direction);
        Check(g.Ground==(direction<0?ladder.Top:ladder.Bottom) && g.TurnFace<-.99f,"Top and bottom restore facing");
    }
    Console.WriteLine("PASS held jump, release, intentional re-grab, bidirectional airborne grabs, facing restoration and missing support");
    Console.WriteLine("PASS thumb deadzone, axis lock, buffered actions, rung contacts and jump transitions");
    Check(HeistRules.Decode("!invalid",input)==0 && HeistRules.Decode("AAAAAA==",input)==0,"Tape bounds");
    Console.WriteLine("PASS support feet, action zones, rewards, relay, gear and verified input races.");
    Console.WriteLine("PASS progression, suits, badges, rankings and daily isolation");
    for(int level=1;level<=10;level++){
        g=new RunnerGame(level);
        foreach(var t in g.Map.Traps){
            g=new RunnerGame(level);g.Ground=t.Deck;g.X=t.X;g.Y=g.Deck[g.Ground].Y;
            g.Clock=3.6f-t.X*.013f%3.6f+.1f;g.Playing=true;Step();
            Check(g.Hits==1 && g.Lives==2 && g.Respawn>0,"Active trap");
            for(int j=0;j<30;j++)Step();
            Check(g.Invincible>1.8f && g.Respawn<=0,"Respawn protection");
        }
        foreach(var plate in g.Map.Plates){
            g=new RunnerGame(level);
            g.History[0]=new RunnerGame.Trace{X=plate.X,Y=g.Deck[plate.Floor].Y,Floor=plate.Floor,Facing=1};
            g.Written=1;Step(0,0,false,false,true);
            Check(g.Switches>0 && g.Score>=150,"Echo activation");
        }
    }
    var random=new Random(123);
    long allocated=0;
    var timer=System.Diagnostics.Stopwatch.StartNew();
    for(int level=1;level<=10;level++){
        g=new RunnerGame(level,0){Lives=-1}; // Endurance run uses the explicit Practice override.
        long before=GC.GetAllocatedBytesForCurrentThread();
        for(int frame=0;frame<18000;frame++){
            float x=random.Next(-1,2),y=random.Next(-1,2);
            Step(x,y,frame%43==0,frame%137==0,frame%321==0,frame%7!=0);
            if(!float.IsFinite(g.X+g.Y) || g.X<0 || g.X>1672 || g.Ground>=g.Deck.Length ||
               g.Ground>=0 && Abs(g.Y-g.Deck[g.Ground].Y)>1 || g.Count>g.Gems.Length ||
               g.Failed || g.Lives!=-1)throw new Exception("Invalid simulation state at "+level+" / "+frame);
            foreach(var b in g.Bots)
                if(!float.IsFinite(b.X+b.Y) || b.Deck<0 || b.Deck>=g.Deck.Length)throw new Exception("Invalid patrol");
        }
        allocated+=GC.GetAllocatedBytesForCurrentThread()-before;
    }
    Check(allocated<8192,$"Unexpected simulation allocations ({allocated} bytes)");
    Console.WriteLine($"PASS active hazards, echo switches and 180,000 randomized ticks. {allocated} managed bytes during tick loops. {timer.ElapsedMilliseconds} ms.");
}

{
    var p=new HeistProfile();int earned=0;
    for(int i=0;i<7;i++){
        earned+=p.CheckIn(707+i);
        Check(p.CheckIn(707+i)==0 && p.CheckIn(600)==0,"Repeated or backdated login");
    }
    Check(earned==235 && p.LoginChain==7,"Seven-day reward");
    Check(p.CheckIn(715)==10 && p.LoginChain==8,"Visit track after gap");
    Check(p.CheckIn(799)==15 && p.LoginChain==9,"Missed days erased progress");
    for(int day=500;day<610;day++){
        var q=new HeistProfile();
        int old=q.GoalAt(day,1);
        Check(q.SwapGoal(day,1) && !q.SwapGoal(day,2) && q.GoalAt(day,1)!=old,"Swap limit");
        var goals=new System.Collections.Generic.HashSet<int>();
        for(int k=0;k<3;k++)Check(goals.Add(q.GoalAt(day,k)),"Repeated goal");
        g=new RunnerGame(1){Won=true,PeakChain=5,Stuns=1,Replays=1,Deflections=1,Bounty=true,Secret=true,Continued=true};
        Check(q.RecordGoals(g,day)==0 && q.GoalBits==0,"Continued mission");
        g.Continued=false;
        Check(q.RecordGoals(g,day)==40 && q.RecordGoals(g,day)==0 && q.Credits==40 && q.GoalBits==7,"Daily mission award");
        Check(q.RecordGoals(g,day-1)==0 && !q.SwapGoal(day-1,1) && q.GoalsOn(day+1)==0,"UTC rollback");
        g.Daily=true;g.Day=day;
        Check(q.RecordGoals(g,day+1)==0,"Expired daily goal");
    }
    var local=new HeistProfile();
    for(int j=1;j<=6;j++){
        g=new RunnerGame(j){Won=true,Replays=1};
        local.RecordLocalEvent(g,705);
        Check(local.RecordLocalEvent(g,705)==0,"Replay paid a second time");
    }
    int localWeek=HeistProfile.WeekOf(705);
    Check(local.Credits==120 && local.OwnStyle(3) && local.OwnStyle(4+localWeek/4%3),"Local season");
    Check(local.EventRewards(localWeek,6,6,6,6)==0,"Server re-granted local prizes");
    g.Continued=true;
    Check(local.RecordLocalEvent(g,740)==0 && local.LocalWeek==localWeek,"Continued run advanced season");
    g.Continued=false;local.RecordLocalEvent(g,740);
    Check(HeistProfile.Bits(local.LocalDistricts)==1 && local.RecordLocalEvent(g,705)==0,"Season rollback");
    Console.WriteLine("PASS 110 daily mission sets, free swaps, missed days, cooldown and duplicate grant guards");
    Check(p.EventRewards(100,3,1,2,6)==120 && p.EventRewards(100,10,10,10,10)==0,"Weekly prize paid once");
    Check(p.OwnStyle(3) && p.OwnStyle(5) && !p.OwnStyle(4),"Four-week season outfit");
    Check(p.EventRewards(99,8,8,8,10)==0 && p.EventRewards(101,3,0,0,3)==40,"New week and prior week");
    Check(!p.Wear(-1) && !p.Wear(7) && !p.Wear(6),"Locked outfit");
    int before=p.Credits;
    Check(p.Wear(1) && p.Wear(1) && p.Credits==before-100 && p.Valid,"Outfit bought twice");
    Check(p.Wear(0) && p.OwnStyle(1) && p.Wear(3) && p.Valid,"Return to locker");
    Console.WriteLine("PASS visit track, missed days, repeat guard, weekly awards, rotating season and permanent outfits");
}

// The continue belongs to one saved attempt. A training copy is always unranked.
if(args.Length==0){
    for(int n=1;n<=10;n++){
        var easy=new RunnerGame(n,0);
        Check(easy.Lives==5 && easy.AutoJump,"Easy starts with five lives and gap assistance");
        for(int k=1;k<=5;k++){
            easy.Ground=-1;easy.Y=easy.Map.Bottom+300;easy.Respawn=easy.Invincible=0;easy.Playing=true;
            easy.Tick(0,0,false,false,false,false);
            Check(easy.Lives==5-k && easy.Failed==(k==5) && !easy.CanContinue,"Easy failure threshold");
        }
        foreach(int hits in new[]{0,2,5,9}){
            var saved=new RunnerGame(n,0){Lives=-1,Hits=hits,Score=730};
            saved.Upgrade();saved.Upgrade();
            Check(saved.Lives==Math.Max(1,5-hits) && saved.Score==730,"Upgrade old Easy save once");
        }
        g=new RunnerGame(n);
        g.Count=1; g.Gems[0].Taken=true; g.Score=600;
        for(int k=0;k<3;k++){
            g.Ground=-1;g.Y=g.Map.Bottom+300;g.Respawn=g.Invincible=0;g.Playing=true;
            g.Tick(0,0,false,false,false,false);
            Check(g.Lives==2-k && g.CanContinue==(k==2),"Continue availability");
        }
        var originalScore=g.Score;
        g.Written=400;g.Echo=1;g.Dash=.1f;
        Check(g.Recover() && g.Continued && !g.CanContinue && !g.Failed && g.Lives==1,"Checkpoint continue");
        Check(g.Gems[0].Taken && g.Count==1 && g.Score==originalScore && g.Hits==3 &&
              g.Dash==0 && g.Echo==0 && g.Written==0 && g.Invincible>0 && g.Solid(g.Ground),"Pickup, history and protection");
        Check(!g.Recover(),"Duplicate continue");
        g.Ground=-1;g.Y=g.Map.Bottom+300;g.Respawn=g.Invincible=0;
        g.Tick(0,0,false,false,false,false);
        Check(g.Failed && !g.CanContinue && !g.Recover(),"Second final loss");
        Check(g.Recover(true) && g.Lives==-1 && !g.Failed,"Practice after loss");
    }
    foreach(int mode in new[]{0,1,2}){
        g=new RunnerGame(1,mode){Failed=true,Hits=3,Lives=0,DeathCause=2,Daily=true};
        Check(!g.Recover() && !g.Recover(true),"No daily recovery");
        g.Daily=false;g.Weekly=true;
        Check(!g.Recover(),"No relay recovery");
        g.Weekly=false;
        Check(g.CanContinue==(mode==1),"Difficulty-specific continue");
    }
    g=new RunnerGame(1){Failed=true,Hits=3,Lives=0,DeathCause=2};
    g.Bots[0].Y=g.Deck[g.checkpoint].Y;g.Bots[0].X=g.safeX;
    Check(g.Recover() && Abs(g.X-g.Bots[0].X)>=112,"Avoid occupied landing");
    var p=new HeistProfile();
    g.Won=true;g.Clock=3;g.Secret=true;g.Score=5000;
    p.Record(g);p.Record(g);
    Check(g.Stars==1 && p.Unlocked==2 && p.Stars[0]==1 && p.Credits==30 && p.Best[10]==0 &&
          p.Times[10]==0 && p.Caches==0 && p.Contracts==0 && p.Medals==0,"Only story progress, once");
    g=new RunnerGame(3);
    g.Ground=g.Map.LinkDeck;g.X=g.Map.LinkB;g.Y=g.Deck[g.Ground].Y;
    g.Written=217;g.History[0]=new RunnerGame.Trace{Floor=g.Ground,X=g.Map.LinkA,Y=g.Y};
    Check(g.CanCastLink,"Link at end of circular buffer");
    g.EchoCooldown=1;Check(!g.CanCastLink,"Cooling down");g.EchoCooldown=0;
    g.Written=433;g.History[0]=default;
    Check(!g.CanCastLink,"Expired crossing");
    g.History[1]=new RunnerGame.Trace{Floor=g.Ground,X=g.Map.LinkA,Y=g.Y};
    Check(g.CanCastLink,"Oldest recorded position valid");
    g.Tick(0,0,false,false,true,false);
    Check(g.Linked && !g.CanCastLink,"Actual link matches preview");
    g=new RunnerGame(1);
    for(int i=0;i<120 && g.X>RunnerGame.LessonB+24;i++)g.Tick(-1,0,false,false,false,false);
    Check(g.LessonReady && !g.LessonSolved,"First-room split appears on the first crystal");
    int earned=g.Score;
    g.Tick(0,0,false,false,true,false);
    Check(g.LessonSolved && !g.Linked && !g.LessonReady && g.Score==earned,"Optional exercise never affects rankings");
    g=new RunnerGame(1){Ground=RunnerGame.LessonFloor,X=RunnerGame.LessonA,Playing=true,Invincible=10000,AutoJump=false};
    g.Y=g.Deck[g.Ground].Y;
    for(int frame=0;frame<360;frame++){
        float direction=g.Clock>.65f && g.X>RunnerGame.LessonB+10?-1:0;
        HeistRules.Apply(g,HeistRules.Pack(direction,0,g.LessonReady && g.Replays==0?4:0,false));
    }
    Check(g.LessonSolved && g.Replays==1 && !g.Failed,"Demonstrated crossing casts exactly one echo and completes the lesson");
    Console.WriteLine("PASS ten final-loss landings, continued clear, practice, mode isolation and circular Echo guidance");
}
