using System;
using static System.Math;
using static EchoHeist.RunnerGame;

namespace EchoHeist
{
    // The layout, guide recorder, player, ghosts and scoring service all use these
    // same route definitions. Local positions run from the inlet to the outlet.
    public sealed partial class Vault
    {
        public static int Count=>CampaignBook.Entries.Length;
        public static readonly string[] DistrictNames={"Neon Heights","Tideglass Bay","Ember Works","Sky Gardens","Starfall Keep"};
        public static readonly string[] Powers={"Decoy","Sonar","Relay","Bloom","Rewind"};
        public sealed class Route {
            public readonly string Name,Plan,Hint,Contract;
            public readonly int ParTime;
            public Route(string name,string plan,int par,string hint,string contract){
                Name=name;Plan=plan;ParTime=par;Hint=hint;Contract=contract;
            }
        }
        // Each letter selects a crossing. Upper case starts in the east.
        public static readonly Route[] Routes={
            new Route("First Dive","aC",26,"Swim to the pearls. Cast Echo at the bell to open the lock.","Ring the bell without dashing"),
            new Route("Pearl Arcade","Ba",24,"Swim left over the reef, then dive. Tap Echo at the violet ring.","Recover the pearl cache"),
            new Route("Blue Grotto","cAb",33,"Dive under the reef. Rise to the high ring and tap Echo.","Escape without a hit"),
            new Route("Bell Tower","DbC",35,"Two bells hold the lock. Use Echo at both rings.","Finish with the cache"),
            new Route("Sunken Tram","eCaD",42,"Follow the descending track. Dash across the stinging tendrils.","Beat the tide with three stars"),
            new Route("Whale Passage","FaDb",40,"An Echo lures the manta. Swim wide while it follows your trail.","Leave with no damage"),
            new Route("Coral Crown","gBeFc",49,"Ride the rising bubbles and slip through the lower reef.","Collect the cache and beat par"),
            new Route("Undertow","HcFgD",47,"Steer against the undertow. Shelter at a bell between surges.","Leave Dash unused"),
            new Route("Mirror Reef","iDfBhG",54,"Follow both bells past the reflected shoals.","Finish with three stars"),
            new Route("Leviathan Lock","JhGiFeD",61,"Distract the ray, weave past the reef and ring the deep locks.","Clear the deep locks with no hits"),

            new Route("First Shift","aB",22,"Tap Echo by the blue drone. Cross while its spray cools the fire.","Shut the furnace without a dash"),
            new Route("Copper Run","Ba",20,"Jump the broken belt. Hold Down to slide under the heat shield.","Find the copper cache"),
            new Route("Smelter Row","cAb",25,"Hold Down at the valve to stop the press. Cross before it restarts.","Escape without a hit"),
            new Route("Counterweight","DbC",31,"Hold Up at the yellow rungs. Climb to the top to unlock the gate.","Climb the tower and beat par"),
            new Route("Casting Line","eCbA",34,"Dash through the sentry to power the exit with its battery.","Carry out the cache"),
            new Route("Furnace Choir","FdCe",38,"Ride the violet Echo lift. Time the press and turn the valve.","Finish with three stars"),
            new Route("Magnet Yard","gBeFd",42,"Climb above the magnets. Dash through the electric coil.","Recover the cache and beat par"),
            new Route("Blacksteel Bend","HdGfE",45,"Climb, dodge the hammer and intercept the charging ram with Dash.","Do not take damage"),
            new Route("The Crucible","iFhCeG",51,"Use the Echo lift, slip under the hot baffle and evade the sentry.","Leave with three stars"),
            new Route("Heart of Brass","JiGfHeD",65,"Quench the core, stun its guard and restart the final turbine.","Three stars in the furnace"),

            new Route("Seedling Steps","aB",22,"Run onto the spring bloom. Hold Jump in the air to glide.","Glide home without a dash"),
            new Route("Kite House","Ba",20,"Hold Jump in the petal stream to grow a leaf bridge.","Find the hidden seed"),
            new Route("Tea Lanterns","cAb",29,"Tap Echo on violet to swing. Tap Jump to launch at the gold arc.","Use the vine and beat par"),
            new Route("Lotus Crossing","DbC",27,"Jump off a fading lotus, then tap Jump again in the air.","Escape without damage"),
            new Route("Silk Canopy","eCdB",37,"Ride the green scarab. Echo draws the owl to your trail.","Finish with the cache"),
            new Route("Hanging Market","FdDc",34,"Hold Down on the lantern flower to fold back the thorns.","Three stars above the market"),
            new Route("Wind Chimes","gAeFc",42,"Climb the striped stem. Pull Up on the vine to ring the sun bell.","Return with the cache under par"),
            new Route("Glass Orchard","HbGdF",39,"Dash through the glass bud or pass while the thorns are folded.","Keep your suit intact"),
            new Route("Rookery","iEhFgC",48,"Dodge the owl’s marked dive. Pull Down to sound the moon bell.","Earn three stars"),
            new Route("Temple of Wind","JhGiDfE",53,"Ring sun then moon. At the temple, reverse the order.","Three stars at the temple"),

            new Route("Blue Hour","aB",23,"Cast Echo to rebuild the shattered bridge for 3.6 seconds.","Rewind without using Dash"),
            new Route("Moon Dial","Ba",21,"Press Up at the moon rune. At the sun rune press Down.","Cross both planes with no hits"),
            new Route("Orbit Rail","cAb",30,"Dash across the orbital rail before it vanishes.","Find the starlight cache"),
            new Route("Mirror Clock","DbC",32,"Use Echo on the ceiling. Your reflection follows your steps.","Cross both dials before par"),
            new Route("North Star","eCbD",37,"Watch the pendulum. Pass when it swings away.","Escape without damage"),
            new Route("Eventide","FdBe",36,"Jump away from the ceiling on the dark side.","Three stars at twilight"),
            new Route("Twin Eclipse","gAeFc",43,"Restore the first span, then rewind again above the moon rune.","Recover the cache and beat par"),
            new Route("Broken Minute","HcGdF",41,"Move past the collapsing clock face before the shadow catches up.","Finish without damage"),
            new Route("Nightfall Spire","iFgDhE",51,"Reverse gravity, avoid the phantom and rewind the upper route.","Reach the spire with three stars"),
            new Route("The Last Sunrise","JhEiGfD",54,"Break the seven seals and bring the stolen sun back to the skyline.","Restore the sun with three stars")
        };
        static Vault(){
            Names=Expand(Names,r=>r.Name);
            Hints=Expand(Hints,r=>r.Hint);
            Par=Expand(Par,r=>r.ParTime);
        }
        public static T[] Expand<T>(T[] original,Func<Route,T> value){
            var a=new T[Count];Array.Copy(original,a,original.Length);
            for(int i=0;i<Routes.Length;i++)a[i+10]=value(Routes[i]);
            return a;
        }
        public sealed partial class Chamber {
            public int Id,Form,Floor,Dir,Y,World;
            public int At(int u)=>Dir>0?u:1672-u;
            public float At(float u)=>Dir>0?u:1672-u;
            public int Offset=>newOffset[Form];
            static readonly int[] newOffset={0,66,-48,30,-24,84,-72,47,-36,16};
            public int Mid=>810+Offset;
            public int Rise=>World==2?(Hoist?205+Offset/2:0):World==3?122+Offset/2:World==4?368+Offset/2:0;
            public bool Hoist=>Form==3 || Form>=5;
            public bool Vine=>Form>=2 && Form!=3 && Form!=5;
            public bool Flip=>Form!=0 && Form!=2;
            public bool LowerBridge=>Form!=1 && Form!=3 && Form!=5;
            public bool UpperBridge=>Flip && Form!=1;
            public bool Twin=>Form==3 || Form>=8;
            internal bool Edited,UseBeast,UsePulse;
            public bool Beast=>Edited?UseBeast:World==1?Form>=5:World==2?Form==4 || Form>=7:World==3?Form==4 || Form>=6:Form==3 || Form>=6;
            public bool Pulse=>Edited?UsePulse:World==1?Form!=0 && Form!=2 && Form!=3:World==2?Form==2 || Form==5 || Form>=7:World==3?Form==5 || Form>=7:Form==4 || Form>=7;
            public bool Gap=>World==2 && Form==1;
            public bool Pit(float u)=>Gap && u>322 && u<442;
            public int Spring=>282+Offset;
            public int ExitHeight=>Y-(World==3?Rise/2:0);
            public int Depth(int node){
                // Hand-placed sonar pockets with room to turn around the stone ribs.
                int[,] d=Depths;return d[Form,node];
            }
            static readonly int[,] Depths={
                {95,286,156},{302,86,354},{70,370,205},{385,195,402},{397,345,66},
                {95,210,408},{242,398,90},{350,64,240},{186,405,171},{421,99,365}};
            public int Node(int i)=>i==0?226+Offset:i==1?Mid:1366-Offset;
            public float VineU(float clock)=>1110+203*(float)Sin(clock*2.6);
            public float VineY(float clock)=>Y-Rise-18-92*(float)Pow(Sin(clock*2.6),2);
            public int Wheel=>1010+Offset;
            public int Pad=>340+Offset;
            public int Dock=>566+Offset;
            public int HazardX=>World==1?1100+Offset:World==2?817+Offset:World==3?1245-Offset:1108-Offset;
            public int HazardY=>World==1?Y-(Depth(1)+Depth(2))/2:World==2?Y-Rise:World==3?Y-Rise-110:Y-Rise+60;
            // Share the exact current field and reef geometry with the controller and water effects.
            public bool LowReef=>Depth(0)>Depth(1);
            public int ReefLip=>Y-(LowReef?210:247);
            public bool BehindReef(float y)=>Form!=0 && (LowReef?y>ReefLip:y<ReefLip);
            public float Tide(float u,float clock)=>Form==0 || u<350 || u>1310 || Abs(u-Mid)<85?0:
                Form==2 || Form==7?-111:Form==4?97:50*(float)Sin(clock*2);
            public float VerticalTide(float u)=>Form==6 && u>480 && u<690?-150:Form==7 && u>900 && u<1200?110:0;
        }
        public Chamber[] Rooms;
        void BuildDistrict(int level,VaultLayout district){
            if(level>Count)throw new ArgumentOutOfRangeException(nameof(level));
            string plan=Routes[level-11].Plan;
            if(district!=null){
                plan=district.plan;
                if(district.format!=2 || district.edits?.Length!=0 || district.rows!=null && district.rows.Length>0 ||
                   string.IsNullOrEmpty(plan) || plan.Length>7 || district.pulses<0 || district.patrols<0 ||
                   (district.pulses|district.patrols)>=(1<<plan.Length))
                    throw new ArgumentException("Invalid crossing plan.");
                foreach(char code in plan)if(!(code>='a' && code<='j' || code>='A' && code<='J'))
                    throw new ArgumentException("Unknown crossing.");
            }
            Theme=4+CampaignBook.Get(level).Region;
            EchoDelay=Theme==5?1.6f:3.6f;
            Rooms=new Chamber[plan.Length];
            for(int j=0;j<Rooms.Length;j++){
                char code=plan[j];
                var c=Rooms[j]=new Chamber{Id=j,Form=char.ToLowerInvariant(code)-'a',World=Theme-4,
                    Dir=char.IsUpper(code)?-1:1,Floor=Deck.Count,Y=755-j*800};
                if(district!=null){
                    c.Edited=true;c.UsePulse=(district.pulses&(1<<j))!=0;c.UseBeast=(district.patrols&(1<<j))!=0;
                }
                int y=c.Y,o=c.Offset,m=c.Mid,h=c.Rise;
                void DeckAt(int left,int right,int height,Surface s=Surface.Steel){
                    if(c.Dir<0)F(1672-right,1672-left,height,s);else F(left,right,height,s);
                }
                // Four surfaces per crossing. Every gem is anchored to its actual
                // resting height, including the inverted and submerged routes.
                switch(c.World){
                    case 1:
                        DeckAt(0,1672,y);
                        for(int k=0;k<3;k++){
                            int x=c.Node(k);DeckAt(x-74,x+74,y-c.Depth(k));
                            G(c.Floor+1+k,c.At(x));
                        }
                        break;
                    case 2:
                        Surface belt=(c.Dir>0)^(c.Form==1||c.Form==3||c.Form==6)?Surface.Right:Surface.Left;
                        DeckAt(0,c.Dock-100,y,belt);
                        DeckAt(c.Dock-100,c.Dock+104,y);
                        DeckAt(c.Dock+104,1130+o,y-h,c.Form==5?belt:Surface.Steel);
                        DeckAt(1130+o,1672,y);
                        G(c.Floor,c.At(205));G(c.Floor+2,c.At(960+o));G(c.Floor+3,c.At(1420));
                        break;
                    case 3:
                        DeckAt(0,c.Spring+74,y);
                        DeckAt(m-169,m+126,y-h,c.Form==3||c.Form==7?Surface.Phase:Surface.Steel);
                        DeckAt(1316-o/2,1672,c.ExitHeight);
                        DeckAt(1014+o/2,1154+o/2,y-h+44,c.Vine?Surface.Bridge:Surface.Phase);
                        G(c.Floor,c.At(174));G(c.Floor+1,c.At(m));G(c.Floor+2,c.At(1446));
                        break;
                    default:
                        DeckAt(0,340+o,y);
                        DeckAt(340+o,658+o,y,c.LowerBridge?Surface.Bridge:Surface.Steel);
                        DeckAt(658+o,1672,y);
                        DeckAt(625+o,1500,y-h,Surface.Bridge);
                        G(c.Floor,c.At(205));G(c.Floor+2,c.At(m));G(c.Floor+2,c.At(1450));
                        break;
                }
            }
            var first=Rooms[0];var last=Rooms[Rooms.Length-1];
            Start=first.At(92);Ground=0;Exit=Beacon=last.At(1570);
            Roof=ExitDeck=last.Floor+(first.World==1?0:first.World==2?3:2);
            BaseDecks=Entry=Deck.Count;Top=last.Y-680;Bottom=904;
            var bonus=Rooms[(level*7+1)%Rooms.Length];
            CacheDeck=bonus.Floor;CacheX=bonus.At(48);
            Stash=last.Floor;StashX=last.At(48);
        }
    }

