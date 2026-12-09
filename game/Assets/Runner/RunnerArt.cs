using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace ShadowRunner
{
    internal sealed class RunnerArt
    {
        readonly Camera cam;
        readonly Material metal, plate, halo;
        readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
        readonly Matrix4x4[] pose=new Matrix4x4[26];
        readonly Mesh courier=RunnerMesh.Courier(), hunter=RunnerMesh.Hunter(), crystal=RunnerMesh.Crystal(),
            lift=RunnerMesh.Elevator(), chains=RunnerMesh.Chains(), sparks=new Mesh { name="Glow sprites" };
        readonly Mesh door=RunnerMesh.Portal(),piston=RunnerMesh.Piston(),pad=RunnerMesh.Pad();
        Mesh ladder;
        Mesh[] floors;
        public int Suit;
        public bool Quiet;
        static readonly int[] suitColors={0xff9327,0x65fff6,0xff58bb,0xffdc4e};
        float fall, climbAmount, lastFace=1, shownSpeed;
        readonly Mesh stage;
        readonly List<Vector3> vertices=new List<Vector3>(800);
        readonly List<Vector2> coords=new List<Vector2>(800);
        readonly List<Color32> colors=new List<Color32>(800);
        readonly List<int> triangles=new List<int>(1200);
        struct Particle { public float X,Y,Vx,Vy,Life,Max,S; public int Color; }
        readonly Particle[] particles=new Particle[96];
        int cursor;
        float time;
        const int Cyan=0x4afaff, Violet=0xcb79ff;
        public RunnerArt(Camera camera,RunnerView source)
        {
            cam=camera;
            metal=new Material(source.Alloy); plate=new Material(source.Backdrop); halo=new Material(source.Halo);
            stage=MakeStage(); sparks.MarkDynamic();
            for(int i=0;i<pose.Length;i++) pose[i]=Matrix4x4.identity;
        }
        public void Dispose()
        {
            DropSet(); foreach(var o in new Object[]{metal,plate,halo,stage,sparks,courier,hunter,crystal,lift,chains,door,piston,pad}) Object.Destroy(o);
        }
        void DropSet()
        {
            if(ladder!=null) Object.Destroy(ladder);
            if(floors!=null) foreach(var m in floors) if(m!=null) Object.Destroy(m);
        }
        public void SetLevel(Texture2D texture, RunnerGame g)
        {
            DropSet();
            ladder=RunnerMesh.Scenery(g);
            floors=new Mesh[g.Deck.Length];
            if(g.Level!=1 && g.Level!=4) for(int i=0;i<floors.Length;i++) floors[i]=RunnerMesh.Platform(g.Deck[i],g.Map.Theme);
            float hot=g.Level==4?1:0;
            plate.mainTexture=texture; plate.SetFloat("_Heat",hot); metal.SetFloat("_Hot",hot);
            plate.SetVector("_Gate",new Vector4(g.Exit,g.ExitY-70,0,0));
            lastFace=g.Facing; shownSpeed=fall=climbAmount=0;
            System.Array.Clear(particles,0,particles.Length);
        }
        Mesh MakeStage()
        {
            var mesh=new Mesh {name="Painted set"};
            mesh.vertices=new[]{new Vector3(0,0,200),new Vector3(1672,0,200),new Vector3(0,-941,200),new Vector3(1672,-941,200)};
            mesh.uv=new[]{Vector2.up,Vector2.one,Vector2.zero,Vector2.right};
            mesh.triangles=new[]{0,1,2,2,1,3};
            return mesh;
        }
        void Draw(Mesh mesh,Matrix4x4 world,Material material,MaterialPropertyBlock block=null)
        {
            Graphics.DrawMesh(mesh,world,material,0,cam,0,block,ShadowCastingMode.Off,false);
        }
        void Solid(Mesh mesh,float x,float y,float z,float yaw=0)
        {
            Draw(mesh,Matrix4x4.TRS(new Vector3(x,-y,z),Quaternion.Euler(0,yaw,0),Vector3.one),metal,props);
        }
        static Matrix4x4 Joint(float x,float y,float z,float angle=0) =>
            Matrix4x4.TRS(new Vector3(x,y,z),Quaternion.Euler(0,0,angle),Vector3.one);
        void Rig(bool enemy,float x,float y,int dir,float phase,float speed,float air,bool climb,bool dash,
            float compression=0,bool ghost=false,float flash=0,bool stun=false,int variant=0)
        {
            float run=Clamp01(Abs(speed)/(enemy?120:330));
            float stride=Sin(phase), swing=Cos(phase);
            float leap=Clamp01(Abs(air));
            float h=(enemy?54:51)+2*Sin(time*4+x*.01f)+run*4*Abs(swing)-compression*14;
            if(dash) h-=11;
            float lean=dash?-32:climb?6:stun?-17:-run*(enemy?5:13)-3*leap;
            if(stun) h=20;
            pose[1]=Joint(0,h,0,lean);
            if(!enemy)
            {
                pose[2]=pose[1]*Joint(5,61,0,-lean*.57f+Sin(time*3)*2);
                float blink=Repeat(time,4.3f)<.095f?.13f:1;
                pose[20]=pose[2]*Matrix4x4.Scale(new Vector3(1,blink,1));
                var end=pose[1]*Joint(-8,29,5);
                for(int j=0;j<7;j++)
                {
                    float angle=10+Sin(time*5+j*.72f)*21-run*19-(dash?11:0)+j*(1-run)*4;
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
                float attach=enemy||ghost?(climb?1:0):climbAmount;
                if(leap>0){
                    float descending=SmoothStep(0,1,Clamp01(.48f+air*.64f));
                    thigh=Lerp(thigh,Lerp(sign>0?87:-42,sign>0?37:-4,descending),leap);
                    calf=Lerp(calf,Lerp(sign>0?-54:-34,-22,descending),leap);
                    arm=Lerp(arm,Lerp(sign>0?-73:36,sign>0?-105:81,descending),leap);
                    fore=Lerp(fore,Lerp(sign>0?16:84,24,descending),leap);
                }
                thigh=Lerp(thigh,35+r*34,attach); calf=Lerp(calf,-60-r*23,attach);
                arm=Lerp(arm,123+r*42,attach); fore=Lerp(fore,28,attach);
                if(dash) { thigh=sign>0?84:-41; calf=-54; arm=-85; fore=24; }
                if(stun) { thigh=sign*76; calf=-10; }
                thigh+=compression*35; calf-=compression*48;
                float a=enemy?24:21;
                if(!enemy && !ghost && !dash && !climb && air==0 && run>.04f)
                {
                    // Two-link stance: keep the sole on the deck during the support phase.
                    float stepX=sign*9*(1-run)+r*28*run;
                    float down=Clamp(h-9-Max(0,-s)*20*run,13,46);
                    float bend=Acos(Clamp(Sqrt(stepX*stepX+down*down)/48,0,1))*Rad2Deg;
                    a=24; thigh=Atan2(stepX,down)*Rad2Deg+bend; calf=-2*bend;
                }
                pose[i]=Joint(0,h,sign*(enemy?15:9),thigh);
                pose[i+1]=pose[i]*Joint(0,-a,0,calf);
                pose[i+2]=pose[i+1]*Joint(0,-a,0,-thigh-calf+(air!=0?sign*20*leap:run*Min(s,0)*49));
                if(!enemy)
                {
                    pose[i+3]=pose[1]*Joint(3,21,sign*15,arm);
                    pose[i+4]=pose[i+3]*Joint(0,-17,0,fore);
                }
            }
            props.SetMatrixArray("_Rig",pose);
            props.SetFloat("_Ghost",ghost?1:0); props.SetFloat("_Flash",flash);
            props.SetFloat("_Variant",variant);
            props.SetColor("_Suit",enemy?Color.clear:RunnerMesh.RGB(suitColors[Suit]));
            float size=enemy?(variant==4?1.29f:1.02f):1;
            var turn=enemy||ghost?Quaternion.identity:Quaternion.Euler(0,(1-Abs(lastFace))*dir*68,0);
            Draw(enemy?hunter:courier,Matrix4x4.TRS(new Vector3(x,-y,ghost?-130:enemy?-210:-320),
                turn,new Vector3(dir*size,size,size)),metal,props);
        }

        void Light(float x,float y,float w,float h,int rgb,float alpha,float z=-460)
        {
            if(alpha<=0) return;
            Color32 c=RunnerMesh.RGB(rgb); c.a=(byte)(Clamp01(alpha)*255);
            int start=vertices.Count;
            for(int j=0;j<4;j++)
            {
                float u=j%2==0?-1:1, v=j<2?-1:1;
                vertices.Add(new Vector3(x+u*w,-y+v*h,z)); colors.Add(c); coords.Add(new Vector2(u,v));
            }
            triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);
            triangles.Add(start+2);triangles.Add(start+1);triangles.Add(start+3);
        }
        void Shadow(float x,float y,RunnerGame g)
        {
            float ground=999;
            foreach(var f in g.Deck) if(f.Covers(x) && f.Y>=y-2) ground=Min(ground,f.Y);
            float fade=1-Clamp01((ground-y)/280);
            Light(x,ground+1,75,12,0x100b28,.78f*fade,-76);
            Light(x,ground,43,8,0x100718,.62f*fade,-77);
        }
        public void Burst(RunnerGame.Effect e,float x,float y)
        {
            bool dust=e==RunnerGame.Effect.Jump || e==RunnerGame.Effect.Land;
            int count=e==RunnerGame.Effect.Win?76:dust?9:17;
            if(Quiet)count=Min(count,5);
            int rgb=dust?0xe3d2d3:e==RunnerGame.Effect.Hurt?0xff3d33:e==RunnerGame.Effect.Echo?Violet:
                e==RunnerGame.Effect.Pickup?0xffc220:Cyan;
            for(int i=0;i<count;i++)
            {
                float a=Random.value*PI*2, force=Random.Range(75,350)*(dust?.5f:1);
                float life=Random.Range(.24f,.64f)*(count>50?2:1);
                particles[cursor++%particles.Length]=new Particle {X=x,Y=y,Vx=Cos(a)*force,Vy=Sin(a)*force-(dust?95:125),
                    Max=life,Life=life,Color=i%4==0?0xffffff:rgb,S=dust?18:Random.Range(3,11)};
            }
        }
        public void Render(RunnerGame g,float delta)
        {
            time+=delta;
            lastFace=MoveTowards(lastFace,g.Facing,delta*19);
            fall=MoveTowards(fall,Clamp(g.Vy/530,-1,1),delta*8);
            climbAmount=MoveTowards(climbAmount,g.Climbing>=0?1:0,delta*12);
            shownSpeed=MoveTowards(shownSpeed,g.Vx,delta*4200);
            vertices.Clear(); colors.Clear(); coords.Clear(); triangles.Clear();
            plate.SetFloat("_Moment",time); plate.SetFloat("_Unlocked",g.Open?1:0);
            Draw(stage,Matrix4x4.identity,plate);
            props.Clear(); props.SetMatrixArray("_Rig",pose);
            Solid(ladder,0,0,0);
            if(g.Level!=1 && g.Level!=4)
            {
                Solid(door,g.Exit,g.ExitY-72,10);
                for(int i=0;i<g.Deck.Length;i++){
                    var f=g.Deck[i]; float cx=(f.L+f.R)/2;
                    if(!g.Solid(i)){ Light(cx,f.Y,(f.R-f.L)*.5f,5,0xff5622,.8f);continue; }
                    Solid(floors[i],cx,f.Y+(g.Panels[i]>0?Sin(time*45)*3:0),34);
                    if(g.Panels[i]>0) Light(cx,f.Y,(f.R-f.L)*.6f,22,0xff4616,.65f);
                    if(f.Surface==Surface.Left || f.Surface==Surface.Right)
                        for(int j=0;j<6;j++)Light(f.L+Repeat(j*.167f+time*(f.Surface==Surface.Left?-.35f:.35f),1)*(f.R-f.L),f.Y,22,6,0x70ffff,.86f);
                }
                for(int i=0;i<g.Map.Plates.Count;i++){
                    var p=g.Map.Plates[i];float y=g.Deck[p.Floor].Y;
                    Solid(pad,p.X,y,-33);bool hit=(g.Switches&(1<<i))!=0;
                    Light(p.X,y-24,75,51,hit?0x0affbc:0xffaf0c,.79f,-60);
                }
                foreach(var t in g.Map.Traps){
                    float y=g.Deck[t.Deck].Y; int danger=g.Danger(t);
                    Solid(pad,t.X,y,-30);
                    if(t.Type==Hazard.Press) Solid(piston,t.X,y-(danger==2?2:danger==1?99:149),-42);
                    Light(t.X,y-17,67,35,danger==0?0x42ccf0:danger==1?0xffa822:0xff1029,.82f,-61);
                    if(danger==2) for(int j=-2;j<=2;j++) Light(t.X+j*15,y-17,9,40+Sin(time*25+j)*11,0xff101a,.93f,-63);
                }
            }
            if(g.Lift>=0)
            {
                float ly=g.Deck[g.Lift].Y;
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
                for(int i=0;i<(Quiet?0:22);i++)
                    Light(Repeat(71*i+time*29,1672),145+Repeat(i*183-time*12,593),3,3,0xffedcf,.53f,-50);
            }
            for(int i=0;i<g.Gems.Length;i++)
            {
                if(g.Gems[i].Taken) continue;
                float x=g.Gems[i].X, y=g.GemY(i)+5*Sin(time*3+i*2);
                Solid(crystal,x,y,-82,time*107+i*73);
                Light(x,y,48,56,0xffae13,.42f,-45);
                Light(x,y+54,47,8,0xffb10c,.46f,-53);
                float glint=Pow(Max(0,Sin(time*3.1f+i*3)),7);
                Light(x-8,y-13,23,3,0xfffdd7,glint); Light(x-8,y-13,3,24,0xffffff,glint);
            }
            if(g.Open)
            {
                Light(g.Exit,g.ExitY-66,144,135,0x33ffe0,.25f+.1f*Sin(time*5),-54);
                for(int j=0;j<16;j++) Light(g.Exit+Cos(time+j*2.4f)*64,g.ExitY-Repeat(17*j+time*95,132),3,7,0x68ffef,.82f);
            }
            foreach(var bot in g.Bots)
            {
                float y=bot.Y;
                Shadow(bot.X,y,g);
                Rig(true,bot.X,y,bot.Dir,bot.Stride,bot.Speed,0,bot.Ladder>=0,false,0,false,0,bot.Stun>0,(int)bot.Kind);
                if(bot.Stun>0) for(int j=0;j<3;j++)
                    Light(bot.X+Cos(time*7+j*2.1f)*38,y-99+Sin(time*7+j*2.1f)*8,9,9,0xffce48,1);
                else Light(bot.X+bot.Dir*44,y-76,36,16,0xff3732,.52f,-275);
            }
            if(g.Echo>0)
            {
                Rig(false,g.EchoX,g.EchoY,g.EchoDir,time*17,400,0,false,false,0,true);
                Light(g.EchoX,g.EchoY-60,96,117,Violet,.38f,-95);
                for(int j=0;j<10;j++) Light(g.EchoX-g.EchoDir*j*12,g.EchoY-40+Sin(j*.55f+time*10)*9,31,8,Violet,.64f-.055f*j,-105);
            }
            if(g.Respawn<=0){
            Shadow(g.X,g.Y,g);
            float air=g.Ground<0 && g.Climbing<0?(fall>=0?.78f+.22f*fall:-.78f+.22f*fall):0;
            Rig(false,g.X,g.Y,g.Facing,g.Stride,shownSpeed,air,g.Climbing>=0,g.Dash>0,g.Landing/.16f,false,
                g.Invincible>0?.32f+.29f*Sin(time*32):0);
            if(!Quiet && (g.Dash>0 || air!=0 && Abs(g.Vx)>320))
            {
                for(int i=0;i<4;i++)
                    Light(g.X-g.Facing*(68+i*23),g.Y-34+i*4,81+i*8,10-i,Cyan,(g.Dash>0?.78f:.36f)-i*.074f,-240);
            }
            }
            for(int i=0;i<particles.Length;i++)
            {
                ref Particle p=ref particles[i]; if(p.Life<=0) continue;
                p.Life-=delta; p.X+=p.Vx*delta; p.Y+=p.Vy*delta; p.Vy+=530*delta;
                Light(p.X,p.Y,p.S,p.S,p.Color,p.Life/p.Max);
            }
            sparks.Clear(); sparks.SetVertices(vertices); sparks.SetUVs(0,coords); sparks.SetColors(colors);
            sparks.SetTriangles(triangles,0); Draw(sparks,Matrix4x4.identity,halo);
        }
    }
}
