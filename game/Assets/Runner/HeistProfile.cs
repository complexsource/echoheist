using System;

namespace ShadowRunner
{
    [Serializable]
    public sealed class HeistProfile
    {
        public int Unlocked=1, Mode=1, Suit, LastDay, DailyBest, Clears, Clean, Medals, DailyClears;
        public bool Audio=true, Buzz=true, Mirror, Assist, Saver, Trained, Large, Fixed, Reduced;
        public int[] Best=new int[30], Stars=new int[10], Times=new int[30];
        public int[] Runs=new int[15], Routes=new int[15], Millis=new int[15];
        public int Total { get { int n=0; foreach(int v in Stars) n+=v; return n; } }
        public int Suits => Total>=20?4:Total>=10?3:Total>=3?2:1;
        public bool Valid => Unlocked>=1 && Unlocked<=10 && Mode>=0 && Mode<=2 && Best?.Length==30 &&
            Times?.Length==30 && Stars?.Length==10 && Runs?.Length==15 && Routes?.Length==15 &&
            Millis?.Length==15 && Suit>=0 && Suit<Suits;
        public static readonly string[] Modes={"RELAXED","NORMAL","EXPERT"};
        public static readonly string[] Badges={"First extraction","Clean getaway","Chain reaction","Misdirection","Quick hands","Against the clock","Master thief","Perfect score"};
        public static readonly string[] Goals={"Clear a vault","Take no damage","Reach a 5x chain","Use an echo and escape","Beat a target time","Win a daily heist","Clear Chrono Core","Earn all 30 stars"};
        public static int Today => (int)(DateTime.UtcNow-new DateTime(2025,1,1)).TotalDays;
        public int Next { get { for(int i=0;i<10;i++) if(Stars[i]==0)return i+1;return 10; } }
        public void Record(RunnerGame g)
        {
            if(!g.Won || g.Failed) return;
            int n=g.Level-1, id=g.Mode*10+n, time=(int)Math.Round(g.Clock*1000);
            if(g.Daily)
            {
                if(LastDay!=g.Day) { DailyBest=0; DailyClears++; }
                LastDay=g.Day; DailyBest=Math.Max(DailyBest,g.Score);
            }
            else
            {
                Unlocked=Math.Max(Unlocked,Math.Min(10,g.Level+1));
                Stars[n]=Math.Max(Stars[n],g.Stars);
                Best[id]=Math.Max(Best[id],g.Score);
                if(Times[id]==0 || time<Times[id]) Times[id]=time;
                int end=g.Mode*5+5;
                for(int i=end-5;i<end;i++)
                {
                    if(g.Score<Runs[i] || g.Score==Runs[i] && time>=Millis[i]) continue;
                    for(int j=end-1;j>i;j--){ Runs[j]=Runs[j-1];Routes[j]=Routes[j-1];Millis[j]=Millis[j-1]; }
                    Runs[i]=g.Score;Routes[i]=g.Level;Millis[i]=time;break;
                }
            }
            Clears++; Medals|=1;
            if(g.Hits==0){ Clean++; Medals|=2; }
            if(g.PeakChain>=5) Medals|=4;
            if(g.Replays>0) Medals|=8;
            if(g.Clock<=Vault.Par[n]) Medals|=16;
            if(g.Daily) Medals|=32;
            if(g.Level==10 && !g.Daily) Medals|=64;
            if(Total==30) Medals|=128;
        }
    }
}
