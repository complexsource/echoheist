using UnityEngine;
using static UnityEngine.Mathf;

namespace ShadowRunner
{
    public sealed partial class RunnerView
    {
        void Overlay()
        {
            bool pause=page==Page.Pause,day=page==Page.Daily,replace=page==Page.Replace;
            bool clear=!day && !replace && game.Won;
            bool next=clear && !game.Daily && game.Level<10;
            int n=day?daily:replace?requested:game.Level;
            Box(318,91,1036,760,Line,36);Box(321,94,1030,754,Dim(Ink,.96f),33);
            Mid(355,136,962,54,(day?"DAILY HEIST":replace?"NEW RUN":game.Daily?"DAILY HEIST":HeistProfile.Modes[game.Mode])+"    /    "+Vault.Names[n-1].ToUpperInvariant(),36,Ice);
            string title=day?"BEAT THE CLOCK":replace?"REPLACE SAVE?":pause?"PAUSED":clear?(game.Level==10 && !game.Daily?"CAMPAIGN CLEAR":"VAULT CLEAR"):game.Clock>=game.Deadline && game.Daily?"TIME UP":"HEIST FAILED";
            Mid(346,192,980,123,title,92,White);
            if(day || replace)
            {
                Mid(373,344,926,66,day?"Normal rules    /    "+Vault.Par[n-1]*1.5f+"s limit    /    No jump assist":"Starting this vault will replace your saved run.",38,Gold);
                Mid(361,428,950,69,day?"Your campaign stays saved. New challenge at 00:00 UTC.":"Choose Back to keep your current progress.",33,White);
                if(day)Mid(370,514,932,61,profile.LastDay==HeistProfile.Today?"TODAY'S BEST    /    "+profile.DailyBest+" PTS":"UNRANKED TODAY",33,Ice);
                if(Button(414,645,518,108,day?"START DAILY":"REPLACE & PLAY",true,39)){
                    if(day)StartRun(n,false,true);else StartRun(n);
                }
                if(Button(957,645,301,108,"BACK"))Show(day?Page.Home:Page.Levels);
                return;
            }
            if(clear)Stars(836,366,game.Stars,77);
            else Mid(367,326,938,67,game.Count+" / "+game.Gems.Length+" CRYSTALS    /    "+game.Hits+" HITS",40,Gold);
            Mid(353,423,966,64,game.Score+" PTS      /      "+game.Clock.ToString("F1")+"s      /      TARGET  "+Vault.Par[n-1]+"s",40,White);
            string info=reward!=""?reward:pause?game.Daily?"Returning home ends this daily run.":"Your current heist is saved.":clear?"Escape, beat the target and take no hits for three stars.":"Use Dash to stun a patrol or Echo to draw it away.";
            Mid(343,491,986,60,info,32,Ice);
            if(Button(409,581,854,98,pause?"RESUME":next?"NEXT VAULT":clear?"RETURN HOME":"TRY AGAIN",true,44)){
                if(pause)Show(Page.Play);else if(next)StartRun(n+1);else if(clear)Show(Page.Home);else StartRun(n,false,game.Daily);
                return;
            }
            if(Button(409,707,263,82,"RESTART",false,34)){StartRun(n,false,game.Daily);return;}
            if(Button(693,707,287,82,pause?"SETTINGS":"VAULTS",false,34)){if(pause){back=Page.Pause;Show(Page.Settings);}else Show(Page.Levels);}
            if(Button(1001,707,262,82,"HOME",false,34))Show(Page.Home);
        }
        void PlayHud()
        {
            Color shade=Dim(Ink,.85f);
            Box(24,18,467,79,shade,21);
            Mid(30,14,99,77,game.Level.ToString("00"),43,Ice);
            Box(129,37,3,41,Line);
            Text(157,14,322,77,Vault.Names[game.Level-1].ToUpperInvariant(),36,White);
            Box(506,18,378,79,shade,21);Bar(554,57,30,30,45,Gold);
            Mid(579,14,120,77,game.Count+"/"+game.Gems.Length,39,White);
            Mid(702,14,170,77,game.Score.ToString("000000"),41,Gold);
            Box(899,18,290,79,shade,21);
            Mid(902,14,147,77,game.Mode==0?"FREE":game.Lives+(game.Lives==1?" LIFE":" LIVES"),34,White);
            Mid(1041,14,142,77,CeilToInt(game.Daily?Max(0,game.Deadline-game.Clock):game.Clock)+"s",37,game.Daily?Gold:Ice);
            if(game.Map.Plates.Count>0){
                Box(1204,18,166,79,shade,21);
                int lit=(game.Switches&1)+((game.Switches>>1)&1);
                Mid(1204,14,166,77,"PAD "+lit+"/"+game.Map.Plates.Count,34,lit==game.Map.Plates.Count?Ice:Gold);
            }
            if(game.Chain>1)Mid(702,94,170,58,"x"+game.Chain,40,Gold);
            if(alert>0 && !profile.Reduced)Box(0,0,Width,Height,Dim(Color.red,alert*.44f));
            Box(1545,15,103,86,shade,25);
            for(int i=0;i<2;i++)Box(1577+i*26,38,13,41,White,4);
            if(Hit(1535,0,137,108)){Suspend();return;}
            if(toast>0 || activity<1.3f || game.Open || game.All){
                string note=toast>0?caption:game.Open?"EXIT OPEN":game.All?"FIND THE AMBER PADS":Vault.Hints[game.Level-1];
                float width=note.Length>27?1100:486;
                Box(836-width/2,848,width,68,shade,24);Mid(836-width/2,844,width,68,note,31,White);
            }
            Vector2 p=stickId==-1?Pad:baseAt;
            float r=112*Size;
            var player=new Vector2(game.X,game.Y-54);
            Color original=GUI.color;
            if((p-player).sqrMagnitude<(r+82)*(r+82))GUI.color=Dim(original,.34f);
            Dot(p.x,p.y,r,Dim(White,.35f));Dot(p.x,p.y,r-4,Dim(Ink,.54f));
            for(int k=0;k<4;k++){
                float angle=k*PI/2;
                var s=p+new Vector2(Cos(angle),Sin(angle))*r*.77f;
                Bar(s.x,s.y,19,7,90*k,White);
            }
            var knob=p+axis*r*.58f;
            Dot(knob.x,knob.y,r*.41f,Dim(Ice,.62f));Dot(knob.x,knob.y,r*.35f,Dim(Slate,.91f));
            for(int i=0;i<3;i++)
            {
                float cd=i==0?0:i==1?game.DashCooldown:game.EchoCooldown;
                r=Radius(i);p=ActionAt(i);
                GUI.color=(p-player).sqrMagnitude<(r+86)*(r+86)?Dim(original,.31f):original;
                var c=i==0?Gold:i==1?Ice:Lilac;
                Dot(p.x,p.y,r,Dim(c,cd>0?.37f:.8f));Dot(p.x,p.y,r-5,Dim(Ink,down && i==0?.28f:.68f));
                if(cd>0)Mid(p.x-r,p.y-r*.92f,2*r,r*1.25f,cd.ToString("F1"),43,White);
                else if(i==2){
                    for(int j=0;j<3;j++) Bar(p.x-23+j*23,p.y-15,35,35,45,Dim(c,.29f+.35f*j));
                }else{
                    for(int j=0;j<2;j++)for(int k=-1;k<=1;k+=2){
                        float a=i==0?k*16:j*30-14,b=i==0?j*27-35:-16+k*15;
                        Bar(p.x+a,p.y+b,43,12,i==0?k*43:-k*44,c);
                    }
                }
                Mid(p.x-r,p.y+r*.16f,r*2,r*.57f,Commands[i],i==0?34:29,White);
            }
            GUI.color=original;
        }
    }
}
