using UnityEngine;
using static UnityEngine.Mathf;

namespace ShadowRunner
{
    public sealed partial class RunnerView
    {
        readonly Texture2D[] diagrams=new Texture2D[10];
        readonly int[] loot=new int[10];
        static readonly string[] HintsAfterLoss={
            "Practice any unlocked route from the vault map.",
            "Hold Jump for distance. Dash in the air to cross a wide pit.",
            "Dash into a patrol or lure it away with Echo.",
            "Wait for blue, then cross the arc. A dash also protects you.",
            "Wait outside the striped press until its warning light turns blue.",
            "Jump the beam or dash across while the laser is active.",
            "Scout the route in Practice before retrying the daily timer."};
        void Blueprint(int n,float x,float y,float width){
            if(diagrams[n]==null){
                var v=new Vault(n+1);
                loot[n]=v.Gems.Count;
                const int w=334,h=156;
                float unit=(h-6)/(880-v.Top);
                var pixels=new Color32[w*h];
                void Stripe(float start,float end,float row,int size,Color32 color){
                    int a=Clamp(RoundToInt(start*.2f),0,w-1),b=Clamp(RoundToInt(end*.2f),0,w-1);
                    int k=Clamp(h-RoundToInt((row-v.Top)*unit),0,h-size);
                    for(int r=0;r<size;r++)for(int i=a;i<=b;i++)pixels[(k+r)*w+i]=color;
                }
                for(int j=0;j<v.Ladders.Count;j++){
                    var l=v.Ladders[j];
                    Stripe(l.X-5,l.X+5,v.Deck[l.Bottom].Y,Max(1,RoundToInt((v.Deck[l.Bottom].Y-v.Deck[l.Top].Y)*unit)),j>=v.CacheLadder?Ice:j>=v.PatrolRoutes?Mint:Gold);
                }
                foreach(var f in v.Deck)Stripe(f.L,f.R,f.Y,5,f.Surface==Surface.Bridge?Lilac:Grey);
                foreach(var t in v.Traps)Stripe(t.X-19,t.X+19,v.Deck[t.Deck].Y-21,7,RGB(0xff6580));
                foreach(var c in v.Gems)Stripe(c.X-9,c.X+9,v.Deck[c.Floor].Y-36,5,Gold);
                Stripe(v.Start-17,v.Start+17,v.Deck[v.Ground].Y-22,10,White);
                Stripe(v.Beacon-26,v.Beacon+26,v.Deck[v.Roof].Y-22,10,Ice);
                var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
                tex.SetPixels32(pixels);tex.Apply(false,true);diagrams[n]=tex;
            }
            GUI.DrawTexture(new Rect(x,y,width,width*156/334),diagrams[n]);
        }
        void Motes(){
            if(profile.Reduced || profile.Saver)return;
            float t=Time.unscaledTime;
            for(int i=0;i<14;i++){
                float u=Repeat(i*.37f+t*.08f,1);
                float x=732+Repeat(i*319,849)+Sin(i+t)*11;
                float y=786-u*631;
                float r=Sin(u*PI)*(i%3+2);
                if(r>.4f)Bar(x,y,r*2,r*2,45,Dim(i%2==0?Gold:Ice,r*.17f));
            }
        }
        // Each tower is one vault. The five illuminated windows correspond to
        // three stars, the cache and the optional contract in the saved profile.
        void Districts(float x,float y){
            float elapsedTime=profile.Reduced || profile.Saver?5:Time.unscaledTime-changed;
            for(int i=0;i<10;i++){
                float px=x+i*141;
                int stars=profile.Stars[i];
                float height=32+(i*19%4)*7;
                float t=Clamp01((elapsedTime-.052f*i)*4);
                Color hue=stars==0?Line:i<3?Ice:i<6?Gold:Lilac;
                Color stripe=Color.Lerp(Line,hue,t);
                Box(px,y-height,131,height,RGB(0x0a172e),5);
                Box(px+13,y-height-5,105,7,stripe,3);
                Box(px+39,y-height-10,53,6,Dim(stripe,.6f),2);
                if(i%3!=1)Box(px+66,y-height-18,3,11,stripe,1);
                for(int j=0;j<5;j++){
                    bool lit=j<3?stars>j:j==3?(profile.Caches&(1<<i))!=0:(profile.Contracts&(1<<i))!=0;
                    Color color=j<3?Gold:j==3?Mint:Lilac;
                    Box(px+12+j*22,y-24,17,17,lit?Color.Lerp(Line,color,t):Line,4);
                }
                if(stars>0 && t<1 && t>0)Box(px+14,y-height-7-14*t,103,4,Dim(White,1-t),2);
            }
        }
        void Career(){
            bool done=profile.Perfect, clear=profile.Complete;
            int n=profile.Pursuit-1;
            string ending=done?"PHANTOM RANK":clear?"THE CITY IS FREE":"OPERATION DAYBREAK";
            string story=done?"Every secret recovered. Every contract fulfilled. The city remembers its ghost.":
                clear?"The Warden is offline. With the crystals back in the grid, the city lights up again.":
                "The Warden drained the city grid. Steal the crystals back from all ten vaults.";
            if(Header(ending,story,Page.Home))return;
            Motes();
            Panel(90,235,1492,238,Dim(Slate,.92f),29);
            Text(130,262,890,74,profile.Rank+"    /    "+profile.Progress+" OF 50",56,White);
            if(Button(884,261,260,77,"RECORDS",false,32,6)){aim=profile.Mode;Show(Page.Records);}
            if(Button(1165,261,366,77,"ACHIEVEMENTS",false,32))Show(Page.Medals);
            Districts(134,411);
            Dot(148,440,10,Gold);Text(174,413,381,50,profile.Total+" / 30 STARS",31,White);
            Dot(610,440,10,Mint);Text(636,413,396,50,HeistProfile.Bits(profile.Caches)+" / 10 CACHES",31,White);
            Dot(1067,440,10,Lilac);Text(1093,413,448,50,HeistProfile.Bits(profile.Contracts)+" / 10 CONTRACTS",31,White);
            Panel(90,499,1492,229,Dim(Ink,.92f),26);
            Blueprint(n,125,523,364);
            Text(531,528,1006,58,done?"SIGNATURE REWARD":(clear?"NEXT TARGET":"NEXT VAULT")+"    /    "+Vault.Names[n].ToUpperInvariant(),42,Gold);
            string target=!clear?Vault.Hints[n]:done?"Nova is ready in the Locker. Try it under Victory.":(profile.Contracts&(1<<n))==0?HeistProfile.Brief[n]+"   /   +50 CR":
                (profile.Caches&(1<<n))==0?"Find the hidden cache and escape   /   +40 CR":"Escape in "+Vault.Par[n]+"s with no damage";
            Text(532,590,1000,64,target,31,White,false,true);
            Text(532,656,989,49,done?"ALL 50 OBJECTIVES COMPLETE":!clear?"CLEAR THE CAMPAIGN TO UNLOCK THE DAWN VISOR":
                profile.Contracts==1023?"REACH 50 TO UNLOCK THE NOVA VICTORY POSE":HeistProfile.Bits(profile.Contracts)<5?"5 CONTRACTS UNLOCK THE JADE ECHO":"10 CONTRACTS UNLOCK THE SOLAR ECHO",30,Ice);
            if(Button(90,778,383,99,"VAULTS"))Show(Page.Levels);
            if(Button(494,778,365,99,"LOCKER"))Show(Page.Collection);
            if(Button(881,778,701,99,done?"DAILY HEIST":HasSave?"RESUME HEIST":"PLAY VAULT "+(n+1).ToString("00"),true,41)){
                if(done)Show(Page.Daily);else if(HasSave)Select(Clamp(PlayerPrefs.GetInt(Slot,1),1,10),true);else Select(n+1);
            }
        }
        void GuideControls(){
            Box(90,803,1492,112,Dim(Ink,.95f),23);
            float u=guideTick/(float)Max(1,guideSize);
            Text(119,812,380,52,"ROUTE GUIDE    /    "+RoundToInt(u*100)+"%",32,White);
            Box(121,873,365,7,Line,4);Box(121,873,365*u,7,Ice,4);
            if(Button(523,818,187,79,SpeedNames[pace],false,36))pace=(pace+1)%4;
            if(Button(731,818,331,79,"REPLAY",false,34))StartRun(game.Level,watch:true);
            if(Button(1083,818,477,79,"TAKE CONTROL",true,35))TakeOver();
        }
        string Coach(){
            if(game.Ascending){
                if(game.Y>10 && game.Climbing<0)return game.SideExit?"Climb the blue ladder to the rooftops.":"Climb the glowing gate ladder to the rooftops.";
                if(!game.SummitReady && game.Ground>game.Map.Relay && game.Map.Relay>=0)return "Go back down to the amber relay to power the roof.";
                if(game.Map.Bypass>=0 && !game.Express && game.Ground==game.Map.Entry && Abs(game.X-game.Ladders[game.Map.Bypass].X)<165)
                    return "Record a step on violet, then Echo to reveal a ladder.";
                if(!game.SummitReady && game.Ground>=game.Map.Relay)return "Activate the amber relay to power the roof exit.";
                if(game.Level==1 && game.Ground==game.Map.Roof && !game.Bounty)return "Exit here, or jump past the gate for a bonus stash.";
                if(game.Ground==game.Map.Roof)return "Reach the cyan portal to escape.";
                return null;
            }
            if(game.CacheReady)return game.Ground==game.Map.CacheRoute.Bottom && Abs(game.X-game.Map.CacheRoute.X)<100?
                "Climb the blue ladder for a shortcut.":"Climb the blue shortcut or enter the gate.";
            if(game.Open)return "Enter the glowing gate to unlock the rooftop route.";
            if(game.CanCastLink)return "Tap Echo now. Stay on this pad until both light up.";
            if(!game.Linked && game.OnLink)return game.Echo>0?"Hold this pad while the copy crosses the other.":"Cross to the other violet pad in 3.6 seconds.";
            if(game.All && !game.Synced)return "Find the two violet pads. Pause for a route hint.";
            if(game.All)return "ACTIVATE THE AMBER PADS";
            if(game.ScanDeck>=0 && game.ScanResult==0 && game.Ground==game.ScanDeck && Abs(game.X-game.ScanX)<349)
                return "Dash through the scan or send your Echo for +350.";
            if(Campaign && profile.Stars[game.Level-1]==0 && game.Level==1){
                if(game.Count==0 && Abs(game.X-498)<165)return profile.Mirror?"Drag the right stick left to collect a crystal.":"Drag the left stick toward the first crystal.";
                if(game.LessonReady)return "Tap the violet Echo. Your copy takes the other pad.";
                if(game.Count==1 && game.Ground==2)return "Push down at the ladder to descend.";
                if(game.Ground==0 && game.Stuns==0)return "Dash through the patrol to stun it.";
                if(game.Ground==1 && game.Count>=5)return "Climb the right ladder toward the exit.";
            }
            if(game.Level==2 && game.Count>=2 && game.Ground==2 && !game.Linked && game.X<1130)return "Teal ladders are yours alone. Patrols take the long way.";
            if(game.Level==3 && !game.Linked && game.Ground==game.Map.LinkDeck)return "Walk from one violet pad to the other, then tap Echo.";
            if(game.Daily && activity<3)return HeistRules.Tasks[HeistRules.Challenge(game.Day)];
            return activity<3?Vault.Hints[game.Level-1]:null;
        }
    }
}
