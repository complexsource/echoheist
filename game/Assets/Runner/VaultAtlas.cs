using UnityEngine;
using static UnityEngine.Mathf;

namespace EchoHeist
{
    public sealed partial class RunnerView
    {
        Texture2D vaultScenery;
        RunnerGame previewVault,atlasRun;
        float vaultScroll,vaultTarget,mapCenter,mapTarget,mapX,mapTargetX,mapZoom=1,zoomTarget=1;
        int atlasFinger=-1;
        Vector2 dragOrigin,dragPrevious;
        bool atlasDragged;
        // Four whole cards at rest, including the first and last vault.
        const int VaultRowHeight=110,VaultRowStep=128,VisibleVaultRows=4;
        static float VaultScrollLimit=>(Vault.Names.Length-VisibleVaultRows)*VaultRowStep;
        static readonly Rect DistrictList=new Rect(88,212,657,554);
        static readonly Rect MapWindow=new Rect(159,168,911,676);
        static readonly Rect ClipWindow=new Rect(790,285,770,242);
        const float PreviewSpan=1776; // Includes the whole 1672-wide level plus both wall caps.
        void FocusRoute(int index){
            focusVault=Clamp(index,0,Vault.Names.Length-1);
            vaultScroll=vaultTarget=Clamp((focusVault-1)*VaultRowStep,0,VaultScrollLimit);
        }

