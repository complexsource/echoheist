using UnityEngine;
using static UnityEngine.Mathf;

namespace ShadowRunner
{
    public sealed partial class RunnerView
    {
        void Overlay()
        {
            bool pause=page==Page.Pause,replace=page==Page.Replace;
            bool clear=!replace && game.Won;
            bool next=clear && (guide?game.Level<10:game.Weekly?CurrentLeg<3:Campaign && game.Level<10);
            bool final=clear && !next && (guide || Campaign);
            int n=replace?requested:game.Level;
            Box(318,91,1036,760,Line,36);Box(321,94,1030,754,Dim(Ink,.96f),33);
            Mid(355,136,962,54,(replace?"NEW RUN":guide?"ROUTE GUIDE":practice?"PRACTICE":game.Weekly?"WEEKLY RELAY":game.Daily?"DAILY HEIST":HeistProfile.Modes[game.Mode])+"    /    "+Vault.Names[n-1].ToUpperInvariant(),36,Ice);
            string title=replace?"REPLACE SAVE?":pause?"PAUSED":clear?(final && Campaign?"CAMPAIGN CLEAR":guide?"ROUTE COMPLETE":"VAULT CLEAR"):Causes[game.DeathCause];
            Mid(346,192,980,123,title,92,White);
            if(replace)
            {
                Mid(373,344,926,66,"Starting this vault will replace your saved run.",38,Gold);
                Mid(361,428,950,69,"Choose Back to keep your current progress.",33,White);
                if(Button(414,645,518,108,"REPLACE & PLAY",true,39))StartRun(n);
                if(Button(957,645,301,108,"BACK"))Show(Page.Levels);
                return;
            }
            float progress=profile.Reduced?1:Clamp01((Time.unscaledTime-changed-.65f)*2.4f);
            if(clear){
                Stars(836,366,CeilToInt(progress*game.Stars),77);
                Mid(373,332,292,64,faster?"PERSONAL BEST":game.Hits==0?"CLEAN":"",34,Ice);
                Mid(1027,332,265,64,earned>0?"+"+earned+" CREDITS":"",34,Gold);
            }
            else Mid(367,326,938,67,game.Count+" / "+game.Gems.Length+" CRYSTALS    /    "+game.Hits+" HITS",40,Gold);
            Mid(353,402,966,60,(clear?RoundToInt(progress*game.Score):game.Score)+" PTS      /      "+game.Clock.ToString("F1")+"s      /      TARGET  "+Vault.Par[n-1]+"s",40,White);
            string stats="CHAIN x"+game.PeakChain+"    /    "+game.Hits+" HITS    /    "+game.Stuns+" STUNNED    /    "+(game.Secret?"CACHE FOUND":"NO CACHE");
            Mid(354,461,964,47,stats,29,Grey);
            string info=reward!=""?reward:pause?practice?"Your campaign save is safe.":!Campaign?"Returning home ends this attempt.":"Contract    /    "+HeistProfile.Brief[n-1]:
                !clear?HintsAfterLoss[game.DeathCause]:game.Weekly?"RELAY    /    "+profile.WeeklyPoints+" PTS":
                Campaign && (profile.Contracts&(1<<(n-1)))==0?"Next goal    /    "+HeistProfile.Brief[n-1]:
                game.Hits>0?"Escape without a hit for a clean star.":game.Clock>Vault.Par[n-1]?"Beat the target for a time star.":"ALL THREE STARS";
            Mid(343,509,986,54,info,32,Ice);
            if(Button(409,581,854,98,pause?"RESUME":next?guide?"NEXT GUIDE":"NEXT VAULT":final?guide?"VIEW PROGRESS":"MISSION DEBRIEF":clear?"RETURN HOME":"TRY AGAIN",true,44)){
                if(pause)Show(Page.Play);else if(final)Show(Page.Finale);else if(next && guide)StartRun(n+1,watch:true);else if(next && game.Weekly)Relay();else if(next)StartRun(n+1);else if(clear)Show(Page.Home);else StartRun(n,false,game.Daily,game.Weekly?game.Leg:-1,practice,guide);
                return;
            }
            if(Button(409,707,263,82,"RESTART",false,34)){StartRun(n,false,game.Daily,game.Weekly?game.Leg:-1,practice,guide);return;}
            if(Button(693,707,287,82,pause?"SETTINGS":"VAULTS",false,34)){if(pause){back=Page.Pause;Show(Page.Settings);}else Show(Page.Levels);}
            if(Button(1001,707,262,82,"HOME",false,34))Show(Page.Home);
        }
        void LinkMarker(int x)
        {
            bool occupied=game.Linked || game.OnPad(x) || game.CopyOnPad(x);
            float y=game.Deck[game.Map.LinkDeck].Y;
            Color c=occupied?Ice:RGB(0xdd99ff);
            Box(x-43,y-9,86,11,Ink,4);Box(x-40,y-8,80,7,c,3);
            if(occupied)return;
            float bounce=profile.Reduced?0:Sin(Time.unscaledTime*4)*3;
            for(int side=-1;side<=1;side+=2){
                Bar(x+side*8,y-24+bounce,24,10,-side*36,Ink);
                Bar(x+side*8,y-24+bounce,21,6,-side*36,c);
            }
        }
        int shownPoints,shownCount,shownSeconds,shownPads;
        string levelId,vaultName,scoreText,countText,timeText,padText;
        static readonly string[] ChainLabels={"","","x2","x3","x4","x5"};
        void ResetReadouts(){
            levelId=game.Level.ToString("00");
            vaultName=guide?"GUIDE":practice?"PRACTICE":Vault.Names[game.Level-1].ToUpperInvariant();
            shownPoints=shownCount=shownSeconds=shownPads=-1;
        }
        void PlayHud()
        {
            Color shade=Dim(Ink,.81f);
            int seconds=CeilToInt(game.Daily?Max(0,game.Deadline-game.Clock):game.Clock);
            if(shownSeconds!=seconds){shownSeconds=seconds;timeText=seconds+"s";}
            if(shownPoints!=game.Score){shownPoints=game.Score;scoreText=game.Score.ToString("N0");}
            if(shownCount!=game.Count){shownCount=game.Count;countText=game.Count+"/"+game.Gems.Length;}
            float w=practice?271:activity<3.6f?421:86;
            Box(24,18,w,69,shade,22);
            Mid(25,15,84,69,levelId,40,Ice);
            if(w>90)Text(121,16,321,69,vaultName,35,White);
            Box(490,18,330,69,shade,22);Bar(529,52,25+(profile.Reduced?0:game.Pop*21),25+(profile.Reduced?0:game.Pop*21),45,Gold);
            Mid(550,15,98,69,countText,36,White);
            Box(665,35,2,34,Line);Mid(671,15,144,69,scoreText,39,Gold);
            Box(832,18,229,69,shade,22);
            if(game.Mode==0 || practice)Mid(837,15,101,69,"FREE",31,White);
            else {
                for(int i=0;i<3;i++){
                    float x=864+i*28;
                    Color c=i<game.Lives?RGB(0xff7989):Line;
                    Icon(8,x,51,13,c);
                }
            }
            Mid(941,15,112,69,timeText,35,game.Daily?seconds<=10?RGB(0xff7989):Gold:Ice);
            float sx=1073;
            if(game.Map.Plates.Count>0){
                Box(sx,18,121,69,shade,19);
                int lit=(game.Switches&1)+((game.Switches>>1)&1);
                if(lit!=shownPads){shownPads=lit;padText="PAD "+lit+"/"+game.Map.Plates.Count;}
                Mid(sx,15,121,69,padText,28,lit==game.Map.Plates.Count?Ice:Gold);sx+=132;
            }
            if(game.Map.LinkDeck>=0){
                LinkMarker(game.Map.LinkA);LinkMarker(game.Map.LinkB);
                Box(sx,18,130,69,shade,19);
                Mid(sx,15,130,69,game.Linked?"LINKED":game.Map.NeedsLink?"LINK 0/1":"BRIDGE",29,game.Linked?Ice:Lilac);
            }
            if(game.Level==10){
                Color c=game.Phase==2?RGB(0xff7583):game.Phase==1?Gold:Ice;
                Box(1345,18,177,69,shade,19);
                Mid(1345,15,177,54,"WARDEN",28,c);
                for(int i=0;i<3;i++)Box(1361+i*50,65,44,7,i<=game.Phase?c:Line,3);
            }
            if(game.Chain>1){
                Box(686,91,119,48,shade,15);
                Mid(688,89,50,44,ChainLabels[game.Chain],32,Gold);
                Box(739,111,51,7,Line,3);Box(739,111,51*Clamp01(game.ChainTime/2.25f),7,Gold,3);
            }
            if(game.Invincible>0 && game.Respawn<=0){
                Box(854,77,185*Clamp01(game.Invincible*.5f),5,Ice,2);
            }
            if(alert>0 && !profile.Reduced)Box(0,0,Width,Height,Dim(Color.red,alert*.44f));
            Box(1545,15,103,79,shade,25);
            for(int i=0;i<2;i++)Box(1578+i*26,35,12,38,White,4);
            if(Hit(1535,0,137,108)){Suspend();return;}
            if(guide){GuideControls();return;}
            string note=toast>0?caption:Coach();
            if(note!=null){
                float width=note.Length>24?828:466;
                Box(836-width/2,853,width,65,shade,21);
                Mid(836-width/2,851,width,65,note,note.Length>52?27:31,game.OnLink?Lilac:White);
            }
            Controls(false);
        }
    }
}
