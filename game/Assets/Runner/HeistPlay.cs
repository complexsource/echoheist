using UnityEngine;
using static UnityEngine.Mathf;

namespace EchoHeist
{
    public sealed partial class RunnerView
    {
        bool hintVisible;
        float idleSince;
        int observedCount,observedSwitches,observedRow,observedHits,lastCause;
        bool observedLink,observedRelay,hintOffered;
        void ResetHintClock(){
            idleSince=game.Clock;observedCount=game.Count;observedSwitches=game.Switches;
            observedRow=game.SavedRow;observedLink=game.Linked;observedRelay=game.Charged;
            observedHits=game.Hits;lastCause=0;hintOffered=false;
        }
        void UpdateHintClock(){
            if(!Campaign)return;
            if(observedCount!=game.Count || observedSwitches!=game.Switches || observedRow!=game.SavedRow ||
                observedLink!=game.Linked || observedRelay!=game.Charged){ResetHintClock();return;}
            bool repeat=false;
            if(game.Hits!=observedHits){
                repeat=lastCause==game.DeathCause && lastCause!=0;
                lastCause=game.DeathCause;observedHits=game.Hits;
            }
            if(!hintOffered && (repeat || game.Clock-idleSince>=12)){
                hintOffered=true;
                caption="Need a clue? Pause and choose Hint.";toast=3.2f;
            }
        }
        string Objective(){
            if(game.Ascending)return game.SummitReady?"Reach the cyan extraction gate.":"Touch the amber relay on the upper deck.";
            if(game.CacheReady)return "Two exits are open.";
            if(FirstSplit && game.LessonReady)return "Tap Echo and hold this pad for an optional link.";
            if(!game.Synced || game.OnLink && !game.Linked)return "Light both violet pads at the same time.";
            if(game.Switches!=(1<<game.Map.Plates.Count)-1)return "Step on the unlit amber switches.";
            if(!game.All)return "Collect the remaining gold crystals.";
            return "Enter the ascent gate, then climb to the roof.";
        }
        void RecoverRun(bool training){
            if(!Campaign)return;
            if(training && !game.Failed)Store();
            if(!game.Recover(training)){hintVisible=true;return;}
            practice=training;guide=false;eligible=false;frames=raceFrame=raceSize=0;art.Rival=null;
            game.Emit=Feedback;reward="";earned=0;faster=false;
            snap=true;overview=0;alert=0;ResetReadouts();ResetHintClock();ResetNearby();
            caption=training?"Practice only. Your saved run is safe.":"One life left. This escape unlocks the next vault.";
            toast=3;Follow(0);
            if(!training)Store();
            Show(Page.Play);
        }
        string NextMove(){
            if(game.Failed)return HintsAfterLoss[game.DeathCause];
            if(game.CanCastLink)return "Cast Echo here and hold this pad while your copy reaches its partner.";
            int floor=-1;float x=game.X;string goal="";
            float best=float.MaxValue;
            void Consider(int deck,float at,string label){
                float d=Abs(game.X-at)+Abs(game.Y-game.Deck[deck].Y)*1.8f;
                if(d>=best)return;best=d;floor=deck;x=at;goal=label;
            }
            if(game.Ascending){
                if(game.SummitReady)Consider(game.Map.Roof,game.Map.Beacon,"rooftop gate");
                else Consider(game.Map.Relay,game.Map.RelayX,"amber relay");
            }else{
                foreach(var gem in game.Gems)if(!gem.Taken)Consider(gem.Floor,gem.X,"crystal");
                for(int i=0;i<game.Map.Plates.Count;i++)if((game.Switches&(1<<i))==0){
                    var plate=game.Map.Plates[i];Consider(plate.Floor,plate.X,"amber switch");
                }
                if(floor<0 && !game.Synced)return "Cross between the violet pads and cast Echo on the second pad.";
                if(floor<0)Consider(game.ExitDeck,game.Exit,"ascent gate");
            }
            if(floor==game.Ground)return "The "+goal+" is on this deck. Move "+(x<game.X?"left.":"right.");
            if(game.Climbing>=0)return "Climb "+(game.Deck[floor].Y<game.Y?"up":"down")+" toward the deck with the "+goal+".";
            for(int i=0;i<game.Ladders.Length;i++){
                var l=game.Ladders[i];if(!game.CanClimb(i))continue;
                bool up=l.Bottom==game.Ground && l.Top==floor,down=l.Top==game.Ground && l.Bottom==floor;
                if(up || down)return "Use the ladder "+(Abs(l.X-game.X)<54?"here":l.X<game.X?"to your left":"to your right")+
                    ". Push "+(up?"up":"down")+" to reach the "+goal+".";
            }
            return "Look "+(game.Deck[floor].Y<game.Y?"above":"below")+" for the "+goal+". Open the map to trace the connecting decks.";
        }
        Vector2[] hintPath;
        int hintLevel,hintPoints,hintStart;
        float hintAt=-1;
        void GuideExcerpt(){
            if(hintLevel!=game.Level || hintPath==null){
                if(guides==null)guides=Resources.Load<TextAsset>("HeistRoutes").text.Trim().Split('\n');
                var inputs=new int[HeistRules.TapeLimit];
                int count=HeistRules.Decode(guides[game.Level-1],inputs);
                var run=new RunnerGame(game.Level);
                hintPath=new Vector2[count/3+1];hintPoints=0;
                for(int i=0;i<count;i++){
                    if(i%3==0)hintPath[hintPoints++]=new Vector2(run.X,run.Y);
                    HeistRules.Apply(run,inputs[i]);
                    if(run.Won || run.Failed)break;
                }
                hintLevel=game.Level;hintAt=-1;
            }
            if(hintPoints<2)return;
            if(hintAt!=game.Clock){
                hintAt=game.Clock;float best=float.MaxValue;
                for(int i=0;i<Max(1,hintPoints-38);i++){
                    float d=(hintPath[i]-new Vector2(game.X,game.Y)).sqrMagnitude;
                    if(d<best){best=d;hintStart=i;}
                }
            }
            int length=Min(38,hintPoints-hintStart);
            float f=profile.Reduced?0:Repeat(Time.unscaledTime*16,length);
            int a=FloorToInt(f),b=Min(a+1,length-1);
            Vector2 runner=Vector2.Lerp(hintPath[hintStart+a],hintPath[hintStart+b],f-a),origin=hintPath[hintStart];
            GUI.BeginGroup(new Rect(310,354,390,138));
            Scenery(game.Map.Theme,new Rect(0,0,390,138));Box(0,0,390,138,Dim(Ink,.77f));
            float X(float value)=>195+(value-origin.x)*.27f;
            float Y(float value)=>77+(value-origin.y)*.27f;
            foreach(var floor in game.Deck)Box(X(floor.L),Y(floor.Y),(floor.R-floor.L)*.27f,6,Grey);
            foreach(var l in game.Ladders){
                float x=X(l.X),top=Y(game.Deck[l.Top].Y),bottom=Y(game.Deck[l.Bottom].Y);
                if(x<0 || x>390 || bottom<0 || top>138)continue;
                Box(x-4,top,2,bottom-top,Gold);Box(x+3,top,2,bottom-top,Gold);
                for(float y=top;y<bottom;y+=9)if(y>0 && y<138)Box(x-4,y,9,2,Gold);
            }
            for(int i=0;i<a;i+=4){var v=hintPath[hintStart+i];Dot(X(v.x),Y(v.y)-4,3,Ice);}
            Dot(X(runner.x),Y(runner.y)-6,8,Ink);Dot(X(runner.x),Y(runner.y)-6,5,Mint);
            GUI.EndGroup();
        }
        void HintPanel(){
            Panel(221,95,1230,750,Dim(Ink,.99f),36);
            Mark(4,312,187,38,Lilac);
            Text(383,140,806,85,"ROUTE HINT",60,White);
            if(Button(1138,142,242,78,"BACK",false,34)){hintVisible=false;return;}
            Panel(286,264,1100,252,Slate,28);
            Mid(306,285,1060,66,Objective(),42,Gold);
            string clue=NextMove();
            bool wrapped=body.wordWrap;body.wordWrap=true;
            GuideExcerpt();
            Text(733,349,630,153,clue,31,White,false,true);body.wordWrap=wrapped;
            var dispatch=VaultDispatch(game.Level);
            bool wrap=body.wordWrap;body.wordWrap=true;
            Text(288,518,1096,108,dispatch!=null?dispatch.body:"Guide plays a recorded escape. Practice starts from this checkpoint.",29,Grey,true,true);
            body.wordWrap=wrap;
            if(Button(285,638,365,104,"SHOW MAP",true,34,4)){hintVisible=false;OpenAtlas(game);return;}
            if(Button(667,638,356,104,"PRACTICE HERE",false,32,19)){RecoverRun(true);return;}
            if(Button(1040,638,346,104,"GUIDE",false,34,3)){pace=1;StartRun(game.Level,watch:true);}
        }
        void Direction(float x,float y,Color color,int icon){
            var p=Project(x,y);
            float l=78-extraX,r=Width-78+extraX,t=153-extraY,b=Height+extraY-158;
            if(p.x>=l && p.x<=r && p.y>=t && p.y<=b)return;
            var q=new Vector2(Clamp(p.x,l,r),Clamp(p.y,t,b));
            if(q.y>490)q.x=Clamp(q.x,516-extraX,1156+extraX);
            Vector2 d=(p-q).normalized;
            Dot(q.x,q.y,34,Dim(Ink,.91f));Mark(icon,q.x,q.y,20,color);
            float a=Atan2(d.y,d.x)*Rad2Deg;
            for(int i=-1;i<=1;i+=2)Bar(q.x+41*d.x-i*6*d.y,q.y+41*d.y+i*6*d.x,17,5,a-i*43,color);
        }
        void Navigator(){
            if(game.Echo>0)Direction(game.EchoX,game.EchoY-50,Lilac,2);
            if(game.Ascending && !game.SummitReady)Direction(game.Map.RelayX,game.Deck[game.Map.Relay].Y-48,Gold,11);
            else if(game.Open){
                var alt=game.Map.CacheRoute;
                if(game.CacheReady && !game.Ascending && Abs(game.X-alt.X)+Abs(game.Y-game.Deck[alt.Bottom].Y)<Abs(game.X-game.Exit)+Abs(game.Y-game.ExitY))
                    Direction(alt.X,game.Deck[alt.Bottom].Y-56,Ice,3);
                else Direction(game.GoalX,game.GoalY-63,Mint,11);
            }
            else if(game.Gems.Length-game.Count<=3 && !game.All){
                float best=float.MaxValue;int pick=-1;
                for(int i=0;i<game.Gems.Length;i++){
                    if(game.Gems[i].Taken)continue;
                    float score=Abs(game.GemY(i)-game.Y)+Abs(game.Gems[i].X-game.X);
                    if(score<best){pick=i;best=score;}
                }
                if(pick>=0)Direction(game.Gems[pick].X,game.GemY(pick),Gold,13);
            }
        }
        bool receiptVisible;
        int goalPrize,weekPrize;
        void ScoreReceipt(){
            Panel(254,64,1164,812,Dim(Ink,.985f),36);
            Text(316,105,812,77,"HEIST RECEIPT",65,White);
            if(Button(1130,105,220,75,"BACK",false,32)){receiptVisible=false;return;}
            string route=game.SideExit?"BLUE SHORTCUT":"MAIN GATE";
            Text(320,190,1040,51,Vault.Names[game.Level-1].ToUpperInvariant()+"    /    "+route,31,Ice);
            int row=0;
            void Item(string name,int value,Color tone){
                float y=266+row++*61;
                Text(334,y,760,57,name,34,White,false,true);
                Mid(1118,y,218,57,value.ToString("N0"),37,tone);
                Box(334,y+59,995,2,Line);
            }
            if(game.RuleSet<7)Item("Crystals and earlier hits",game.Score-game.RoutePoints-game.PatrolPoints-game.TreasurePoints-game.ClearPoints,Gold);
            else Item("Crystals and chains",game.CrystalPoints,Gold);
            Item("Switches, links and ascent",game.RoutePoints,Lilac);
            Item("Cache and rooftop stash",game.TreasurePoints,Ice);
            Item("Patrols and scanner",game.PatrolPoints,Ice);
            Item("Escape, time and bonuses",game.ClearPoints,Mint);
            if(game.RuleSet>=7)Item("Damage",-game.LostPoints,game.LostPoints>0?Coral:Grey);
            Text(332,654,720,85,"TOTAL",53,White);
            Mid(1096,654,270,85,game.Score.ToString("N0"),56,Gold);
            string note=practice?"Training runs never spend or earn credits.":game.Continued?"Clear only. Ranking and bonus goals are off.":
                goalPrize+weekPrize>0?"Mission rewards  +"+(goalPrize+weekPrize)+" CR     /     Total  +"+earned+" CR":"Credits earned this escape    /    +"+earned;
            Text(335,755,980,63,note,31,Mint,false,true);
        }
        void Metric(int x,string label,string value,Color color){
            Panel(x,404,287,89,Slate,15);
            Mid(x,408,287,29,label,24,Grey);Mid(x,435,287,51,value,42,color);
        }
        void Overlay()
        {
            bool pause=page==Page.Pause,replace=page==Page.Replace;
            if(receiptVisible){ScoreReceipt();return;}
            if(mapVisible){MapPanel();return;}
            if(hintVisible){HintPanel();return;}
            bool clear=!replace && game.Won;
            bool next=clear && (guide?game.Level<10:game.Weekly?CurrentLeg<3:Campaign && game.Level<10);
            bool final=clear && !next && (guide || Campaign);
            int n=replace?requested:game.Level;
            Color accent=replace?Gold:pause?Ice:clear?Mint:Coral;
            Box(300,80,1072,778,Line,40);Panel(303,83,1066,772,Dim(Ink,.97f),38);
            Box(728,80,216,7,accent,4);
            if(!replace && Campaign && (pause || game.Failed) && Button(349,101,206,72,"HINT",false,32,4)){hintVisible=true;return;}
            if(pause && !game.Daily && !game.Weekly && Button(1117,101,202,72,"MAP",false,32,4)){OpenAtlas(game);return;}
            if(clear && Button(1084,98,234,74,"RECEIPT",false,30,6)){receiptVisible=true;return;}
            Mark(replace?27:pause?14:clear?11:27,836,126,27,accent);
            Mid(355,152,962,47,(replace?"NEW RUN":guide?"ROUTE GUIDE":practice?"PRACTICE":game.Weekly?"WEEKLY RELAY":game.Daily?"DAILY HEIST":HeistProfile.Modes[game.Mode])+"    /    "+Vault.Names[n-1].ToUpperInvariant(),32,accent);
            string title=replace?"REPLACE SAVE?":pause?"PAUSED":clear?(final && Campaign?"CAMPAIGN CLEAR":guide?"ROUTE COMPLETE":"VAULT CLEAR"):Causes[game.DeathCause];
            Mid(346,197,980,110,title,86,White);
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
                for(int starIndex=0;starIndex<3;starIndex++){
                    float a=Clamp01(progress*3-starIndex);
                    float size=67+(profile.Reduced?0:Sin(a*PI)*18);
                    bool got=a>0 && (starIndex==0 || !game.Continued && (starIndex==1?game.Hits==0:game.Clock<=Vault.Par[n-1]));
                    GUI.DrawTexture(new Rect(836+(starIndex-1)*100-size*.5f,340-size*.5f,size,size),star,ScaleMode.StretchToFill,true,0,got?Gold:Line,0,0);
                }
                if(!game.Continued){
                    Mid(671,377,130,31,"CLEAR",21,Gold);
                    Mid(780,377,110,31,"CLEAN",21,game.Hits==0?Gold:Grey);
                    Mid(876,377,120,31,"TIME",21,game.Clock<=Vault.Par[n-1]?Gold:Grey);
                }
                Mid(373,332,292,64,faster?"PERSONAL BEST":game.Hits==0?"CLEAN":"",34,Ice);
                Mid(1027,332,265,64,earned>0?"+"+RoundToInt(earned*progress)+" CREDITS":"",34,Gold);
            }
            else Mid(367,326,938,67,game.Count+" / "+game.Gems.Length+" CRYSTALS COLLECTED",40,Gold);
            Metric(384,"SCORE",(clear?RoundToInt(progress*game.Score):game.Score).ToString("N0"),Gold);
            Metric(693,"RUN TIME",game.Clock.ToString("F1")+"s",White);
            Metric(1002,"TARGET",Vault.Par[n-1]+"s",Ice);
            Mid(354,496,964,41,"Best chain  "+game.PeakChain+"/5       Hits  "+game.Hits+"       Stuns  "+game.Stuns+"       Cache  "+(game.Secret?"found":"hidden"),28,Grey);
            string info=reward!=""?reward:pause?practice?"Your campaign save is safe.":!Campaign?"Returning home ends this attempt.":"Contract    /    "+HeistProfile.Brief[n-1]:
                !clear?HintsAfterLoss[game.DeathCause]:game.Weekly?"RELAY    /    "+profile.WeeklyPoints+" PTS":
                Campaign && (profile.Contracts&(1<<(n-1)))==0?"Next goal    /    "+HeistProfile.Brief[n-1]:
                game.Hits>0?"Escape without a hit for a clean star.":game.Clock>Vault.Par[n-1]?"Beat the target for a time star.":"ALL THREE STARS";
            Mid(343,536,986,40,info,29,accent);
            if(!pause && game.CanContinue && Campaign){
                if(Button(409,581,854,98,"FREE CONTINUE    /    1 LIFE",true,39,3)){RecoverRun(false);return;}
                if(Button(409,707,263,82,"RESTART",false,33,19)){StartRun(n);return;}
                if(Button(693,707,287,82,"PRACTICE",false,33,4)){RecoverRun(true);return;}
                if(Button(1001,707,262,82,"HOME",false,34))Show(Page.Home);
                Mid(372,799,930,39,"One free checkpoint per run. Clear only, no ranking.",27,Grey);
                return;
            }
            if(Button(409,581,854,98,pause?"RESUME":next?guide?"NEXT GUIDE":"NEXT VAULT":final?guide?"VIEW PROGRESS":"MISSION DEBRIEF":clear?"RETURN HOME":"TRY AGAIN",true,44)){
                if(pause)Show(Page.Play);else if(final)Show(Page.Finale);else if(next && guide)StartRun(n+1,watch:true);else if(next && game.Weekly)Relay();else if(next)StartRun(n+1);else if(clear)Show(Page.Home);else StartRun(n,false,game.Daily,game.Weekly?game.Leg:-1,practice,guide,currentLayout,playingCup);
                return;
            }
            bool learn=!pause && !clear && Campaign;
            if(Button(409,707,263,82,learn?"SEE GUIDE":"RESTART",false,33,learn?3:19)){
                if(learn){pace=1;StartRun(n,watch:true);}else StartRun(n,false,game.Daily,game.Weekly?game.Leg:-1,practice,guide,currentLayout,playingCup);
                return;
            }
            if(Button(693,707,287,82,pause?"SETTINGS":"VAULTS",false,34)){if(pause){back=Page.Pause;Show(Page.Settings);}else Show(Page.Levels);}
            if(Button(1001,707,262,82,"HOME",false,34))Show(Page.Home);
        }
        bool FirstSplit=>Campaign && game.Level==1 && profile.Stars[0]==0 && game.Ground==RunnerGame.LessonFloor && !game.LessonSolved;
        void LinkMarker(int x,bool lesson=false)
        {
            bool occupied=lesson?Abs(game.X-x)<54:game.Linked || game.OnPad(x) || game.CopyOnPad(x);
            var anchor=Project(x,game.Deck[lesson?RunnerGame.LessonFloor:game.Map.LinkDeck].Y);
            x=RoundToInt(anchor.x);float y=anchor.y;
            if(y<80-extraY || y>Height+extraY)return;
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
        float displayPoints;
        struct FloatLabel { public float Time,X,Y;public string Text;public Color Tint; }
        readonly FloatLabel[] floats=new FloatLabel[6];
        static readonly string[] Bonus={"+100","+125","+150","+175","+200"};
        int floatingIndex;
        void Award(string label,float x,float y,Color tint){
            if(profile.Reduced || profile.Saver || guide && pace>1)return;
            floats[floatingIndex++%floats.Length]=new FloatLabel{Time=Time.unscaledTime,X=x,Y=y,Text=label,Tint=tint};
        }
        void PaintAwards(){
            for(int i=0;i<floats.Length;i++){
                var p=floats[i];if(p.Text==null)continue;
                float t=(Time.unscaledTime-p.Time)*1.39f;
                if(t>=1)continue;
                var anchor=Project(p.X,p.Y);
                if(anchor.y<65-extraY || anchor.y>Height+extraY+55)continue;
                float x=Clamp(anchor.x,80-extraX,Width+extraX-80)-76,y=Max(95-extraY,anchor.y-93-57*t);
                float a=Clamp01((1-t)*3);
                Mid(x+2,y+3,152,46,p.Text,36,Dim(Ink,a));Mid(x,y,152,46,p.Text,36,Dim(p.Tint,a));
            }
        }
        string levelId,vaultName,scoreText,countText,timeText,padText;
        static readonly string[] ChainLabels={"","1 / 5    +125","2 / 5    +150","3 / 5    +175","4 / 5    +200","5 / 5    +200"};
        void ResetReadouts(){
            levelId=game.Level.ToString("00");
            vaultName=guide?"GUIDE":practice?"PRACTICE":Vault.Names[game.Level-1].ToUpperInvariant();
            shownPoints=shownCount=shownSeconds=shownPads=-1;
            displayPoints=game.Score;floatingIndex=0;System.Array.Clear(floats,0,floats.Length);
        }
        void PlayHud()
        {
            Color shade=Dim(Ink,.90f);
            PaintAwards();Navigator();
            if(echoDrill){
                string instruction=game.LessonSolved?"LINK COMPLETE":game.LessonReady?"HOLD HERE AND TAP ECHO":"CROSS FROM THE RIGHT PAD TO THE LEFT";
                Panel(450,130,770,70,Ink,15);Mid(463,132,743,65,instruction,29,game.LessonSolved?Mint:Lilac);
                if(Button(528,212,296,64,demonstrating?"TRY IT":"WATCH",false,26)){StartEchoDrill(!demonstrating);return;}
                if(Button(848,212,292,64,"LEAVE DRILL",false,26)){Show(Page.Home);return;}
            }
            if(FirstSplit || echoDrill){LinkMarker(RunnerGame.LessonA,true);LinkMarker(RunnerGame.LessonB,true);}
            if(game.Map.LinkDeck>=0){LinkMarker(game.Map.LinkA);LinkMarker(game.Map.LinkB);}
            var hudMatrix=GUI.matrix;
            GUI.matrix*=Matrix4x4.Translate(new Vector3(0,-extraY,0));
            int seconds=CeilToInt(game.Daily?Max(0,game.Deadline-game.Clock):game.Clock);
            if(shownSeconds!=seconds){shownSeconds=seconds;timeText=seconds+"s";}
            displayPoints=profile.Reduced || profile.Saver?game.Score:MoveTowards(displayPoints,game.Score,Time.unscaledDeltaTime*Max(980,Abs(game.Score-displayPoints)*11));
            int total=RoundToInt(displayPoints);
            if(shownPoints!=total){shownPoints=total;scoreText=total.ToString("N0");}
            if(shownCount!=game.Count){shownCount=game.Count;countText=game.Count+"/"+game.Gems.Length;}
            float w=practice?271:activity<3.6f?421:86;
            GUI.matrix*=Matrix4x4.Translate(new Vector3(-extraX,0,0));
            Box(24,18,w,69,shade,22);
            Mid(25,15,84,69,levelId,40,Ice);
            if(w>90)Text(121,16,321,69,vaultName,35,White);
            GUI.matrix=hudMatrix*Matrix4x4.Translate(new Vector3(0,-extraY,0));
            Box(490,18,330,69,shade,22);Mark(13,525,51,22+(profile.Reduced?0:game.Pop*19),Gold);
            Box(516,80,274,5,Line,3);if(game.Count>0)Box(516,80,274f*game.Count/game.Gems.Length,5,game.All?Mint:Gold,3);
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
            if(game.Ascending){
                Box(sx,18,257,69,shade,19);
                Mid(sx,15,257,69,game.SummitReady?"ROOF OPEN":"RELAY REQUIRED",30,game.SummitReady?Ice:Gold);
            }
            if(!game.Ascending && game.Map.Plates.Count>0){
                Box(sx,18,121,69,shade,19);
                int lit=(game.Switches&1)+((game.Switches>>1)&1);
                if(lit!=shownPads){shownPads=lit;padText="PAD "+lit+"/"+game.Map.Plates.Count;}
                Mid(sx,15,121,69,padText,28,lit==game.Map.Plates.Count?Ice:Gold);sx+=132;
            }
            if(!game.Ascending && game.Map.LinkDeck>=0){
                Box(sx,18,130,69,shade,19);
                Mid(sx,15,130,69,game.Linked?"LINKED":game.Map.NeedsLink?"LINK 0/1":"BRIDGE",29,game.Linked?Ice:Lilac);
            }
            if(!game.Ascending && game.Level==10){
                Color c=game.Phase==2?RGB(0xff7583):game.Phase==1?Gold:Ice;
                Box(1345,18,177,69,shade,19);
                Mid(1345,15,177,54,"WARDEN",28,c);
                for(int i=0;i<3;i++)Box(1361+i*50,65,44,7,i<=game.Phase?c:Line,3);
            }
            if(game.Chain>0){
                Box(581,93,226,50,shade,15);
                Mark(13,607,116,13,Gold);
                Mid(625,94,170,39,ChainLabels[game.Chain],28,Gold);
                Box(606,133,174,4,Line,2);Box(606,133,174*Clamp01(game.ChainTime/2.25f),4,Gold,2);
            }
            if(game.Invincible>0 && game.Respawn<=0){
                Box(854,77,185*Clamp01(game.Invincible*.5f),5,Ice,2);
            }
            GUI.matrix=hudMatrix;
            if(alert>0 && !profile.Reduced){
                Box(view.x,view.y,view.width,12,Dim(Coral,alert*2));Box(view.x,view.yMax-12,view.width,12,Dim(Coral,alert*2));
            }
            if(game.Echo>0 && !guide){
                Box(31-extraX,93-extraY,176,13,shade,6);Box(34-extraX,96-extraY,170*Clamp01(game.Echo/3.6f),7,Lilac,4);
            }
            Box(1545+extraX,15-extraY,103,79,shade,25);
            Mark(14,1597+extraX,54-extraY,28,White);
            if(Hit(1535+extraX,-extraY,137,108)){Suspend();return;}
            if(guide){GuideControls();return;}
            string note=toast>0?caption:Coach();
            if(note!=null){
                float width=note.Length>24?808:466;
                Box(836-width/2,853+extraY,width,65,shade,21);
                Mid(836-width/2,851+extraY,width,65,note,note.Length>52?26:30,game.OnLink?Lilac:White);
            }
            Controls(false);
        }
    }
}