        RunnerGame PreviewVault(int index){
            if(previewVault==null || previewVault.Level!=index+1)previewVault=new RunnerGame(index+1);
            return previewVault;
        }
        Texture2D districtViews;
        void Scenery(int district,Rect area){
            if(district>=5){
                if(!districtViews)districtViews=Decode(Resources.Load<TextAsset>("DistrictSky"));
                int index=district-5;
                GUI.DrawTextureWithTexCoords(area,districtViews,new Rect(index%2*.5f+.007f,(1-index/2)*.5f+.007f,.486f,.486f));return;
            }
            if(!vaultScenery)vaultScenery=Decode(Resources.Load<TextAsset>("VaultViews"));
            GUI.DrawTextureWithTexCoords(area,vaultScenery,new Rect(0,(4-Clamp(district,0,4))*.2f,1,.2f));
        }
        void OpenAtlas(RunnerGame run){
            atlasRun=run;mapVisible=true;atlasFinger=-1;
            mapZoom=zoomTarget=page==Page.Levels?1:Min(2,FitWidthZoom);
            mapX=LimitX(mapTargetX=run.X);
            mapCenter=CenterLimit(mapTarget=run.Y);
        }
        float MapSpan=>Max(PreviewSpan*MapWindow.height/MapWindow.width,atlasRun.Map.Bottom-atlasRun.Map.Top+120);
        float FitWidthZoom=>MapSpan*MapWindow.width/(MapWindow.height*PreviewSpan);
        float MapWidth=>MapSpan/mapZoom*MapWindow.width/MapWindow.height;
        float LimitX(float x){
            float travel=Max(0,(PreviewSpan-MapWidth)*.5f);
            return Clamp(x,Width*.5f-travel,Width*.5f+travel);
        }
        float CenterLimit(float y){
            float top=atlasRun.Map.Bottom+60-MapSpan,half=MapSpan/(2*mapZoom);
            return Clamp(y,top+half,top+MapSpan-half);
        }
        void ScrollAtlas(float delta){
            if(mapVisible)mapTarget=CenterLimit(mapTarget-delta*MapSpan/(MapWindow.height*mapZoom));
            else vaultTarget=Clamp(vaultTarget+delta,0,VaultScrollLimit);
        }
        bool AtlasTouch(int id,Vector2 p,bool start,bool end){
            bool list=page==Page.Levels && !mapVisible;
            if(!list && !mapVisible)return false;
            if(start && atlasFinger==-1 && (list?DistrictList:MapWindow).Contains(p)){
                atlasFinger=id;dragPrevious=dragOrigin=p;atlasDragged=false;
            }
            if(id!=atlasFinger)return false;
            if((p-dragOrigin).sqrMagnitude>100)atlasDragged=true;
            if(atlasDragged){
                ScrollAtlas(p.y-dragPrevious.y);
                if(list)vaultScroll=vaultTarget;
                else mapTargetX=LimitX(mapTargetX-(p.x-dragPrevious.x)*MapWidth/MapWindow.width);
            }
            if(end){
                if(list && atlasDragged)vaultTarget=Round(vaultTarget/VaultRowStep)*VaultRowStep;
                else if(list){tap=p;click=true;}
                atlasFinger=-1;
            }
            dragPrevious=p;return true;
        }
        void CancelRouteDrag(){
            if(page==Page.Levels && !mapVisible)vaultTarget=Round(vaultTarget/VaultRowStep)*VaultRowStep;
            atlasFinger=-1;
        }
        void TickAtlas(){
            if(!mapVisible && page!=Page.Levels)return;
            if(Input.mouseScrollDelta.y!=0)ScrollAtlas(mapVisible?Input.mouseScrollDelta.y*72:Sign(Input.mouseScrollDelta.y)*VaultRowStep);
            if(Input.GetKeyDown(KeyCode.UpArrow))ScrollAtlas(mapVisible?118:VaultRowStep);
            if(Input.GetKeyDown(KeyCode.DownArrow))ScrollAtlas(mapVisible?-118:-VaultRowStep);
            float blend=profile.Reduced?1:1-Exp(-15*Time.unscaledDeltaTime);
            vaultScroll=Lerp(vaultScroll,vaultTarget,blend);
            if(mapVisible){
                mapZoom=Lerp(mapZoom,zoomTarget,blend);
                if(Input.GetKeyDown(KeyCode.LeftArrow))mapTargetX=LimitX(mapTargetX-MapWidth*.22f);
                if(Input.GetKeyDown(KeyCode.RightArrow))mapTargetX=LimitX(mapTargetX+MapWidth*.22f);
                mapX=LimitX(Lerp(mapX,mapTargetX,blend));
                mapCenter=CenterLimit(Lerp(mapCenter,mapTarget,blend));
            }
        }
        // A single small render target is shared by the route preview, hint and
        // atlas. Only the live atlas reads the real run, and never steps it.
        Camera miniatureCamera;
        RunnerArt miniatureArt;
        RenderTexture miniatureTexture;
        Texture2D miniatureStage;
        int miniatureTheme=-1,miniatureKind,clipStart,clipEnd,clipAt;
        RunnerGame miniatureSource,clip;
        int[] clipInputs;
        float clipAccum,lastMapX,lastMapY,lastMapZoom;
        void ReleaseMiniature(){
            if(!miniatureCamera)return;
            miniatureCamera.enabled=false;miniatureCamera.targetTexture=null;
            Destroy(miniatureCamera.gameObject);miniatureCamera=null;
            miniatureTexture.Release();Destroy(miniatureTexture);
            miniatureArt.Dispose();miniatureArt=null;
            if(miniatureStage)Destroy(miniatureStage);
            miniatureStage=null;miniatureTheme=-1;miniatureKind=0;miniatureSource=clip=null;
        }
        void ShowMiniature(Rect box,RunnerGame source,int kind){
            if(miniatureKind==kind && miniatureSource==source && miniatureTexture && miniatureTexture.IsCreated())
                GUI.DrawTexture(box,miniatureTexture,ScaleMode.StretchToFill,false);
            else Scenery(source.Map.Theme,box);
        }
        void BeginClip(int kind,RunnerGame source){
            if(guides==null)guides=Resources.Load<TextAsset>("HeistRoutes").text.Trim().Split('\n');
            if(clipInputs==null)clipInputs=new int[HeistRules.TapeLimit];
            int length=HeistRules.Decode(guides[source.Level-1],clipInputs);
            clipStart=0;clipEnd=Min(length,kind==1?420:175);
            if(kind==2){
                float best=float.MaxValue;
                var search=new RunnerGame(source.Level);
                for(int i=0;i<length;i++){
                    if(i%4==0 && search.Ascending==source.Ascending && search.Respawn<=0){
                        float score=Abs(search.X-source.X)+Abs(search.Y-source.Y)*2;
                        if(score<best){best=score;clipStart=Clamp(i-18,0,Max(0,length-clipEnd));}
                    }
                    HeistRules.Apply(search,clipInputs[i]);
                }
                clipEnd+=clipStart;
            }
            RestartClip();
        }
        void RestartClip(){
            clip=new RunnerGame(miniatureSource.Level);clipAccum=0;
            for(clipAt=0;clipAt<clipStart;clipAt++)HeistRules.Apply(clip,clipInputs[clipAt]);
        }
        void UpdateMiniature(){
            int kind=mapVisible?3:hintVisible?2:page==Page.Levels?1:0;
            if(kind==0){if(miniatureCamera)ReleaseMiniature();return;}
            var source=kind==3?atlasRun:kind==2?game:PreviewVault(focusVault);
            if(!miniatureCamera){
                miniatureCamera=new GameObject("Vault miniature").AddComponent<Camera>();
                miniatureCamera.CopyFrom(cam);miniatureCamera.depth=cam.depth-1;
                miniatureCamera.allowMSAA=false;miniatureCamera.allowHDR=false;
                miniatureCamera.transform.position=new Vector3(0,0,-2000);
                miniatureCamera.rect=new Rect(0,0,1,1);
                miniatureArt=new RunnerArt(miniatureCamera,this);
            }
            bool reset=miniatureSource!=source || miniatureKind!=kind;
            if(miniatureKind!=kind){
                if(miniatureTexture){miniatureCamera.targetTexture=null;miniatureTexture.Release();Destroy(miniatureTexture);}
                int w=kind==3?(int)MapWindow.width:kind==1?(int)ClipWindow.width:480;
                int h=kind==3?(int)MapWindow.height:kind==1?(int)ClipWindow.height:170;
                miniatureTexture=new RenderTexture(w,h,16,RenderTextureFormat.ARGB32){name="Vault live view",useMipMap=false};
                miniatureCamera.targetTexture=miniatureTexture;
            }
            miniatureCamera.enabled=false;
            bool stillMap=Abs(lastMapX-mapX)<.02f && Abs(lastMapY-mapCenter)<.02f && Abs(lastMapZoom-mapZoom)<.0001f;
            if(!reset && miniatureTexture.IsCreated() && (kind==3?stillMap:profile.Reduced || profile.Saver))return;
            if(reset){
                miniatureSource=source;miniatureKind=kind;
                if(kind!=3)BeginClip(kind,source);
                if(miniatureTheme!=source.Map.Theme){
                    if(miniatureStage)Destroy(miniatureStage);
                    miniatureTheme=source.Map.Theme;
                    miniatureStage=Decode(miniatureTheme>=5?Resources.Load<TextAsset>("DistrictSky"):miniatureTheme==0?Skyline:miniatureTheme==1?Transit:miniatureTheme==2?Molten:miniatureTheme==3?Arctic:Orbital);
                }
                miniatureArt.SetLevel(miniatureStage,source,source==game?currentLayout:null);
                miniatureArt.Quiet=true;miniatureArt.Suit=art.Suit;miniatureArt.Armor=art.Armor;miniatureArt.Visor=art.Visor;
            }
            bool motion=kind!=3 && !profile.Reduced && !profile.Saver;
            if(motion && clipEnd>clipStart){
                if(clipAt>=clipEnd)RestartClip();
                clipAccum+=Min(.1f,Time.unscaledDeltaTime)*60;
                while(clipAccum>=1 && clipAt<clipEnd){HeistRules.Apply(clip,clipInputs[clipAt++]);clipAccum--;}
            }
            var g=kind==3?source:clip;
            lastMapX=mapX;lastMapY=mapCenter;lastMapZoom=mapZoom;
            float width=kind==3?MapWidth:PreviewSpan;
            float height=kind==3?MapSpan/mapZoom:width*miniatureTexture.height/miniatureTexture.width;
            float cx=kind==3?mapX:Width*.5f;
            float cy=kind==3?mapCenter:g.Y-height*.26f;
            miniatureCamera.transform.position=new Vector3(cx,-cy,-2000);
            miniatureCamera.orthographic=true;miniatureCamera.orthographicSize=height/2;
            miniatureCamera.aspect=width/height;
            miniatureArt.Lens(new Rect(cx-width/2,cy-height/2,width,height));
            miniatureArt.Render(g,motion?Time.unscaledDeltaTime:0,kind==3);
            miniatureCamera.enabled=true;
        }
        void MapPanel(){
            var g=atlasRun;var m=g.Map;
            Panel(126,56,1420,826,Ink,30);
            Text(182,76,1020,80,g.Map.Custom?"FIELD COURSE":Vault.Names[g.Level-1].ToUpperInvariant(),55,White);
            if(Button(1244,80,242,70,"BACK",false,30)){mapVisible=false;return;}
            GUI.BeginGroup(MapWindow);
            float w=MapWindow.width,h=MapWindow.height;
            ShowMiniature(new Rect(0,0,w,h),g,3);
            float X(float x)=>w*.5f+(x-mapX)*w/MapWidth;
            float Y(float y)=>h*.5f+(y-mapCenter)*h*mapZoom/MapSpan;
            // Keep tall rooftops at their true aspect ratio and frame the sides
            // instead of exposing the edges of the finite background mesh.
            float margin=Max(0,(w-w*PreviewSpan/MapWidth)*.5f);
            if(margin>0){
                Box(0,0,margin,h,Ink);Box(w-margin,0,margin,h,Ink);
                Box(margin-2,0,2,h,Line);Box(w-margin,0,2,h,Line);
            }
            bool InView(float y)=>y>-24 && y<h+24;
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
            if(g.District){
                foreach(var c in m.Rooms){
                    Pin(c.At(1570),c.ExitHeight,11,c.Id<g.Section?Mint:Ice,14);
                    if(c.Pulse && !(c==g.Room && g.ThornOpen))Pin(c.At(c.HazardX),c.HazardY,27,Coral,11);
                    if(c.World==1){
                        for(int k=c.Twin?0:1;k<2;k++)
                            if(c.Id>g.Section || c==g.Room && (g.RungBells&(1<<k))==0)
                                Pin(c.At(c.Node(k)),c.Y-c.Depth(k),2,Lilac,13);
                        if(c.Beast && (c!=g.Room || !g.Awake))Pin(c.At(1340),c.Y-245,27,Coral,12);
                    }
                    if(g.InForge){
                        if(c.Hoist)Pin(c.At(c.Dock),c.Y,c.Rungs?3:2,c.Rungs?Gold:Lilac,11);
                        if(c.Form!=3 && c.Form!=4 && c.Form!=7 || c.Crucible(g.Level,m.Rooms.Length))
                            Pin(c.At(c.Machine(g.Level)),c.Y-c.Rise,c.Form==0 || c.Form==9?2:20,Ice,11);
                    }else if(c.World==2)Pin(c.At(c.Wheel),c.Y-c.Rise,20,Gold,11);
                    if(g.Garden){
                        bool stem=c.Form==6 || c.Form==9,bug=c.Form==4 || c.Form==8;
                        Pin(c.At(c.Spring),c.Y,stem?3:bug?11:0,stem?Mint:bug?Ice:Gold,11);
                        if(c.Vine && (c.Id>g.Section || c==g.Room && !g.Released))
                            Pin(c.At(c.Mid),c.Y-c.Rise-92,2,Lilac,13);
                        if(c.Beast && c==g.Room && g.Awake)Pin(g.EnemyX,g.EnemyY,27,g.StunTime>0?Grey:Coral,11);
                    }else if(c.World==3)Pin(c.At(c.Spring),c.Y,2,Lilac,11);
                    if(c.World==4 && c.Flip)Pin(c.At(c.Mid),c.Y-68,2,Lilac,11);
                }
                if(g.Room.Beast && g.Awake)Pin(g.EnemyX,g.EnemyY,27,g.StunTime>0?Grey:Coral,11);
            }else{Pin(g.Exit,g.ExitY,11,Ice,14);Pin(m.Beacon,g.Deck[m.Roof].Y,11,Mint,18);}
            if(g.SavedRow>0)Pin(g.safeX,g.Deck[g.checkpoint].Y,24,Mint,15);
            if(g.Echo>0)Pin(g.EchoX,g.EchoY,2,Lilac,13);
            float px=X(g.X),py=Y(g.Y)-10;
            if(InView(py)){Dot(px,py,15,Ink);Dot(px,py,10,White);Dot(px,py,5,Blue);}
            if(py<0 || py>h || px<0 || px>w)Mark(17,Clamp(px,19,w-19),Clamp(py,19,h-19),14,Mint);
            GUI.EndGroup();
            Text(1100,188,385,64,Nav("ROUTE MAP"),39,Ice);
            Text(1100,257,385,48,mapZoom>1.01f?"Drag to explore":"Zoom in to explore",30,White,false,true);
            Mark(13,1124,351,17,Gold);Text(1160,325,320,52,"Crystal",30,White);
            Mark(27,1124,408,17,Coral);Text(1160,382,320,52,"Hazard or patrol",30,White);
            Mark(11,1124,465,17,Mint);Text(1160,439,320,52,"Extraction",30,White);
            if(Button(1100,518,173,76,"-",false,39))zoomTarget=Max(1,zoomTarget/1.4f);
            if(Button(1290,518,173,76,"+",false,39))zoomTarget=Min(5,zoomTarget*1.4f);
            if(Button(1100,612,363,77,page==Page.Levels?"START":"YOUR POSITION",false,29,17)){mapTarget=g.Y;mapTargetX=g.X;zoomTarget=Max(1.6f,FitWidthZoom);}
            if(Button(1100,699,363,70,"FULL ROUTE",false,30,4))zoomTarget=1;
            if(page==Page.Pause && Button(1100,784,363,70,"RESUME",true,34,3))Show(Page.Play);
        }
    }
}
