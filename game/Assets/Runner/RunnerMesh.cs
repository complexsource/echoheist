using System.Collections.Generic;
using UnityEngine;

namespace EchoHeist
{
    // Every vertex has a rigid joint index and an emissive weight. A whole runner
    // (including visor, backpack, gloves and scarf) is one GPU submission.
    internal sealed class RunnerMesh
    {
        readonly List<Vector3> positions=new List<Vector3>(), normals=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<int> indices=new List<int>();
        public int Bone;
        Vector3 offset;
        public static Color32 RGB(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        public Mesh Finish(string name)
        {
            var mesh=new Mesh{name=name};
            if(positions.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(positions); mesh.SetNormals(normals); mesh.SetUVs(0,uv);
            mesh.SetColors(colors); mesh.SetTriangles(indices,0);
            // Static geometry uses the actual bounds from SetTriangles. Animated
            // joints move outside bind space, so only rigs need padded bounds.
            if(Bone>0)mesh.bounds=new Bounds(new Vector3(0,45,0),new Vector3(520,490,420));
            mesh.UploadMeshData(true);
            return mesh;
        }
        void Vertex(Vector3 v,Vector3 n,int color,float shine)
        {
            positions.Add(v+offset); normals.Add(n); colors.Add(RGB(color)); uv.Add(new Vector2(Bone,shine));
        }
        static float Pow(float x,float p) => Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),p);
        static Vector3 Shape(float a,float b,float p) => new Vector3(Pow(Mathf.Cos(a)*Mathf.Cos(b),p),Pow(Mathf.Sin(b),p),Pow(Mathf.Sin(a)*Mathf.Cos(b),p));
        // Reuse each rounded unit shape. The deck rails alone use thousands
        // of identical samples. Keep the cache local to one generated mesh.
        readonly Dictionary<(int,float),(Vector3 point,Vector3 normal)[]> shapes=new Dictionary<(int,float),(Vector3,Vector3)[]>();
        (Vector3 point,Vector3 normal)[] UnitShape(int n,float round){
            if(shapes.TryGetValue((n,round),out var samples))return samples;
            int steps=n/2;
            samples=new (Vector3,Vector3)[(steps+1)*n];
            for(int j=0;j<=steps;j++)
            for(int i=0;i<n;i++)
            {
                float a=i*Mathf.PI*2/n, b=(j/(float)steps-.5f)*Mathf.PI;
                Vector3 v=Shape(a,b,1);
                for(int k=0;k<3;k++) if(Mathf.Abs(v[k])<.0001f) v[k]=0;
                Vector3 s=new Vector3(Pow(v.x,round),Pow(v.y,round),Pow(v.z,round));
                Vector3 norm=new Vector3(Pow(v.x,2-round),Pow(v.y,2-round),Pow(v.z,2-round));
                samples[j*n+i]=(s,norm);
            }
            shapes[(n,round)]=samples;
            return samples;
        }
        public void Form(float x,float y,float z,float rx,float ry,float rz,int color,float round=1,float tilt=0,float yaw=0,float glow=0,int n=12)
        {
            Quaternion rot=Quaternion.Euler(0,yaw,tilt);
            Vector3 centre=new Vector3(x,y,z), radii=new Vector3(rx,ry,rz);
            var inv=new Vector3(1/rx,1/ry,1/rz);
            var samples=UnitShape(n,round);
            int first=positions.Count, steps=n/2;
            for(int j=0;j<=steps;j++)
            for(int i=0;i<n;i++)
            {
                var (s,norm)=samples[j*n+i];
                Vertex(centre+rot*Vector3.Scale(s,radii),rot*Vector3.Scale(norm,inv).normalized,color,glow);
                if(j==steps) continue;
                int l=first+j*n+i, r=first+j*n+(i+1)%n;
                indices.Add(l); indices.Add(l+n); indices.Add(r);
                indices.Add(r); indices.Add(l+n); indices.Add(r+n);
            }
        }
        public void Bar(float x,float y,float z,float w,float h,float d,int c,float angle=0,float glow=0)
        {
            Form(x,y,z,w*.5f,h*.5f,d*.5f,c,.22f,angle,0,glow,8);
        }
        void Tri(Vector3 a,Vector3 b,Vector3 c,int color,float glow=0)
        {
            Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            int i=positions.Count;
            Vertex(a,n,color,glow); Vertex(b,n,color,glow); Vertex(c,n,color,glow);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        }
        public static Mesh Crystal(int count=1)
        {
            var m=new RunnerMesh();
            for(int i=0;i<count;i++){
                m.Bone=i;
                m.AppendCrystal();
            }
            var mesh=m.Finish("Sunstone");
            if(count>1)mesh.bounds=new Bounds(new Vector3(836,-420,0),new Vector3(1900,1400,240));
            return mesh;
        }
        void AppendCrystal()
        {
            var m=this;
            Vector3 top=new Vector3(0,29),bottom=new Vector3(0,-29);
            for(int i=0;i<6;i++)
            {
                Vector3 a=Quaternion.Euler(0,i*60,0)*new Vector3(0,0,-17);
                Vector3 b=Quaternion.Euler(0,(i+1)*60,0)*new Vector3(0,0,-17);
                Vector3 d=Vector3.up*8;
                m.Tri(a+d,b+d,top,i%2==0?0xffda48:0xff9b0a,.62f);
                m.Tri(a+d,a-d,b+d,i%2==0?0xff9c05:0xff7d03,.62f);
                m.Tri(a-d,b-d,b+d,i%2==0?0xff9c05:0xff7d03,.62f);
                m.Tri(a-d,bottom,b-d,i%2==0?0xffcc12:0xffad00,.7f);
                m.Bar(a.x,0,a.z,1.1f,17,1.1f,0xfff491,0,1);
            }

        }

