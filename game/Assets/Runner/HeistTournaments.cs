using System;
using UnityEngine;

namespace EchoHeist {
    public sealed partial class RunnerView {
        [Serializable] sealed class Cup {
            public string id,title,status,appeal,decision,variant;
            public VaultLayout layout;public int layoutRevision;
            public int level,mode,version,coins,points,place;
            public long starts,ends;public bool joined;
        }
        [Serializable] sealed class Standing {public string name;public int points,ms,place;}
        [Serializable] sealed class Cups {public Cup[] events;public Standing[] standings;}
        [Serializable] sealed class CupAction {public string id,action,message;}
        [Serializable] sealed class TrialSubmission {public string id,tape;public int revision;public long ends;}
        Cup playingCup;
        string trialKey="";
        TrialSubmission pendingTrial;
        float trialRetry;
        void LoadTrialQueue(){
            trialKey=Joined?AccountKey+"trial."+PlayerPrefs.GetString(AccountKey+"player-id"):"";
            pendingTrial=null;
            if(trialKey!="" && PlayerPrefs.HasKey(trialKey)){
                try{pendingTrial=JsonUtility.FromJson<TrialSubmission>(PlayerPrefs.GetString(trialKey));}
                catch(ArgumentException){PlayerPrefs.DeleteKey(trialKey);}
            }
        }
        void SubmitTrial(){
            if(pendingTrial==null||!Joined||!CanEnterEvents||busy||Time.unscaledTime<trialRetry||page==Page.Play)return;
            var pending=pendingTrial;string savedKey=trialKey;
            void Clear(){if(savedKey==trialKey && pendingTrial==pending){pendingTrial=null;PlayerPrefs.DeleteKey(savedKey);PlayerPrefs.Save();}}
            if(pending.ends<=UtcSeconds()){Clear();return;}
            trialRetry=Time.unscaledTime+30;
            Call("tournaments/run","POST",JsonUtility.ToJson(pending),(s,r)=>{
                Clear();if(page==Page.Result && playingCup?.id==pending.id)reward="TOURNAMENT RESULT VERIFIED";
            },status=>{if(status==409||status==422){Clear();if(page==Page.Result)reward="EVENT CLOSED OR RESULT INELIGIBLE";}});
        }
        Cups cups;string cupId="",cupMessage="";
        bool cupLoading;
        int standingPage;
        void ReadCups(string selected){
            if(busy||cupLoading){cupMessage="Account sync is busy. Tap Refresh in a moment.";return;}
            cupLoading=true;cupMessage="Loading events...";
            Call("tournaments?build="+MeasurementBuild+(selected==""?"":"&id="+selected),"GET",null,(s,r)=>{
                cupLoading=false;cups=JsonUtility.FromJson<Cups>(s);cupId=selected;
                cupMessage="";standingPage=0;
                if(selected=="" && cups.events.Length>0)ReadCups(cups.events[0].id);
            },status=>{cupLoading=false;cupMessage=status==403?"Google sign-in, eligible event access and ranking consent are required.":"Connection unavailable. Tap Refresh to retry.";});
        }
        void CupCommand(string action,string message=""){
            if(busy||cupLoading||cupId=="")return;
            cupLoading=true;var selected=cupId;
            Call("tournaments","POST",JsonUtility.ToJson(new CupAction{id=selected,action=action,message=message}),(s,r)=>{
                cupLoading=false;ReadCups(selected);
            },status=>{cupLoading=false;cupMessage=status==409?"The event is closed or full. Refresh the calendar.":"This entry could not be saved.";});
        }
        void TournamentScreen(){
            if(Header("TOURNAMENTS","Enter a vault competition and submit a verified campaign run.",Page.Inbox,1064))return;
            if(Button(1064,51,267,84,"REFRESH",false,30))ReadCups("");
            int index=cups?.events==null?-1:Array.FindIndex(cups.events,t=>t.id==cupId);
            if(index<0){Mid(215,377,1240,128,cupMessage.Length>0?cupMessage:"No tournaments scheduled.",37,Grey);return;}
            var t=cups.events[index];long at=UtcSeconds();
            Panel(90,237,864,510,Slate,25);Panel(975,237,603,510,Slate,25);
            Text(135,268,768,84,t.title,48,White);
            Text(135,361,768,67,Vault.Names[t.level-1]+"    /    "+new[]{"Relaxed","Normal","Expert"}[t.mode],34,Mint);
            Text(135,445,768,58,"Winner earns "+t.coins+" event coins",30,Gold);
            Text(135,510,768,62,"Ends "+DateTimeOffset.FromUnixTimeSeconds(t.ends).UtcDateTime.ToString("dd MMM, HH:mm")+" UTC",28,Grey);
            bool open=t.status=="open" && at>=t.starts && at<t.ends;
            if(open && t.version!=HeistRules.Version){Text(137,617,737,78,"Update Echo Heist to play this event.",30,Gold);open=false;}
            if(open && !t.joined && Button(137,617,737,78,"JOIN TOURNAMENT",true,32))CupCommand("enter");
            if(open && t.joined && Button(137,617,737,78,t.layout!=null?"START FIELD TRIAL":"OPEN CAMPAIGN VAULTS",true,32)){
                if(t.layout!=null){if(pendingTrial!=null){cupMessage="A previous result is awaiting delivery.";return;}StartRun(t.level,training:true,fieldLayout:t.layout,cup:t);}
                else {Show(Page.Levels);focusVault=Mathf.Min(t.level-1,profile.Unlocked-1);}return;
            }
            if(!open && t.version==HeistRules.Version)Text(137,617,737,78,t.status=="final"?"FINAL RESULTS":t.status=="cancelled"?"CANCELLED":at<t.starts?"OPENS SOON":"ENTRY CLOSED",34,Lilac);
            Text(1010,263,520,72,"STANDINGS",38,Mint);
            var rows=cups.standings??Array.Empty<Standing>();
            for(int i=standingPage*4;i<Math.Min(rows.Length,standingPage*4+4);i++)Text(1014,352+(i%4)*65,518,62,"#"+(rows[i].place>0?rows[i].place:i+1)+"   "+rows[i].name+"   "+rows[i].points,27,White);
            if(rows.Length==0)Text(1014,383,510,95,"Waiting for the first verified clear.",28,Grey);
            if(standingPage>0 && Button(1010,640,200,64,"PREV",false,23))standingPage--;
            if((standingPage+1)*4<rows.Length && Button(1280,640,230,64,"MORE",false,23))standingPage++;
            if(index>0 && Button(95,789,250,80,"PREV EVENT",false,26))ReadCups(cups.events[index-1].id);
            if(index+1<cups.events.Length && Button(1300,789,278,80,"NEXT EVENT",false,26))ReadCups(cups.events[index+1].id);
            if(t.joined && t.status=="open" && at<t.ends+86400 && string.IsNullOrEmpty(t.appeal)){
                if(Button(638,776,390,64,"REQUEST REVIEW",false,24))Ask("cup-appeal","Review reason (8-140 characters)");
            }
            Mid(260,863,1150,65,cupMessage.Length>0?cupMessage:t.decision??(string.IsNullOrEmpty(t.appeal)?"":"Your appeal was received."),25,Grey);
        }
    }
}
