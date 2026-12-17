using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace EchoHeist
{
    internal sealed partial class RunnerArt
    {
        readonly Camera cam;
        readonly Material metal, plate, halo, projection;
        readonly MaterialPropertyBlock scenery=new MaterialPropertyBlock(), jewels=new MaterialPropertyBlock();
        const int GemBatch=8;
        readonly Mesh gemGroup=RunnerMesh.Crystal(GemBatch);
        readonly Matrix4x4[] gemPose=new Matrix4x4[26];
        static readonly int RigId=Shader.PropertyToID("_Rig");
        int loadedLevel;
        VaultLayout loadedLayout;
        readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
        readonly Matrix4x4[] pose=new Matrix4x4[26];
        readonly Mesh[] regalia=new Mesh[5];
        readonly Mesh courier=RunnerMesh.Courier(), hunter=RunnerMesh.Hunter(), crystal=RunnerMesh.Crystal(),
            lift=RunnerMesh.Elevator(), chains=RunnerMesh.Chains(), sparks=new Mesh { name="Glow sprites" };
        readonly Mesh door=RunnerMesh.Portal(),piston=RunnerMesh.Piston(),scout=RunnerMesh.Scout(),pad=RunnerMesh.Pad();
        Mesh ladder,shortcut,express,cacheEntry,cacheUpper;
        readonly Mesh weight=RunnerMesh.BalanceWeight();
        Mesh[] terraces;
        Texture2D skyline;
        Mesh[] floors;
        public int Suit, Armor, Visor, Trail, Projection, Emote;
        public RunnerGame Rival;
        public float Victory;
        public bool Quiet;
        static readonly int[] suitColors={0xff9327,0x65fff6,0xff58bb,0xffdc4e,0x8f89ff,0xd5ffe4,0xff5984,0x46ffbe,0xbd84ff,0xffa947,0x5acaff,0xdaff54,0xff73ac,0x50edeb,0xff8634,0xa5ff70,0xffda83};
        static readonly int[] shell={0xf0f5ff,0x364668,0x79ded8,0xffcb61,0xd4acff,0x431b45,0x123c58,0x302360,0x5c294b,0xa9e4ff,0x213b35,0x30244d,0xe2f9ff,0x5b302c,0x354530,0x422a64};
        static readonly int[] eyes={0x44faff,0x91ff90,0xffd858,0xff77db,0xfff4bf};
        static readonly int[] trails={0x4afaff,0xffac34,0x77ffe1,0xff699b,0x75bcff};
        static readonly int[] copies={0xb283ff,0xf78bff,0x789aff,0x77ffc7,0xffde6c};
        readonly Mesh stage;
        readonly List<Vector3> vertices=new List<Vector3>(1600);
        readonly List<Vector2> coords=new List<Vector2>(1600);
        readonly List<Color32> colors=new List<Color32>(1600);
        readonly List<int> triangles=new List<int>(2400);
        struct Particle { public float X,Y,Vx,Vy,Life,Max,S; public int Color; }
        readonly Particle[] particles=new Particle[96];
        int cursor;
        float time;
        const int Cyan=0x4afaff, Violet=0xcb79ff;
        public RunnerArt(Camera camera,RunnerView source)
        {
            cam=camera;
            metal=new Material(source.Alloy); plate=new Material(source.Backdrop); halo=new Material(source.Halo);
            // Let opaque scenery reject covered backdrop pixels before shading.
            // Only the translucent Echo and rival need alpha blending.
            projection=new Material(metal);
            projection.SetInt("_Src",(int)BlendMode.SrcAlpha);
            projection.SetInt("_Dst",(int)BlendMode.OneMinusSrcAlpha);
            metal.renderQueue=1990;
            stage=MakeStage(); sparks.MarkDynamic();
            skyline=new Texture2D(2,2,TextureFormat.RGB24,false){wrapMode=TextureWrapMode.Clamp};
            skyline.LoadImage(Resources.Load<TextAsset>("AscentSky").bytes,true);
            plate.SetTexture("_Sky",skyline);
            for(int i=0;i<pose.Length;i++)pose[i]=Matrix4x4.identity;
            scenery.SetMatrixArray(RigId,pose);
        }
        public void Dispose()
        {
            DropSet(); DisposeDistrict(); foreach(var item in regalia)if(item)Object.Destroy(item); foreach(var o in new Object[]{skyline,metal,projection,gemGroup,plate,halo,stage,sparks,courier,hunter,crystal,lift,chains,door,piston,pad,scout,weight}) Object.Destroy(o);
        }
        void DropSet()
        {
            if(ladder!=null) Object.Destroy(ladder);
            if(terraces!=null)foreach(var m in terraces)Object.Destroy(m);
            if(express!=null)Object.Destroy(express);
            if(cacheEntry!=null)Object.Destroy(cacheEntry);
            if(cacheUpper!=null)Object.Destroy(cacheUpper);
            if(shortcut!=null)Object.Destroy(shortcut);
            if(floors!=null) foreach(var m in floors) if(m!=null) Object.Destroy(m);
        }
        public void SetLevel(Texture2D texture, RunnerGame g,VaultLayout layout=null)
        {
            System.Array.Clear(particles,0,particles.Length);
            // Retain only the current vault. Restarting never recreates immutable
            // terrain. Timers, hazards and moving decks come from the fresh game.
            if(loadedLevel==g.Level && plate.mainTexture==texture && loadedLayout==layout)return;
            loadedLayout=layout;
            DropSet();
            PrepareDistrict(g);
            ladder=g.District?null:RunnerMesh.Scenery(g);
            cacheEntry=g.District?null:RunnerMesh.Scenery(g,false,97);
            cacheUpper=g.Level>1 && !g.District?RunnerMesh.Scenery(g,false,98):null;
            terraces=new Mesh[(g.Map.Rows+2)/3];
            for(int i=0;i<terraces.Length;i++)terraces[i]=RunnerMesh.Scenery(g,false,i);
            express=g.Map.Bypass<0?null:RunnerMesh.Scenery(g,false,99);
            Resize(Rect.MinMaxRect(-1300,g.Map.Top-1700,3000,2200));
            shortcut=g.Map.Bridge>=0?RunnerMesh.Scenery(g,true):null;
            floors=new Mesh[g.Deck.Length];
            for(int i=0;i<floors.Length;i++)if(!g.District && (g.Deck[i].Surface==Surface.Phase || i==g.Map.Bridge))
                floors[i]=RunnerMesh.Platform(g.Deck[i],g.Map.Theme);
            if(g.District)for(int i=0;i<floors.Length;i++)floors[i]=RunnerMesh.DistrictFloor(g.Map.Rooms[i/4],i%4,g.Deck[i]);
            float hot=g.Level==4 || g.Map.Theme==6?1:0;
            // Each vault keeps its own palette all the way from street level to extraction.
            int[] grades={0xffeee3,0xffc3df,0x92e2ff,0xff9a56,0x8cecff,0xffcd89,0x9574ff,0xff7c89,0xb7a2ff,0x65ffdb};
            plate.SetVector("_Grade",(Vector4)(Color)RunnerMesh.RGB(grades[(g.Level-1)%10]));
            plate.mainTexture=texture; plate.SetFloat("_Heat",hot); metal.SetFloat("_Hot",hot);projection.SetFloat("_Hot",hot);
            plate.SetFloat("_District",g.Map.Theme);plate.SetFloat("_Summit",g.Map.Top);
            plate.SetVector("_Gate",new Vector4(g.Exit,g.ExitY-70,0,0));
            loadedLevel=g.Level;
        }
        Rect bounds;
        public void Resize(Rect rect){
            bounds=rect;
            float l=rect.xMin,r=rect.xMax,t=rect.yMin,b=rect.yMax;
            stage.vertices=new[]{new Vector3(l,-t,200),new Vector3(r,-t,200),new Vector3(l,-b,200),new Vector3(r,-b,200)};
            stage.uv=new[]{new Vector2(l/1672,1-t/941),new Vector2(r/1672,1-t/941),new Vector2(l/1672,1-b/941),new Vector2(r/1672,1-b/941)};
            stage.RecalculateBounds();
            float factor=Max(rect.width/1672,rect.height/941);
            plate.SetVector("_Framing",new Vector4(rect.center.x/1672,1-rect.center.y/941,1/factor,0));
        }
        Mesh MakeStage()
        {
            var mesh=new Mesh {name="Painted set"};
            mesh.vertices=new[]{new Vector3(0,0,200),new Vector3(1672,0,200),new Vector3(0,-941,200),new Vector3(1672,-941,200)};
            mesh.uv=new[]{Vector2.up,Vector2.one,Vector2.zero,Vector2.right};
            mesh.triangles=new[]{0,1,2,2,1,3};
            return mesh;
        }
        public void Lens(Rect rect){
            bounds=rect;
            plate.SetVector("_Framing",new Vector4(.5f+(rect.center.x-836)*.000115f,.5f-(rect.center.y-470)*.00011f,.94f,0));
            plate.SetVector("_Eye",new Vector4(rect.center.x,rect.center.y,rect.width,rect.height));
        }
        bool Visible(float y)=>y>=bounds.yMin-160 && y<=bounds.yMax+225;
        void Draw(Mesh mesh,Matrix4x4 world,Material material,MaterialPropertyBlock block=null)
        {
            Graphics.DrawMesh(mesh,world,material,0,cam,0,block,ShadowCastingMode.Off,false);
        }
        void Solid(Mesh mesh,float x,float y,float z,float yaw=0)
        {
            Draw(mesh,Matrix4x4.TRS(new Vector3(x,-y,z),Quaternion.Euler(0,yaw,0),Vector3.one),metal,scenery);
        }
        static Matrix4x4 Joint(float x,float y,float z,float angle=0) =>
            Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,0,angle),Vector3.one);
        void Rig(bool enemy,float x,float y,int dir,float phase,float speed,float air,bool climb,bool dash,
            float compression=0,bool ghost=false,float flash=0,bool stun=false,int variant=0,float span=38,float attachAmount=0,bool rival=false,float displayScale=1,float previewAngle=0,RunnerGame.Trace motion=default)
        {
            bool timed=!enemy && motion.Facing!=0;
            float beat=timed?motion.Beat:time;
            float thrust=timed?SmoothStep(0,1,motion.Boost):dash?1:0;
            if(timed)compression=SmoothStep(0,1,motion.Load);
            float run=timed?motion.Run:Clamp01(Abs(speed)/(enemy?120:415));
            bool swimming=timed && motion.Swim>.5f;
            if(swimming && motion.Beat==0 && !ghost){beat=time;phase=Sin(time*2.55f)*.73f;}
            float swingWeight=timed?SmoothStep(0,1,motion.Gait):SmoothStep(0,1,Clamp01(Abs(speed)/78f));
            float brake=timed?motion.Brake:0;
            float brace=timed?SmoothStep(0,1,motion.Brace):0;
            float turnFace=timed?motion.Turn:dir;
            int sideView=Abs(turnFace)<.01f?dir:turnFace>0?1:-1;
            float win=enemy||ghost?0:Clamp01(Victory*3.4f);
            float stride=Sin(phase), swing=Cos(phase);
            float leap=timed?SmoothStep(0,1,motion.Air):air==0?0:1;
            float h=(enemy?54:51)+2*Sin(time*4+x*.01f)+run*4*Abs(swing)-compression*14;
            if(!enemy){
                float contact=Repeat(phase/PI,1)*span;
                float flight=span<=40?0:Sin(Clamp01((contact-40)/(span-40))*PI);
                float walk=Lerp(51+Sin(beat*3)*1.25f,49-3*Sin(Clamp01(contact/40)*PI)+flight*5*run,swingWeight);
                h=Lerp(Lerp(walk,52+run*2,leap),51,attachAmount)-compression*10-brake*4;
            }
            h=Lerp(h,38,thrust);
            float slide=timed?SmoothStep(0,1,motion.Slide):0;
            h=Lerp(h,38,slide);
            float wind=timed?motion.Lean:0;
            float load=run*swingWeight;
            if(!enemy && !Quiet)h+=win*(4+4*Sin(time*7));
            float lean=stun?-17:-run*(enemy?5:4)-leap*(3-air*5)+win*5+brake*12-compression*9-wind*6;
            lean=Lerp(Lerp(lean,enemy?4+Sin(phase)*3:0,enemy?(climb?1:0):attachAmount),-35,thrust);
            // Follow the climbing hand through the pull. The same phase and weight are on the Echo tape.
            if(!enemy){
                float pull=Sin(phase*2)*attachAmount;
                h+=pull*2.3f-Abs(air)*leap*1.6f-brace*4;
                lean+=(1-attachAmount)*(3.2f*leap*air-brace*5);
            }
            lean=Lerp(lean,-14,slide);
            if(stun) h=20;
            // Pitch from the chest, keeping the diver centred on the pickup and contact point.
            // Vertical travel straightens a climb or rolls the nose down into a dive.
            float swimPitch=0;
            if(swimming){
                swimPitch=Lerp(12+run*61+motion.Lean*61,86,thrust);
                h=52;
                lean=(2+3*run)*Sin(phase*2-.38f)*(1-thrust);
            }
            // Inertia during a turn, vine release and two-foot landing.
            float hangBlend=timed?SmoothStep(0,1,motion.Hang):0;
            if(timed && !swimming){
                lean+=4*compression-3*brace+3.5f*hangBlend*Sin(beat*3);
                h+=hangBlend*3-1.7f*thrust*(1-thrust);
            }
            pose[1]=Joint(0,h,0,lean);
            if(!enemy)
            {
                pose[2]=pose[1]*Joint(5,61,0,-lean*.68f+Sin(beat*3)*1.5f+compression*5-air*5*leap+Sin(phase*2)*load*2-attachAmount*2+thrust*5);
                if(swimming)pose[2]=pose[1]*Joint(4,60,0,swimPitch*.69f-lean*.72f+Sin(phase)*2);
                float blink=Lerp(.14f,1,SmoothStep(0,1,Abs(Repeat(beat+.63f,4.3f)-.073f)/.073f));
                blink=Lerp(blink,.79f,Clamp01(brace+thrust*.78f));
                pose[20]=pose[2]*Matrix4x4.Scale(new Vector3(1,blink,1));
                var end=pose[1]*Joint(-8,29,5);
                for(int j=0;j<7;j++)
                {
                    float wave=Sin(beat*(4+run*3)-j*.78f)*(.32f+.68f*j/6f)+.22f*Sin(phase*2-j*.52f)*load;
                    float angle=8+wave*Lerp(7,16,run)*(Quiet?.45f:1)-run*12-thrust*14+j*(1-run)*4.7f+air*leap*(18+j*2.6f)+brake*j*4+compression*(j-3)*4+brace*j*1.5f+wind*(j-2)*2+brake*Sin(j*.52f)*14+attachAmount*(11+Sin(beat*4-j*.58f)*5);
                    if(swimming)angle=swimPitch-10-motion.Lean*40+Sin(phase*1.52f-j*.76f)*(5+j*1.65f)*(Quiet?.38f:1)*(1-thrust*.72f);
                    pose[13+j]=Joint(end.m03,end.m13,end.m23,angle);
                    end=pose[13+j]*Joint(-15,0,0);
                }
            }
            for(int side=0;side<2;side++)
            {
                int i=3+side*5, sign=side==0?1:-1;
                float r=stride*sign, s=swing*sign;
                float thigh=10+sign*(1-run)*(enemy?29:17)+run*(r*51+14), calf=-20-run*Max(0,-s)*56;
                float arm=-15-sign*15*(1-run)-run*r*56, fore=34+run*42;
                float attach=enemy?(climb?1:0):attachAmount;
                if(!enemy){
                    arm=-8+sign*(15+2*Sin(beat*3))*(1-swingWeight)-Cos(phase-.06f)*sign*(17+run*29)*swingWeight+brake*sign*31-compression*19;
                    fore=24+run*52+Sin(phase-.38f)*sign*load*13+compression*19;
                    if(win>0){
                        arm=Lerp(arm,Emote==3?156+14*Sin(time*7):Emote==1?139+16*Sin(time*12):sign>0?124:Emote==2?75:-28,win);
                        fore=Lerp(fore,25+12*Cos(time*9),win);
                    }
                }
                const float a=24;
                float toe=0;
                if(!enemy){
                    HeistRules.Sole(phase,span,sign,out float stepX,out float liftSole,out float roll);
                    stepX=Lerp(sign*(10+brake*8),stepX,swingWeight)-wind*2*(1-swingWeight);
                    toe=roll*swingWeight;
                    float down=Clamp(h-9-liftSole*swingWeight,10,47.5f);
                    float bend=Acos(Clamp(Sqrt(stepX*stepX+down*down)/48,0,1))*Rad2Deg;
                    thigh=Atan2(stepX,down)*Rad2Deg+bend;
                    calf=-2*bend;
                }
                if(leap>0){
                    toe=Lerp(toe,sign*16-12*air,leap);
                    float descending=SmoothStep(0,1,Clamp01(.5f+air*.68f));
                    float tuck=(1-Abs(air))*leap;
                    thigh=Lerp(thigh,Lerp(sign>0?87:-42,sign>0?32:-7,descending)+tuck*17,leap);
                    calf=Lerp(calf,Lerp(sign>0?-62:-42,-20,descending)-tuck*22,leap);
                    arm=Lerp(arm,Lerp(sign>0?-73:36,sign>0?-105:81,descending),leap);
                    fore=Lerp(fore,Lerp(sign>0?16:84,24,descending),leap);
                    thigh+=brace*(22+sign*6);calf-=brace*37;toe+=brace*12;
                    arm+=brace*(sign*14+12);fore+=brace*19;
                }
                if(enemy && climb){thigh=42+r*31;calf=-66-r*20;}
                else if(enemy && !stun){
                    HeistRules.Sole(phase,43,sign,out float footX,out float raised,out float pitch);
                    float travel=Clamp01(Abs(speed)/70);
                    float reach=Lerp(sign*15,footX,travel);
                    float lower=Clamp(h-14-raised*travel,11,44);
                    float flex=Acos(Clamp01(Sqrt(reach*reach+lower*lower)/48))*Rad2Deg;
                    thigh=Atan2(reach,lower)*Rad2Deg+flex;calf=-2*flex;toe=pitch*travel*.56f;
                }
                if(!enemy && attach>0){
                    HeistRules.Rung(phase,sign,out float ankle,out float reach);
                    float d=Clamp(h-ankle,10,43);
                    float bend=Acos(Clamp(Sqrt(d*d+reach*reach)/48,0,1))*Rad2Deg;
                    thigh=Lerp(thigh,Atan2(reach,d)*Rad2Deg+bend,attach);
                    calf=Lerp(calf,-2*bend,attach);
                    toe=Lerp(toe,0,attach);
                    HeistRules.Rung(phase,-sign,out float hand,out float pull);
                    float up=hand+62-h-21;
                    float extension=Max(9,31-pull);
                    float elbow=Acos(Clamp((extension*extension+up*up-650)/646,-1,1));
                    float shoulder=Atan2(extension,-up)-Atan2(19*Sin(elbow),17+19*Cos(elbow));
                    arm=Lerp(arm,shoulder*Rad2Deg,attach);fore=Lerp(fore,elbow*Rad2Deg,attach);
                }
                if(thrust>0){
                    thigh=Lerp(thigh,sign>0?89:-38,thrust);calf=Lerp(calf,sign>0?-89:-23,thrust);
                    arm=Lerp(arm,sign>0?31:-99,thrust);fore=Lerp(fore,sign>0?81:24,thrust);toe=Lerp(toe,-17,thrust);
                }
                if(timed){
                    float stroke=Sin(phase+sign*PI*.5f);
                    if(swimming){
                        // Opposed flutter kicks with knee and ankle delay. Hands scull at rest,
                        // reach on recovery and pull back close to the suit during a boost.
                        float kick=sign*Sin(phase*2),pull=sign*Cos(phase);
                        thigh=Lerp(16+stroke*17,8+kick*24,run)*(1-thrust);
                        calf=Lerp(-32+sign*Cos(phase-.6f)*12,-17-16*sign*Sin(phase*2-.77f),run)*(1-thrust);
                        toe=-23-run*28+sign*Sin(phase*2-1.2f)*12-thrust*18;
                        arm=Lerp(Lerp(4+sign*26+stroke*33,58+pull*108,run),-12+sign*8,thrust);
                        fore=Lerp(32+sign*Sin(phase)*19,13+55*Max(0,sign*Sin(phase)),run)*(1-thrust);
                    }
                    // The grip takes priority over glide. Keep the trailing leg bent
                    // as the second arm reaches for the handle.
                    float reachHang=SmoothStep(0,1,motion.Hang);
                    float sail=motion.Glide*(1-reachHang);
                    arm=Lerp(arm,sign*(102+4*Sin(beat*4)),sail);
                    fore=Lerp(fore,-sign*17,sail);
                    thigh=Lerp(thigh,-21+sign*15,sail);calf=Lerp(calf,-37,sail);
                    arm=Lerp(arm,sign*(motion.GardenGrip?108:157)+5*Sin(beat*3),reachHang);
                    fore=Lerp(fore,sign*26,reachHang);
                    if(motion.Swing!=0 || motion.Reach!=0){
                        float pull=sign*motion.Reach;
                        arm+=reachHang*(motion.Swing*5+pull*15);
                        fore-=reachHang*pull*33;
                        calf+=reachHang*pull*11;
                    }
                    thigh=Lerp(thigh,4+sign*26+10*Sin(beat*4)-motion.Swing*24+sign*motion.Reach*28,reachHang);
                    calf=Lerp(calf,-52+sign*9,reachHang);toe=Lerp(toe,-19,reachHang);
                    if(slide>0){
                        float dx=sign*29,dy=h-13;
                        float knee=Acos(Clamp01(Sqrt(dx*dx+dy*dy)/(2*a)))*Rad2Deg;
                        thigh=Lerp(thigh,Atan2(dx,dy)*Rad2Deg+knee,slide);
                        calf=Lerp(calf,-2*knee,slide);toe=Lerp(toe,0,slide);
                        arm=Lerp(arm,sign*68+5*Sin(beat*5),slide);
                        fore=Lerp(fore,20-sign*12,slide);
                    }
                }
                if(timed && !swimming){
                    // Hold a toe through take-off and settle the rear knee before the wrists.
                    toe-=7*leap*(1-brace)*(1-attach);
                    float release=Clamp01(motion.Glide)*(1-hangBlend)*(1-thrust);
                    arm=Lerp(arm,sign*65+14+4*Sin(beat*4),release*.46f);
                    fore=Lerp(fore,sign*8+16,release*.55f);
                    arm-=sign*compression*11;
                    if(!Quiet)fore+=3.1f*run*Sin(phase-.34f)*sign;
                }
                if(stun){thigh=sign*76;calf=-10;}
                pose[i]=Joint(0,h,sign*(enemy?15:9),thigh);
                pose[i+1]=pose[i]*Joint(0,-a,0,calf);
                pose[i+2]=pose[i+1]*Joint(0,-a,0,-thigh-calf+toe);
                if(!enemy)
                {
                    pose[i+3]=pose[1]*Joint(3,21,sign*(swimming?20:15),arm);
                    pose[i+4]=pose[i+3]*Joint(0,-17,0,fore);
                }
            }
            props.SetMatrixArray(RigId,pose);
            props.SetFloat("_Ghost",ghost?1:0); props.SetFloat("_Flash",flash);
            props.SetFloat("_Variant",variant);
            props.SetColor("_Armor",enemy?Color.clear:RunnerMesh.RGB(shell[Armor]));
            props.SetColor("_Optic",enemy?Color.clear:RunnerMesh.RGB(eyes[Visor]));
            props.SetColor("_Copy",RunnerMesh.RGB(rival?0x46fbd0:copies[Projection]));
            props.SetFloat("_Rival",rival?1:0);
            props.SetColor("_Suit",enemy?Color.clear:RunnerMesh.RGB(suitColors[Suit]));
            float size=enemy?(variant==4?1.29f:1.02f):displayScale;
            var turn=enemy?Quaternion.identity:Quaternion.Euler(0,Lerp((1-Sin(Abs(turnFace)*PI*.5f))*sideView*90,-90*sideView,attachAmount)+previewAngle,0);
            if(timed){
                float tilt=motion.Roll*sideView-sideView*(motion.Glide*21+motion.Hang*(motion.GardenGrip?-motion.Swing*12:Sin(beat*2.6f)*16));
                if(swimming){
                    tilt=-swimPitch*turnFace;
                    float bob=Quiet?0:Lerp(5.8f*Sin(phase),1.9f*Sin(phase*2),run);
                    x+=Sin(tilt*Deg2Rad)*67;
                    y+=Cos(tilt*Deg2Rad)*67-66-16*(1-run)-bob;
                }
                turn=Quaternion.Euler(0,0,tilt)*turn;
                if(motion.Roll>90)sideView=-sideView;
            }
            var rig=Matrix4x4.TRS(new Vector3(x,-y,ghost?(rival?-265:-130):enemy?-210:-320),
                turn,new Vector3(sideView*size,size,size));
            if(timed && !ghost && motion.GardenGrip && motion.Hang>.02f)
                HandLines(rig,x,y,dir,motion);
            Draw(enemy?hunter:courier,rig,ghost?projection:metal,props);
            int reg=Suit-12;
            if(!enemy && !rival && reg>=0 && reg<regalia.Length){
                if(!regalia[reg])regalia[reg]=RunnerMesh.Regalia(reg);
                Draw(regalia[reg],rig,ghost?projection:metal,props);
            }
        }

        public void Preview(float x,float y,float yaw,float magnitude,float dt,bool demo)
        {
            time+=dt;
            Rig(false,x,y,1,demo?time*9:0,demo?228:0,0,false,false,0,false,0,false,0,50,0,false,magnitude,yaw);
        }
        void Replay(RunnerGame.Trace p,bool rival)
        {
            if(p.Facing==0 || !Visible(p.Y))return;
            float air=Clamp(p.Vertical/530,-1,1);
            Rig(false,p.X+p.Offset,p.Y,p.Facing,p.Stride,p.Speed,air,p.Climb>.45f,p.Dashing,p.Compression,true,0,false,0,Max(38,p.Span),p.Climb,rival,motion:p);
        }
        void Light(float x,float y,float w,float h,int rgb,float alpha,float z=-460,bool ring=false)
        {
            if(alpha<=0 || y+h<bounds.yMin || y-h>bounds.yMax || x+w<bounds.xMin || x-w>bounds.xMax) return;
            Color32 c=RunnerMesh.RGB(rgb); c.a=(byte)(Clamp01(alpha)*255);
            int start=vertices.Count;
            for(int j=0;j<4;j++)
            {
                float u=j%2==0?-1:1, v=j<2?-1:1;
                vertices.Add(new Vector3(x+u*w,-y+v*h,z)); colors.Add(c); coords.Add(new Vector2(ring?u+4:u,v));
            }
            triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);
            triangles.Add(start+2);triangles.Add(start+1);triangles.Add(start+3);
        }
        void Shadow(float x,float y,RunnerGame g)
        {
            float ground=999;
            for(int i=0;i<g.Deck.Length;i++){
                var f=g.Deck[i];if(g.Solid(i) && f.Covers(x) && f.Y>=y-2)ground=Min(ground,f.Y);
            }
            if(ground==999)return;
            float fade=1-Clamp01((ground-y)/320);
            if(!Quiet && ground-y>46 && Abs(g.X+g.AlignX-x)<1){
                Light(x,ground-3,28,5,0x68ffe8,.58f*fade,-104);
                for(int side=-1;side<=1;side+=2)Light(x+side*25,ground-3,4,7,0xbdfff4,.66f*fade,-105);
            }
            Light(x,ground+1,75,12,0x100b28,.78f*fade,-76);
            Light(x,ground,43,8,0x100718,.62f*fade,-77);
        }
        public void Burst(RunnerGame.Effect e,float x,float y)
        {
            if(e==RunnerGame.Effect.Rung){
                if(!Quiet)for(int side=-1;side<=1;side+=2)
                    particles[cursor++%particles.Length]=new Particle{X=x+side*21,Y=y-5,Vx=side*64,Vy=-68,Life=.19f,Max=.19f,S=6,Color=0xffcc72};
                return;
            }
            if(e==RunnerGame.Effect.Sight || e==RunnerGame.Effect.Alert || e==RunnerGame.Effect.Alarm || e==RunnerGame.Effect.Lift)return;
            bool dust=e==RunnerGame.Effect.Jump || e==RunnerGame.Effect.Land;
            int count=e==RunnerGame.Effect.Win?76:dust?9:17;
            if(e==RunnerGame.Effect.Step || e==RunnerGame.Effect.Turn){if(Quiet)return;count=e==RunnerGame.Effect.Step?2:5;dust=true;}
            if(Quiet)count=Min(count,5);
            int rgb=dust?0xe3d2d3:e==RunnerGame.Effect.Hurt || e==RunnerGame.Effect.Surge?0xff3d33:e==RunnerGame.Effect.Echo?Violet:
                e==RunnerGame.Effect.Blossom?Violet:e==RunnerGame.Effect.Petal?0xff8fba:
                e==RunnerGame.Effect.Swoop?0xff5731:e==RunnerGame.Effect.Chime || e==RunnerGame.Effect.Pickup?0xffc220:Cyan;
            for(int i=0;i<count;i++)
            {
                float a=Random.value*PI*2, force=Random.Range(75,350)*(dust?.5f:e==RunnerGame.Effect.Pickup?.59f:1);
                float life=Random.Range(.24f,.64f)*(count>50?2:1);
                particles[cursor++%particles.Length]=new Particle {X=x,Y=y,Vx=Cos(a)*force,Vy=Sin(a)*force-(dust?95:125),
                    Max=life,Life=life,Color=i%4==0?0xffffff:rgb,S=dust?18:Random.Range(3,11)};
            }
        }
        void DrawCrystals(int count){
            // The same joint format as the courier gives every crystal its own
            // rotation, pickup pull and lift offset in a single submission.
            if(count==1){Draw(crystal,gemPose[0],metal,scenery);return;}
            for(int i=count;i<GemBatch;i++)gemPose[i]=Matrix4x4.Translate(new Vector3(0,0,2000));
            jewels.SetMatrixArray(RigId,gemPose);
            Draw(gemGroup,Matrix4x4.identity,metal,jewels);
        }
        public void Render(RunnerGame g,float delta,bool overview=false)
        {
            time+=delta;
            vertices.Clear(); colors.Clear(); coords.Clear(); triangles.Clear();
            plate.SetFloat("_Moment",time);plate.SetFloat("_Invert",g.Roll/180);
            plate.SetFloat("_Motion",Quiet?0:1);
            plate.SetFloat("_Shift",(g.X/1672f-.5f)*.009f); plate.SetFloat("_Unlocked",g.Open && !g.Ascending?1:0);
            Draw(stage,Matrix4x4.identity,plate);
            if(g.Inside)DrawPassage(g);
            else {
            if(!overview && g.RuleSet>=11)SentinelArt(g);
            if(!Quiet){
                // Side lights and weather use the existing additive batch, including the expanded sides.
                for(int i=0;i<14;i++){
                    float x=bounds.x+Repeat(i*937+time*(7+i%4),bounds.width);
                    float y=bounds.y+Repeat(231*i-time*(12+3*(i%5)),bounds.height);
                    Light(x,y,1.7f+i%3,2+i%4,g.Map.Theme==2?0xff9957:0x84eaff,.25f+.18f*Sin(i+time*2),-42);
                }
                if(g.Climbing>=0){
                    var active=g.Ladders[g.Climbing];
                    float top=g.Deck[active.Top].Y,bottom=g.Deck[active.Bottom].Y;
                    for(int i=-1;i<=1;i++){
                        float y=top+14+31*(Round((g.Y-top-22)/31)+i);
                        if(y>=top && y<=bottom)Light(active.X,y,39,8,0xffdd89,.6f*Clamp01(1-Abs(y-g.Y+9)/54),-155);
                    }
                }
                if(g.Brake>.12f && g.Ground>=0){
                    var floor=g.Deck[g.Ground];
                    int tone=floor.Surface==Surface.Ice?0xbffaff:0xffbb6c;
                    for(int i=0;i<5;i++){
                        float f=Repeat(g.Clock*3.5f+i*.2f,1);
                        Light(g.X-g.Facing*(18+f*51),g.Y-3-Sin(PI*f)*(5+i*2),7,3,tone,g.Brake*(1-f)*.8f,-343);
                    }
                }
                if(g.Landing>0 && g.Ground>=0){
                    float f=g.Landing/.16f*Max(.36f,g.Impact);
                    for(int side=-1;side<=1;side+=2)Light(g.X+side*(19+42*(1-f)),g.Y-2,30*f+4,5,0x89ebff,.79f*f,-338);
                }
            }
            if(g.District){
                for(int i=0;i<floors.Length;i++){
                    var f=g.Deck[i];
                    if(floors[i]!=null && (overview || i/4==g.Section || !g.InForge && g.Transfer>0 && i/4==g.Section+1) && g.Solid(i) && Visible(f.Y))
                        Solid(floors[i],(f.L+f.R)/2,f.Y+(g.Panels[i]>0?Sin(time*45)*2:0),34);
                }
                DrawDistrict(g,overview);
            }
            else {DrawSkyline(g);if(bounds.yMax>-10)Solid(ladder,0,0,0);}
            if(g.CacheReady){
                if(bounds.yMax>-105)Solid(cacheEntry,0,0,0);
                if(g.Ascending && cacheUpper!=null)Solid(cacheUpper,0,0,0);
                for(int i=g.Map.CacheLadder;i<g.Ladders.Length;i++){
                    var link=g.Ladders[i];float y=g.Deck[link.Bottom].Y;
                    if(!Visible(y) || i!=g.Map.CacheLadder && !g.Ascending)continue;
                    Light(link.X,y-38,52,57,0x40afff,.55f,-24);
                    for(int k=0;k<4;k++){
                        float u=Quiet?k*.25f:Repeat(k*.25f+time*.69f,1);
                        Light(link.X,y-12-u*119,24,5,0xc6faff,1-u,-33);
                    }
                }
            }
            if(!g.District && (g.Ascending || overview)){
                for(int i=0;i<terraces.Length;i++){
                    float row=-34-i*684;
                    if(bounds.yMax>=row-624 && bounds.yMin<=row+305)Solid(terraces[i],0,0,0);
                }
                if(g.SavedRow>0 && Visible(g.Deck[g.checkpoint].Y)){
                    float cy=g.Deck[g.checkpoint].Y;
                    Light(g.safeX,cy-7,46,7,0x56ffb3,.92f);
                    if(!Quiet)for(int j=0;j<5;j++){
                        float t=Repeat(time*.82f+j*.2f,1);
                        Light(g.safeX+Sin(j*4)*19,cy-8-t*48,3,5,0x64ffda,(1-t)*.8f);
                    }
                }
                if(g.Express && express!=null && Visible(-136))Solid(express,0,0,0);
                else if(g.Map.Bypass>=0 && Visible(-34)){
                    float x=g.Ladders[g.Map.Bypass].X;
                    Solid(pad,x,-34,-53);Light(x,-60,70,48,Violet,.87f);
                    for(int j=0;j<6;j++)Light(x,-68-j*31,26,5,Violet,.5f+.36f*Sin(j+time*5));
                }
                if(g.Map.Relay>=0 && Visible(g.Deck[g.Map.Relay].Y)){
                    float y=g.Deck[g.Map.Relay].Y;
                    Solid(pad,g.Map.RelayX,y,-71);
                    Light(g.Map.RelayX,y-24,69,45,g.Charged?Cyan:0xffb831,.9f,-92);
                }
                if((!overview || g.Secret) && !g.Bounty && Visible(g.Deck[g.Map.Stash].Y)){
                    float y=g.Deck[g.Map.Stash].Y-53;
                    for(int j=-1;j<=1;j++)Solid(crystal,g.Map.StashX+j*27,y-19+Abs(j)*21,-85,time*110+j*20);
                    Light(g.Map.StashX,y-5,103,78,0xffac21,.54f);
                }
                if((!overview || g.Ascending) && Visible(g.GoalY)){
                    Solid(door,g.GoalX,g.GoalY-72,10);
                    Light(g.GoalX,g.GoalY-70,122,120,g.SummitReady?Cyan:0xff7256,.42f);
                }
            }
            if(shortcut!=null && g.Solid(g.Map.Bridge))Solid(shortcut,0,0,0);
            {
                if(!g.District && overview && !g.Ascending)Solid(door,g.Map.Beacon,g.Deck[g.Map.Roof].Y-72,10);
                if(!g.District && !g.Ascending && g.Level!=1 && g.Level!=4 && Visible(g.ExitY))Solid(door,g.Exit,g.ExitY-72,10);
                if(!g.District)for(int i=0;i<g.Deck.Length;i++){
                    var f=g.Deck[i];if(!Visible(f.Y) || !g.Ascending && i>=g.Map.BaseDecks)continue; float cx=(f.L+f.R)/2;
                    if(!g.Solid(i)){ Light(cx,f.Y,(f.R-f.L)*.5f,5,i==g.Map.Bridge?Violet:0xff5622,.8f);continue; }
                    if(floors[i]!=null)Solid(floors[i],cx,f.Y+(g.Panels[i]>0?Sin(time*45)*3:0),34);
                    if(g.Panels[i]>0){
                        Light(cx,f.Y,(f.R-f.L)*.6f,22,0xff4616,.65f);
                        int left=CeilToInt(g.Panels[i]*9);
                        for(int pip=0;pip<left;pip++)Light(f.L+(pip+.5f)*(f.R-f.L)*.1f,f.Y+10,12,6,0xffb44b,.96f,-94);
                    }
                    if(f.Surface==Surface.Left || f.Surface==Surface.Right)
                        for(int j=0;j<6;j++)Light(f.L+Repeat(j*.167f+time*(f.Surface==Surface.Left?-.35f:.35f),1)*(f.R-f.L),f.Y,22,6,0x70ffff,.86f);
                }
                for(int i=0;i<g.Map.Plates.Count;i++){
                    var p=g.Map.Plates[i];float y=g.Deck[p.Floor].Y;if(!Visible(y))continue;
                    Solid(pad,p.X,y,-33);bool hit=(g.Switches&(1<<i))!=0;
                    Light(p.X,y-24,75,51,hit?0x0affbc:0xffaf0c,.79f,-60);
                }
                foreach(var t in g.Map.Traps){
                    float y=g.Deck[t.Deck].Y;if(!Visible(y) || !g.Ascending && t.Deck>=g.Map.BaseDecks)continue; int danger=g.Danger(t);
                    Solid(pad,t.X,y,-30);
                    float cycle=g.TrapTime(t), warning=Clamp01((cycle-g.Cycle+.75f)/.75f);
                    if(t.Type==Hazard.Press){
                        float height=danger==2?2:danger==1?Lerp(148,91,warning*warning):Lerp(88,148,SmoothStep(0,1,(cycle-.85f)/.26f));
                        Solid(piston,t.X,y-height,-42);
                        if(danger==1)Light(t.X,y-3,62,8,0xff8536,.45f+warning*.54f,-88);
                    }
                    if(danger==1){
                        for(int j=0;j<5;j++)Light(t.X+(j-2)*18,y-36,8,5,j<warning*5?0xffdb64:0x875d46,.96f,-84);
                    }
                    Light(t.X,y-17,67,35,danger==0?0x42ccf0:danger==1?0xffa822:0xff1029,.82f,-61);
                    if(danger==1){
                        float spread=Quiet?38:26+12*Sin(time*13);
                        Light(t.X-spread,y-19,6,24,0xff991e,1,-70);
                        Light(t.X+spread,y-19,6,24,0xff991e,1,-70);
                    }
                    if(danger==2){
                        if(t.Type==Hazard.Arc){
                            for(int j=0;j<17;j++){
                                float h=Sin(PI*j/16)*(32+(Quiet?4:10*Sin(time*31+j*2.1f)));
                                Light(t.X-37+j*4.625f,y-h-5,7,11,0xff4956,1,-92);
                                Light(t.X-37+j*4.625f,y-h-5,4,5,0xffedde,.91f,-93);
                            }
                        }else if(t.Type==Hazard.Laser){
                            for(int j=0;j<3;j++){
                                Light(t.X,y-9-j*14,51,8,0xff1739,1,-85);
                                Light(t.X,y-9-j*14,44,3,0xffddc5,1,-86);
                            }
                        }else Light(t.X,y-9,71,24,0xff3145,.72f,-83);
                    }
                }
            }
            // Rungs light only inside the actual grab window. No automatic climb.
            if(g.Climbing<0 && g.Ground>=0 && g.Dash<=0 && g.Respawn<=0){
                for(int i=0;i<g.Ladders.Length;i++){
                    if(!g.CanClimb(i))continue;
                    var a=g.Ladders[i];
                    if((a.Top!=g.Ground && a.Bottom!=g.Ground) || Abs(a.X-g.X)>52 || !g.Solid(a.Top) || !g.Solid(a.Bottom))continue;
                    float direction=a.Top==g.Ground?1:-1;
                    float dy=direction*(Quiet?29:26+5*Sin(time*6));
                    Light(a.X,g.Y+dy,51,27,Cyan,.58f,-88);
                    for(int h=-1;h<=1;h+=2){
                        Light(a.X+h*21,g.Y+dy,5,33,Cyan,.96f,-90);
                        Light(a.X+h*21,g.Y+dy,2,26,0xffffff,.92f,-91);
                    }
                }
            }
            if(g.Map.LinkDeck>=0 && Visible(g.Deck[g.Map.LinkDeck].Y)){
                float row=g.Deck[g.Map.LinkDeck].Y;
                for(int k=0;k<2;k++){
                    int x=k==0?g.Map.LinkA:g.Map.LinkB;
                    bool lit=g.Linked || g.OnPad(x)||g.CopyOnPad(x);
                    int tone=lit?0x60ffba:Violet;
                    Solid(pad,x,row,-43);
                    Light(x,row-10,106,44,tone,.98f,-68);
                    for(int j=0;j<3;j++)Light(x+(j-1)*17,row-19,10,lit?23:10,tone,.87f,-69);
                }
                if(g.Linked || g.OnLink)for(int j=0;j<14;j++)
                    Light(Lerp(g.Map.LinkA,g.Map.LinkB,Repeat(j/14f+time*.32f,1)),row-16,7,4,g.Linked?Cyan:Violet,.76f);
            }
            if(!g.Secret){
                float x=g.Map.CacheX, y=g.Deck[g.Map.CacheDeck].Y-34;
                float a=Clamp01(1-Abs(g.X-x)/300f)*.7f+.16f;
                Light(x,y,22,28,0x56ffe5,a);
                Light(x,y,3,15,0xffffff,a); Light(x,y,15,3,0xffffff,a);
            }
            if(g.Lift>=0 && bounds.yMax>0)
            {
                float ly=g.Deck[g.Lift].Y;
                float weightY=1022-ly;
                Solid(weight,660,weightY,66);
                Light(660,weightY,41,74,0xff7526,.22f,40);
                bool headingUp=Repeat(g.Clock,7.2f)<3.6f;
                for(int j=0;j<2;j++){
                    float dockY=j==0?727:295;
                    bool dock=Abs(ly-dockY)<6;
                    int lamp=dock?0x48ffd2:headingUp==(j==1)?0xffad3a:0x6184a7;
                    for(int side=-1;side<=1;side+=2){
                        Light(824+side*161,dockY-8,18,18,lamp,.94f,-62);
                        Light(824+side*161,dockY-8,7,7,0xffffff,dock?1:.32f,-62);
                    }
                }
                if(!Quiet)for(int j=0;j<3;j++){
                    float f=Repeat(time*1.45f+j/3f,1);
                    Light(824,ly+54+(headingUp?-1:1)*(f-.5f)*48,12,7,0xffcd69,Sin(f*PI),-68);
                }
                Solid(chains,824,ly,36); Solid(lift,824,ly,0);
                Light(824,ly+49,59,50,Cyan,.17f,-51);
                for(int j=0;j<(Quiet?6:35);j++)
                {
                    float t=Repeat(time*.38f+j*.618f,1);
                    Light(610+Repeat(j*131,430)+Sin(time*2+j)*30,935-640*t,3,6,0xff9c21,Sin(t*PI)*.9f,-60);
                }
            }
            else
            {
                bool snow=g.Map.Theme==3,orbit=g.Map.Theme==4;
                for(int i=0;i<(Quiet?0:26);i++){
                    float f=1+i%3;
                    float x=Repeat(719*i+time*(orbit?-48:snow?12:19)*f,1672);
                    float y=118+Repeat(i*183+time*(snow?25:orbit?-4:-9)*f,684);
                    Light(x,y,orbit?8:1.5f+f,snow?f*2:3,orbit?0x79dbff:snow?0xe5ffff:0xffedcf,.26f+f*.1f,-50);
                }
            }
            int gemCount=0;
            for(int i=0;i<g.Gems.Length;i++)
            {
                if(g.Gems[i].Taken || !Visible(g.GemY(i))) continue;
                float x=g.Gems[i].X, y=g.GemY(i)+5*Sin(time*3+i*2);
                if(!Quiet){
                    // A short attraction inside the pickup radius's outer edge gives
                    // the gem a direction while the simulation still owns the pickup.
                    float dx=g.X-x,dy=g.Y-55-y;
                    float pull=.25f*Clamp01(1-(dx*dx+dy*dy)/16384f);
                    x+=dx*pull;y+=dy*pull;
                }
                gemPose[gemCount++]=Matrix4x4.TRS(new Vector3(x,-y,-82),Quaternion.Euler(0,time*107+i*73,0),Vector3.one);
                if(gemCount==GemBatch){DrawCrystals(gemCount);gemCount=0;}
                Light(x,y,48,56,0xffae13,.42f,-45);
                if(!g.InBay)Light(x,g.Deck[g.Gems[i].Floor].Y,47,8,0xffb10c,.46f,-53);
                float glint=Pow(Max(0,Sin(time*3.1f+i*3)),7);
                Light(x-8,y-13,23,3,0xfffdd7,glint); Light(x-8,y-13,3,24,0xffffff,glint);
            }
            if(gemCount>0)DrawCrystals(gemCount);
            if(g.Open && (!g.Ascending || g.SummitReady))
            {
                Light(g.GoalX,g.GoalY-66,144,135,0x33ffe0,.25f+.1f*Sin(time*5),-54);
                for(int j=0;j<16;j++) Light(g.GoalX+Cos(time+j*2.4f)*64,g.GoalY-Repeat(17*j+time*95,132),3,7,0x68ffef,.82f);
            }
            if(g.ScanDeck>=0 && g.ScanResult==0 && Visible(g.Deck[g.ScanDeck].Y)){
                float x=g.ScanX,y=g.Deck[g.ScanDeck].Y,h=131+(Quiet?0:Sin(time*5)*4);
                Solid(scout,x,y-h,-78);
                int c=g.Exposure>.18f?0xff616a:0xffc147;
                Light(x,y-h+6,38,17,c,.93f,-110);
                Light(x,y-3,97,6,c,.93f,-106);
                for(int i=1;i<=9;i++){
                    float u=i*.1f;
                    Light(x,y-h*(1-u),12+85*u,21,c,.13f,-93);
                    for(int k=-1;k<=1;k+=2)Light(x+k*82*u,y-h*(1-u),3,6,c,.74f,-94);
                }
            }
            if(Victory>0 && !Quiet){
                for(int i=0;i<g.Gems.Length;i++){
                    float u=Clamp01(Victory*2.7f-i*.032f);
                    if(u>=1)continue;
                    float a=6.283f*i/g.Gems.Length+u*2.8f;
                    float x=g.GoalX+Cos(a)*(1-u)*211,y=g.GoalY-63+Sin(a)*(1-u)*107;
                    Light(x,y,22,22,0xffbf42,.72f);Light(x,y,4,10,0xffffc1,1);
                }
            }
            foreach(var bot in g.Bots)
            {
                float y=bot.Y;if(!Visible(y) || g.Ascending!=(bot.Deck>=g.Map.BaseDecks))continue;
                if(!Quiet && bot.Alert>0 && bot.Stun<=0 && bot.Ladder<0){
                    int tone=bot.Fooled?Violet:bot.Alert>=.68f?0xff405c:0xffc64c;
                    var deck=g.Deck[bot.Deck];
                    float distance=Min(159,bot.Dir>0?deck.R-bot.X:bot.X-deck.L);
                    for(int beam=1;beam<=6;beam++)Light(bot.X+bot.Dir*distance*beam/6f,y-9,19,4,tone,.61f-.065f*beam,-92);
                }
                Shadow(bot.X,y,g);
                if(bot.Kind==Kind.Tracker && bot.Ladder<0)Hound(bot);
                else Rig(true,bot.X,y,bot.Dir,bot.Stride,bot.Speed,0,bot.Ladder>=0,false,0,false,0,bot.Stun>0,(int)bot.Kind);
                if(bot.Paid && (g.Level==5 || g.Level==9)){
                    Light(bot.X-7,y-107,5,6,Cyan,.9f);
                    Light(bot.X,y-102,5,6,Cyan,.95f);
                    Light(bot.X+7,y-109,5,6,Cyan,.93f);
                    Light(bot.X+14,y-116,5,6,Cyan,.88f);
                }
                if(bot.Kind==Kind.Tracker && !bot.Fooled && g.Echo>0 && bot.Stun<=0){
                    for(int j=-3;j<=3;j++)Light(bot.X+j*5,y-145+j*4,6,6,Violet,.99f);
                }
                if(bot.Ladder>=0){
                    float sign=Sign(g.Deck[bot.Target].Y-y);
                    for(int j=0;j<3;j++)Light(bot.X,y-58+sign*(56+18*j),10,7,bot.Fooled?Violet:0xff9653,.83f-.22f*j,-240);
                }
                if(bot.Stun>0 && bot.Stun<.52f)Light(bot.X,y-114,32,10,0xff5729,Quiet?.88f:.58f+.4f*Sin(time*27));
                if(bot.Stun<=0 && bot.Alert>.08f){
                    int c=bot.Fooled?Violet:bot.Alert>=.68f?0xff405c:0xffc64c;
                    Light(bot.X,y-123,18,16,c,.46f);
                    Light(bot.X,y-124,5,11,c,1);Light(bot.X,y-111,5,5,c,1);
                    if(!Quiet)Light(bot.X+bot.Dir*74,y-53,93,27,c,.12f);
                }
                if(bot.Stun>0) for(int j=0;j<3;j++)
                    Light(bot.X+Cos(time*7+j*2.1f)*38,y-99+Sin(time*7+j*2.1f)*8,9,9,0xffce48,1);
                else Light(bot.X+bot.Dir*44,y-76,36,16,0xff3732,.52f,-275);
            }
            }
            if(Rival!=null && g.Inside==Rival.Inside && (!g.Inside || g.PassageIndex==Rival.PassageIndex) && !Rival.Won && !Rival.Failed && Rival.Respawn<=0 && (!g.InForge || Rival.Section==g.Section))Replay(Rival.Capture(),true);
            if(!Quiet && g.EchoCooldown<=0)
                for(int j=6;j<=Min(g.Written,216);j+=6){
                    var p=g.History[(g.Written-j)%216];
                    if(Abs(p.X-g.X)+Abs(p.Y-g.Y)>58)Light(p.X,p.Y-13,6,5,Violet,.64f-.002f*j,-146);
                }
            if(g.Echo>0)
            {
                Replay(g.Double,false);
                float fade=Clamp01(g.Echo*4);
                if(!Quiet && g.Echo>3.15f){
                    float spread=(3.6f-g.Echo)/.45f;
                    for(int k=0;k<22;k++){
                        float a=PI*k/11+spread;
                        Light(g.EchoX+Cos(a)*(36+78*spread),g.EchoY-56+Sin(a)*(48+80*spread),6,7,copies[Projection],.96f*(1-spread),-189);
                    }
                }
                Light(g.EchoX,g.EchoY-60,96,117,copies[Projection],.43f*fade,-95);
                if(!Quiet)for(int i=0;i<12;i++){
                    float a=2*PI*i/12+time*3;
                    Light(g.EchoX+Cos(a)*48,g.EchoY-55+Sin(a)*67,3,5,copies[Projection],fade*.72f,-179);
                }
                for(int j=0;j<10;j++) Light(g.EchoX-g.EchoDir*j*12,g.EchoY-40+Sin(j*.55f+time*10)*9,31,8,copies[Projection],(.64f-.055f*j)*fade,-105);
            }
            if(g.Respawn<=0){
            if(!g.Inside && g.Inverted==0 && g.Swim<.5f)Shadow(g.X+g.AlignX,g.Y,g);
            if(g.Invincible>0 && !Quiet){
                for(int i=0;i<16;i++){
                    float a=i*PI/8+time*2;
                    Light(g.X+Cos(a)*48,g.Y-63+Sin(a)*76,5,6,Cyan,Min(.8f,g.Invincible*2),-362);
                }
            }
            float air=g.Ground<0 && g.Climbing<0 && !g.OnRungs?Clamp((g.Vy==0?1:g.Vy)/530,-1,1):0;
            Rig(false,g.X+g.AlignX,g.Y,g.Facing,g.Stride,g.TravelSpeed,air,g.Climbing>=0 || g.OnRungs,g.Dash>0,g.Landing/.16f,false,
                g.Hidden?.61f:g.Invincible>0?.32f+.29f*Sin(time*32):0,false,0,Max(40,g.Span),g.LadderBlend,motion:g.Capture());
            if(!Quiet && g.Slide>.08f){
                int tint=g.Level==5?0xbbeaff:0xffb947;
                for(int i=0;i<4;i++){
                    float f=Repeat(time*3.6f+i*.25f,1);
                    Light(g.X-Sign(g.Vx)*(22+f*81),g.Y-3-Sin(f*PI)*(6+i*3),11,3,tint,g.Slide*(1-f),-300);
                }
            }
            if(!Quiet && g.BoostBlend>0){
                for(int i=0;i<6;i++){
                    float d=Repeat(time*4.2f+i*.39f,1);
                    Light(g.X-g.Facing*(56+d*137),g.Y-17-i*13,29+d*47,3,trails[Trail],g.BoostBlend*.84f*(1-d),-286);
                }
            }
            if(!Quiet && !g.InBay && (g.Dash>0 || air!=0 && Abs(g.Vx)>320))
            {
                for(int i=0;i<4;i++)
                    Light(g.X-g.Facing*(68+i*23),g.Y-34+i*4,81+i*8,10-i,trails[Trail],(g.Dash>0?.78f:.36f)-i*.074f,-240);
            }
            }
            for(int i=0;i<particles.Length;i++)
            {
                ref Particle p=ref particles[i]; if(p.Life<=0) continue;
                p.Life-=delta; p.X+=p.Vx*delta; p.Y+=p.Vy*delta; p.Vy+=530*delta;
                Light(p.X,p.Y,p.S*(1+Abs(p.Vx)*.0015f),p.S,p.Color,p.Life/p.Max);
                if(!Quiet && p.Life>p.Max*.78f)Light(p.X,p.Y,p.S*.32f,p.S*.75f,0xfff9e7,.85f);
            }
            sparks.Clear(); sparks.SetVertices(vertices); sparks.SetUVs(0,coords); sparks.SetColors(colors);
            sparks.SetTriangles(triangles,0,false);sparks.bounds=new Bounds(new Vector3(bounds.center.x,-bounds.center.y,0),new Vector3(bounds.width+200,bounds.height+200,1500)); Draw(sparks,Matrix4x4.identity,halo);
        }
    }
}
