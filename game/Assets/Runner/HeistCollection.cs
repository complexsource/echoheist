using UnityEngine;
using static UnityEngine.Mathf;

namespace ShadowRunner
{
    public sealed partial class RunnerView
    {
        static int Today=>HeistProfile.Today;
        static readonly string[] Slots={"SCARF","ARMOR","VISOR","DASH TRAIL","ECHO","VICTORY"};
        static readonly string[][] Items={
            new[]{"Tangerine","Polar","Orchid","Solar","Twilight","Mint"},
            new[]{"Porcelain","Carbon","Lagoon","Honey","Opal"},
            new[]{"Cyan","Acid","Flare","Bloom","Dawn"},
            new[]{"Glacier","Sunset","Aurora","Cherry","Comet"},
            new[]{"Violet","Fuchsia","Iris","Jade","Solar"},
            new[]{"Salute","Wave","Spotlight","Nova"}
        };
        static readonly int[][] Swatch={
            new[]{0xff9327,0x65fff6,0xff58bb,0xffdc4e,0x8f89ff,0xd5ffe4},
            new[]{0xf0f5ff,0x364668,0x79ded8,0xffcb61,0xd4acff},
            new[]{0x44faff,0x91ff90,0xffd858,0xff77db,0xfff4bf},
            new[]{0x4afaff,0xffac34,0x77ffe1,0xff699b,0x75bcff},
            new[]{0xb283ff,0xf78bff,0x789aff,0x77ffc7,0xffde6c},
            new[]{0xff9327,0x65fff6,0xff58bb,0xffe690}
        };
        void PreviewGear(){
            Look();art.Suit=profile.Suit;art.Armor=profile.Gear[1];
            switch(tab){
                case 0:art.Suit=item;break;
                case 1:art.Armor=item;break;
                case 2:art.Visor=item;break;
                case 3:art.Trail=item;break;
                case 4:art.Projection=item;break;
                default:art.Emote=item;break;
            }
        }
        void Collection()
        {
            if(Header("THE LOCKER",profile.Credits+" credits    /    +30 per new star    /    +40 per hidden cache    /    +15 per new badge",Page.Home))return;
            for(int s=0;s<6;s++)
                if(Button(89,239+109*s,355,87,Slots[s],s==tab,34)){tab=s;item=profile.Equipped(s);PreviewGear();}
            for(int i=0;i<Items[tab].Length;i++){
                int x=1188,y=233+i*91;
                Panel(x,y,399,80,item==i?Line:Slate,19);
                if(item==i)Box(x,y+14,6,52,Ice,3);
                Dot(x+41,y+40,17,RGB(Swatch[tab][i]));
                Text(x+82,y-1,234,80,Items[tab][i],33,White,false,true);
                Mid(x+288,y-1,104,80,i==profile.Equipped(tab)?"ON":profile.Own(tab,i)?"OWNED":profile.Cost(tab,i)==0?"EARN":profile.Cost(tab,i)+"",26,i==profile.Equipped(tab)?Ice:Gold);
                if(Hit(x,y,399,80)){item=i;PreviewGear();}
            }
            if(Button(473,227,208,70,"SAVE LOOK",false,28)){profile.SaveLook();SavePrefs();}
            if(profile.Favorite!=0 && Button(972,227,211,70,"RESTORE",false,28) && profile.Recall()){
                item=profile.Equipped(tab);Look();SavePrefs();
            }
            Color accent=RGB(Swatch[tab][item]);
            Box(636,697,402,5,Dim(accent,.65f),3);
            Mark(10,568,505,24,Dim(Grey,.67f));Mark(25,1102,505,24,Dim(Grey,.67f));
            if(tab==3 || tab==4)for(int j=0;j<4;j++)Box(606-j*15,513+j*27,107+j*5,11,Dim(accent,.38f+j*.19f),5);
            Mid(480,716,710,60,Items[tab][item].ToUpperInvariant(),47,Color.Lerp(accent,White,.36f));
            bool own=profile.Own(tab,item),equipped=profile.Equipped(tab)==item;
            int price=profile.Cost(tab,item);
            string locked=tab==0 && item<4?(item==1?3:item==2?10:20)+" STARS TO UNLOCK":
                "DAILY REWARD   /   DAY "+(System.Array.IndexOf(HeistProfile.Track,tab*5+item)+1);
            if(profile.Gift(tab,item))locked=tab==2?"CLEAR THE CAMPAIGN":tab==3?"FINISH A WEEKLY RELAY":tab==5?"ALL 50 OBJECTIVES":item==3?"5 VAULT CONTRACTS":"10 VAULT CONTRACTS";
            bool ready=!equipped && (own || price>0 && price<=profile.Credits);
            string label=equipped?"EQUIPPED":own?"EQUIP":price==0?locked:ready?"BUY & EQUIP    /    "+price:"NEED "+(price-profile.Credits)+" MORE CREDITS";
            if(Button(554,794,563,86,label,ready,34) && ready && profile.Equip(tab,item)){if(!own)PlayCue(Prize,.65f,RewardPulse);profile.Style=0;SavePrefs();Look();}
        }
        int CurrentLeg => profile.Week==HeistProfile.WeekOf(Today)?profile.Leg:0;
        void Relay(){
            int leg=CurrentLeg;
            if(leg<3)StartRun(HeistRules.WeeklyVault(HeistProfile.WeekOf(Today),leg),false,false,leg);
            else Show(Page.Contracts);
        }
        void Contracts()
        {
            bool day=page==Page.Daily;
            int today=Today,week=HeistProfile.WeekOf(today), n=HeistRules.DailyVault(today),task=HeistRules.Challenge(today);
            if(Header(day?"DAILY HEIST":"WEEKLY RELAY",day?"A new vault at 00:00 UTC. Missed days keep your progress.":"Three vaults, one score. Each completed leg is saved until Monday at 00:00 UTC.",Page.Home))return;
            Panel(88,231,1496,359,Slate,30);
            if(day){
                Text(135,251,920,99,Vault.Names[n-1].ToUpperInvariant(),72,White);
                Mark(5,1101,288,23,Ice);
                Text(1142,259,402,58,HeistRules.Titles[task].ToUpperInvariant(),34,Ice);
                Text(139,348,975,56,"NORMAL     /     "+Vault.Par[n-1]*1.5f+"s LIMIT     /     NO ASSIST",34,Gold);
                Text(139,420,927,69,HeistRules.Tasks[task]+"   +500 pts",39,Ice,false,true);
                Text(139,501,970,47,profile.LastDay==today?"TODAY'S BEST    /    "+profile.DailyBest+" PTS":"FINISH TO CLAIM TODAY'S REWARD",28,Grey);
                for(int i=0;i<7;i++){
                    int x=88+i*216,code=HeistProfile.Track[i];
                    bool done=i<profile.Stamp || profile.LastPaid==today && profile.Stamp==0;
                    bool hot=!done && i==profile.Stamp && profile.LastPaid!=today;
                    Panel(x,616,200,136,hot?Gold:Slate,20);
                    Mark(done?11:26,x+33,652,23,done?Mint:hot?Ink:Grey);
                    Mid(x+23,623,177,58,done?"CLAIMED":"DAY "+(i+1),30,hot?Ink:done?Ice:Grey);
                    string name=code<0?HeistProfile.Payout[i]+" CR":(profile.Own(code/5,code%5) && !done?"120 CR":Items[code/5][code%5].ToUpperInvariant());
                    Mid(x,679,200,63,name,36,hot?Ink:White);
                }
                if(Button(1072,361,454,106,profile.LastDay==today?"RETRY DAILY":"START DAILY",true,40))StartRun(n,false,true);
            }else{
                int leg=CurrentLeg;
                for(int i=0;i<3;i++){
                    int x=116+i*485,level=HeistRules.WeeklyVault(week,i);
                    Blueprint(level-1,x+122,246,219);
                    if(i>0)Box(x-11,270,2,271,Line);
                    Mid(x,347,463,78,Vault.Names[level-1].ToUpperInvariant(),46,White);
                    Mark(i==leg?3:i<leg?11:12,x+232,449,18,i==leg?Gold:i<leg?Mint:Grey);
                    Mid(x,472,463,58,i==leg?"UP NEXT":i<leg?"CLEARED":"LOCKED",31,i==leg?Gold:i<leg?Ice:Grey);
                }
                Text(112,637,940,78,(leg>0?profile.WeeklyPoints:0)+" PTS    /    "+(leg==3?"150 CREDITS EARNED":"150 CREDITS + COMET TRAIL"),37,White);
                if(leg<3 && Button(1048,623,527,107,leg==0?"START RELAY":"NEXT LEG",true))Relay();
            }
            if(Button(463,796,744,87,day?"VIEW WEEKLY RELAY":"VIEW DAILY HEIST"))Show(day?Page.Contracts:Page.Daily);
        }
    }
}
