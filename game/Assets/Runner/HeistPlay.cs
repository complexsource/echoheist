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
            if(game.District)return Vault.DistrictNames[game.Room.World]+"   /   "+(game.Section+1)+" of "+game.Map.Rooms.Length+"   /   "+Vault.Powers[game.Room.World];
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
            if(game.Inside)return game.TrialHint();
            if(game.District)return game.Prompt();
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
        void GuideExcerpt(){
            ShowMiniature(new Rect(310,354,390,138),game,2);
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
        Vector2 BellTarget(){
            var room=game.Room;int k=game.NextBell;
            return Project(room.At(room.Node(k)),room.Y-room.Depth(k)-52);
        }
        void SonarMarker(){
            var c=game.Room;int k=game.NextBell;
            var p=BellTarget();
            float top=154-extraY,bottom=Height+extraY-156;
            if(p.x<78-extraX || p.x>Width-78+extraX || p.y<top || p.y>bottom){
                Direction(c.At(c.Node(k)),c.Y-c.Depth(k)-52,Lilac,2);return;
            }
            bool near=game.BellInReach,ready=near && game.EchoCooldown<=0;
            float wave=profile.Reduced || profile.Saver?0:Sin(game.Clock*5);
            float r=near?37+3*wave:29;
            // Put the ability glyph above the pearl while it is still visible.
            // Once collected, the glyph occupies the empty socket until unlocked.
            float y=p.y;
            if(!game.Gems[game.Section*3+k].Taken)y+=p.y>top+105?-95:95;
            Color edge=ready?White:Lilac;
            Dot(p.x,y,r+4,edge);Dot(p.x,y,r,ready?RGB(0x743bea):Ink);
            Mark(2,p.x,y,r*.78f,edge);
            if(game.AtLock && !near){
                float x=Clamp(Project(game.X,game.Y-64).x,100-extraX,Width-100+extraX);
                int d=game.Y>c.Y-c.Depth(k)?-1:1;
                float a=Clamp(Project(game.X,game.Y-64).y+d*(117+5*wave),top,bottom);
                for(int s=-1;s<=1;s+=2)Bar(x+s*12,a,32,9,-s*d*35,Lilac);
            }
        }
        void Navigator(){
            if(game.District){
                if(game.Transfer!=0)return;
                int i=game.Missing;
                if(game.InBay && game.NextBell>=0 && (game.AtLock || i<0 || i%3>=game.NextBell)){
                    SonarMarker();return;
                }
                if(game.InForge && game.NeedsFuse && !game.Fuse && game.Cooled)
                    Direction(game.EnemyX,game.EnemyY-79,Coral,27);
                else if(game.InForge && !game.Cooled && !game.NeedsInlet && (game.HasValve || game.HasDrone || game.LowDuct || game.Room.Form==6) && (!game.Room.Hoist || game.Powered))
                    Direction(game.Room.At(game.Station),game.Room.Y-game.Room.Rise-65,Ice,game.HasDrone?2:20);
                else if(i>=0)Direction(game.Gems[i].X,game.GemY(i),Gold,13);
                else Direction(game.Room.At(1570),game.Room.ExitHeight-65,Mint,11);
                return;
            }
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
            Text(332,105,770,77,"HEIST RECEIPT",65,White);
            if(Button(1118,105,222,75,"BACK",false,32)){receiptVisible=false;return;}
            string route=game.SideExit?"BLUE SHORTCUT":"MAIN GATE";
            Text(332,190,1008,51,Vault.Names[game.Level-1].ToUpperInvariant()+"    /    "+route,31,Ice);
            int row=0;
            void Item(string name,int value,Color tone){
                float y=254+row++*(game.RuleSet>=7?64:77);
                Text(332,y,760,60,name,34,White,false,true);
                Mid(1100,y,240,60,value.ToString("N0"),37,tone);
                Box(332,y+62,1008,2,Line);
            }
            if(game.RuleSet<7)Item("Crystals and earlier hits",game.Score-game.RoutePoints-game.PatrolPoints-game.TreasurePoints-game.ClearPoints,Gold);
            else Item("Crystals and chains",game.CrystalPoints,Gold);
            Item(game.Evolved?"Switches, passages and seals":"Switches, links and ascent",game.RoutePoints,Lilac);
            Item("Cache and rooftop stash",game.TreasurePoints,Ice);
            Item("Patrols and scanner",game.PatrolPoints,Ice);
            Item("Escape, time and bonuses",game.ClearPoints,Mint);
            if(game.RuleSet>=7)Item("Damage",-game.LostPoints,game.LostPoints>0?Coral:Grey);
            Text(332,654,720,85,"TOTAL",53,White);
            Mid(1100,654,240,85,game.Score.ToString("N0"),56,Gold);
            string note=practice?"Training runs never spend or earn credits.":game.Continued?"Clear only. Ranking and bonus goals are off.":
                goalPrize+weekPrize>0?"Mission rewards  +"+(goalPrize+weekPrize)+" CR     /     Total  +"+earned+" CR":"Credits earned this escape    /    +"+earned;
            Text(332,755,1008,63,note,31,Mint,false,true);
        }
        // The award strip, metric cards and lower actions use the same three columns.
        static readonly string[] DispatchLines={
            "The rooftops are dark. Follow the signal to the Watch.",
            "Someone hid a power cell beneath the reef. Listen for its song.",
            "The city is burning its last fuel. Steal the furnace key.",
            "An owl carries the stolen wind. Let your double lead it away.",
            "A second courier is running through yesterday. Follow the shadow."};
        static readonly string[] FinalDispatch={
            "Bait the watchdog. Link the alarms. Reflect the beam.",
            "Dodge the wave. Dive. Play the deep chord.",
            "Break the armour. Bait the hammer. Cool the king.",
            "Draw a dive. Reverse the bells. Turn the wind.",
            "Hold the shadow. Reflect the hand. Reunite at dawn."};
        static readonly string[] DistrictEnding={
            "The grid wakes. A signal answers beneath the bay.",
            "The deep locks fall. Steam rises from the old foundry.",
            "The last turbine turns. A sky garden stirs above the smoke.",
            "The wind returns. A broken clock points to the Keep.",
            "Day breaks. A beacon lights beyond the Keep."};
        const int ResultLeft=356,ResultWidth=960,ResultGap=24;
        const int ResultCell=(ResultWidth-2*ResultGap)/3;
        const int PrimaryY=606,SecondaryY=728;
        static int ResultX(int i)=>ResultLeft+i*(ResultCell+ResultGap);
        void Metric(int column,string label,string value,Color color){
            int x=ResultX(column);
            Panel(x,375,ResultCell,105,Slate,18);
            Mid(x+12,383,ResultCell-24,32,label,25,Grey);
            Mid(x+12,418,ResultCell-24,53,value,43,color);
        }
        void RunDetail(int column,string value){
            int x=ResultLeft+column*ResultWidth/4;
            if(column>0)Box(x-1,503,2,24,Line);
            Mid(x+6,494,ResultWidth/4-12,42,value,29,Grey);
        }
        void AwardStar(int column,string caption,bool achieved,float progress){
            float phase=Clamp01(progress*3-column);
            // Even at maximum scale (78), the star clears the title and the caption.
            float size=64+(profile.Reduced?0:Sin(phase*PI)*14);
            float x=Width/2+(column-1)*104;
            bool lit=achieved && phase>0;
            GUI.DrawTexture(new Rect(x-size/2,285-size/2,size,size),star,ScaleMode.StretchToFill,true,0,lit?Gold:Line,0,0);
            Mid(x-50,328,100,30,caption,23,lit?Gold:Grey);
        }
        void Overlay()
        {
            if(page==Page.Result && raceError!=null){
                Panel(252,263,1168,415,Ink,36);
                Mid(276,318,1120,82,"RACE INTERRUPTED",57,Ice);
                Mid(276,417,1120,75,raceError,34,White);
                if(Button(616,540,440,82,"HOME",true,33))Show(Page.Home);
                return;
            }
            if(page==Page.Result && podium!=null){RaceOutcome(podium,false);return;}
            if(page==Page.Result && verifying){
                Panel(352,340,968,260,Ink,28);
                Mid(366,378,940,88,"CHECKING BOTH RUNS",54,Gold);
                Mid(366,476,940,62,"Waiting for the official result…",34,White);
                return;
            }
            bool pause=page==Page.Pause,replace=page==Page.Replace;
            if(receiptVisible){ScoreReceipt();return;}
            if(mapVisible){MapPanel();return;}
            if(hintVisible){HintPanel();return;}
            bool clear=!replace && game.Won;
            bool next=clear && (guide?game.Level<Vault.Count:game.Weekly?CurrentLeg<3:Campaign && game.Level<Vault.Count);
            bool final=clear && !next && (guide || Campaign);
            int n=replace?requested:game.Level;
            Color accent=replace?Gold:pause?Ice:clear?Mint:Coral;
            bool canContinue=!pause && !replace && game.CanContinue && Campaign;
            int topY=replace?185:56,frameHeight=replace?571:canContinue?836:814;
            Box(300,topY,1072,frameHeight,Line,40);
            Panel(303,topY+3,1066,frameHeight-6,Dim(Ink,.97f),38);
            Box(728,topY,216,7,accent,4);
            if(clear && game.Evolved && game.Finale){
                float phase=profile.Reduced?1:Clamp01(Time.unscaledTime-changed);
                for(int k=0;k<3;k++){
                    float u=SmoothStep(0,1,Clamp01(phase*2-k*.4f));
                    if(!profile.Reduced && u>0 && u<1){
                        for(int p=0;p<5;p++){
                            float theta=1.2566f*p+k;
                            Dot(357+74*k+Cos(theta)*34*u,103+Sin(theta)*34*u,4,Dim(Mint,1-u));
                        }
                    }
                    Mark(6,357+74*k,119-17*u,19+5*u,Dim(Gold,u));
                }
            }
            if(!replace && Campaign && (pause || game.Failed) && Button(ResultLeft,80,218,74,"HINT",false,32,4)){hintVisible=true;return;}
            if(pause && !game.Daily && !game.Weekly && Button(1098,80,218,74,"MAP",false,32,4)){OpenAtlas(game);return;}
            if(clear && !game.Map.Custom && !racing && Button(1098,80,218,74,"RECEIPT",false,30,6)){receiptVisible=true;return;}
            string mode=replace?"NEW RUN":guide?"ROUTE GUIDE":racing?"LIVE RACE":practice?"PRACTICE":game.Weekly?"WEEKLY RELAY":game.Daily?"DAILY HEIST":HeistProfile.Modes[game.Mode];
            string heading=Nav(mode)+"    /    "+(!replace && game.Map.Custom?"FIELD COURSE":Vault.Names[n-1].ToUpperInvariant());
            int headerY=topY+60,headingSize=FitLabel(display,heading,31,428);
            float labelWidth=Min(428,LabelWidth(heading,headingSize));
            Mark(replace?27:pause?14:clear?11:27,Width/2-labelWidth/2-9,headerY,22,accent);
            Mid(652,headerY-24,428,48,heading,headingSize,accent);
            string title=replace?"REPLACE SAVE?":pause?"PAUSED":clear?(final && Campaign?"CAMPAIGN CLEAR":guide?"ROUTE COMPLETE":"VAULT CLEAR"):Causes[game.DeathCause];
            Mid(ResultLeft,topY+93,ResultWidth,89,Nav(title),74,White);
            if(replace)
            {
                Mid(373,409,926,66,"Starting this vault will replace your saved run.",38,Gold);
                Mid(361,486,950,69,"Choose Back to keep your current progress.",33,White);
                if(Button(414,601,518,100,"REPLACE & PLAY",true,39))StartRun(n);
                if(Button(957,601,301,100,"BACK"))Show(Page.Levels);
                return;
            }
            float progress=profile.Reduced?1:Clamp01((Time.unscaledTime-changed-.65f)*2.4f);
            if(clear && (game.Map.Custom || racing)){
                Mid(365,268,942,65,game.Count+" / "+game.Gems.Length+" CRYSTALS   /   "+(game.Hits==0?"CLEAN ESCAPE":game.Hits+" HITS"),39,Gold);
            }else if(clear){
                AwardStar(0,"CLEAR",true,progress);
                AwardStar(1,"CLEAN",!game.Continued && game.Hits==0,progress);
                AwardStar(2,"TIME",!game.Continued && game.Clock<=game.Target,progress);
                Mid(ResultX(0),269,ResultCell,64,faster?"PERSONAL BEST":game.Hits==0?"CLEAN":"",34,Ice);
                Mid(ResultX(2),269,ResultCell,64,earned>0?"+"+RoundToInt(earned*progress)+" CREDITS":"",34,Gold);
            }
            else Mid(ResultLeft,268,ResultWidth,65,game.Count+" / "+game.Gems.Length+" CRYSTALS COLLECTED",40,Gold);
            Metric(0,"SCORE",(clear?RoundToInt(progress*game.Score):game.Score).ToString("N0"),Gold);
            Metric(1,"RUN TIME",game.Clock.ToString("F1")+"s",White);
            if(game.Map.Custom)Metric(2,"DECKS",currentLayout.rows.Length.ToString(),Ice);
            else if(racing)Metric(2,"RIVAL",art.Rival==null?"…":art.Rival.Score+" PTS",Ice);
            else Metric(2,"TARGET",game.Target+"s",Ice);
            RunDetail(0,"Best chain  "+game.PeakChain+"/5");
            RunDetail(1,"Hits  "+game.Hits);
            RunDetail(2,"Stuns  "+game.Stuns);
            RunDetail(3,"Cache  "+(game.Secret?"found":"hidden"));
            string info=pause && racing?"Clock runs during pause. Home or restart forfeits after GO.":reward!=""?reward:pause?practice?"Your campaign save is safe.":!Campaign?"Returning home ends this attempt.":"Contract    /    "+HeistProfile.Brief[n-1]:
                !clear?HintsAfterLoss[game.DeathCause]:game.Finale && Campaign?DistrictEnding[game.Zone]:game.Weekly?"RELAY    /    "+profile.WeeklyPoints+" PTS":
                Campaign && !profile.Paid(n-1)?"Next goal    /    "+HeistProfile.Brief[n-1]:
                game.Hits>0?"Escape without a hit for a clean star.":game.Clock>game.Target?"Beat the target for a time star.":"ALL THREE STARS";
            Mid(ResultLeft,545,ResultWidth,41,info,30,accent);
            if(canContinue){
                if(Button(ResultLeft,PrimaryY,ResultWidth,98,"FREE CONTINUE    /    1 LIFE",true,39,3)){RecoverRun(false);return;}
                if(Button(ResultX(0),SecondaryY,ResultCell,86,"RESTART",false,33,19)){StartRun(n);return;}
                if(Button(ResultX(1),SecondaryY,ResultCell,86,"PRACTICE",false,33,4)){RecoverRun(true);return;}
                if(Button(ResultX(2),SecondaryY,ResultCell,86,"HOME",false,34))Show(Page.Home);
                Mid(372,833,930,39,"One free checkpoint per run. Clear only, no ranking.",27,Grey);
                return;
            }
            if(Button(ResultLeft,PrimaryY,ResultWidth,98,pause?"RESUME":next?guide?"NEXT GUIDE":"NEXT VAULT":final?guide?"VIEW PROGRESS":"MISSION DEBRIEF":clear?"RETURN HOME":"TRY AGAIN",true,44)){
                if(pause)Show(Page.Play);else if(final)Show(Page.Finale);else if(next && guide)StartRun(n+1,watch:true);else if(next && game.Weekly)Relay();else if(next)StartRun(n+1);else if(clear)Show(Page.Home);else StartRun(n,false,game.Daily,game.Weekly?game.Leg:-1,practice,guide,currentLayout,playingCup);
                return;
            }
            bool learn=!pause && !clear && Campaign;
            if(Button(ResultX(0),SecondaryY,ResultCell,86,learn?"SEE GUIDE":"RESTART",false,33,learn?3:19)){
                if(learn){pace=1;StartRun(n,watch:true);}else StartRun(n,false,game.Daily,game.Weekly?game.Leg:-1,practice,guide,currentLayout,playingCup);
                return;
            }
            if(Button(ResultX(1),SecondaryY,ResultCell,86,pause?"SETTINGS":"VAULTS",false,34)){if(pause){back=Page.Pause;Show(Page.Settings);}else Show(Page.Levels);}
            if(Button(ResultX(2),SecondaryY,ResultCell,86,"HOME",false,34))Show(Page.Home);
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
        static readonly string[] MachineNames={"DRONE","SLIDE","VALVE","CLIMB","FUSE","PRESS","COIL","RAM","DUCT","FORGE"};
        int shownRoom;
        string roomText,levelId,vaultName,scoreText,countText,timeText,padText;
        static readonly string[] ChainLabels={"","1 / 5    +125","2 / 5    +150","3 / 5    +175","4 / 5    +200","5 / 5    +200"};
        void ResetReadouts(){
            levelId=game.Level.ToString("00");
            vaultName=game.Map.Custom?"COURSE":guide?"GUIDE":racing?"LIVE":practice?"PRACTICE":Vault.Names[game.Level-1].ToUpperInvariant();
            shownRoom=shownPoints=shownCount=shownSeconds=shownPads=-1;
            displayPoints=game.Score;floatingIndex=0;System.Array.Clear(floats,0,floats.Length);
        }
        void PlayHud()
        {
            Color shade=Dim(Ink,.90f);
            PaintAwards();if(!game.Inside)Navigator();RaceHud();
            if(game.Evolved && overview>0 && !profile.Reduced && (game.StageIndex==0 || game.Finale)){
                float rise=SmoothStep(0,1,Clamp01(Min(overview,2.55f-overview)*4));
                float mid=836-491*rise;
                var tone=game.Finale?Gold:Mint;
                Panel(mid,201,982*rise,207,Dim(Ink,.93f),27);
                Box(mid+48*rise,201,886*rise,5,tone,3);
                if(rise>.88f){
                    Mid(350,217,972,37,game.Finale?"WARDEN   /   THREE SEALS":"DISTRICT   0"+(game.Zone+1),26,tone);
                    Mid(350,247,972,79,game.Finale?RunnerGame.Wardens[game.Zone]:Vault.DistrictNames[game.Zone].ToUpperInvariant(),57,White);
                    Mid(362,319,948,66,game.Finale?FinalDispatch[game.Zone]:DispatchLines[game.Zone],32,Ice);
                }
            }
            if(echoDrill){
                string instruction=game.LessonSolved?"LINK COMPLETE":game.LessonReady?"HOLD HERE AND TAP ECHO":"CROSS FROM THE RIGHT PAD TO THE LEFT";
                Panel(450,130,770,70,Ink,15);Mid(463,132,743,65,instruction,29,game.LessonSolved?Mint:Lilac);
                if(Button(528,212,296,64,demonstrating?"TRY IT":"WATCH",false,26)){StartEchoDrill(!demonstrating);return;}
                if(Button(848,212,292,64,"LEAVE DRILL",false,26)){Show(Page.Home);return;}
            }
            if(FirstSplit || echoDrill){LinkMarker(RunnerGame.LessonA,true);LinkMarker(RunnerGame.LessonB,true);}
            if(!game.Inside && game.Map.LinkDeck>=0){LinkMarker(game.Map.LinkA);LinkMarker(game.Map.LinkB);}
            var hudMatrix=GUI.matrix;
            GUI.matrix*=Matrix4x4.Translate(new Vector3(0,-extraY,0));
            int seconds=CeilToInt(racing?Clamp(240+goAt-Time.unscaledTime,0,240):game.Daily?Max(0,game.Deadline-game.Clock):game.Clock);
            if(shownSeconds!=seconds){shownSeconds=seconds;timeText=seconds+"s";}
            displayPoints=profile.Reduced || profile.Saver?game.Score:MoveTowards(displayPoints,game.Score,Time.unscaledDeltaTime*Max(980,Abs(game.Score-displayPoints)*11));
            int total=RoundToInt(displayPoints);
            if(shownPoints!=total){shownPoints=total;scoreText=total.ToString("N0");}
            if(shownCount!=game.Count){shownCount=game.Count;countText=game.Count+"/"+game.Gems.Length;}
            float w=racing?435:practice?271:activity<3.6f?421:86;
            GUI.matrix*=Matrix4x4.Translate(new Vector3(-extraX,0,0));
            Box(24,18,w,69,shade,22);
            if(racing && art.Rival!=null){
                Mid(29,15,196,69,Alias(opponent,11),29,Mint);
                Mark(13,242,51,16,Mint);
                Mid(257,15,68,69,art.Rival.Count.ToString(),31,White);
                Mid(320,15,131,69,art.Rival.Score.ToString("N0"),34,Mint);
            }else{
                Mid(25,15,84,69,levelId,40,Ice);
                if(w>90)Text(121,16,321,69,vaultName,35,White);
            }
            GUI.matrix=hudMatrix*Matrix4x4.Translate(new Vector3(0,-extraY,0));
            Box(490,18,330,69,shade,22);Mark(13,525,51,22+(profile.Reduced?0:game.Pop*19),Gold);
            Box(516,80,274,5,Line,3);if(game.Count>0)Box(516,80,274f*game.Count/game.Gems.Length,5,game.All?Mint:Gold,3);
            Mid(550,15,98,69,countText,36,White);
            Box(665,35,2,34,Line);Mid(671,15,144,69,scoreText,39,Gold);
            Box(832,18,229,69,shade,22);
            if(game.Lives<0)Mid(837,15,101,69,"FREE",31,White);
            else if(game.Mode==0){
                Icon(8,864,51,19,RGB(0xff7989));
                Mid(883,15,53,69,"×"+game.Lives,32,White);
            }
            else {
                int slots=RunnerGame.StartingLives(game.Mode);
                for(int i=0;i<slots;i++){
                    float x=892+(i-(slots-1)*.5f)*28;
                    Color c=i<game.Lives?RGB(0xff7989):Line;
                    Icon(8,x,51,13,c);
                }
            }
            Mid(941,15,112,69,timeText,35,game.Daily || racing?seconds<=10?RGB(0xff7989):Gold:Ice);
            float sx=1073;
            if(game.Inside){
                Box(sx,18,259,69,shade,19);
                Mid(sx+6,15,247,69,game.Underpass?"Secret gallery":game.Seal>0?"SEAL    "+game.Seal+" / 3":game.Beat.Name,28,game.TrialOpen?Mint:Ice);
                if(game.Seal>0 && !game.Underpass && game.PassageTick<=100 && !game.TrialOpen && !profile.Reduced){
                    float q=SmoothStep(0,1,Clamp01(Min(game.PassageTick,101-game.PassageTick)*.075f));
                    Box(836-250*q,178,500*q,50,Dim(Ink,.85f),14);
                    if(q>.86f)Mid(586,176,500,50,game.Beat.Name,31,Gold);
                }
                if(game.Seal>0){
                    Box(1342,18,186,69,shade,19);
                    Mid(1343,16,184,50,RunnerGame.Wardens[game.Zone],26,Gold);
                    for(int i=0;i<3;i++)Box(1356+i*54,65,48,7,i<game.Armour?Gold:Mint,3);
                }
                if(!game.Underpass && game.Gear!=Gift.None && (game.ToolReady || game.AbilityTime>0 || game.LastBeat<0)){
                    Box(1073,94,259,54,shade,14);
                    Mid(1082,92,240,50,CampaignBook.Gear[(int)game.Gear],27,game.LastBeat<0?Grey:Gold);
                    if(game.AbilityTime>0)Box(1092,138,221*game.PowerFraction,5,Mint,2);
                }
                if(game.Echo>0)Box(36-extraX,97,194*Clamp01(game.Echo/3),8,Lilac,4);
                if(!guide){
                    Box(293,103,762,64,shade,16);
                    Mid(300,100,748,64,game.TrialHint(),28,game.Marked?Gold:game.TrialOpen?Mint:White);
                }
                GUI.matrix=hudMatrix;
                Box(1545+extraX,15-extraY,103,79,shade,25);
                Mark(14,1597+extraX,54-extraY,28,White);
                if(Hit(1535+extraX,-extraY,137,108)){Suspend();return;}
                if(guide)GuideControls();else Controls(false);
                return;
            }
            if(game.District){
                if(shownRoom!=game.Section){
                    shownRoom=game.Section;
                    string label=game.InForge?(game.Core?"CORE":game.Level==21 && game.Room.Form==1?"BELT":MachineNames[game.Room.Form]):
                        Vault.Powers[game.Room.World].ToUpperInvariant();
                    roomText=label+"   "+(shownRoom+1)+" / "+game.Map.Rooms.Length;
                }
                Box(sx,18,257,69,shade,19);
                Mid(sx,15,257,69,roomText,30,game.CompletedRoom?Mint:Ice);
            }else if(game.Ascending){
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
            if(game.Finale && game.District){
                Box(1342,18,186,69,shade,19);
                Mid(1342,16,186,50,RunnerGame.Wardens[game.Zone],26,game.Armour>0?Gold:Mint);
                for(int i=0;i<3;i++)Box(1356+i*54,65,48,7,i<game.Armour?Gold:Line,3);
            }
            if(!game.Ascending && game.Level==10){
                Color c=game.Phase==2?RGB(0xff7583):game.Phase==1?Gold:Ice;
                Box(1345,18,177,69,shade,19);
                Mid(1345,15,177,54,"WARDEN",28,c);
                for(int i=0;i<3;i++)Box(1361+i*50,65,44,7,i<=game.Phase?c:Line,3);
            }
            if(game.StoredGuard || game.Exposed){
                Box(325,93,240,48,shade,14);
                Mid(325,92,240,48,Nav(game.StoredGuard?"GUARDED":"MARKED"),27,game.StoredGuard?Mint:Gold);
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
            if(game.InForge && game.Coolant>0){
                float charge=Clamp01(game.Coolant/game.CoolingWindow);
                Color meter=game.Coolant<.65f?Gold:Ice;
                Box(832,93-extraY,369,50,shade,15);
                Mid(837,92-extraY,149,49,"COOLANT",28,meter);
                Box(989,113-extraY,188,10,Line,5);
                Box(989,113-extraY,188*charge,10,meter,5);
            }
            if(game.Echo>0 && !guide){
                Box(31-extraX,93-extraY,176,13,shade,6);Box(34-extraX,96-extraY,170*Clamp01(game.Echo/3.6f),7,Lilac,4);
            }
            Box(1545+extraX,15-extraY,103,79,shade,25);
            Mark(14,1597+extraX,54-extraY,28,White);
            if(Hit(1535+extraX,-extraY,137,108)){Suspend();return;}
            if(guide){GuideControls();return;}
            // Do not let a points toast mask the only instruction at a closed gate.
            string note=game.InForge || game.Garden || game.AtLock || game.Grabbed?game.Prompt():toast>0?caption:Coach();
            if(game.LockTicks>0 && !game.Escaped && !game.WarningOnly && !game.AtLock && !game.Grabbed && !game.BloomReady && !game.OnRungs)
                note=Nav(RunnerGame.Evade[game.Zone]);
            if(note!=null){
                float width=note.Length>24?808:466;
                Box(836-width/2,853+extraY,width,65,shade,21);
                Mid(836-width/2,851+extraY,width,65,note,note.Length>52?26:30,game.OnLink || game.AtLock?Lilac:White);
            }
            Controls(false);
        }
    }
}