    public sealed partial class RunnerGame
    {
        // Optional shortcuts in the original skyline. Deliberate two-input
        // gestures keep single-button ladder, dash and Echo controls intact.
        public bool Hidden;
        public int ZipTicks;
        public int Shelter=>District || Map.Custom || Ascending || Bots.Length==0?-1:ScanDeck>=0?ScanDeck:Map.Bots[0].Deck;
        public float CoverX=>Shelter<0?0:Deck[Shelter].L+(Deck[Shelter].R-Deck[Shelter].L)*(Level%2==0?.33f:.66f);
        public bool InCover=>Shelter>=0 && Ground==Shelter && Abs(X-CoverX)<69;
        // Keep the long express lines. Short cables hid the ascent ladders and
        // cost more time to mount than the distance saved.
        public bool HasCable=>!District && !Map.Custom && Ascending &&
            (RuleSet<9 || Level>=3 && Abs(Map.Spine[0]-Exit)>=720);
        public bool CanRide=>HasCable && Ground==Map.Entry && Abs(X-Exit)<92;
        bool Skyline(float dy,bool dash,bool echo,bool jump){
            Hidden=InCover && dy>.42f && !jump && !dash && Dash<=0 && (Hidden || echo && Echo>3.5f);
            if(Hidden)Vx=0;
            if(CanRide && dash && dy<-.42f && DashCooldown<=0){
                ZipTicks=48;DashCooldown=Map.DashDelay;Dashes++;Facing=Sign(Map.Spine[0]-Exit);
                Vx=Vy=Dash=0;Ground=-1;Climbing=-1;Burst(Effect.Dash);
            }
            if(ZipTicks==0)return false;
            if(RuleSet>=9 && jump){
                ZipTicks=0;Hang=0;coyote=0;Jump();return true;
            }
            if(RuleSet>=9){
                Pivot=Landing=Slide=LadderBlend=AirBlend=AlignX=0;
                Stride=(Stride+Step*8)%(float)(2*PI);
            }
            float f=1-(--ZipTicks/48f);
            X=Exit+(Map.Spine[0]-Exit)*f;
            Y=Deck[Map.Entry].Y-(float)Sin(PI*f)*36;
            Hang=Min(1,Min(f,1-f)*10);TurnFace=Approach(TurnFace,Facing,Step*16);
            if(ZipTicks==0){
                Ground=Map.Entry;Y=Deck[Ground].Y;
                if(RuleSet>=9){Landing=.12f;Impact=.44f;grabLock=0;}
                Burst(Effect.Land);
            }
            return true;
        }
        public bool District=>Map.Rooms!=null;
        public bool InBay=>District && Room.World==1;
        public Vault.Chamber Room=>Map.Rooms[Section];
        public int GripBuffer,FlipBuffer;
        public int Section,Transfer,Inverted,RungBells,Defeated;
        public float LocalTime,Roll,Swim,Hang,Glide,HoistY,StunTime,VineTime,EnemyX,EnemyY,GateTime;
        public bool Cooled,Powered,Grabbed,Turned,Over,Released,Awake;
        public float U=>Room.At(X);
        public bool Bell(int k)=>k==1 || k==0 && Room.Twin;
        public int NextBell=>Room.Twin && (RungBells&1)==0?0:(RungBells&2)==0?1:-1;
        bool SonarRange(int k,float u,float y){
            float gap=u-Room.Node(k);
            return RuleSet<9?Abs(gap)<=108 && Abs(y-(Room.Y-Room.Depth(k)))<107:
                gap>=-116 && gap<=153 && Abs(y-(Room.Y-Room.Depth(k)))<=112;
        }
        public bool BellInReach=>InBay && Transfer==0 && NextBell>=0 && SonarRange(NextBell,U,Y);
        public bool AtLock=>InBay && NextBell>=0 && U>=Room.Node(NextBell)-125 && Transfer==0;
        public bool NeedsInlet=>District && RuleSet>=9 && !Gems[Section*3].Taken &&
            (Room.World==2 && Room.Hoist || Room.World==3 || Room.World==4 && Room.Flip);
        public int Missing {
            get{for(int j=Section*3;j<Section*3+3;j++)if(!Gems[j].Taken)return j;return -1;}
        }
        public bool CompletedRoom=>Missing<0 && (Room.World==1?RungBells==(Room.Twin?3:2):
            Room.World==2?(InForge?FoundryReady:Cooled):Room.World==3?!Room.Vine || Released:!Room.Flip || Over);
        public bool PulseLive=>PulsePhase<.86f;
        public float PulsePeriod=>Mode==0?4.4f:Mode==2?2.8f:3.45f;
        public float PulsePhase=>(LocalTime+Room.Form*.37f)%PulsePeriod;
        public bool PulseWarning=>PulsePhase>PulsePeriod-.8f;
        public float Pendulum=>Room.HazardX+132*(float)Sin(LocalTime*2.9);
        public string Prompt(){
            var c=Room;
            if(Transfer>0)return Vault.DistrictNames[c.World];
            int miss=Missing;
            if(NeedsInlet && U>c.At(Gems[Section*3].X)+67)
                return c.Dir>0?"Collect the crystal to your left first.":"Collect the crystal to your right first.";
            if(InForge)return FoundryPrompt();
            if(Garden)return GardenPrompt();
            if(CompletedRoom && c.World==1 && Y<c.Y-142)return "Swim down to the glowing gate.";
            if(CompletedRoom)return c.Dir>0?"Enter the gate on the right.":"Enter the gate on the left.";
            if(U>1480 && miss>=0)return c.Dir>0?"Return left for the marked crystal.":"Return right for the marked crystal.";
            switch(c.World){
                case 1:
                    if(BellInReach)return EchoCooldown>0?"Hold here. Echo is recharging.":"Tap the violet Echo button to open the lock.";
                    if(AtLock)return Y>c.Y-c.Depth(NextBell)?"Swim up to the violet ring.":"Dive down to the violet ring.";
                    if(c.BehindReef(Y) && Abs(U-514)<118)return c.LowReef?"Swim up over the coral.":"Dive below the hanging coral.";
                    if(NextBell<0 && miss>=0 && U>c.At(Gems[miss].X)+86)
                        return c.Dir>0?"Follow the gold marker back to the left.":"Follow the gold marker back to the right.";
                    if(Level==11 && Section==0 && U<352)return "Steer in any direction. Hold Jump to rise.";
                    if(c.Pulse && Abs(U-c.HazardX)<186 && (PulseLive || PulseWarning))
                        return "Avoid the sting or dash through it.";
                    if(c.Twin && (RungBells&1)==0)return "Swim to the first violet bell. Tap Echo nearby.";
                    if((RungBells&2)==0)return "Swim to the violet bell and tap Echo to open the lock.";
                    return c.Beast?"Dash through the ray or draw it away with Echo.":"Swim around the coral and collect the pearls.";
                case 2:
                    if(c.Gap && U<442)return "Jump the break in the belt before the copper wheel.";
                    if(c.Hoist && !Powered && U>c.Dock-100 && LocalTime>4 && !HasCrossing(c.Floor,c.At(c.Pad)))
                        return "Step back onto violet. Return to the lift and tap Echo.";
                    if(c.Hoist && !Powered)return U<c.Dock-110?"Cross the violet switch. Stop on the lift.":"On the lift, cast Echo to replay the violet switch.";
                    if(!Cooled)return "Hold Down beside the copper wheel to cool the slag.";
                    return c.Beast?"Dash through the beetle to stun it.":"Follow the blue vents to the exit.";
                case 3:
                    if(Grabbed)return c.VineU(LocalTime)>1170?"Jump now. Hold toward the gate!":"Stay on the vine until it swings toward the gate.";
                    if(U<c.Mid-160)return "Run over the pink flower. Hold Jump to glide.";
                    if(c.Vine && !Released && VineTime<=0 && Ground!=c.Floor+1)return "Land on the violet island to grow your vine.";
                    if(c.Vine && !Released)return VineTime>0?"Hold Up at the island edge to grab the swinging vine.":"Tap Echo on the island to grow a vine.";
                    return "Jump and glide toward the next bloom.";
                default:
                    if(Over)return "Run under the sun to the gate.";
                    if(c.Flip && Inverted==0 && !Gems[Section*3+1].Taken && U>c.Mid+28)
                        return "Touch the moon crystal before reversing gravity.";
                    if(c.LowerBridge && U<658+c.Offset && Echo<=0)return "Echo rewinds the shattered span for 3.6 seconds.";
                    if(Inverted!=0)return U>1230?"Press Down at the sun rune to land.":c.UpperBridge&&Echo<=0?"Tap Echo to restore the ceiling.":"Follow the ceiling to the golden sun rune.";
                    return c.Flip?"Press Up at the moon rune to reverse gravity.":"Cross the time bridge before Echo fades.";
            }
        }
        void RestartRoom(){
            var c=Room;
            GripBuffer=FlipBuffer=0;
            Array.Clear(Panels,c.Floor,4);
            if(InForge)ResetFoundry();
            if(Garden)ResetGarden();
            checkpoint=c.Floor;safeX=c.At(92);Powered=Grabbed=Awake=false;
            LocalTime=Roll=Swim=Hang=Glide=HoistY=VineTime=GateTime=StunTime=0;
            if(c.World==1)Swim=1;
            if(RuleSet>=9)Over=Released=false;
            EchoCooldown=DashCooldown=0;Inverted=Transfer=0;Facing=c.Dir;Turned=false;
            EnemyX=c.At(1340);EnemyY=c.Y-245;
            RestoreChambers();
        }
        void RestoreChambers(){
            if(Garden)RestoreBranch();
            for(int i=0;i<Map.Rooms.Length;i++){
                var c=Map.Rooms[i];
                if(c.World==2 && c.Hoist){
                    var f=Map.Deck[c.Floor+1];
                    Deck[c.Floor+1]=new Floor(f.L,f.R,c.Y-(i<Section?c.Rise:i==Section?HoistY:0));
                }
            }
        }
        bool DistrictSolid(int index){
            if(index<0 || index>=Deck.Length)return false;
            var c=Map.Rooms[index/4];int k=index%4;
            if(c.World==1)return k==0;
            if(Garden && k==3 && c.Id==Section){
                if(Kite || Lantern)return Seeded;
                if(Skiff || Stem)return true;
            }
            if(c.World==3)return k==3?!c.Vine && Panels[index]>=0:Panels[index]>=0;
            if(c.World==4){
                if(k==1 && c.LowerBridge)return c.Id==Section && Echo>0;
                if(k==3)return c.Flip;
            }
            return true;
        }
        void Acquire(int i){
            if(Gems[i].Taken)return;
            Gems[i].Taken=true;Count++;Chain=Min(5,Chain+1);ChainTime=2.25f;
            PeakChain=Max(PeakChain,Chain);int v=100+25*(Chain-1);
            CrystalPoints+=v;Score+=v;Pop=.32f;
            Emit?.Invoke(Effect.Pickup,Gems[i].X,GemY(i));
        }
        void Relay(){
            Switches|=1<<Section; Score+=150;
            if(Section==Map.Rooms.Length-1){
                Won=true;Score+=ClearPoints;Burst(Effect.Win);return;
            }
            if(InForge){Transfer=DoorTicks;Dash=Echo=0;Vx=Vy=0;Burst(Effect.Shutter);return;}
            Transfer=45;Burst(Effect.Open);Vx=Vy=0;Ground=-1;Dash=0;Burst(Effect.Lift);
        }
        void DistrictTick(float dx,float dy,bool jump,bool dash,bool echo,bool held){
            if(Daily && Clock>Deadline){DeathCause=6;Failed=true;return;}
            var c=Room;
            if(InForge && CycleDoor())return;
            if(Transfer>0){
                var next=Map.Rooms[Section+1];
                float v=1-(--Transfer/45f);v=v*v*(3-2*v);
                X=c.At(1570)+(next.At(92)-c.At(1570))*v;
                Y=c.ExitHeight+(next.Y-c.ExitHeight)*v;
                AirBlend=(float)Sin(v*PI);
                if(RuleSet>=11 && (c.World==3 || c.World==4)){
                    // Carry the actual take-off pose through a petal launch or a
                    // clockwise orbit. The next contact always starts on its deck.
                    float arc=(float)Sin(v*PI);
                    X-=c.Dir*(c.World==3?74:116)*arc;
                    Stride+=Step*(c.World==3?5:9);
                    Glide=c.World==3?arc:0;
                    Roll=c.World==4?360*v:0;
                    Lean=c.World==3?-.42f*arc:0;
                    TurnFace=Approach(TurnFace,next.Dir,Step*6);
                }
                if(Garden && Written>0){
                    var last=History[(Written-1)%History.Length];
                    X+=(last.X-c.At(1570))*(1-v);
                }
                if(c.World==1 && Written>0){
                    // Enter from the diver's actual approach rather than snapping to the floor.
                    // This is a non-interactive 45-tick transfer with no pickups or contacts.
                    var start=History[(Written-1)%History.Length];
                    float blend=Max(0,1-(45-Transfer)/18f);
                    blend=blend*blend*(3-2*blend);
                    X+=(start.X-c.At(1570))*blend;
                    Y+=(start.Y-c.ExitHeight)*blend;
                    RunBlend=Approach(RunBlend,AirBlend*.77f,.1f);
                    Lean=Approach(Lean,-AirBlend*.81f,.11f);
                    TurnFace=Approach(TurnFace,next.Dir,.075f);
                    BoostBlend=Approach(BoostBlend,0,Step*10);
                    Stride=(Stride+Step*(2.55f+6.45f*RunBlend))%(float)(2*PI);
                }
                if(Transfer==0){
                    Section++;RungBells=0;Over=Cooled=Released=false;
                    float carriedPhase=Stride;
                    ReturnToCheckpoint();Invincible=.75f;Respawn=0;SavedRow=Section;Burst(Effect.Secure);
                    if(c.World==1 || RuleSet>=11 && c.World>=3)Stride=carriedPhase;
                }
                return;
            }
            LocalTime+=Step;
            float u=U,wasX=X,wasY=Y,belt=0,oldSpeed=Vx;int d=c.Dir;
            if(!Awake){Awake=true;EnemyX=c.At(1340);EnemyY=c.Y-245;}
            Invincible=Dec(Invincible);Echo=Dec(Echo);EchoCooldown=Dec(EchoCooldown);
            Dash=Dec(Dash);DashCooldown=Dec(DashCooldown);Landing=Dec(Landing);Pop=Dec(Pop);
            StunTime=Dec(StunTime);VineTime=Dec(VineTime);CachePop=Dec(CachePop);
            FootTimer=Dec(FootTimer);grabLock=Dec(grabLock);GateTime=Dec(GateTime);
            if((ChainTime=Dec(ChainTime))<=0)Chain=0;
            if(Abs(dx)>.15f && Dash<=0)Facing=Sign(dx);
            bool cast=echo && EchoCooldown<=0;
            if(cast){
                Echo=3.6f;EchoCooldown=Map.EchoDelay;Replays++;
                Read=Max(0,Written-History.Length);ReplayEnd=Written;Double=Capture();Burst(Effect.Echo);
                if(!Garden && c.World==3 && c.Vine && Ground==c.Floor+1 && (RuleSet<9 || !Released))VineTime=6;
            }
            if(Echo>0){
                if(Read<ReplayEnd)Double=History[Read++%History.Length];
                EchoX=Double.X;EchoY=Double.Y;EchoDir=Double.Facing;EchoDeck=Double.Floor;
            }
            History[Written++%History.Length]=Capture();
            if(dash && DashCooldown<=0 && !Grabbed){
                Dashes++;Dash=.18f;DashCooldown=DashWait;Vy=0;Burst(Effect.Dash);
            }
            if(!Secret && c.Floor==Map.CacheDeck && (RuleSet>=9?u<86 && Abs(Y-c.Y)<=79:u<72 && Y>=c.Y-66)){
                Secret=true;Score+=500;CachePop=.7f;Burst(Effect.Cache);
            }
            if(!Bounty && Section==Map.Rooms.Length-1 && (RuleSet>=9?u<86 && Y<c.Y-58 && Y>c.Y-224:u<88 && Y<c.Y-92 && Y>c.Y-218)){
                Bounty=true;Score+=750;Burst(Effect.Bounty);
            }
            float speed=Mode==0?.76f:Mode==2?1.12f:1;
            if(c.World==1){
                float flow=c.Tide(u,LocalTime),current=c.VerticalTide(u);
                float mag=Max(1,(float)Sqrt(dx*dx+dy*dy));
                Vx=Dash>0?Facing*820:Approach(Vx,dx*396/mag+flow*d,Step*2200);
                Vy=Approach(Vy,dy*376/mag+current,Step*2200);
                u+=Vx*d*Step;Y=Max(c.Y-482,Min(c.Y,Y+Vy*Step));Ground=-1;
                for(int k=0;k<2;k++)if(Bell(k) && (RungBells&(1<<k))==0){
                    if(cast && (RuleSet<9?SonarRange(k,u,Y):
                        k==NextBell && (SonarRange(k,U,wasY) || SonarRange(k,Min(u,c.Node(k)+153),Y)))){
                        // The pearl inside this ring is collected by the same sonar pulse.
                        if(RuleSet>=9)Acquire(Section*3+k);
                        RungBells|=1<<k;Burst(Effect.Open);
                        if(c.Beast && Abs(EnemyX-X)<405)StunTime=2.4f;
                    }
                    if((RungBells&(1<<k))==0 && u>c.Node(k)+153){
                        u=c.Node(k)+153;
                        if(RuleSet>=9){Vx=0;Dash=0;}
                    }
                }
                if(Abs(u-514)<57 && c.BehindReef(Y)){
                    u=U<=514?457:571; Vx=0;
                }
                Swim=1;
            }else{
                float dir=dx*d;
                coyote=Ground>=0?.12f:Dec(coyote);jumpBuffer=jump?.14f:Dec(jumpBuffer);
                if(InForge){
                    FoundryControls(c,ref u,dy,cast,jump);
                }else if(c.World==2){
                    if(c.Hoist && !Powered && !NeedsInlet && Ground==c.Floor+1 && Echo>0 && EchoDeck==c.Floor && Abs(c.At(EchoX)-c.Pad)<65){
                        Powered=true;Burst(Effect.Lift);
                    }
                    if(c.Hoist && Powered && HoistY<c.Rise){
                        HoistY=Approach(HoistY,c.Rise,Step*266);RestoreChambers();
                        if(Ground==c.Floor+1)Y=c.Y-HoistY;
                    }
                    if(!Cooled && Ground==c.Floor+2 && Abs(u-c.Wheel)<90 && dy>.3f){Cooled=true;Burst(Effect.Open);}
                }
                if(Garden)GardenInput(c,ref u,dy,jump,held,cast,ref belt);
                else if(RuleSet>=11 && c.World==3){
                    GripBuffer=dy<-.3f?8:dy>.3f?0:Max(0,GripBuffer-1);
                    if(c.Vine && Ground==c.Floor+1 && !Released && Echo>3.42f && VineTime<=0)VineTime=6;
                }
                if(!Garden && c.World==3 && c.Vine && !Grabbed && (RuleSet<9 || !Released) && VineTime>0 && (dy<-.3f || GripBuffer>0) && Abs(u-c.VineU(LocalTime))<155 && Abs(Y-c.VineY(LocalTime))<167){
                    Grabbed=true;Ground=-1;Dash=Vx=Vy=0;Burst(Effect.Rung);
                }
                if(!Garden && Grabbed){
                    u=c.VineU(LocalTime);Y=c.VineY(LocalTime);VineTime=Max(.6f,VineTime);
                    if(jump || RuleSet>=9 && jumpBuffer>0){
                        Grabbed=false;Released=true;Vy=-507;Vx=d*305;Jumps++;jumpBuffer=0;
                        if(RuleSet>=9){coyote=0;VineTime=0;Jumping=true;}
                        Burst(Effect.Jump);
                    }
                }
                if(RuleSet>=11 && c.World==4 && c.Flip){
                    float press=Inverted==0?-dy:dy;
                    FlipBuffer=press>.32f?7:press<-.32f?0:Max(0,FlipBuffer-1);
                }
                if(c.World==4 && c.Flip && GateTime<=0 && Ground>=0){
                    if(Inverted==0 && !NeedsInlet && (RuleSet<9 || Gems[Section*3+1].Taken) && Abs(u-c.Mid)<94 && (dy<-.32f || FlipBuffer>0)){
                        Inverted=1;Ground=-1;Vy=-340;Vx=0;GateTime=.4f;Turned=true;Burst(Effect.Lift);
                    }else if(Inverted!=0 && u>=1235 && (dy>.32f || FlipBuffer>0)){
                        Inverted=0;Over=true;Ground=-1;Vy=340;Vx=0;GateTime=.4f;Burst(Effect.Lift);
                    }
                }
                if(!Grabbed && !OnRungs){
                    int sign=Inverted!=0?-1:1;
                    bool spring=c.World==3 && !Stem && !Skiff && !NeedsInlet && Ground==c.Floor && Abs(u-c.Spring)<46;
                    bool assist=InForge && AutoJump && c.Gap && Ground==c.Floor && Dash<=0 &&
                        (dir>.44f && u>=284 && u<=322 || dir<-.44f && u>=442 && u<=480);
                    if(Garden && !Stem && !Skiff && !NeedsInlet && Ground==c.Floor && dir>.16f && jumpBuffer>0 && Abs(u-c.Spring)<110)spring=true;
                    if(spring || assist || jumpBuffer>0 && coyote>0 && Dash<=0 && GateTime<=0 && Skid<=0){
                        if(Garden && spring){WindTicks=32;Dash=0;Burst(Effect.Petal);}
                        Ground=-1;Vy=sign*(spring?-975:-705);Jumps++;jumpBuffer=coyote=0;Jumping=true;
                        Burst(Effect.Jump);
                    }
                    float wind=0;
                    if(Ground>=0){
                        var s=Deck[Ground].Surface;
                        wind=s==Surface.Left?-118:s==Surface.Right?118:0;
                        if(c.World==2 && c.Form==6 && !Cooled)wind=InForge?d*MagnetPull:-d*104;
                        belt+=wind;
                    }
                    bool glide=c.World==3 && Ground<0 && held && Vy>=-100;
                    if(Garden){
                        if(Skiff && Ground==c.Floor+3 && Ferry<98){dx=0;Dash=Vx=0;}
                        wind=PetalWind(u);
                        if(WindTicks>0 && Ground<0 && dir>0)dx=d*Max(dir,.86f);
                        if(Released && WindTicks>0 && u<1388 && Abs(dx)<.15f)dx=d;
                    }else if(c.World==3 && Ground<0 && (c.Form==6 || c.Form==9))wind=-d*45;
                    Vx=Dash>0?Facing*995:Approach(Vx,dx*441+wind,(Ground>=0?4100:2900)*Step);
                    if(InForge && Skid>0 && Ground>=0)Vx=d*558;
                    u+=Vx*d*Step;
                    if(InForge)FoundryLimits(c,ref u);
                    else if(c.World==2){
                        if(c.Hoist && HoistY<c.Rise)u=Min(u,c.Dock+67);
                        if(!Cooled)u=Min(u,1113+c.Offset);
                        if(Powered && HoistY>0)u=Max(u,c.Dock-82);
                    }
                    if(c.World==4 && c.Flip){
                        if(Inverted==0 && !Over)u=Min(u,c.Mid+72);
                        if(Inverted!=0)u=Max(690+c.Offset,Min(1425,u));
                        if(Inverted!=0 && c.UpperBridge && Echo<=0 && u>926 && u<1244){
                            u=U>=1244?1244:926;Vx=0;
                        }
                    }
                    if(Stem && Ground==c.Floor && u>=c.Spring+36){u=c.Spring+36;Vx=Dash=0;}
                    if(NeedsInlet && c.World==3 && u>c.Spring+38){u=c.Spring+38;Vx=0;Dash=0;}
                    int limit=c.Mid+(Garden && !Gems[Section*3+1].Taken?52:108);
                    if(c.World==3 && (!Gems[Section*3+1].Taken || c.Vine && !Released || NeedsPetals) && u>limit){
                        u=limit;
                        if(Garden){Vx=0;Dash=0;}
                    }
                    u=Max(35,Min(1637,u));X=c.At(u);
                    if(Ground>=0 && Deck[Ground].Surface==Surface.Phase && !(PoweredFlower && Ground==c.Floor+3)){
                        // A crumbling island should allow at least one complete vine swing.
                        if(Panels[Ground]==0)Panels[Ground]=RuleSet>=9 && c.World==3 && c.Vine?3.4f:2.1f;
                        else if(Panels[Ground]>0 && (Panels[Ground]-=Step)<=0){Panels[Ground]=-2;Ground=-1;}
                    }
                    for(int i=c.Floor;i<c.Floor+4;i++)if(Panels[i]<0)Panels[i]=Min(0,Panels[i]+Step);
                    if(Garden && Ground==c.Floor+1 && (c.Vine && !Released || NeedsPetals) && u<c.Mid-164){
                        u=c.Mid-164;X=c.At(u);Vx=Dash=0;
                    }
                    if(Ground>=0 && (c.Pit(u)||!Solid(Ground)||!Deck[Ground].Covers(X)))Ground=-1;
                    if(Ground<0){
                        float before=Y;
                        if(Dash<=0)Vy+=sign*Step*(glide?740:1880);
                        if(glide)Vy=Garden && Vy>192?Max(192,Vy-Step*2580):Min(192,Vy);
                        if(Garden){
                            // Bleed speed at the edge of a thermal. Never lift a stationary
                            // glider into the death plane or slam a fast fall to a stop.
                            if(InGust && held && Y>c.Y-320 && Vy>-105)Vy=Approach(Vy,-92,Step*1700);
                            if(dy>.52f && !held && Vy>0)Vy=Min(960,Vy+Step*940);
                        }else if(c.World==3 && held && (c.Form==1 || c.Form==4 || c.Form>=7) && u>390 && u<594)Vy=Min(Vy,-90);
                        Y+=Vy*Step;
                        for(int i=c.Floor;i<c.Floor+4;i++){
                            var f=Deck[i];if(c.Pit(u) || !Solid(i) || !f.Covers(X) || sign*Vy<0)continue;
                            if(c.World==4 && (i==c.Floor+3)!=(sign<0))continue;
                            if(sign*(before-f.Y)>.2f || sign*(Y-f.Y)<0)continue;
                            if(Abs(Vy)>380){Landing=.15f;Impact=Min(1,Abs(Vy)/760);Burst(Effect.Land);}
                            Ground=i;Y=f.Y;Vy=0;Jumping=false;
                            if(Garden && i==c.Floor+1 && !Released && c.Vine)jumpBuffer=0;
                            break;
                        }
                    }
                    Glide=Approach(Glide,glide && (!Garden || Ground<0)?1:0,Step*7);
                }
            }
            u=Max(35,Min(1637,u));X=c.At(u);
            Roll=Approach(Roll,Inverted!=0?180:0,Step*540);
            Hang=Approach(Hang,Grabbed?1:0,Step*10);
            if(Y>c.Y+115 || Y<c.Y-616){DeathCause=1;Falls++;Hurt(true);return;}
            if(Ground>=0 && Dash<=0){
                TravelSpeed=(X-wasX)/Step;
                if(Abs(TravelSpeed)>1)TravelSpeed-=belt;
                Span=HeistRules.StepLength(TravelSpeed);
                Stride=(Stride+Abs(TravelSpeed)*Step*(float)PI/Span)%(float)(PI*2);
                if(Abs(TravelSpeed)>100 && FootTimer<=0 && Skid<=0){FootTimer=Span/Abs(TravelSpeed);FootSide^=1;Burst(Effect.Step);}
            }else TravelSpeed=0;
            TurnFace=Approach(TurnFace,Facing,18*Step);
            AirBlend=Approach(AirBlend,Ground<0 && !OnRungs?1:0,13*Step);
            Gait=Approach(Gait,Abs(TravelSpeed)>12?1:0,14*Step);
            if(c.World==1){
                // Use actual displacement for strokes, including currents and stops at a wall.
                // These pose channels are recorded on the Echo and never drive physics.
                float vx=(X-wasX)/Step,vy=(Y-wasY)/Step;
                float effort=Min(1,(float)Sqrt(vx*vx+vy*vy)/382);
                RunBlend+=(effort-RunBlend)*.19f;
                Lean+=(Max(-1,Min(1,vy/376))-Lean)*.17f;
                Stride=(Stride+Step*(2.55f+6.45f*RunBlend))%(float)(2*PI);
            }else{
                RunBlend=Approach(RunBlend,Min(1,Abs(TravelSpeed)/420),9*Step);
                Lean=Approach(Lean,Ground>=0 && Dash<=0?Max(-1,Min(1,(Vx-oldSpeed)*Facing/65)):0,Step*11);
                Brake=Approach(Brake,Ground>=0 && Vx*dx< -50?1:0,Step*12);
            }
            BoostBlend=Approach(BoostBlend,Dash>0?1:0,18*Step);
            FootLoad=Approach(FootLoad,Landing>0?Impact:0,16*Step);
            if(RuleSet<9 && DistrictDanger(c,u,speed))return;
            for(int j=0;j<3;j++){
                int k=Section*3+j;if(Gems[k].Taken)continue;
                if(RuleSet>=9){
                    if(TouchGem(k,wasX,wasY))Acquire(k);
                    continue;
                }
                if(Abs(X-Gems[k].X)>60)continue;
                if(c.World==1 && Abs(Y-GemY(k)-54)>88)continue;
                if(c.World==3 && j==1 && Ground!=c.Floor+1)continue;
                if(c.World==4 && j!=1 && Inverted!=0)continue;
                if(c.World==2 && j==1 && Ground!=c.Floor+2)continue;
                Acquire(k);
            }
            if(InForge){if(FoundryDanger(c,u,speed))return;}
            else if(RuleSet>=9 && DistrictDanger(c,u,speed))return;
            if(u>=1510 && CompletedRoom && (c.World!=1 || Y>=c.Y-142) && (c.World==1 || Ground>=0)){if(Evolved)BeginPassage();else Relay();}
        }