        const int Dark=0x20233a, Coal=0x101626, Steel=0x8591a9, Ice=0xf0f5ff, Gold=0xffae18, Teal=0x13bbbf;
        public static Mesh Courier()
        {
            var m=new RunnerMesh();
            m.Bone=1;
            m.Form(0,12,0,14,18,12,Dark,.7f);
            m.Form(1,20,0,14,10,13,Teal,.65f);
            m.Form(0,3,0,13,6,13,0x383c58,.5f);
            m.Bar(2,6,-13,8,6,3,Gold);
            m.Form(-14,12,-8,11,13,9,0x733715,.35f,-12);
            m.Form(-15,13,-10,10,12,9,0xf5a120,.38f,-12);
            m.Bar(-15,17,-19,19,4,3,0xffcf49,-12);
            m.Bar(-14,14,-21,5,8,2,Dark,-12);
            m.Form(0,28,0,18,7,15,0xff6410,.64f,-13);
            m.Form(2,31,0,17,4,14,0xffa120,.56f,7);
            m.Bone=2;
            // Pearl ceramic shell, inset smoked visor, light-up cyan optics and audio ports.
            m.Form(0,0,0,32,32,31,0xf4eef9,.94f,0,0,0,28);
            m.Form(16,-2,-14,24,22,13,0x282238,.78f,0,-46,0,24);
            m.Form(16.8f,-2,-15,23,21,13,0x050d22,.78f,0,-46,.58f,24);
            m.Form(-9,-3,-29,11,12,5,Dark,.95f,0,0,0,20);
            m.Form(-9,-3,-32,9,10,4,0xbacadd,.96f);
            m.Form(-9,-3,-35,6,7,2,0x21f9fe,1,0,0,.74f);
            m.Form(-9,-3,-36,4,5,2,0x18516b);
            for(int side=-1;side<=1;side+=2)
            {
                float z=side*14;
                m.Form(-26,20,z,22,6,6,Ice,.8f,-31);
                m.Form(-37,27,z,14,3.5f,4,0xffbb31,.7f,-31);
                m.Form(-47,33,z,7,1.7f,2,Ice,.9f,-31);
            }
            m.Bone=20;
            m.Form(20,-2,-30,3.8f,8.8f,3.1f,0x00fcff,.85f,-5,-39,1,16);
            m.Form(33,-2,-15,3,8.5f,3.6f,0x00f6ff,.85f,-5,-44,1,16);
            for(int i=0;i<2;i++)
            {
                int b=3+i*5;
                m.Bone=b;
                m.Form(0,0,0,7,7,7,Steel);
                m.Form(0,-11,0,5,10,5,0x484768,.45f);
                m.Bone=b+1;
                m.Form(0,0,0,6,6,6,Dark);
                m.Form(0,-12,0,5,11,5,0x72758c,.52f);
                m.Bar(0,-18,0,11,6,12,Gold);
                m.Bone=b+2;
                m.Form(5,0,0,15,8,9,Teal,.56f,6);
                m.Form(6,-5,0,16,3,10,Ice,.43f,5);
                m.Form(6,-7,0,16,2,10,Dark,.41f,5);
                m.Bar(6,3,-8,3,7,2,Gold,-24);
                m.Bar(0,3,-8,3,8,2,Gold,-24);
                m.Bone=b+3;
                m.Form(0,0,0,7,7,8,0xb0bfd6);
                m.Form(0,-8,0,4,9,4,Dark,.55f);
                m.Bone=b+4;
                m.Form(0,0,0,5,5,5,Coal);
                m.Form(0,-8,0,5,8,5,0xa6acbf,.6f);
                m.Form(0,-19,0,7,7,7,Dark,.55f);
                for(int j=0;j<3;j++) m.Bar(-4+4*j,-22,-5,2.4f,6,4,0xbcc4d8);
            }
            for(int i=0;i<7;i++)
            {
                m.Bone=13+i;
                m.Form(-8,0,0,10,7-i*.53f,2.8f, i%2==0?0xff8412:0xff7610,.37f,0,0,.36f);
                m.Bar(-8,4-i*.28f,-2,17,1.6f,2,0xffbd38,0,.55f);
            }
            return m.Finish("Relay courier");
        }
        // One extra skinned mesh per mastery outfit. The parts use exactly
        // the courier's head, chest and ankle transforms, including on replays.
        public static Mesh Regalia(int district){
            var m=new RunnerMesh();
            const int steel=0x253450, gold=0xffb838, light=0xffefa9;
            for(int s=-1;s<=1;s+=2){
                float z=s*17;
                m.Bone=2;
                switch(district){
                    case 0:
                        // Split, luminous fox ears with an inset ridge.
                        m.Form(-12,30,z,10,20,7,steel,.48f,23);
                        m.Form(-13,34,z+s*5,7,16,4,0xff5796,.59f,23);
                        m.Bar(-14,37,z+s*9,4,20,3,light,23,.67f);
                        m.Form(-21,-10,z*1.6f,12,4,3,0xff6a9a,.6f,18);break;
                    case 1:
                        m.Form(-11,-5,s*31,14,15,7,0x114060,.72f);
                        m.Form(-11,-5,s*37,11,11,4,gold);
                        m.Form(-11,-5,s*40,8,8,3,0x32fff0,1,0,0,.85f);
                        for(int k=0;k<4;k++)m.Bar(-20-k*3,-15-k*4,s*28,6,6,6,0x66ece6,-28);
                        m.Bone=1;
                        m.Form(-20,15,z,10,20,9,0x106485,.52f,10);
                        m.Bar(-20,15,z+s*10,13,6,3,light,10,.46f);
                        m.Bone=s<0?5:10;m.Form(19,0,0,16,3,11,0x46dede,.53f,6);
                        break;
                    case 2:
                        for(int j=0;j<4;j++)
                            m.Form(-3-j*9,28+5*j,z*.6f,10-j,10-j*1.5f,4, j%2==0?0xff6731:gold,.62f,19);
                        m.Bone=1;
                        m.Form(0,19,s*21,15,12,8,0x9b3928,.4f,-18);
                        m.Bar(0,13,s*29,28,4,3,gold,-18,.52f);
                        m.Bar(1,22,s*29,10,5,3,0xff812d,32,.75f);break;
                    case 3:
                        m.Form(-14,19,s*22,19,6,6,0xb8ff7f,.65f,-24);
                        m.Bone=1;
                        for(int j=0;j<4;j++){
                            m.Form(-26-j*3,26-j*7,z,29-2*j,6,4,0x334768,.76f,22-j*13);
                            m.Form(-41-j*2,33-j*12,z+s*3,13-2*j,4,3,j%2==0?0x89ffe3:0xc8fe79,.67f,22-j*13,0,.47f);
                        }
                        break;
                    case 4:
                        for(int k=0;k<12;k++){
                            float a=k*Mathf.PI/6;
                            m.Bar(-14+41*Mathf.Cos(a),8+41*Mathf.Sin(a),s*6,17,3,4,k%3==0?light:gold,k*30+90,.71f);
                        }
                        m.Bar(-14,50,s*6,10,10,4,light,45,.86f);
                        m.Bone=1;m.Form(-8,18,z,17,7,5,0x986eff,.78f,29);
                        m.Bar(-8,18,z+s*5,12,12,3,gold,45,.7f);break;
                }
            }
            return m.Finish("District regalia "+district);
        }
        public static Mesh Hunter()
        {
            var m=new RunnerMesh(); int red=0xcf3036;
            m.Bone=1;
            m.Form(0,9,0,29,19,22,Dark,.55f);
            m.Form(1,31,0,51,29,27,red,.47f,0,0,0,20);
            m.Form(33,27,-12,26,17,20,0x2b1121,.46f,0,-15);
            m.Form(40,27,-19,20,5.8f,14,0xff202c,.31f,0,-19,1);
            m.Bar(43,27,-30,32,5,6,0xffede0,0,1);
            m.Form(-15,30,-26,38,23,6,0xb42d35,.33f,-6);
            for(int i=0;i<3;i++) m.Bar(-38+i*20,30,-33,10,30,2,0xffd6c1,-38);
            m.Bar(-10,62,0,32,6,11,Coal,-6);
            m.Bar(-2,58,0,7,11,7,Dark);
            for(int i=-1;i<=1;i+=2) for(int j=-1;j<=1;j+=2)
                m.Form(-15+i*31,30+j*16,-33,2.5f,2.5f,2,Steel);
            for(int side=0;side<2;side++)
            {
                int b=3+5*side; m.Bone=b;
                m.Form(0,0,0,12,12,12,Coal);
                m.Form(0,-13,0,10,13,11,red,.38f);
                m.Bone=b+1;
                m.Form(0,0,0,10,10,10,Dark);
                m.Form(0,0,-9,6,6,3,Steel);
                m.Form(0,-14,0,6,12,7,Coal,.45f);
                m.Bar(0,-22,0,15,9,15,red);
                m.Bone=b+2;
                m.Form(6,1,0,21,8,13,red,.55f);
                m.Bar(5,-5,0,43,8,26,Dark);
                m.Bar(7,-3,-13,35,3,2,Steel);
            }
            return m.Finish("Patrol bot");
        }
        public static Mesh Scenery(RunnerGame game,bool bridge=false,int tier=-1)
        {
            var m=new RunnerMesh();
            bool painted=game.Level==1 || game.Level==4;
            int cut=game.Map.BaseLadders;
            for(int j=tier<0?(painted?3:0):cut;j<(tier<0?cut:game.Ladders.Length);j++)
            {
                var link=game.Ladders[j];
                bool service=j>=game.Map.PatrolRoutes;
                bool cache=j>=game.Map.CacheLadder;
                if(cache ? tier!=(j==game.Map.CacheLadder?97:98) : tier==97 || tier==98)continue;
                if(tier>=0 && !cache){
                    if(j==game.Map.Bypass ? tier!=99 : tier==99 || (game.Row(link.Top)-1)/3!=tier)continue;
                    service=j==game.Map.Bypass || link.Top==game.Map.Stash || link.X!=(link.Top==game.Map.Entry?game.Exit:game.Map.Spine[game.Row(link.Top)-2]);
                }
                bool hidden=link.Top==game.Map.Bridge || link.Bottom==game.Map.Bridge;
                if(hidden!=bridge)continue;
            float x=link.X, top=game.Deck[link.Top].Y, bottom=game.Deck[link.Bottom].Y;
            for(int side=-1;side<=1;side+=2)
            {
                m.Bar(x+side*21,-(top+bottom)/2,-3,10,bottom-top+12,11,cache?0x3585d2:service?0x22dec5:0xffaf14);
                m.Bar(x+side*21-2,-(top+bottom)/2,-9,2,bottom-top+7,2,cache?0xb3efff:service?0x99fff7:0xffdc74,0,.8f);
            }
            for(float y=top+14;y<bottom;y+=31) m.Bar(x,-y,-2,42,7,9,cache?0x86d9ff:service?0x38ead9:0xffb520);
              if(cache){
                  // Double chevron and capped feet distinguish the shortcut without relying on color.
                  for(int side=-1;side<=1;side+=2){
                      m.Bar(x+side*22,-bottom+5,-12,16,18,10,0x234573);
                      for(int k=0;k<2;k++)m.Bar(x+side*10,-bottom+36+k*16,-16,24,6,5,0xaffaff,-side*32,1);
                  }
              }
            }
            // Bake fixed geometry directly into one GPU submission. Only decks that
            // move, disappear or unlock during play require separate objects.
            if(!bridge && tier<97)for(int i=0;i<game.Deck.Length;i++){
                var f=game.Deck[i];
                if(tier<0?(painted || i>=game.Map.BaseDecks):i<game.Map.BaseDecks || (game.Row(i)-1)/3!=tier)continue;
                if(f.Surface==Surface.Phase || f.Surface==Surface.Bridge)continue;
                m.offset=new Vector3((f.L+f.R)*.5f,-f.Y,34);
                AppendDeck(m,f,game.Map.Theme);
            }
            m.offset=Vector3.zero;
            if(tier<0 && !bridge){
                for(int k=0;k<2;k++){
                    float x=k==0?13:1659,y=game.Deck[k==0?0:game.Map.RightFloor].Y;
                    if(painted){
                        float w=game.Level==4?126:32;
                        m.Bar(k==0?w/2:1672-w/2,-y-19,16,w,38,44,0x284567);
                        m.Bar(k==0?w/2:1672-w/2,-y-1,-12,w,5,10,0xa5ecff,0,.7f);
                    }
                    m.Bar(x,-y+53,-25,27,107,26,0x213654);
                    m.Bar(x,-y+108,-35,30,8,34,0x57ffed,0,1);
                    for(int j=0;j<3;j++)m.Bar(x,-y+23+j*23,-44,21,6,8,0xffbe39,k==0?28:-28,.65f);
                }
            }
            return m.Finish(bridge?"Shortcut ladder":"Fixed decks and ladders");
        }
        public static Mesh DistrictFloor(Vault.Chamber c,int k,RunnerGame.Floor f){
            if(c.World==2 && k==1 && c.Hoist || c.World==3 && k==3 && c.Vine ||
               c.World==4 && (k==1 && c.LowerBridge || k==3 && !c.Flip))return null;
            var m=new RunnerMesh();
            float width=f.R-f.L;
            void Tile(float x,float w,bool ceiling=false){
                int side=ceiling?1:-1;
                int iron=c.World==1?0x10495c:c.World==2?0x63383b:c.World==3?0x395452:0x333460;
                int light=c.World==1?0x60eddf:c.World==2?0xffaa4f:c.World==3?0xa2eb85:0xcaa0ff;
                m.Bar(x,side*22,8,w,44,55,iron);
                m.Bar(x,side*3,-9,w,8,57,light,0,.52f);
                m.Bar(x,side*40,-7,w,8,33,0x17243b);
                int n=Mathf.Max(1,Mathf.RoundToInt(w/107));
                for(int j=0;j<n;j++){
                    float a=x+(j+.5f)*w/n-w/2,b=w/n;
                    if(c.World==1 || c.World==3){
                        int stone=c.World==1?0x20767b:0x4f656e;
                        m.Form(a,-25,0,b*.56f,23,34,stone,.48f,6);
                        m.Form(a,-46,3,b*.33f,23+12*Mathf.Sin(j*7),29,iron,.61f,19);
                        for(int t=-1;t<=1;t++)m.Form(a+t*b*.33f,-10,-26,b*.23f,10+j%2*5,15,t==0?light:c.World==3?0x61af64:0x257f99,.8f,t*21);
                        if(j%2==0)m.Form(a,-21,-36,6,7,6,0xffbb76,1,0,0,.78f);
                    }else{
                        m.Bar(a,side*21,-21,b-6,29,11,c.World==2?0x945c42:0x494078);
                        m.Bar(a,side*21,-28,b*.63f,9,8,0x172337);
                        m.Bar(a,side*21,-33,b*.45f,4,5,light,0,1);
                        if(c.World==2)for(int s=-1;s<=1;s+=2)
                            m.Bar(a+s*b*.37f,-21,-31,8,22,7,0xffb246,-28);
                        else m.Bar(a,side*21,-37,14,14,5,0xffb451,45,.6f);
                    }
                }
                if(c.World==2)for(int s=-1;s<=1;s+=2){
                    m.Bar(x+s*(w*.5f-32),-78,6,26,95,34,iron);
                    m.Bar(x+s*(w*.5f-55),-67,2,21,82,28,0x9d663e,45*s);
                }
            }
            if(c.Gap && k==0){
                float mid=(f.L+f.R)/2;
                Tile(c.At(161)-mid,322);
                Tile(c.At((442+width)/2)-mid,width-442);
            }else if(c.World==4 && k==3 && c.UpperBridge){
                float mid=(f.L+f.R)/2;
                void Above(int a,int b)=>Tile((c.At(a)+c.At(b))*.5f-mid,b-a,true);
                Above(625+c.Offset,926);Above(1244,1500);
            }else Tile(0,width,c.World==4 && k==3);
            return m.Finish("District terrace");
        }
        public static Mesh Platform(RunnerGame.Floor f,int theme)
        {
            var m=new RunnerMesh();
            AppendDeck(m,f,theme);
            return m.Finish("Dynamic deck");
        }
        static void AppendDeck(RunnerMesh m,RunnerGame.Floor f,int theme)
        {
            float w=f.R-f.L;
            int alloy=theme==3?0x37769c:theme==4?0x52455f:0x265279;
            int light=f.Surface==Surface.Bridge?0xbd8aff:f.Surface==Surface.Ice?0x92fbff:f.Surface==Surface.Phase?0xff672e:theme==1?0xffbf63:0x5cfffc;
            if(f.Surface==Surface.Rail)
            {
                m.Bar(0,-3,0,w,8,12,0xffaa32);m.Bar(0,-14,2,w,5,8,0x935138);
                for(float x=15;x<w;x+=47)m.Bar(x-w/2,-9,-3,7,19,9,0xffd186);
                return;
            }
            m.Bar(0,-21,0,w,43,45,Dark);
            m.Bar(0,-17,-18,w-4,33,19,alloy);
            m.Bar(0,-2,-12,w,8,60,f.Surface==Surface.Ice?0x92edff:0xb4cde0);
            m.Bar(0,-38,-21,w-4,6,6,0x101928);
            int panels=Mathf.Max(1,Mathf.RoundToInt(w/142));
            for(int i=0;i<panels;i++)
            {
                float x=-w/2+(i+.5f)*w/panels;
                m.Bar(x,-22,-27,w/panels-8,20,6,alloy);
                m.Bar(x,-20,-31,61,10,6,Dark);
                m.Bar(x,-19,-34,48,4,4,light,0,1);
                m.Bar(x-w/panels*.48f,-18,-28,5,26,5,0x7588a4);
                m.Bar(x+42,-16,-32,5,5,4,Steel);
                m.Bar(x-42,-16,-32,5,5,4,Steel);
                if(f.Surface==Surface.Left || f.Surface==Surface.Right)
                {
                    float sign=f.Surface==Surface.Left?-1:1;
                    for(int z=-1;z<=1;z+=2)m.Bar(x+sign*46,-19+z*5,-35,16,5,4,light,-z*sign*35,1);
                }
                if(f.Surface==Surface.Ice){
                    // Frost facets and a high-contrast braking seam.
                    m.Bar(x-12,-14,-38,42,3,2,0xb4fbff,16,.58f);
                    m.Bar(x+12,-17,-38,23,3,2,0x84cdf0,-32,.45f);
                }
                if(f.Surface==Surface.Phase)for(int a=-2;a<=2;a++)m.Bar(x+a*18,-21,-35,8,26,3,0xff8230,-30,.6f);
            }
            for(int k=-1;k<=1;k+=2){
                m.Bar(k*(w/2-23),-33,2,45,33,26,0x263d62);
                m.Bar(k*(w/2-18),-19,-33,16,32,6,0xc47a2a);
            }
        }
        public static Mesh Portal()
        {
            var m=new RunnerMesh();
            for(int k=0;k<6;k++){
                float a=k*60*Mathf.Deg2Rad;
                for(int l=0;l<3;l++){
                    float r=72-8*l;
                    m.Bar(Mathf.Sin(a)*r,Mathf.Cos(a)*r,-l*6,r*1.21f,11,13,l==0?0x7582a2:l==1?0x163653:0x44ffe1,-60*k,l==2?1:0);
                }
            }
            return m.Finish("Exit gate");
        }
        public static Mesh BalanceWeight()
        {
            var m=new RunnerMesh();
            m.Bar(0,0,0,56,85,28,0x14253e);
            for(int j=-2;j<=2;j++)m.Bar(0,j*15,-12,61,10,11,0x708da3);
            for(int k=-1;k<=1;k+=2)m.Bar(k*22,0,-21,7,82,7,0xffb350,0,.64f);
            return m.Finish("Lift counterweight");
        }
        public static Mesh Piston()
        {
            var m=new RunnerMesh();
            m.Bar(0,63,10,37,93,29,Steel);m.Bar(0,31,0,102,48,39,0x2d3856);
            m.Bar(0,10,-9,113,18,42,0xb14339);
            for(int i=-2;i<=2;i++)m.Bar(i*18,28,-21,10,25,5,0xff9934,-30);
            return m.Finish("Press");
        }
        public static Mesh Pad()
        {
            var m=new RunnerMesh();
            m.Bar(0,4,0,101,10,12,Dark);m.Bar(0,10,-4,83,8,12,Gold,0,.6f);
            return m.Finish("Trigger");
        }
        public static Mesh Elevator()
        {
            var m=new RunnerMesh();
            m.Bar(0,-52,0,274,94,32,0x201e29);
            m.Bar(0,-49,-17,266,80,12,0x484656);
            for(int i=-1;i<=1;i+=2)
            {
                m.Bar(i*114,-47,-21,43,80,12,0xd77b0b);
                for(int j=0;j<3;j++) m.Bar(i*114,-21-j*25,-29,49,12,3,0x171c2a,37);
                m.Bar(i*80,-50,-23,11,88,9,0x282331);
                for(int j=0;j<3;j++) m.Form(i*80,-19-30*j,-29,3,3,3,0xd3c7ad);
                m.Bar(i*14,-38,-31,37,8,4,0x32fdff,-i*36,1);
                m.Bar(i*14,-62,-31,37,8,4,0x32fdff,-i*36,1);
                m.Bar(i*118,9,0,24,24,16,0xaa752d);
            }
            m.Bar(0,-4,-11,280,13,45,0xdbc5a3);
            m.Bar(0,-94,-12,231,7,38,0xa45e29);
            m.Bar(0,-100,-17,93,5,11,0xffb439,0,1);
            return m.Finish("Freight lift");
        }
        public static Mesh Scout()
        {
            var m=new RunnerMesh();
            m.Form(0,0,0,27,18,19,0xf7b83c);
            m.Form(0,-4,-13,23,12,12,Dark);
            m.Bar(0,-5,-25,16,5,4,0xffffff,0,1);
            for(int s=-1;s<=1;s+=2){
                m.Bar(s*28,5,0,23,6,9,Steel,s*18);
                m.Bar(s*37,9,-2,17,11,19,Gold);
                m.Bar(s*37,1,-2,12,4,12,0x88ffff,0,1);
            }
            return m.Finish("Sentinel");
        }
        public static Mesh Chains()
        {
            var m=new RunnerMesh();
            for(int i=-1;i<=1;i+=2)
            {
                for(int j=0;j<45;j++)
                {
                    float x=i*118,y=23+17*j;
                    m.Bar(x,y,0,7,20,7,0x2b2121);
                    if(j%2==0)
                    {
                        m.Bar(x-6,y,-4,5,22,5,0x807267); m.Bar(x+6,y,-4,5,22,5,0x423433);
                        m.Bar(x,y-11,-4,15,5,5,0xb99a72); m.Bar(x,y+11,-4,15,5,5,0x635048);
                    }
                }
            }
            return m.Finish("Lift chains");
        }
    }
}
