using System.Collections.Generic;
using UnityEngine;
using static EchoHeist.Prototype.DeckMesh;

namespace EchoHeist.Prototype
{
    internal sealed class ReactorStage
    {
        private static readonly Color Dark = Rgb(0x111b2a), Graphite = Rgb(0x25364b), Silver = Rgb(0xadcad5);
        private static readonly Color Ice = Rgb(0x6efaf6), Lilac = Rgb(0xc295ff), Gold = Rgb(0xffb339);
        private static readonly Color Mint = Rgb(0x92ff82), Red = Rgb(0xff4b64);
        private static readonly Color[] Sectors = { Rgb(0x30b9e5), Rgb(0xff895b), Rgb(0x7b7afd), Rgb(0x38e0ad) };
        private const float Depth = 1.24f;
        private readonly Material solid, additive, space;
        private readonly Transform root;
        private readonly Camera camera;
        private readonly List<Mesh> geometry = new List<Mesh>();
        private readonly Level map;
        private readonly Color sector, metal;
        private readonly Transform[] pilots = new Transform[3], shadows = new Transform[3];
        private readonly Transform[] drones = new Transform[2], rotors = new Transform[2];
        private readonly Transform[] beacons = new Transform[2], active = new Transform[2];
        private readonly Transform gate, crystal, dock, coreAura, cargo, platform, openLamps;
        private readonly Transform[] trails = new Transform[2];
        private int lastEchoCount;
        private float gateLift, animationTime;

        private static Color Rgb(int value) => new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);
        private static Vector3 Ground(Point p, float height = 0) => Position(p.X / 100f, p.Y / 100f, height);

        public ReactorStage(Camera camera, Level map, int index)
        {
            this.camera = camera;
            this.map = map;
            sector = Sectors[index / 3];
            metal = Color.Lerp(Rgb(0x58728b), sector, .18f);
            root = new GameObject("Orbital station").transform;
            root.localScale = new Vector3(1,1,Depth);
            solid = new Material(Resources.Load<Shader>("Deck"));
            solid.SetVector("_PlateA", LightPosition(map.Plates[0]));
            solid.SetVector("_PlateB", LightPosition(map.Plates[1]));
            solid.SetVector("_Gate", new Vector4((map.Gate.X + map.Gate.Right)/200f,
                (map.Gate.Y + map.Gate.Bottom)/200f,0,0));
            solid.SetColor("_Sector",sector);
            additive = new Material(Resources.Load<Shader>("Radiance"));
            space = new Material(Resources.Load<Shader>("Orbit"));
            space.SetColor("_Tint", sector);
            var sky = new DeckMesh();
            sky.Quad(new Vector3(-1,-1,0), new Vector3(1,-1,0), new Vector3(1,1,0), new Vector3(-1,1,0), Color.white);
            Build(sky,"Planet",space).localPosition = Position(195,350,-100);
            Station(index);
            gate = Door();
            var green = new DeckMesh();
            float halfDoor = (map.Gate.Right - map.Gate.X)/200f;
            foreach (int side in new[]{-1,1}) green.Block(side*halfDoor,0,25,6,18,1,Mint,1,0);
            openLamps = Build(green,"Open signal");
            openLamps.localPosition = GateCenter();
            if (map.Ferry) platform = Ferry();
            for (int i = 0; i < 2; i++)
            {
                Color color = i == 0 ? Ice : Lilac;
                beacons[i] = Pad(map.Plates[i], color, i + 1);
                var light = new DeckMesh();
                light.Glow(0,0,2,38,color,.58f);
                active[i] = Build(light,"Plate active",additive);
                active[i].localPosition = Ground(map.Plates[i]);
                if (i == 0 || map.SecondPatrolY > 0) CreateDrone(i);
            }
            dock = Pad(map.Entry, Gold, 0);
            Pad(map.Core, Mint, 3);
            var prism = new DeckMesh();
            prism.Gem(11,17,Mint);
            crystal = Build(prism,"Energy crystal");
            var glow = new DeckMesh();
            glow.Glow(0,0,0,36,Mint,.62f);
            coreAura = Build(glow,"Crystal light",additive);
            for (int i = 0; i < pilots.Length; i++)
            {
                CreatePilot(i, i == 0 ? Gold : i == 1 ? Ice : Lilac);
            }
            var pack = new DeckMesh();
            pack.Gem(5,7,Mint);
            cargo = Build(pack,"Carried core");
        }