        bool DistrictDanger(Vault.Chamber c,float u,float speed){
            bool immune=Invincible>0 || Dash>0 || Garden && Grabbed;
            if(Garden && c.Pulse && Dash>0 && Abs(u-c.HazardX)<70 && Abs(Y-c.HazardY)<120)OpenPetals();
            if(!immune && (Garden?Thorns:c.Pulse && PulseLive) && (c.World==4?
                Abs(u-Pendulum)<53 && Abs(Y-c.HazardY)<96:
                Abs(u-c.HazardX)<51 && Abs(Y-c.HazardY)<(c.World==2?98:81))){
                DeathCause=c.World==2?4:3;Hurt(false);return true;
            }
            if(!c.Beast)return false;
            float t=LocalTime*speed;
            bool lured=Echo>0 && c.World!=4;
            if(c.World==1 && lured && Echo>2.8f){
                // The first sonar wave repels a ray before it tracks the echo.
                EnemyX=Approach(EnemyX,c.At(1560),Step*175);
            }
            if(Garden)GardenEnemy(c,speed,lured);
            if(StunTime>0)return false;
            if(!Garden)switch(c.World){
                case 1:
                    EnemyX=Approach(EnemyX,lured?EchoX:X,Step*speed*98);
                    EnemyY=Approach(EnemyY,lured?EchoY:Y,Step*speed*138);
                    break;
                case 2:
                    EnemyX=c.At(1369+118*(float)Sin(t*2.5));EnemyY=c.Y;break;
                case 3:
                    EnemyX=Approach(EnemyX,lured?EchoX:c.At(1080+260*(float)Cos(t*1.8)),Step*speed*279);
                    EnemyY=Approach(EnemyY,lured?EchoY:c.Y-345+172*(float)Cos(t*2),Step*speed*305);
                    break;
                default:
                    if(Written<88)return false;
                    var p=History[(Written-88)%History.Length];EnemyX=p.X;EnemyY=p.Y;break;
            }
            if(Evolved && Garden && LocalTime<1.2f)return false;
            bool decoy=lured && Abs(EchoX-EnemyX)<68 && Abs(EchoY-EnemyY)<76;
            if(!decoy && (Abs(X-EnemyX)>54 || Abs(Y-EnemyY)>76))return false;
            if(decoy || Dash>0 || Garden && Grabbed){
                StunTime=2.55f;
                if((Defeated&(1<<Section))==0){
                    Defeated|=1<<Section;Stuns++;Score+=100;if(decoy){Lures++;Score+=50;}
                }
                Emit?.Invoke(Effect.Strike,EnemyX,EnemyY-48);
            }else if(!immune){DeathCause=2;Hurt(false);return true;}
            return false;
        }
    }
}
