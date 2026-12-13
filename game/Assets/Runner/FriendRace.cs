using System;
using UnityEngine;

namespace EchoHeist {
    public sealed partial class RunnerView {
        [Serializable] sealed class Heat {
            public string id,action,room,tape;
            public int level,count;
        }
        [Serializable] sealed class HeatState {
            public string room;
            public bool waiting;
            public int delay,remaining,peer,mine,theirs;
        }
        Heat heat;
        HeatState live;
        float nextHeat,goAt;
        bool racing;
        string opponent;
        void LeaveHeat(){
            var old=heat;heat=null;live=null;racing=false;goAt=0;
            if(old!=null && old.room!=null && !busy && OnlineAllowed){
                old.action="leave";old.tape="";
                Call("duel","POST",JsonUtility.ToJson(old),(s,r)=>{});
            }
        }
        void HeatPanel(){
            Panel(440,235,1130,620,Slate,28);
            Mid(465,301,1080,90,"LIVE RACE    /    VAULT "+heat.level.ToString("00"),51,Mint);
            Mid(465,412,1080,81,"Waiting for "+opponent,42,White);
            Mid(465,511,1080,65,"Both players select LIVE on the same vault. Normal rules.",31,Grey);
            Mid(465,583,1080,62,live==null?"Connecting…":"Room closes in "+live.remaining+" s    /    No stakes",29,Ice);
            if(Button(782,699,445,85,"CANCEL",false,36))LeaveHeat();
        }
        void HeatTick(){
            if(heat==null||busy)return;
            if(!CanShare||!CanEnterEvents||!Joined){LeaveHeat();return;}
            if(Time.unscaledTime<nextHeat)return;
            var match=heat;
            match.action=match.room==null?"join":match.tape!=null?"finish":"poll";
            match.count=racing?game.Count:0;
            float sent=Time.realtimeSinceStartup;
            Call("duel","POST",JsonUtility.ToJson(match),(s,r)=>{
                if(match!=heat)return;
                retries=0;live=JsonUtility.FromJson<HeatState>(s);match.room=live.room;
                nextHeat=Time.unscaledTime+1;
                if(live.waiting)return;
                if(!racing){
                    if(page!=Page.Club){LeaveHeat();return;}
                    racing=true;
                    StartRun(match.level,training:true,liveRace:true);
                    goAt=Time.unscaledTime+Mathf.Max(0,live.delay*.001f-(Time.realtimeSinceStartup-sent)*.5f);
                    return;
                }
                if(live.mine>0){
                    match.tape=null;
                    reward=live.theirs==0?"FINISH VERIFIED    /    WAITING FOR RIVAL":
                        (live.mine==live.theirs?"DRAW":live.mine<live.theirs?"YOU WIN":"RIVAL WINS")+"    /    "+
                        (live.mine*.001f).ToString("F2")+" s   vs   "+(live.theirs*.001f).ToString("F2")+" s";
                    if(live.theirs>0)nextHeat=float.PositiveInfinity;
                }
            },status=>{
                if(match!=heat)return;
                if((status==0||status>=500) && live!=null && Time.realtimeSinceStartup-sent<15 && retries++<2){
                    nextHeat=Time.unscaledTime+2;return;
                }
                string note=status==422?"Finish could not be verified.":status==403?"Race access unavailable.":"Room closed. Choose the same vault and retry.";
                if(!racing)banner=note;
                else if(page==Page.Result)reward=note;
                else{caption="Rival disconnected. Finish as practice.";toast=4;}
                heat=null;racing=false;goAt=0;live=null;
            });
        }
        int retries;
        void RaceHud(){
            if(!racing||live==null)return;
            int left=Mathf.CeilToInt(goAt-Time.unscaledTime);
            if(left>0){
                Panel(549,320,574,231,Ink,30);
                Mid(552,343,568,61,"LIVE RACE   /   NORMAL",33,Ice);
                Mid(552,405,568,119,left.ToString(),93,Gold);
            }else{
                Box(661,99,350,55,Dim(Ink,.88f),20);
                Mid(665,99,342,55,live.theirs>0?"RIVAL FINISHED":"RIVAL    "+live.peer+" / "+game.Gems.Length,29,Lilac);
            }
        }
    }
}
