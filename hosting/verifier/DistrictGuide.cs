using EchoHeist;
using static System.Math;

// Shared by the guide tests and the server. No state is changed outside
// normal input ticks. An independent replay is required for publication.
internal static class DistrictGuide
{
    // Generate honest controller input. This recorder has no access to Unity,
    // checkpoints, debug commands or any method that can advance a goal.
    static int Pilot(RunnerGame g,int delay){
        var c=g.Room;
        float u=g.U, dx=1,dy=0;
        int cmd=0;bool hold=false;
        float brake(float t)=>Clamp((t-u)/46,-1f,1f);
        bool active=g.Level!=18 && g.Dash<=0 && g.DashCooldown<=0;
        if(c.Floor==g.Map.CacheDeck && !g.Secret)return HeistRules.Pack(-c.Dir,0,0,false);
        if(g.Transfer>0 || g.LocalTime<delay*.05f && g.LocalTime>0)return HeistRules.Pack(0,0,0,false);
        switch(c.World){
        case 1:
            int j=0;
            while(j<3 && g.Gems[g.Section*3+j].Taken && (!g.Bell(j)||(g.RungBells&(1<<j))!=0))j++;
            int tx=j==3?1580:c.Node(j), ty=j==3?c.Y:c.Y-c.Depth(j);
            if(j==2 && c.Form==7 && u<c.HazardX+70)ty=c.Y-358;
            if(j==1 && u<576 && c.Form>0)ty=c.Depth(0)>c.Depth(1)?Min(ty,c.Y-253):Max(ty,c.Y-181);
            dx=brake(tx);dy=Clamp((ty-g.Y)/51,-1f,1f);
            if(j<3 && g.Bell(j) && Abs(g.Y-ty)<85 && Abs(u-tx)<85 && g.EchoCooldown<=0)cmd=4;
            if(c.Pulse && u>976 && u<1088 && active && c.Form!=7 && dx>.6f)cmd=2;
            if(c.Beast && active && c.Form!=7 && Abs(g.X-g.EnemyX)<140 && Abs(g.Y-g.EnemyY)<142 && dx>.7f)cmd=2;
            break;
        case 2:
            if(g.InForge){
                if(c.Gap && u>=234 && u<321 && g.Ground==c.Floor){cmd=1;hold=true;}
                if(c.Hoist && g.HoistY<c.Rise){
                    dx=brake(c.Dock);
                    if(g.HasRungs){if(Abs(u-c.Dock)<65)dy=-1;}
                    else if(g.Ground==c.Floor+1 && !g.Powered && Abs(u-c.Dock)<28 && g.EchoCooldown<=0)cmd=4;
                }else if(!g.Cooled && g.HasValve && g.Valve<1){
                    dx=brake(g.Station);if(Abs(u-g.Station)<79)dy=1;
                }else if(!g.Cooled && g.HasDrone){
                    dx=brake(g.Station);if(g.DroneRange && g.EchoCooldown<=0)cmd=4;
                }else if(!g.Cooled && g.LowDuct && u>=g.Station-96)dy=1;
                else if(!g.Cooled && c.Form==6 && u>=g.Station-107 && active)cmd=2;
                if(c.Beast && u>1080 && active && g.StunTime<=0){
                    float gap=c.At(g.EnemyX)-u;
                    if(g.NeedsFuse && gap<0)dx=-1;
                    if(Abs(gap)<147 && Abs(g.Y-g.EnemyY)<108)cmd=2;
                }
                break;
            }
            if(c.Gap && u>=234 && u<321 && g.Ground==c.Floor){cmd=1;hold=true;}
            if(c.Hoist && g.HoistY<c.Rise){
                dx=brake(c.Dock);if(g.Ground==c.Floor+1 && !g.Powered && Abs(u-c.Dock)<28 && g.EchoCooldown<=0)cmd=4;
            }else if(!g.Cooled){
                dx=brake(c.Wheel);if(Abs(u-c.Wheel)<60)dy=1;
                if(c.Pulse && active && u>=c.HazardX-104 && u<c.HazardX)cmd=2;
            }
            if(c.Beast && u>1140 && active && c.At(g.EnemyX)>u && c.At(g.EnemyX)-u<106)cmd=2;
            break;
        case 3:
            if(g.Garden){
                if(g.Stem && u<c.Spring+75 && (g.Ground==c.Floor || g.OnRungs)){
                    if(u>c.Spring-40)dy=-1;
                }else if(!g.Gems[g.Section*3+1].Taken || g.Ground<0 && !g.Released && !g.Grabbed && u<c.Mid+19){
                    dx=brake(c.Mid);hold=g.Ground<0 && u<c.Mid-102;
                }else if(c.Vine && !g.Released){
                    dx=brake(c.Mid+6);
                    if(g.Grabbed){
                        if(g.NeedHigh)dy=-1;
                        else if(g.NeedLow)dy=1;
                        if(g.LaunchWindow){cmd=1;hold=true;dx=1;}
                    }else if(g.BloomReady && g.EchoCooldown<=0)cmd=4;
                }else if(g.NeedsPetals && g.Ground==c.Floor+1){
                    dx=brake(c.Mid);dy=g.Lantern?1:0;hold=g.Kite;
                }else{
                    if(!c.Vine && g.Ground==c.Floor+1 && u>c.Mid+36)cmd=1;
                    if(g.PetalStep && u>c.Mid+189 && g.Ground<0 && g.Vy>-200)cmd=1;
                    hold=u<1322;
                    if(c.Pulse && !g.ThornOpen && u>c.HazardX-121 && u<c.HazardX && active)cmd=2;
                }
                if(c.Beast && !g.Grabbed && active && cmd==0 && g.StunTime<=0 && Abs(g.X-g.EnemyX)<104 && Abs(g.Y-g.EnemyY)<134)cmd=2;
                break;
            }
            if(!g.Gems[g.Section*3+1].Taken){
                dx=brake(c.Mid);hold=g.Ground<0 && u<c.Mid-98;
            }else if(c.Vine && !g.Released){
                dx=brake(c.Mid+80);
                if(g.Grabbed){
                    dx=1;
                    if(c.VineU(g.LocalTime)>1210-(delay%5)*26){cmd=1;hold=true;}
                }else if(g.VineTime<=0){if(g.Ground==c.Floor+1)cmd=4;}
                else dy=-1;
            }else{
                if(!c.Vine && g.Ground==c.Floor+1 && u>c.Mid+43)cmd=1;
                hold=true;
            }
            if(c.Pulse && g.Ground<0 && !g.Grabbed && u>c.HazardX-144 && u<c.HazardX && active && cmd==0 && delay%2==1)cmd=2;
            if(c.Beast && g.Ground<0 && u>1000 && !g.Grabbed && cmd==0 && active && Abs(g.X-g.EnemyX)<124)cmd=2;
            break;
        case 4:
            if(c.LowerBridge && u>227 && u<330+c.Offset && g.Echo<=0)cmd=4;
            if(c.Flip && !g.Over){
                if(g.Inverted==0){
                    dx=brake(c.Mid);if(Abs(c.Mid-u)<39 && g.Gems[g.Section*3+1].Taken)dy=-1;
                }else if(g.Ground<0)dx=0;
                else if(c.UpperBridge && g.Echo<1.1f && u<=951){
                    dx=0;if(g.EchoCooldown<=0)cmd=4;
                }else if(u>=1260){dy=1;dx=0;}
                else if(c.Pulse && active && u>=956 && u<1172)cmd=2;
            }
            break;
        }
        return HeistRules.Pack(dx*c.Dir,dy,cmd,hold);
    }
    public static int Cross(RunnerGame g){
        float u=g.Along,x=1,y=0;
        int command=0;
        if(!g.TrialOpen){
            float stop=Clamp((g.StationX-u)/43,-1,1);
            x=stop;
            if(g.TargetStrike || g.TaskKey==ActionKey.Push)x=1;
            else if(g.UseHigh){
                if(g.Wet)y=-1;
                else if(g.Ground>=0 && u>g.StationX-119)command=1;
            }else if(g.PlatformRide)y=-1;
            else if(g.EchoStation || g.TaskKey==ActionKey.Reflect){
                if(g.Latched)x=1;
                else if(g.OnStation && (g.TaskKey!=ActionKey.Reflect || g.Window))command=4;
            }else switch(g.TaskKey){
                case ActionKey.Mirror: if(g.Latched && g.PhaseAge>32)x=1;break;
                case ActionKey.Relay: y=1;if(g.Carrying)x=1;break;
                case ActionKey.Flip: y=g.Latched?1:-1;if(g.Latched)x=1;break;
                case ActionKey.Chord: y=g.CueUp?-1:1;break;
                case ActionKey.Prism:y=-1;break;
                case ActionKey.Dash: if(u>g.StationX-122){x=1;command=2;}break;
                default:y=1;break;
            }
        }else{
            if(g.Wet)y=-1;
            else if(g.PlatformRide && g.Height>0 && g.Vy>=0 && u<g.BeamX-159)x=0;
            else if(g.Ground>=0 && u>g.BeamX-202 && u<g.BeamX-60)command=1;
        }
        return HeistRules.Pack(x*g.RouteDirection,y,command,true);
    }
    public static string Extend(int n,int mode,string previous){
        var input=new int[HeistRules.TapeLimit];var tape=new int[input.Length];
        int size=HeistRules.Decode(previous,input),at=0,count=0;
        var run=new RunnerGame(n,mode);
        while(!run.Won && !run.Failed && count<tape.Length && (at<size || run.Inside)){
            int word=run.Inside?Cross(run):input[at++];
            tape[count++]=word;
            HeistRules.Apply(run,word);
            if(run.TrialMisses>0 || run.PassageTick>950)break;
        }
        if(!run.Won || run.TrialMisses!=0 || run.Score!=run.ReceiptTotal)
            throw new System.InvalidOperationException($"Unfinished {n}/{mode} {run.PassageIndex} {run.TaskKey} hits={run.TrialMisses} u={run.Along} y={run.Height} tick={run.PassageTick} open={run.TrialOpen} t={run.Clock} points={run.Score}/{run.ReceiptTotal}");
        return HeistRules.Encode(tape,count);
    }
    public static string Record(int level,int mode,VaultLayout layout=null,int version=HeistRules.Version){
        if(layout==null && version==13)return Extend(level,mode,Record(level,mode,null,12));
        int[] input=new int[HeistRules.TapeLimit];
        var delays=new int[8];
        for(int retry=0;retry<(layout==null?240:50);retry++){
            var g=new RunnerGame(level,mode,false,layout){RuleSet=version};
            int i=0;
            while(!g.Won && !g.Failed && g.Hits==0 && g.Clock<(layout==null?g.Deadline:90) && i<input.Length){
                int step=g.Inside?Cross(g):Pilot(g,delays[g.Section]);input[i++]=step;HeistRules.Apply(g,step);
            }
            if(g.Won && g.Score==g.ReceiptTotal && (layout!=null || g.Stars==3 && g.Secret && HeistProfile.Mission(g)))
                return HeistRules.Encode(input,i);
            if(++delays[g.Section]>48)break;
        }
        return "";
    }
}
