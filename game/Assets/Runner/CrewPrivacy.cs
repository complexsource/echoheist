using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace EchoHeist
{
    public sealed partial class RunnerView
    {
        // A sharing choice never grants access to an account or establishes age.
        [Serializable] sealed class Sharing {
            public int revision,notice;
            public bool social,rankings;
        }
        [Serializable] sealed class BlockChoice { public string id;public bool blocked; }
        [Serializable] sealed class Report { public string id,category; }
        enum SafetyView { Closed, Preferences, Withdraw, Revoke, Person, Reason, Block, Blocked, Unblock }
        SafetyView safety;
        Row subject;
        Row[] blocked=Array.Empty<Row>();
        int blockedOffset;
        bool moreBlocks;
        bool withdrawAll;
        const int Notice=1;
        bool FriendsEnabled=>CanShare && Ready && me.privacy!=null && me.privacy.notice==Notice && me.privacy.social;
        static readonly string[] reasons={"alias","unsolicited","replay","conduct"};
        static readonly string[] reasonTitles={"OFFENSIVE NAME","UNWANTED CONTACT","SUSPICIOUS REPLAY","OTHER CONDUCT"};
        void ClearSafety(){
            safety=SafetyView.Closed;subject=null;blocked=Array.Empty<Row>();blockedOffset=0;moreBlocks=false;
        }
        void OpenPrivacy(){
            if(busy || !Ready)return;
            safety=SafetyView.Preferences;banner="";
            Call("privacy","GET",null,(s,r)=>{me.privacy=JsonUtility.FromJson<Sharing>(s);});
        }
        void SetSharing(bool crew,bool rank){
            if(busy || !Ready || me.privacy==null || me.privacy.notice!=Notice)return;
            var request=new Sharing{revision=me.privacy.revision,notice=Notice,social=crew,rankings=rank};
            Call("privacy","PUT",JsonUtility.ToJson(request),(s,r)=>{
                me.privacy=JsonUtility.FromJson<Sharing>(s);
                banner="Sharing settings saved";
                if(!crew){guestTape=null;rows=Array.Empty<Row>();friendsOnly=false;}
                if(safety==SafetyView.Withdraw)safety=SafetyView.Preferences;
            },status=>{
                if(status==409){refresh=true;banner="Settings changed on another device. Review the latest choices.";}
            });
        }
        void RevokeOthers(){
            if(!Joined || busy)return;
            Call("sessions/others","DELETE",null,(s,r)=>{
                secret=confirm="";ClearSafety();
                banner="Other sessions and pending device codes removed.";
            });
        }
        void WithdrawSharing(){
            if(busy || !Joined)return;
            Call("privacy","DELETE",null,(s,r)=>{
                if(me!=null)me.privacy=null;
                rows=Array.Empty<Row>();guestTape=null;friendsOnly=false;confirm="";ClearSafety();
                banner="Sharing stopped. Your save is safe.";refresh=true;
            });
        }
        void LoadBlocks(){
            if(!Ready || busy)return;
            safety=SafetyView.Blocked;
            Call("blocks?page="+blockedOffset,"GET",null,(s,r)=>{
                if(safety!=SafetyView.Blocked)return;
                var pageData=JsonUtility.FromJson<Reply>(s);
                blocked=pageData.rows??Array.Empty<Row>();moreBlocks=pageData.more;
                if(blocked.Length==0 && blockedOffset>0){blockedOffset=0;LoadBlocks();}
            });
        }
        void BlockPlayer(bool block){
            if(!Ready || busy || subject==null)return;
            string id=subject.id;
            Call("block","POST",JsonUtility.ToJson(new BlockChoice{id=id,blocked=block}),(s,r)=>{
                banner=block?"Player blocked. Links and invitations removed.":"Unblocked. No links were restored.";
                if(block){
                    guestTape=null;rows=Array.Empty<Row>();
                    ClearSafety();if(page==Page.Club && section>=1 && section<=3)ListRows();
                }else if(safety==SafetyView.Unblock)LoadBlocks();
            });
        }
        void RevokePanel(){
            Mid(483,325,1050,85,"SIGN OUT OTHER DEVICES?",48,Gold);
            Mid(472,426,1076,67,"Other sessions and unused device codes will stop working.",32,White);
            Mid(472,504,1076,60,"This session, your recovery key and your progress stay safe.",31,Grey);
            if(Button(564,655,425,94,"CANCEL",true,35)&&!busy){confirm="";ClearSafety();}
            if(Button(1014,655,425,94,"SIGN OUT OTHERS",false,32))RevokeOthers();
        }
        void SafetyPanel(){
            Panel(438,222,1142,666,Slate,26);
            if(safety==SafetyView.Revoke){
                RevokePanel();return;
            }
            if(safety==SafetyView.Preferences){
                Text(485,250,720,82,"PRIVACY & SAFETY",46,White);
                if(Button(1274,248,261,77,"DONE",false,30) && !busy){ClearSafety();return;}
                var p=me.privacy;
                if(p==null || p.notice!=Notice){
                    Mid(480,390,1050,90,busy?"CHECKING CHOICES":"SHARING UNAVAILABLE",38,Gold);
                    Mid(480,490,1050,75,"You can still stop all sharing and keep your save.",32,Grey);
                }else if(!CanShare){
                    Mid(486,383,1042,73,"SHARING IS PAUSED",39,Gold);
                    Mid(487,474,1040,77,"You can still review blocks or stop sharing.",32,Grey);
                    if(Button(479,653,1052,77,"SIGN OUT OTHER DEVICES",false,30)&&!busy)safety=SafetyView.Revoke;
                }else{
                    Text(486,355,668,63,"Show my verified scores",37,White);
                    Text(486,422,719,54,"Lists your alias, avatar, points and times on the board.",29,Grey,false,true);
                    if(Button(1230,368,303,87,p.rankings?"VISIBLE":"HIDDEN",p.rankings,31) && !busy)SetSharing(p.social,!p.rankings);
                    Text(486,506,690,60,"Friends and replays",37,White);
                    Text(486,567,716,54,"Allow invites by ID. Friends can race your recorded runs.",29,Grey,false,true);
                    if(Button(1230,517,303,87,p.social?"ON":"OFF",p.social,31) && !busy){
                        if(p.social){withdrawAll=false;safety=SafetyView.Withdraw;}
                        else SetSharing(true,p.rankings);
                    }
                    if(Button(479,653,1052,77,"SIGN OUT OTHER DEVICES",false,30)&&!busy)safety=SafetyView.Revoke;
                }
                if(Button(479,751,515,87,"BLOCKED PLAYERS",false,30) && !busy)LoadBlocks();
                if(Button(1010,751,521,87,"STOP ALL SHARING",false,30) && !busy){withdrawAll=true;safety=SafetyView.Withdraw;}
                return;
            }
            if(safety==SafetyView.Blocked){
                Text(485,247,700,85,"BLOCKED PLAYERS",44,White);
                if(Button(1280,251,251,77,"BACK",false,30)&&!busy)safety=SafetyView.Preferences;
                if(blocked.Length==0)Mid(482,475,1054,104,busy?"LOADING":"NO BLOCKED PLAYERS",39,Ice);
                for(int i=0;i<4 && i<blocked.Length;i++){
                    int y=351+i*99;
                    var row=blocked[i];
                    Text(497,y,619,82,row.id,36,White);
                    if(Button(1171,y,362,78,"UNBLOCK",false,31)&&!busy){subject=row;safety=SafetyView.Unblock;}
                }
                if(blockedOffset>0 && Button(484,774,280,72,"PREVIOUS",false,28)&&!busy){blockedOffset--;LoadBlocks();}
                if(moreBlocks && Button(1257,774,272,72,"NEXT",false,28)&&!busy){blockedOffset++;LoadBlocks();}
                return;
            }
            if(safety==SafetyView.Person || safety==SafetyView.Reason){
                Mid(489,258,1030,81,subject.name,46,White);
                Mid(489,340,1030,60,safety==SafetyView.Person?"Choose an action for this player.":"Choose a reason. Reports go to the moderation queue.",31,Grey);
                if(safety==SafetyView.Person){
                    if(Button(500,464,489,101,"REPORT",false,33))safety=SafetyView.Reason;
                    if(Button(1008,464,501,101,"BLOCK",false,33))safety=SafetyView.Block;
                }else for(int i=0;i<reasons.Length;i++){
                    if(Button(493+i%2*521,437+i/2*109,499,88,reasonTitles[i],false,30)&&!busy){
                        Call("report","POST",JsonUtility.ToJson(new Report{id=subject.id,category=reasons[i]}),(s,r)=>{
                            if(safety==SafetyView.Reason)safety=SafetyView.Person;
                            banner="Report received. You can also block this player.";
                        });
                    }
                }
                if(Button(747,737,514,84,"BACK",false,32)&&!busy)ClearSafety();
                return;
            }
            bool withdraw=safety==SafetyView.Withdraw,unblock=safety==SafetyView.Unblock;
            Mid(471,342,1061,92,withdraw?(withdrawAll?"STOP ALL SHARING?":"TURN OFF FRIENDS?"):unblock?"UNBLOCK PLAYER?":"BLOCK PLAYER?",48,Gold);
            Mid(471,459,1061,64,withdraw?"Friend links, invitations and replay challenges will be removed.":
                unblock?"The player can contact you again if friends are on.":"Remove friend links and prevent new invites or races.",32,White);
            Mid(471,531,1061,59,withdraw?(withdrawAll?"Scores will be hidden. Your cloud save stays available.":"Your ranking choice and cloud save stay the same."):
                unblock?"Previous friend links will stay removed.":"You will no longer see each other on the board.",30,Grey);
            if(Button(495,681,487,89,"CANCEL",true,33)&&!busy)
                safety=withdraw?SafetyView.Preferences:unblock?SafetyView.Blocked:SafetyView.Person;
            if(Button(1007,681,514,89,"CONFIRM",false,33)&&!busy){
                if(!withdraw)BlockPlayer(!unblock);
                else if(withdrawAll)WithdrawSharing();
                else SetSharing(false,me.privacy.rankings);
            }
        }
    }
}
