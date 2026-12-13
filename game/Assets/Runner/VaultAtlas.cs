using UnityEngine;
using static UnityEngine.Mathf;

namespace EchoHeist
{
    public sealed partial class RunnerView
    {
        Texture2D vaultScenery;
        RunnerGame previewVault,atlasRun;
        float vaultScroll,vaultTarget,mapCenter,mapTarget,mapZoom=1,zoomTarget=1;
        int atlasFinger=-1;
        Vector2 dragOrigin,dragPrevious;
        bool atlasDragged;
        static readonly Rect DistrictList=new Rect(88,212,657,537);
        static readonly Rect MapWindow=new Rect(179,173,891,614);

        RunnerGame PreviewVault(int index){
            if(previewVault==null || previewVault.Level!=index+1)previewVault=new RunnerGame(index+1);
            return previewVault;
        }
        void Scenery(int district,Rect area){
            if(!vaultScenery)vaultScenery=Decode(Resources.Load<TextAsset>("VaultViews"));
            GUI.DrawTextureWithTexCoords(area,vaultScenery,new Rect(0,(4-Clamp(district,0,4))*.2f,1,.2f));
        }
        void OpenAtlas(RunnerGame run){
            atlasRun=run;mapVisible=true;mapCenter=mapTarget=run.Y;mapZoom=zoomTarget=2;
        }
        float MapSpan=>Max(941,atlasRun.Map.Bottom-atlasRun.Map.Top+120);
        float CenterLimit(float y){
            float top=atlasRun.Map.Bottom+60-MapSpan,half=MapSpan/(2*mapZoom);
            return Clamp(y,top+half,top+MapSpan-half);
        }
        void ScrollAtlas(float delta){
            if(mapVisible)mapTarget=CenterLimit(mapTarget-delta*MapSpan/(MapWindow.height*mapZoom));
            else vaultTarget=Clamp(vaultTarget+delta,0,708);
        }
        bool AtlasTouch(int id,Vector2 p,bool start,bool end){
            bool list=page==Page.Levels && !mapVisible;
            if(!list && !mapVisible)return false;
            if(start && atlasFinger==-1 && (list?DistrictList:MapWindow).Contains(p)){
                atlasFinger=id;dragPrevious=dragOrigin=p;atlasDragged=false;
            }
            if(id!=atlasFinger)return false;
            if((p-dragOrigin).sqrMagnitude>100)atlasDragged=true;
            if(atlasDragged)ScrollAtlas(p.y-dragPrevious.y);
            if(end){
                if(list && !atlasDragged){tap=p;click=true;}
                atlasFinger=-1;
            }
            dragPrevious=p;return true;
        }
        void TickAtlas(){
            if(!mapVisible && page!=Page.Levels)return;
            if(Input.mouseScrollDelta.y!=0)ScrollAtlas(Input.mouseScrollDelta.y*72);
            if(Input.GetKeyDown(KeyCode.UpArrow))ScrollAtlas(118);
            if(Input.GetKeyDown(KeyCode.DownArrow))ScrollAtlas(-118);
            float blend=profile.Reduced?1:1-Exp(-15*Time.unscaledDeltaTime);
            vaultScroll=Lerp(vaultScroll,vaultTarget,blend);
            if(mapVisible){
                mapZoom=Lerp(mapZoom,zoomTarget,blend);
                mapCenter=CenterLimit(Lerp(mapCenter,mapTarget,blend));
            }
        }
        void MapPanel(){
            var g=atlasRun;var m=g.Map;
            Panel(126,56,1420,826,Ink,30);
            Text(182,76,1020,80,Vault.Names[g.Level-1].ToUpperInvariant(),55,White);
            if(Button(1244,80,242,70,"BACK",false,30)){mapVisible=false;return;}
            GUI.BeginGroup(MapWindow);
            float w=MapWindow.width,h=MapWindow.height;
            Scenery(m.Theme,new Rect(0,0,w,h));Box(0,0,w,h,Dim(Ink,.83f));
            float X(float x)=>25+x*(w-50)/1672;
            float Y(float y)=>h*.5f+(y-mapCenter)*h*mapZoom/MapSpan;
            bool InView(float y)=>y>-24 && y<h+24;
            for(int i=0;i<g.Ladders.Length;i++){
                var ladder=g.Ladders[i];
                if(i==m.Bypass && !g.Express || i>=m.CacheLadder && !g.CacheReady && !g.Secret)continue;
                float x=X(ladder.X),a=Y(g.Deck[ladder.Top].Y),b=Y(g.Deck[ladder.Bottom].Y);
                if(b<0 || a>h)continue;
                Color color=i>=m.PatrolRoutes?Mint:Gold;
                Box(x-7,a,3,b-a,color);Box(x+4,a,3,b-a,color);
                float step=Max(8,31*h*mapZoom/MapSpan);
                for(float y=a+Ceil(Max(0,-a)/step)*step;y<b && y<h;y+=step)Box(x-5,y,11,2,color);
            }
            for(int i=0;i<g.Deck.Length;i++){
                var f=g.Deck[i];float x=X(f.L),y=Y(f.Y),length=X(f.R)-x;
                if(!InView(y))continue;
                Color edge=f.Surface==Surface.Ice?Ice:f.Surface==Surface.Bridge?Lilac:f.Surface==Surface.Steel?Grey:Gold;
                Box(x,y,length,11,RGB(0x27435b),3);Box(x,y,length,3,edge,1);
            }
            void Pin(float x,float y,int icon,Color tint,float radius){
                y=Y(y)-radius;if(!InView(y))return;
                x=X(x);Dot(x,y,radius+2,Ink);Mark(icon,x,y,radius,tint);
            }
            foreach(var gem in g.Gems)if(!gem.Taken)Pin(gem.X,g.Deck[gem.Floor].Y,13,Gold,10);
            foreach(var trap in m.Traps)Pin(trap.X,g.Deck[trap.Deck].Y,27,Coral,11);
            foreach(var bot in g.Bots)Pin(bot.X,bot.Y,27,bot.Stun>0?Grey:Coral,9);
            for(int i=0;i<m.Plates.Count;i++){var p=m.Plates[i];Pin(p.X,g.Deck[p.Floor].Y,20,(g.Switches&(1<<i))!=0?Mint:Gold,10);}
            if(m.LinkDeck>=0){Pin(m.LinkA,g.Deck[m.LinkDeck].Y,2,Lilac,12);Pin(m.LinkB,g.Deck[m.LinkDeck].Y,2,Lilac,12);}
            if(m.Relay>=0)Pin(m.RelayX,g.Deck[m.Relay].Y,20,g.Charged?Mint:Gold,13);
            if(g.Secret && !g.Bounty)Pin(m.StashX,g.Deck[m.Stash].Y,13,Gold,14);
            Pin(m.Start,g.Deck[m.Ground].Y,3,White,15);
            Pin(g.Exit,g.ExitY,11,Ice,14);Pin(m.Beacon,g.Deck[m.Roof].Y,11,Mint,18);
            if(g.SavedRow>0)Pin(g.safeX,g.Deck[g.checkpoint].Y,24,Mint,15);
            if(g.Echo>0)Pin(g.EchoX,g.EchoY,2,Lilac,13);
            float px=X(g.X),py=Y(g.Y)-10;
            if(InView(py)){Dot(px,py,15,Ink);Dot(px,py,10,White);Dot(px,py,5,Blue);}
            GUI.EndGroup();
            Text(1100,188,385,64,"ROUTE MAP",39,Ice);
            Text(1100,257,385,48,"Drag to explore",30,White,false,true);
            Mark(13,1124,351,17,Gold);Text(1160,325,320,52,"Crystal",30,White);
            Mark(27,1124,408,17,Coral);Text(1160,382,320,52,"Hazard or patrol",30,White);
            Mark(11,1124,465,17,Mint);Text(1160,439,320,52,"Extraction",30,White);
            if(Button(1100,518,173,76,"-",false,39))zoomTarget=Max(1,zoomTarget/1.6f);
            if(Button(1290,518,173,76,"+",false,39))zoomTarget=Min(5,zoomTarget*1.6f);
            if(Button(1100,612,363,77,"YOUR POSITION",false,29,17)){mapTarget=g.Y;zoomTarget=2;}
            if(Button(1100,699,363,70,"FULL ROUTE",false,30,4))zoomTarget=1;
            if(page==Page.Pause && Button(1100,784,363,70,"RESUME",true,34,3))Show(Page.Play);
        }
    }
}