        private Transform Build(DeckMesh builder, string name, Material material = null)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(root, false);
            Mesh mesh = builder.Create(name);
            geometry.Add(mesh);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material ?? solid;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part.transform;
        }

        public void Dispose()
        {
            if (root != null)
            {
                root.gameObject.SetActive(false);
                Object.Destroy(root.gameObject);
            }
            foreach (Mesh mesh in geometry) Object.Destroy(mesh);
            Object.Destroy(solid);
            Object.Destroy(additive);
            Object.Destroy(space);
        }

        public void FrameCamera(Rect view)
        {
            const float distance = 1610;
            float scale = view.width / 390 * .97f;
            camera.fieldOfView = 2 * Mathf.Atan(Screen.height / (2 * scale * distance)) * Mathf.Rad2Deg;
            var rotation = Quaternion.Euler(51, 0, 0);
            var center = new Vector3(195, 0, -380 * Depth);
            var offset = new Vector3(Screen.width / 2f - view.center.x, view.center.y - Screen.height / 2f, 0) / scale;
            camera.transform.SetPositionAndRotation(center + rotation * (offset + Vector3.back * distance), rotation);
            camera.nearClipPlane = 600;
            camera.farClipPlane = 2600;
        }

        public Vector2 LabelPosition(Point point, float height, Rect view)
        {
            Vector3 p = camera.WorldToScreenPoint(root.TransformPoint(Ground(point, height)));
            return new Vector2(p.x - view.x, Screen.height - p.y - view.y) * (390 / view.width);
        }

        private void Station(int index)
        {
            var deck = new DeckMesh();
            var lights = new DeckMesh();
            var panels = new DeckMesh();
            // The frame steps down toward the camera, exposing the service decks under the tiles.
            deck.Block(195,344,-34,335,415,18,Graphite,25,3);
            deck.Block(195,344,-17,338,416,11,metal,22,2);
            deck.Block(195,344,-7,334,414,6,Dark,20,1);
            float top = map.Gate.Y / 100f, lower = map.Gate.Bottom / 100f;
            Floor(deck, 138, top, index);
            Floor(deck, lower, 550, index);
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? 31 : 359;
                for (int i = 0; i < 7; i++)
                {
                    float y = 175 + i * 56;
                    deck.Block(x, y, -8, 14, 53, 16, Graphite, 4, 1);
                    deck.Block(x, y, 8, 13, 48, 3, metal, 3, 1);
                    deck.Strip(x,y - 18,x,y + 18,5,11.1f,Dark);
                    deck.Strip(x,y - 13,x,y + 13,2,11.3f,sector);
                    lights.Glow(x,y,12,18,sector,.23f);
                    if ((i + side + index) % 3 != 0) continue;
                    float outer = x + (side == 0 ? -8 : 8);
                    deck.Block(outer,y,-24,17,32,41,Graphite,5,2);
                    deck.Block(outer,y,17,13,26,3,Silver * .7f,2,1);
                    for (int j = -2; j <= 2; j++) deck.Strip(outer-4,y+j*4,outer+4,y+j*4,2,20.2f,Dark);
                }
            }
            for (int i = 0; i < 8; i++)
            {
                float x = 55 + 40 * i;
                deck.Block(x, 142, -10, 37, 12, 22, metal, 3, 1);
                deck.Block(x, 546, -13, 37, 10, 19, Graphite, 2, 1);
                deck.Strip(x-12,546,x+12,546,2,6.2f,sector);
                deck.Strip(x-12,142,x+12,142,3,12.2f,Dark);
                deck.Strip(x-8,142,x+8,142,1.5f,12.4f,sector);
            }
            for (int i = 0; i < 2; i++)
            {
                int x = i == 0 ? 53 : 337;
                deck.Block(x, 153, -8, 28, 39, 31, Graphite, 6, 2);
                deck.Block(x, 153, 23, 24, 33, 6, metal, 5, 2);
                deck.Disc(x,153,29.2f,10,Dark,12);
                deck.Ring(x,153,29.4f,8,2,sector,12);
                deck.Disc(x,153,29.6f,4,Silver,8);
                lights.Glow(x,153,30,25,sector,.35f);
            }
            foreach (Box wall in map.Walls)
            {
                float width = (wall.Right - wall.X) / 100f, depth = (wall.Bottom - wall.Y) / 100f;
                float x = (wall.X + wall.Right) / 200f, y = (wall.Y + wall.Bottom) / 200f;
                bool bulkhead = wall.Y == map.Gate.Y && wall.Bottom == map.Gate.Bottom;
                float h = bulkhead ? 21 : 13;
                panels.Block(x,y+3,.06f,width+3,depth+5,.2f,Dark * .70f,3,0);
                panels.Block(x,y,0,width,depth,h,Graphite,4,1.5f);
                panels.Block(x,y,h-4,width,depth,3,sector,3,1);
                panels.Block(x,y,h-1,width+1,depth+1,5,metal,4,1.6f);
                panels.Block(x,y,h+4,width-5,depth-5,1,Graphite,3,.5f);
                int count = Mathf.FloorToInt(width / 13);
                for (int n = 0; n < count; n++)
                {
                    float sx = x + (n - (count-1)*.5f)*12;
                    panels.Strip(sx-2,y+3,sx+2,y-3,4,h+5.3f,bulkhead && n%4 < 2 ? Gold : metal);
                }
                if (depth > 37)
                {
                    panels.Strip(x-width*.28f,y-depth*.34f,x+width*.28f,y-depth*.34f,2,h+5.3f,sector);
                    panels.Strip(x-width*.28f,y+depth*.34f,x+width*.28f,y+depth*.34f,2,h+5.3f,sector);
                }
            }
            for (int i = 0; i < (map.SecondPatrolY > 0 ? 2 : 1); i++)
            {
                int y = (i == 0 ? map.PatrolY : map.SecondPatrolY) / 100;
                for (int x = map.PatrolLeft / 100; x < map.PatrolRight / 100; x += 10)
                    panels.Strip(x, y, x+5, y, 1.2f, .52f, Red * .82f);
                foreach (float x in new[] { map.PatrolLeft / 100f, map.PatrolRight / 100f })
                    panels.Ring(x, y, .55f, 4.2f, 1.6f, Red, 4);
            }
            Build(deck,"Hull and deck plating");
            Build(panels,"Bulkheads and patrol lanes");
            Build(lights,"Hull lights",additive);
        }

        private void Floor(DeckMesh deck, float top, float bottom, int index)
        {
            int rows = Mathf.RoundToInt((bottom - top) / 40);
            float d = (bottom - top) / rows;
            for (int row = 0; row < rows; row++)
            for (int column = 0; column < 8; column++)
            {
                float x = 55 + 40 * column, y = top + (row + .5f) * d;
                float variation = ((column*37+row*17+index*7)%7)/65f;
                Color tint = Color.Lerp(Rgb(0x24354b),sector,.08f + variation*.5f);
                if (column == 0 || column == 7) tint *= .78f;
                deck.Block(x,y,-3,39.4f,d-.6f,3,tint,1.5f,.72f);
                deck.Strip(x-15,y-d*.37f,x-10,y-d*.37f,1,.1f,metal*.72f);
                deck.Strip(x+14,y+d*.37f,x+16,y+d*.37f,1,.1f,Dark);
                if ((row+column+index)%7 == 1)
                    for (int j = -2; j <= 2; j++) deck.Strip(x-7,y+j*3,x+7,y+j*3,1.55f,.17f,Graphite*.76f);
            }
        }

        private Transform Door()
        {
            var door = new DeckMesh();
            float width = (map.Gate.Right - map.Gate.X) / 100f;
            for (int i = 0; i < 3; i++)
                door.Block(0,0,3+i*6,width,2.4f,2.4f,Red,1,.2f);
            door.Block(0,0,4,23,10,13,Dark,3,1);
            door.Strip(-5,-3,5,3,2,17.1f,Red);
            door.Strip(-5,3,5,-3,2,17.1f,Red);
            var rails = new DeckMesh();
            for (int i = -1; i <= 1; i+=2)
            {
                rails.Block(i*width/2,0,0,9,24,23,Silver*.75f,2,1);
                rails.Block(i*width/2,0,23,6,18,2,Red,1,0);
            }
            var mid = GateCenter();
            Build(rails,"Gate posts").localPosition = mid;
            if (!map.Ferry)
            {
                var bridge = new DeckMesh();
                bridge.Block(0,0,-3,width,28,3,Graphite,1,.5f);
                for (int y = -9; y <= 9; y+=9)
                {
                    bridge.Strip(-9,y+3,0,y-2,2,.5f,Mint);
                    bridge.Strip(0,y-2,9,y+3,2,.5f,Mint);
                }
                Build(bridge,"Gate threshold").localPosition = mid;
            }
            return Build(door,"Energy barrier");
        }

        private Vector3 GateCenter() => Position((map.Gate.X+map.Gate.Right)/200f,(map.Gate.Y+map.Gate.Bottom)/200f,0);

        private Transform Ferry()
        {
            var shuttle = new DeckMesh();
            shuttle.Block(0,0,0,50,29,4,Silver*.78f,6,1);
            shuttle.Block(0,0,4,44,25,2,Graphite,4,1);
            shuttle.Ring(0,0,6.2f,9,2,Gold,6);
            foreach (int side in new[]{-1,1})
                shuttle.Block(side*20,0,5,3,19,2,Gold,1,.3f);
            return Build(shuttle,"Transfer platform");
        }

        private Transform Pad(Point p, Color color, int type)
        {
            var basePlate = new DeckMesh();
            float r = type == 0 ? 24 : 21;
            basePlate.Disc(0,0,.6f,r+4,Dark,12);
            basePlate.Ring(0,0,.72f,r+3,3,Silver*.62f,12);
            basePlate.Disc(0,0,.84f,r,Color.Lerp(Dark,color,.19f));
            basePlate.Ring(0,0,1,r-1,2.3f,color);
            for (int n = 0; n < 4; n++)
                basePlate.Ring(0,0,1.12f,r+3,2,color,6,n*90+28,34);
            Build(basePlate,"Docking pad").localPosition = Ground(p);
            var marker = new DeckMesh();
            for (int i = 0; i < 3; i++) marker.Ring(0,0,1.25f,r-5,1.35f,color,8,i*120,57);
            var ring = Build(marker,"Beacon");
            ring.localPosition = Ground(p);
            return ring;
        }

        private void CreateDrone(int index)
        {
            var body = new DeckMesh();
            body.Block(0,0,0,32,6,5,Graphite,2,1);
            body.Block(0,0,2,19,17,9,Red,5,2);
            body.Block(0,3,10,14,7,3,Dark,2,.8f);
            body.Strip(-4,4,4,4,2,13.3f,Rgb(0xffd6b6));
            body.Strip(-3,-4,3,-4,2,11.1f,Dark);
            for (int side = -1; side <= 1; side+=2)
            {
                body.Disc(side*14,0,6,6.8f,Dark,12);
                body.Ring(side*14,0,6.2f,6.6f,1.7f,Red,12);
                body.Strip(side*14-3,-2,side*14+3,2,2,6.6f,Silver);
                body.Disc(side*14,0,6.9f,1.6f,Red,8);
            }
            drones[index] = Build(body,"Sentry");
            var shadow = new DeckMesh();
            shadow.Disc(0,0,.85f,11,Dark,12);
            shadow.Ring(0,0,.96f,15,1.2f,Red,16,0,250);
            rotors[index] = Build(shadow,"Sentry scanner");
        }

        private void CreatePilot(int index, Color suit)
        {
            var robot = new DeckMesh();
            robot.Block(0,0,3,13,10,11,suit*.84f,3,1.4f);
            for (int side=-1; side<=1; side+=2)
            {
                robot.Block(5*side,3,0,6,11,6,Dark,2,1);
                robot.Block(5*side,5,4,5,6,2,suit,1,.5f);
                robot.Block(9*side,1,5,5,8,7,Graphite,2,1);
                robot.Block(9*side,0,10,6,8,4,suit,2,.8f);
            }
            robot.Block(0,0,12,18,16,11,suit,5,2);
            robot.Block(0,4,18,18.2f,9,6,Dark,3,1);
            robot.Strip(-5,4,5,4,2,24.1f,index==0?Ice:Color.white);
            robot.Strip(-4,2,-1,2,1,24.2f,Silver);
            robot.Block(0,-3,22,14,7,3,suit,2,1);
            for (int stripe = 0; stripe < index; stripe++)
                robot.Strip(-4+stripe*5,-5,-4+stripe*5,-1,2,25.2f,Dark);
            pilots[index] = Build(robot,index == 0 ? "Courier" : "Echo " + index);
            pilots[index].localScale = Vector3.one * 1.16f;
            var shadow = new DeckMesh();
            shadow.Disc(0,1,.96f,12,Dark,16);
            shadow.Ring(0,1,1.42f,12,1.5f,suit,20,10,160);
            shadows[index] = Build(shadow,"Suit outline");
        }

        private void UpdateTrails(Mission mission)
        {
            if (mission.EchoCount == lastEchoCount) return;
            for (int i = 0; i < 2; i++)
            {
                if (trails[i] != null)
                {
                    Mesh old = trails[i].GetComponent<MeshFilter>().sharedMesh;
                    geometry.Remove(old);
                    Object.Destroy(old);
                    Object.Destroy(trails[i].gameObject);
                    trails[i] = null;
                }
                if (i >= mission.EchoCount) continue;
                var path = new DeckMesh();
                Point last = mission.Map.Entry;
                for (int tick = 1; tick < Mission.Limit; tick++)
                {
                    Point p = mission.EchoAt(i,tick);
                    if (last.Near(p,1000)) continue;
                    path.Disc(p.X/100f,p.Y/100f,.45f,1.15f,(i==0 ? Ice : Lilac)*.83f,6);
                    last = p;
                }
                trails[i] = Build(path,"Recorded route");
            }
            lastEchoCount = mission.EchoCount;
        }

        private static Vector4 LightPosition(Point p) => new Vector4(p.X / 100f, p.Y / 100f, 0, 0);

        public void Draw(Mission mission, float fraction, bool paused, Point previousPlayer)
        {
            float delta = paused ? 0 : Time.unscaledDeltaTime;
            animationTime += delta;
            UpdateTrails(mission);
            float bob = Mathf.Sin(animationTime * 3);
            float spin = animationTime * 60;
            int tick = mission.Tick, prior = Mathf.Max(0,tick-1);
            bool activePlay = mission.Phase == Phase.Playing;
            solid.SetVector("_Pilot",LightPosition(mission.Player));
            solid.SetVector("_Core",LightPosition(mission.HasCore ? mission.Player : map.Core));
            solid.SetVector("_Sentry",LightPosition(mission.DroneAt(tick)));
            solid.SetVector("_Sentry2",map.SecondPatrolY>0 ? LightPosition(mission.DroneAt(tick,true)) : new Vector4(-100,-100,0,0));
            solid.SetFloat("_IsOpen",mission.GateOpen ? 1 : 0);
            openLamps.gameObject.SetActive(mission.GateOpen);
            for (int i = 0; i < 2; i++)
            {
                active[i].gameObject.SetActive(mission.PlateActive(i));
                beacons[i].localRotation = Quaternion.Euler(0,(i == 0 ? 1 : -1)*spin,0);
                if (drones[i] == null) continue;
                var p = Vector3.Lerp(Ground(mission.DroneAt(prior,i==1)),Ground(mission.DroneAt(tick,i==1)),fraction);
                drones[i].localPosition = p + Vector3.up * (8 + bob*1.5f);
                rotors[i].localPosition = p;
                rotors[i].localRotation = Quaternion.Euler(0,spin*3,0);
            }
            dock.localRotation = Quaternion.Euler(0,-spin*.6f,0);
            gateLift = Mathf.MoveTowards(gateLift,mission.GateOpen ? 1 : 0,delta*6);
            gate.localPosition = GateCenter() - Vector3.up * (24 * gateLift);
            gate.gameObject.SetActive(gateLift < 1);
            if (platform != null) platform.localPosition = Ground(mission.FerryPosition,.6f);
            crystal.gameObject.SetActive(!mission.HasCore);
            coreAura.gameObject.SetActive(!mission.HasCore);
            crystal.localPosition = Ground(map.Core,25 + 3*bob);
            crystal.localRotation = Quaternion.Euler(0,spin*1.5f,0);
            coreAura.localPosition = Ground(map.Core,10);
            for (int i = 0; i < 3; i++)
            {
                bool visible = i <= mission.EchoCount && (i == 0 || activePlay || mission.Phase == Phase.Extracted);
                pilots[i].gameObject.SetActive(visible);
                shadows[i].gameObject.SetActive(visible);
                if (!visible) continue;
                Point from = i==0 ? previousPlayer : mission.EchoAt(i-1,prior);
                Point to = i==0 ? mission.Player : mission.EchoAt(i-1,tick);
                Vector3 feet = Vector3.Lerp(Ground(from),Ground(to),fraction);
                float lift = i==0 && mission.Riding ? 7 : 1.6f;
                shadows[i].localPosition = feet;
                Vector3 stride = Ground(to) - Ground(from);
                if (stride.sqrMagnitude > .001f && activePlay)
                    pilots[i].localRotation = Quaternion.LookRotation(-stride,Vector3.up);
                else if (tick == 0) pilots[i].localRotation = Quaternion.identity;
                pilots[i].localPosition = feet + Vector3.up * (lift + (stride.sqrMagnitude > .01f ? Mathf.Abs(Mathf.Sin(animationTime*13))*2 : .6f*bob));
            }
            cargo.gameObject.SetActive(mission.HasCore);
            cargo.localPosition = pilots[0].localPosition + Vector3.up * 37;
            cargo.localRotation = crystal.localRotation;
        }
    }
}
