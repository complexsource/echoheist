using System;

namespace EchoHeist
{
    public sealed partial class HeistProfile
    {
        // Keep the original JSON-safe 50-bit masks forever. Later levels use
        // one flag word per stable ID instead of shifting a long past its width.
        const int CacheFlag=1,ContractFlag=2,IntroFlag=4,WonFlag=8,CleanFlag=16,
                  EchoFlag=32,MonthFlag=64,RelicFlag=128,CrownFlag=256;
        public int[] Finds;
        public int[] PriorBest,PriorTimes,PriorRuns,PriorRoutes,PriorMillis;
        public int PriorDaily,ToolsFound,EchoArts;
        public int LastRelay,LastRelayPoints,LastRelayWeek;
        public bool ArchiveOK=>PriorRuns==null || PriorRuns.Length==0 ||
            PriorBest?.Length==150 && PriorTimes?.Length==150 && PriorRuns.Length==15 &&
            PriorRoutes?.Length==15 && PriorMillis?.Length==15 &&
            Array.TrueForAll(PriorRoutes,x=>x>=0 && x<=50);
        public bool HasArchive=>PriorRuns?.Length==15 && ArchiveOK;
        bool ValidFinds(){
            if(Finds==null || Finds.Length==0)Finds=new int[Vault.Count];
            if(Finds.Length!=Vault.Count || !ArchiveOK || ToolsFound<0 || ToolsFound>511 || EchoArts<0 || EchoArts>127)return false;
            for(int n=0;n<Finds.Length;n++)
                if((Finds[n]&~(n<50?RelicFlag|CrownFlag:511))!=0)return false;
            return true;
        }
        bool Extra(int i,int flag)=>Finds!=null && i<Finds.Length && (Finds[i]&flag)!=0;
        int Extras(int flag){
            int value=0;
            if(Finds!=null)foreach(int f in Finds)if((f&flag)!=0)value++;
            return value;
        }
        void Mark(int n,int flag){
            if(Finds==null || Finds.Length==0)Finds=new int[Vault.Count];
            Finds[n]|=flag;
        }
        void Clear(int flags){
            if(Finds!=null)for(int i=0;i<Finds.Length;i++)Finds[i]&=~flags;
        }
        public void RememberIntro(int n){if(n<50)IntroMask|=1L<<(n+1);else Mark(n,IntroFlag);}
        public bool SawIntro(int n)=>n<50?(IntroMask&(1L<<(n+1)))!=0:Extra(n,IntroFlag);
        public bool Cached(int n)=>n<50?(Caches&(1L<<n))!=0:Extra(n,CacheFlag);
        public bool Paid(int n)=>n<50?(Contracts&(1L<<n))!=0:Extra(n,ContractFlag);
        public bool FoundRelic(int n)=>Extra(n,RelicFlag);
        public int Relics=>Extras(RelicFlag);
        public int CacheTotal=>Bits(Caches)+Extras(CacheFlag);
        public int ContractTotal=>Bits(Contracts)+Extras(ContractFlag);
        public bool Trophy(int region){
            int i=CampaignBook.Finals[region];
            return i>=0 && (Extra(i,CrownFlag) || region<5 && (Medals&(1<<(24+region)))!=0);
        }
        public int Mastery(int region){
            int count=0;
            foreach(int n in CampaignBook.Groups[region])
                count+=Stars[n]+(Paid(n)?1:0)+(Cached(n)?1:0)+(FoundRelic(n)?1:0);
            return count;
        }
        public bool Mastered(int region)=>Trophy(region) && Mastery(region)>=CampaignBook.Groups[region].Length*5;
        void Discover(RunnerGame g,int n){
            if(!g.Evolved)return;
            if(g.Finale)Mark(n,CrownFlag);
            if(g.TrialSecrets>0 && !FoundRelic(n)){Mark(n,RelicFlag);Credits+=60;}
            ToolsFound|=g.PowerMask;EchoArts|=g.CounterMask;
        }
        // Extend only complete old records. Future formats fail closed on old clients.
        internal bool ExtendStorage(int count){
            int old=Stars?.Length??0;
            if(old<50 || old>=count || Best?.Length!=old*3 || Times?.Length!=old*3 ||
                Finds!=null && Finds.Length!=0 && Finds.Length!=old)return false;
            if(Unlocked==old && Stars[old-1]>0)Unlocked=old+1;
            Array.Resize(ref Stars,count);Array.Resize(ref Best,count*3);
            Array.Resize(ref Times,count*3);Array.Resize(ref Finds,count);
            return true;
        }
    }
}
