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
            bool next=clear && (game.Weekly?game.Leg<2:Campaign && game.Level<10);
            int n=replace?requested:game.Level;
            Box(318,91,1036,760,Line,36);Box(321,94,1030,754,Dim(Ink,.96f),33);
            Mid(355,136,962,54,(replace?"NEW RUN":game.Weekly?"WEEKLY RELAY":game.Daily?"DAILY HEIST":HeistProfile.Modes[game.Mode])+"    /    "+Vault.Names[n-1].ToUpperInvariant(),36,Ice);
            string title=replace?"REPLACE SAVE?":pause?"PAUSED":clear?(game.Level==10 && Campaign?"CAMPAIGN CLEAR":"VAULT CLEAR"):Causes[game.DeathCause];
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
            Mid(353,423,966,64,(clear?RoundToInt(progress*game.Score):game.Score)+" PTS      /      "+game.Clock.ToString("F1")+"s      /      TARGET  "+Vault.Par[n-1]+"s",40,White);
            string info=reward!=""?reward:pause?!Campaign?"Returning home ends this attempt.":"Your current heist is saved.":clear?"Escape, beat the target and take no hits for three stars.":"Use Dash to stun a patrol or Echo to draw it away.";
            Mid(343,491,986,60,info,32,Ice);
            if(Button(409,581,854,98,pause?"RESUME":next?"NEXT VAULT":clear?"RETURN HOME":"TRY AGAIN",true,44)){
                if(pause)Show(Page.Play);else if(next && game.Weekly)Relay();else if(next)StartRun(n+1);else if(clear)Show(Page.Home);else StartRun(n,false,game.Daily,game.Weekly?game.Leg:-1);
                return;
            }
            if(Button(409,707,263,82,"RESTART",false,34)){StartRun(n,false,game.Daily,game.Weekly?game.Leg:-1);return;}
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
        void PlayHud()
        {
            Color shade=Dim(Ink,.81f);
            float w=activity<3.6f?421:86;
            Box(24,18,w,69,shade,22);
            Mid(25,15,84,69,game.Level.ToString("00"),40,Ice);
            if(w>90)Text(121,16,321,69,Vault.Names[game.Level-1].ToUpperInvariant(),35,White);
            Box(490,18,330,69,shade,22);Bar(529,52,25,25,45,Gold);
            Mid(550,15,98,69,game.Count+"/"+game.Gems.Length,36,White);
            Box(665,35,2,34,Line);Mid(671,15,144,69,game.Score.ToString("N0"),39,Gold);
            Box(832,18,229,69,shade,22);
            if(game.Mode==0)Mid(837,15,101,69,"FREE",31,White);
            else {
                for(int i=0;i<3;i++){
                    float x=864+i*28;
                    Color c=i<game.Lives?RGB(0xff7989):Line;
                    Dot(x-5,48,7,c);Dot(x+5,48,7,c);Bar(x,53,16,16,45,c);
                }
            }
            Mid(941,15,112,69,CeilToInt(game.Daily?Max(0,game.Deadline-game.Clock):game.Clock)+"s",35,game.Daily?Gold:Ice);
            float sx=1073;
            if(game.Map.Plates.Count>0){
                Box(sx,18,121,69,shade,19);
                int lit=(game.Switches&1)+((game.Switches>>1)&1);
                Mid(sx,15,121,69,"PAD "+lit+"/"+game.Map.Plates.Count,28,lit==game.Map.Plates.Count?Ice:Gold);sx+=132;
            }
            if(game.Map.LinkDeck>=0){
                LinkMarker(game.Map.LinkA);LinkMarker(game.Map.LinkB);
                Box(sx,18,130,69,shade,19);
                Mid(sx,15,130,69,game.Linked?"LINKED":game.Map.NeedsLink?"LINK 0/1":"BRIDGE",29,game.Linked?Ice:Lilac);
            }
            if(game.Chain>1)Mid(664,89,157,49,"x"+game.Chain,39,Gold);
            if(alert>0 && !profile.Reduced)Box(0,0,Width,Height,Dim(Color.red,alert*.44f));
            Box(1545,15,103,79,shade,25);
            for(int i=0;i<2;i++)Box(1578+i*26,35,12,38,White,4);
            if(Hit(1535,0,137,108)){Suspend();return;}
            bool link=!game.Linked && game.OnLink;
            if(toast>0 || activity<2.5f || game.All || link){
                string note=toast>0?caption:game.Open?"EXIT OPEN":link || game.All && !game.Synced?"Stand on one violet pad. Send Echo to the other.":game.All?"ACTIVATE THE AMBER PADS":Vault.Hints[game.Level-1];
                float width=note.Length>27?824:466;
                Box(836-width/2,853,width,65,shade,21);
                Mid(836-width/2,851,width,65,note,note.Length>52?27:31,link?Lilac:White);
            }
            Controls(false);
        }
    }
}
