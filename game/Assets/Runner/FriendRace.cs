using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace EchoHeist {
    public sealed partial class RunnerView {
        // Every packet acknowledges a prefix of the two 60 Hz input streams.
        // Position and score never come from another client's display state.
        [Serializable] sealed class Heat {
            public string id,action,room,delta;
            public int level,offset,cursor;
        }
        [Serializable] sealed class HeatState {
            public string room,delta;
            public bool waiting;
            public int delay,remaining,offset,ack;
            public ArenaResult result;
        }
        [Serializable] sealed class ArenaResult {
            public string room,id,name,outcome,reason;
            public int level,points,other,crystals,oppCrystals,ms,coins;
            public long at;
        }
        [Serializable] sealed class Racer {
            public string name,id;
            public int wins,losses,draws;
        }
        [Serializable] sealed class ArenaPage {
            public int wins,losses,draws,prize;
            public bool more,moreRanks;
            public ArenaResult[] rows;
            public Racer[] leaders;
        }
        Heat heat;
        HeatState live;
        ArenaResult podium;
        ArenaPage archive;
        int archiveOffset;
        bool ladder;
        string arenaMessage="";
        float nextHeat,goAt,peerClock,arenaHeight;
        bool racing,verifying;
        string raceError;
        string opponent;
        int retries,played;
        byte[] sendInputs,peerInputs;
        const string ArenaPath="duel/play";
        void QueueHeat(string id,string name,int level){
            if(busy||heat!=null)return;
            raceError=null;inspectRace=null;podium=null;live=null;verifying=racing=false;
            opponent=name;filterVault=level;filterMode=1;section=2;
            heat=new Heat{id=id,level=level};nextHeat=0;retries=played=0;
            peerClock=0;arenaHeight=0;banner="";
            if(page!=Page.Club)Show(Page.Club);
        }
        void LeaveHeat(){
            var old=heat;heat=null;live=null;racing=verifying=false;goAt=0;
            if(art!=null)art.Rival=null;
            if(old!=null && !string.IsNullOrEmpty(old.room) && !busy && OnlineAllowed){
                old.action="leave";old.delta="";
                Call(ArenaPath,"POST",JsonUtility.ToJson(old),(s,r)=>{});
            }
        }
        void HeatPanel(){
            Panel(260,225,1152,615,Slate,30);
            Mid(280,277,1112,62,"MULTIPLAYER ARENA     /     VAULT "+heat.level.ToString("00"),37,Mint);
            Mid(280,361,1112,96,Vault.Names[heat.level-1].ToUpperInvariant(),67,White);
            Mid(280,477,1112,65,"Waiting for "+opponent,40,Gold);
            Mid(280,548,1112,56,"Both tap LIVE or REMATCH. Escape first or lead on points at 4 minutes.",30,Grey);
            Mid(280,611,1112,54,live==null?"Connecting…":"Room closes in "+live.remaining+" s    /    Normal    /    3 lives",29,Ice);
            if(Button(619,692,434,88,"CANCEL",false,35))LeaveHeat();
        }
        void ArenaEnd(ArenaResult result){
            if(!verifying && racing)EndMeasurement("leave");
            podium=result;heat=null;live=null;verifying=racing=false;art.Rival=null;
            earned=0;faster=false;reward="";Show(Page.Result);
            if(result.outcome=="win")PlayCue(Prize,.82f,RewardPulse);
            else PlayCue(Tap,.5f,Contact);
        }
        void HeatTick(){
            if(heat==null || busy)return;
            if(!CanShare||!CanEnterEvents||!Joined){
                if(racing){raceError="Online access changed. Check your Crew profile.";Show(Page.Result);}
                LeaveHeat();return;
            }
            if(Time.unscaledTime<nextHeat)return;
            var match=heat;
            match.action=string.IsNullOrEmpty(match.room)?"join":verifying?"finish":"poll";
            match.delta="";
            if(racing && frames>match.offset){
                int at=match.offset*4,bytes=frames*4-at;
                Buffer.BlockCopy(tape,at,sendInputs,at,bytes);
                match.delta=Convert.ToBase64String(sendInputs,at,bytes);
            }
            float sent=Time.realtimeSinceStartup;
            Call(ArenaPath,"POST",JsonUtility.ToJson(match),(s,r)=>{
                var reply=JsonUtility.FromJson<HeatState>(s);
                if(match!=heat){
                    if(!string.IsNullOrEmpty(reply.room) && string.IsNullOrEmpty(reply.result?.room)){
                        match.room=reply.room;match.action="leave";match.delta="";
                        Call(ArenaPath,"POST",JsonUtility.ToJson(match),(a,b)=>{});
                    }
                    return;
                }
                if(reply==null || string.IsNullOrEmpty(reply.room) ||
                    !string.IsNullOrEmpty(match.room) && match.room!=reply.room ||
                    !reply.waiting && string.IsNullOrEmpty(reply.result?.room) &&
                    (reply.ack<match.offset || reply.ack>(racing?frames:0))){
                    if(racing){raceError="Arena desynced. Check match history.";Show(Page.Result);}
                    else banner="Room changed. Join again.";
                    LeaveHeat();return;
                }
                if(me!=null)connected=true;
                retries=0;live=reply;match.room=live.room;
                if(!string.IsNullOrEmpty(live.result?.room)){ArenaEnd(live.result);return;}
                nextHeat=Time.unscaledTime+(live.waiting?.75f:.22f);
                if(live.waiting)return;
                if(!racing){
                    if(page!=Page.Club){LeaveHeat();return;}
                    racing=true;
                    sendInputs=sendInputs??new byte[HeistRules.TapeLimit*4];
                    peerInputs=peerInputs??new byte[HeistRules.TapeLimit*4];
                    StartRun(match.level,training:true,liveRace:true);
                    art.Rival=new RunnerGame(match.level,1,false);
                    goAt=Time.unscaledTime+Max(0,live.delay*.001f-(Time.realtimeSinceStartup-sent)*.5f);
                }
                match.offset=live.ack;
                if(live.offset==match.cursor && !string.IsNullOrEmpty(live.delta)){
                    var delta=Convert.FromBase64String(live.delta);
                    if(delta.Length%4==0 && delta.Length+match.cursor*4<=peerInputs.Length){
                        Buffer.BlockCopy(delta,0,peerInputs,match.cursor*4,delta.Length);
                        match.cursor+=delta.Length/4;
                    }
                }
                // Do not poll at render speed while the other finish is being verified.
                if(verifying)nextHeat=Time.unscaledTime+.32f;
            },status=>{
                if(match!=heat)return;
                if((status==0||status>=500||status==429) && retries++<3){
                    nextHeat=Time.unscaledTime+retries;return;
                }
                string note=status==422?"Replay could not be verified.":status==403?"Check both players’ sharing settings.":status==409?"Room unavailable. Match vaults and try again.":"Connection lost. Check Arena history.";
                if(racing){
                    if(!verifying)EndMeasurement("leave");
                    raceError=note;Show(Page.Result);
                }else banner=note;
                heat=null;live=null;racing=verifying=false;goAt=0;art.Rival=null;
            });
        }
        void AdvancePeer(){
            if(!racing||heat==null||art.Rival==null||Time.unscaledTime<goAt)return;
            int backlog=heat.cursor-played;
            if(backlog<=0){peerClock=0;return;}
            // Small jitter buffer. Consume each input once, including after a slow frame.
            peerClock+=Min(.12f,Time.unscaledDeltaTime)*60*Clamp(.84f+backlog*.011f,.9f,1.6f);
            int steps=Min(backlog,Max(FloorToInt(peerClock),Min(45,backlog-47)));
            peerClock=Max(0,peerClock-steps);
            for(int i=0;i<steps;i++)HeistRules.Apply(art.Rival,BitConverter.ToInt32(peerInputs,4*played++));
        }
        void FrameBoth(ref float cx,ref float cy,ref float w,ref float h,float dt){
            if(!racing||art.Rival==null)return;
            if(game.InForge && game.Section!=art.Rival.Section){arenaHeight=0;return;}
            float rx=art.Rival.X,ry=art.Rival.Y,ar=w/h;
            // Keep both feet above the thumb zones and both nameplates below the HUD.
            // Fit the full spread immediately, then ease back in as runners converge.
            float dx=Abs(rx-game.X),dy=Abs(ry-game.Y);
            float need=Max(h,Max((dx+110)/(.74f*ar),(dy+190)/.60f));
            if(arenaHeight==0)arenaHeight=need;
            arenaHeight=Lerp(arenaHeight,need,1-Exp(-dt*5));
            h=Max(arenaHeight,need);w=h*ar;
            cx=Clamp(cx,Max(game.X,rx)-.37f*w+55,Min(game.X,rx)+.37f*w-55);
            cy=Clamp(cy,Max(game.Y,ry)-.24f*h,Min(game.Y,ry)+.36f*h-190);
        }
        static string Alias(string value,int limit=15)=>string.IsNullOrEmpty(value)?"Player":value.Length<=limit?value:value.Substring(0,limit-1)+"…";
        void RaceHud(){
            if(!racing||live==null||art.Rival==null)return;
            int left=CeilToInt(goAt-Time.unscaledTime);
            if(left>0){
                Panel(496,294,680,284,Ink,30);
                Mid(502,316,668,61,"LIVE RACE    /    NORMAL",33,Ice);
                Mid(502,367,668,119,left.ToString(),93,Gold);
                Mid(502,494,668,56,"First verified escape wins",31,White);
                return;
            }
            var peer=art.Rival;
            if(game.InForge && game.Section!=peer.Section){
                Box(24-extraX,105-extraY,324,48,Dim(Ink,.89f),14);
                Mid(24-extraX,105-extraY,324,48,game.Section>peer.Section?"RIVAL BEHIND":"RIVAL AHEAD",28,Mint);
                return;
            }
            float x=Clamp(view.x+(peer.X-lens.x)*view.width/lens.width,113-extraX,Width+extraX-113);
            float y=Clamp(view.y+(peer.Y-170-lens.y)*view.height/lens.height,102-extraY,Height-100);
            if(Abs(peer.X-game.X)<80 && Abs(peer.Y-game.Y)<110)x=Clamp(x+(x<Width*.5f?125:-125),113-extraX,Width+extraX-113);
            if(Abs(peer.X-game.X)>125 || Abs(peer.Y-game.Y)>150){
                float ux=Clamp(view.x+(game.X-lens.x)*view.width/lens.width,75-extraX,Width+extraX-75);
                float uy=Clamp(view.y+(game.Y-170-lens.y)*view.height/lens.height,102-extraY,Height-100);
                if(Abs(x-ux)>166 || Abs(y-uy)>48){
                    Box(ux-54,uy,108,42,Dim(Ink,.89f),14);Mid(ux-54,uy-1,108,42,"YOU",26,Gold);
                }
            }
            Box(x-106,y,212,42,Dim(Ink,.89f),14);
            Mid(x-106,y-1,212,42,Alias(opponent,12),26,Mint);
        }
        void OpenArena(bool ranks=false,int offset=0){
            if(busy || !FriendsEnabled || !CanEnterEvents)return;
            inspectRace=null;ladder=ranks;archiveOffset=offset;archive=null;arenaMessage="Loading arena…";
            Show(Page.Arena);
            Call("duel/history?offset="+offset,"GET",null,(s,r)=>{
                archive=JsonUtility.FromJson<ArenaPage>(s);arenaMessage="";
            },status=>arenaMessage=status==403?"Check your online region and friend sharing.":"Could not load arena. Refresh to retry.");
        }
        void ArenaScreen(){
            if(inspectRace!=null){RaceOutcome(inspectRace,true);return;}
            if(Header("MULTIPLAYER ARENA","Normal rules    /    First verified escape wins. Scores freeze when the race ends.",Page.Club,1060))return;
            if(Button(1060,51,271,84,"REFRESH",false,30)&&!busy)OpenArena(ladder,archiveOffset);
            if(archive==null){Mid(100,400,1472,100,arenaMessage,38,Gold);return;}
            var a=archive;
            Panel(88,220,1490,144,Slate,22);
            int total=a.wins+a.losses+a.draws;
            void Stat(int i,string caption,string value,Color tone){
                float x=102+i*218;
                Mid(x,238,208,40,caption,26,Grey);Mid(x,278,208,69,value,49,tone);
            }
            Stat(0,"WINS",a.wins.ToString(),Mint);Stat(1,"LOSSES",a.losses.ToString(),Coral);
            Stat(2,"DRAWS",a.draws.ToString(),White);Stat(3,"WIN RATE",total==0?"—":RoundToInt(100f*a.wins/total)+"%",Gold);
            if(Button(1014,248,539,88,"FIND A FRIEND TO RACE",true,32)){Show(Page.Club);ChangeTab(2);return;}
            if(Button(88,388,380,75,"MATCH HISTORY",!ladder,31))OpenArena(false);
            if(Button(485,388,362,75,"RANKINGS",ladder,31))OpenArena(true);
            Text(882,391,690,68,ladder?"Wins    /    Losses    /    Draws":a.prize>0?"First escape win each UTC day    +"+a.prize+" coins":"Private races    /    No coin prize",28,Ice);
            int count=ladder?a.leaders.Length:a.rows.Length;
            if(count==0)Mid(116,532,1440,89,ladder?"No visible arena wins yet.":"Choose Friends, match vaults and tap LIVE.",37,Grey);
            for(int i=0;i<count;i++){
                int y=484+i*80;
                Panel(88,y,1490,70,Slate,15);
                if(ladder){
                    var r=a.leaders[i];
                    Text(122,y,125,69,"#"+(i+1+archiveOffset),36,Gold);
                    Text(251,y,624,69,r.name,34,r.id==me.id?Mint:White);
                    Text(917,y,620,69,r.wins+" W     "+r.losses+" L     "+r.draws+" D",30,Ice);
                }else{
                    var r=a.rows[i];
                    Text(118,y,197,70,DateTimeOffset.FromUnixTimeSeconds(r.at).UtcDateTime.ToString("dd MMM HH:mm"),27,Grey);
                    Text(320,y,205,70,"VAULT "+r.level.ToString("00"),30,Ice);
                    Text(519,y,370,70,Alias(r.name,18),32,White);
                    Text(912,y,193,70,r.outcome.ToUpperInvariant(),31,r.outcome=="win"?Mint:r.outcome=="loss"?Coral:Grey);
                    Mid(1096,y,251,70,r.points+"  /  "+r.other,32,White);
                    if(Button(1356,y+5,201,60,"DETAILS",false,26)){inspectRace=r;return;}
                }
            }
            if(archiveOffset>0 && Button(88,816,224,71,"PREV",false,29))OpenArena(ladder,archiveOffset-4);
            Mid(348,817,980,62,ladder?"RANKED PLAYERS    /    PAGE "+(1+archiveOffset/4):"UTC    /    YOUR SCORE FIRST    /    PAGE "+(1+archiveOffset/4),27,Grey);
            if((ladder?a.moreRanks:a.more) && Button(1354,816,224,71,"NEXT",false,29))OpenArena(ladder,archiveOffset+4);
        }
        ArenaResult inspectRace;
        void RaceOutcome(ArenaResult r,bool history){
            bool won=r.outcome=="win";
            Color accent=won?Mint:r.outcome=="loss"?Coral:Ice;
            float t=profile.Reduced||history?1:SmoothStep(0,1,Clamp01((Time.unscaledTime-changed-(game.Won?.65f:0))*2.7f));
            Panel(169,48,1334,845,Dim(Ink,.98f),39);
            Box(630,49,412,7,accent,4);
            Mid(203,81,1266,52,"ARENA    /    "+Vault.Names[r.level-1].ToUpperInvariant()+"    /    "+(r.ms*.001f).ToString("F2")+" s",32,Ice);
            Mid(198,147,1276,109,won?"VICTORY":r.outcome=="loss"?"DEFEAT":"DRAW",RoundToInt(72+17*t),accent);
            void Lane(int x,bool local){
                int n=local?r.points:r.other,gems=local?r.crystals:r.oppCrystals;
                bool first=local?won:r.outcome=="loss";
                Color tone=local?Gold:Mint;
                Panel(x,278,566,278,Slate,26);
                Box(x+24,278,518,6,tone,4);
                Mid(x,297,566,40,local?"YOU":"RIVAL",28,tone);
                Mid(x+20,344,526,52,Alias(local?me?.name:r.name,20),37,White);
                Mid(x+20,404,526,70,RoundToInt(n*t).ToString("N0")+" PTS",51,tone);
                Mid(x,484,566,49,gems+" CRYSTALS"+(first?"     /     WINNER":""),28,White);
            }
            Lane(250,true);Lane(856,false);
            Mid(211,580,1250,53,r.reason+(r.coins>0?"    /    +"+r.coins+" EVENT COINS":""),32,accent);
            if(!history && !string.IsNullOrEmpty(r.id) && Button(250,659,566,98,"REMATCH",true,38)&&!busy){QueueHeat(r.id,r.name,r.level);return;}
            if(history){
                if(Button(250,659,566,98,"BACK TO HISTORY",true,34))inspectRace=null;
                if(!string.IsNullOrEmpty(r.id) && Button(856,659,566,98,"RACE AGAIN",false,34)&&!busy)QueueHeat(r.id,r.name,r.level);
            }else if(Button(856,659,566,98,"MATCH HISTORY",false,34)&&!busy){OpenArena();}
            if(Button(632,787,408,72,"HOME",false,30)){inspectRace=null;podium=null;Show(Page.Home);}
        }
    }
}
