using UnityEngine;

namespace EchoHeist.Prototype
{
    public sealed partial class ReactorView
    {
        private static readonly Color Sun = new Color32(255, 191, 69, 255);
        private static readonly Color Panel = new Color32(15, 29, 49, 255);
        private static readonly Color Edge = new Color32(56, 80, 105, 255);
        private static readonly Color Shade = new Color32(6, 14, 28, 232);
        private Texture2D star;

        private void OnGUI()
        {
            if (heading == null) InitializeHud();
            Rect viewport = Viewport();
            float zoom = viewport.width / Width;
            GUI.matrix = Matrix4x4.TRS(viewport.position, Quaternion.identity, new Vector3(zoom,zoom,1));
            if (choosing) { LevelMenu(); return; }
            bool briefing = mission.Phase == Phase.Briefing;
            if (briefing) TitleBar();
            else Instruments();
            WorldLabels(viewport);
            if (paused) PauseMenu();
            else if (briefing) LaunchMenu();
            else if (mission.Phase == Phase.Playing) Controls();
            else if (mission.Phase == Phase.Extracted) Results();
            else BetweenRuns();
        }

        private void InitializeHud()
        {
            var big = Resources.Load<Font>("BarlowCondensed-Bold");
            var regular = Resources.Load<Font>("Barlow-SemiBold");
            heading = Style(big, 36);
            button = Style(big, 21);
            text = Style(regular, 15);
            small = Style(regular, 12);
            star = new Texture2D(64,64,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
            for (int y=0; y<64; y++)
            for (int x=0; x<64; x++)
            {
                Vector2 p = new Vector2(x-31.5f, y-31.5f);
                float angle = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(p.x,p.y) + Mathf.PI/5,2*Mathf.PI/5)-Mathf.PI/5);
                float edge = p.magnitude * (Mathf.Cos(angle) + 1.92f*Mathf.Sin(angle));
                star.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(32 - edge)));
            }
            star.Apply(false,true);
        }

        private static GUIStyle Style(Font font, int size)
        {
            var style = new GUIStyle { font = font, fontSize = size, clipping = TextClipping.Clip };
            style.normal.textColor = Color.white;
            return style;
        }

        private static void Fill(Rect r, Color color, float radius = 0)
        {
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);
        }

        private static void Label(Rect r, string value, Color color, GUIStyle style,
            TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            style.alignment = anchor;
            GUI.contentColor = color;
            GUI.Label(r,value,style);
            GUI.contentColor = Color.white;
        }

        private static void Center(Rect r, string value, Color color, GUIStyle style) =>
            Label(r,value,color,style,TextAnchor.MiddleCenter);

        private static void Right(Rect r, string value, Color color, GUIStyle style) =>
            Label(r,value,color,style,TextAnchor.MiddleRight);

        private void Star(float x, float y, float size, bool lit)
        {
            GUI.color = lit ? Sun : Edge;
            GUI.DrawTexture(new Rect(x,y,size,size),star);
            GUI.color = Color.white;
        }

        private void Stars(float x, float y, float size, int count)
        {
            for (int i=0; i<3; i++) Star(x+i*(size+2), y, size, i < count);
        }

        private static void Line(Vector2 start, Vector2 end, float weight, Color color)
        {
            Matrix4x4 before = GUI.matrix;
            Vector2 d = end - start;
            var rotation = Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
            GUI.matrix = before * Matrix4x4.TRS(start,rotation,Vector3.one);
            Fill(new Rect(0,-weight/2,d.magnitude,weight),color);
            GUI.matrix = before;
        }

        private static void Arrow(float x, float y, Color color)
        {
            Line(new Vector2(x-5,y-6),new Vector2(x+1,y+1),2.5f,color);
            Line(new Vector2(x-5,y+6),new Vector2(x+1,y-1),2.5f,color);
        }

        private bool ActionButton(Rect r, string message, Color color, bool primary = false, bool interactive = true)
        {
            bool down = interactive && Input.GetMouseButton(0) && r.Contains(Event.current.mousePosition);
            Color background = primary ? color : Panel;
            Fill(r, primary ? color*.7f : Edge, 12);
            Fill(new Rect(r.x+1,r.y+1,r.width-2,r.height-(primary?4:2)),down ? Color.Lerp(background,Color.white,.16f) : background,11);
            Center(new Rect(r.x,r.y-1,r.width,r.height),message,primary ? Ink : color,primary ? button : text);
            if (primary && r.width > 200) Arrow(r.xMax-26,r.center.y-1,Ink);
            return interactive && GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        private void Brand()
        {
            for (int i = 0; i < 3; i++)
                Line(new Vector2(23+i*6,29),new Vector2(29+i*6,17),4,i==0?Cyan:i==1?Violet:Sun);
            Label(new Rect(52,10,190,26),"S H A D O W   P A R T N E R",Muted,small);
        }

        private void TitleBar()
        {
            Brand();
            int total = 0;
            foreach (Record record in records) total += record.Points;
            Right(new Rect(229,10,137,26),$"{total:N0}  PTS",Sun,text);
            Label(new Rect(22,33,286,48),Current.Name.ToUpperInvariant(),Pale,heading);
            Right(new Rect(310,37,57,44),$"{selected+1:00} / 10",Cyan,text);
            Stars(23,87,17,records[selected].Stars);
            Label(new Rect(90,82,157,26),$"PAR   {Current.ParSeconds}s",Muted,small);
            var recordHere = records[selected];
            string best = recordHere.FastestTicks > 0 ? $"BEST   {recordHere.FastestTicks/30f:0.00}s" : "NO TIME YET";
            Right(new Rect(211,82,155,26),best,Muted,small);
        }

        private void LaunchMenu()
        {
            Center(new Rect(9,579,372,29),Current.Hint,Pale,text);
            if (ActionButton(new Rect(23,615,344,55),"START MISSION",Sun,true)) StartRun();
            if (ActionButton(new Rect(23,680,132,43),"Levels",Pale)) choosing = true;
            if (ActionButton(new Rect(165,680,202,43),"Watch example",Cyan)) Restart(true);
        }

        private string Goal()
        {
            if (mission.Run == 1) return "LOCK PLATE A";
            if (mission.Run == 2) return "LOCK PLATE B";
            if (mission.HasCore) return "RETURN TO EXIT";
            if (mission.Map.Ferry && mission.FerryTravel < Mission.CrossingTicks) return "RIDE THE FERRY";
            return "TAKE THE CORE";
        }

        private void Instruments()
        {
            string mode = example ? "EXAMPLE" : playback != null ? "REPLAY" : Current.Name.ToUpperInvariant();
            Label(new Rect(23,8,210,25),$"{selected+1:00}   /   {mode}",Muted,small);
            Right(new Rect(208,8,99,25),Watching ? "PRACTICE" : $"{mission.Points:N0} PTS",Sun,small);
            Label(new Rect(23,32,245,32),$"{mission.Run} / 3    {Goal()}",Pale,button);
            float time = (Mission.Limit-mission.Tick) / (float)Mission.Rate;
            Right(new Rect(240,31,67,32),$"{time:0.0}s",time<4?Danger:Sun,button);
            Fill(new Rect(23,71,344,4),Edge,2);
            if (time>0) Fill(new Rect(23,71,344*time/20,4),time<4?Danger:Sun,2);
            for (int i=0;i<2;i++)
            {
                string state;
                if (mission.EchoCount <= i) state = mission.Run == i+1 ? "RECORDING" : "WAITING";
                else state = mission.EchoAt(i,mission.Tick).Near(mission.Map.Plates[i],Mission.PlateRadius)
                    ? (i == 0 ? "ON A" : "ON B") : "REPLAYING";
                float x = 23+i*180;
                Color accent = i==0 ? Cyan : Violet;
                Fill(new Rect(x,87,4,12),accent,1);
                if (i==1) Fill(new Rect(x+6,87,4,12),accent,1);
                Label(new Rect(x+15,79,155,26),$"ECHO {i+1}   {state}",accent,small);
            }
        }

        private void WorldLabels(Rect viewport)
        {
            for (int i=0;i<2;i++)
            {
                Vector2 p = stage.LabelPosition(mission.Map.Plates[i],3,viewport);
                bool occupied = mission.PlateActive(i);
                Color tint = i==0?Cyan:Violet;
                if (occupied) p.x += p.x < 195 ? 26 : -26;
                Center(new Rect(p.x-12,p.y-15,24,30),i==0?"A":"B",tint,button);
            }
            if (mission.Phase == Phase.Briefing) return;
            Box g = mission.Map.Gate;
            Vector2 gate = stage.LabelPosition(new Point((g.X+g.Right)/2,g.Y),33,viewport);
            string label = mission.GateOpen ? "OPEN" : "LOCKED";
            if (mission.Map.Ferry) label = mission.GateOpen ? "BOARD" : "FERRY";
            if (mission.Map.PulsePeriod != 0 && mission.EchoCount == 2 && mission.PlateActive(0) && mission.PlateActive(1))
            {
                int half = mission.Map.PulsePeriod/2;
                label = $"{label}  {(half-mission.Tick%half)/30f:0.0}";
            }
            float w = label.Length > 6 ? 84 : 56;
            Fill(new Rect(gate.x-w/2,gate.y-7,w,18),Shade,6);
            Center(new Rect(gate.x-w/2,gate.y-8,w,19),label,mission.GateOpen ? Lime : Danger,small);
            if (mission.Run == 3 && mission.HasCore)
            {
                Vector2 exit = stage.LabelPosition(mission.Map.Entry,4,viewport);
                Center(new Rect(exit.x-32,exit.y-12,64,24),"EXIT",Sun,small);
            }
        }

        private void Controls()
        {
            if (Watching)
            {
                Center(new Rect(20,595,350,28),Current.Hint,Muted,text);
                if (ActionButton(new Rect(90,645,210,50),example?"Stop example":"Exit replay",Pale)) Restart(false);
                return;
            }
            bool desktop = !Application.isMobilePlatform && Input.touchCount == 0;
            Fill(PauseButton,Panel,11);
            Fill(new Rect(337,29,4,16),Pale,2);
            Fill(new Rect(346,29,4,16),Pale,2);
            if (desktop && GUI.Button(PauseButton,GUIContent.none,GUIStyle.none)) Suspend();
            var origin = touchOwner.HasValue ? stickOrigin : StickCenter;
            Circle(origin,52,Edge);
            Circle(origin,50,Panel);
            Circle(origin,34,GraphiteBlue);
            Circle(origin+stick*32,20,Muted);
            Circle(origin+stick*32,16,Pale);
            Center(new Rect(27,704,112,22),"M O V E",Muted,small);
            bool ready = mission.Cooldown == 0;
            if (ActionButton(DashButton,ready ? "DASH" : $"{mission.Cooldown/30f:0.0}s",ready?Sun:Muted,true,desktop))
                queued |= ActionBits.Dash;
            if (mission.CanLock)
            {
                if (ActionButton(LockButton,"LOCK RUN", mission.Run==1 ? Cyan : Violet,true,desktop))
                    queued |= ActionBits.Lock;
            }
            else
            {
                string hint = mission.Run < 3 ? "Stand on " + (mission.Run==1?"A":"B") + " to lock" :
                    mission.HasCore ? "Back to the exit" : "Follow the echoes";
                Right(new Rect(186,597,181,38),hint,Muted,text);
            }
            if (hitFlash > 0)
            {
                Fill(new Rect(100,476,190,37),Shade,10);
                Center(new Rect(100,476,190,37),"DRONE HIT   /   RESET",Danger,text);
            }
        }

        private static readonly Color GraphiteBlue = new Color32(34,55,78,255);
        private void Circle(Vector2 p, float radius, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(p.x-radius,p.y-radius,radius*2,radius*2),disc);
            GUI.color = Color.white;
        }

        private static void Sheet(float top, float height)
        {
            Fill(new Rect(-500,-500,1390,1740),new Color(.01f,.028f,.072f,.73f));
            Fill(new Rect(18,top,354,height),Edge,21);
            Fill(new Rect(19,top+1,352,height-2),Ink,20);
        }

        private void PauseMenu()
        {
            Sheet(177,379);
            Center(new Rect(30,195,330,52),"PAUSED",Pale,heading);
            Center(new Rect(30,245,330,24),"Run timer stopped",Muted,text);
            if (ActionButton(new Rect(38,290,314,51),"RESUME",Sun,true)) paused = false;
            if (!Watching && ActionButton(new Rect(38,351,152,44),"Retry run",Pale)) StartRun();
            if (ActionButton(new Rect(Watching?38:200,351,Watching?314:152,44),Watching?"Stop playback":"Restart",Pale))
                Restart(false);
            bool browser = Application.platform == RuntimePlatform.WebGLPlayer;
            if (ActionButton(new Rect(38,405,browser?314:152,44),
                plateTone == null ? "Audio unavailable" : sound ? "Sound on" : "Sound off",
                plateTone == null ? Muted : Cyan, false, plateTone != null))
            {
                sound = !sound;
                PlayerPrefs.SetInt("effects",sound?1:0);
                PlayerPrefs.Save();
            }
            if (!browser && ActionButton(new Rect(200,405,152,44),haptics?"Haptics on":"Haptics off",Violet))
            {
                haptics = !haptics;
                PlayerPrefs.SetInt("haptics",haptics?1:0);
                PlayerPrefs.Save();
            }
            if (ActionButton(new Rect(38,473,314,48),"Levels",Pale)) choosing = true;
        }

        private void BetweenRuns()
        {
            bool timeout = mission.Phase == Phase.Timeout;
            Color tint = timeout ? Danger : mission.EchoCount == 1 ? Cyan : Violet;
            string title = timeout ? "TIME EXPIRED" : $"ECHO {mission.EchoCount} RECORDED";
            string next = timeout ? "Your earlier echoes are safe." : mission.EchoCount == 1 ?
                "Lock B while Echo 1 repeats your route." : "Take the core and bring it back to entry.";
            Center(new Rect(10,567,370,38),title,tint,button);
            Center(new Rect(10,598,370,28),next,Pale,text);
            if (Watching)
            {
                if (ActionButton(new Rect(84,653,222,48),"Stop playback",Muted)) Restart(false);
                return;
            }
            if (ActionButton(new Rect(23,635,344,49),timeout?"RETRY RUN":$"START RUN {mission.Run+1}",Sun,true)) Advance();
            if (ActionButton(new Rect(81,690,228,41),"Restart mission",Muted)) Restart(false);
        }

        private void Results()
        {
            Sheet(136,468);
            bool assisted = Watching;
            string name = example ? "EXAMPLE COMPLETE" : playback != null ? "REPLAY COMPLETE" :
                selected == chambers.Length-1 && System.Array.TrueForAll(records, r => r.Stars > 0)
                    ? "CAMPAIGN CLEAR" : "CORE EXTRACTED";
            Center(new Rect(32,154,326,47),name,Pale,heading);
            Stars(142,211,34,Current.Stars(mission));
            Center(new Rect(36,253,318,49),$"{mission.Points:N0} PTS",Sun,heading);
            Center(new Rect(32,300,326,24),assisted ? "Practice only    /    No points saved" :
                newBest ? "NEW PERSONAL BEST" : $"BEST     {records[selected].Points:N0} PTS",Cyan,small);
            Center(new Rect(32,330,326,26),$"{mission.ActiveTicks/30f:0.00}s   /   Par {Current.ParSeconds}s   /   {mission.Hits} hits",Pale,text);
            Center(new Rect(27,362,336,24),$"Clear  2,000     Time  +{mission.TimeBonus}     Clean  +{mission.CleanBonus}",Muted,small);
            if (ActionButton(new Rect(38,409,314,54),assisted ? "BACK TO MISSION" :
                selected+1 == chambers.Length ? "VIEW CAMPAIGN" : "NEXT LEVEL",Sun,true)) { Advance(); return; }
            if (!assisted)
            {
                if (ActionButton(new Rect(38,473,152,44),"Play again",Pale)) Restart(false);
                if (ActionButton(new Rect(200,473,152,44),"Watch replay",Pale)) WatchReplay();
            }
            if (ActionButton(new Rect(38,assisted?479:530,314,44),"Levels",Muted)) { Restart(false); choosing = true; }
        }

        private void LevelMenu()
        {
            int stars = 0, points = 0;
            foreach (var record in records) { stars += record.Stars; points += record.Points; }
            Fill(new Rect(-500,-500,1390,1740),Shade);
            Label(new Rect(23,17,185,48),"CAMPAIGN",Pale,heading);
            Right(new Rect(205,20,161,40),$"{points:N0} PTS",Sun,button);
            Label(new Rect(23,63,202,28),"Best score per level",Muted,text);
            Star(286,65,19,true);
            Right(new Rect(303,59,61,30),$"{stars} / 30",Pale,text);
            for (int i=0;i<chambers.Length;i++)
            {
                Rect row = new Rect(22,104+i*56,346,51);
                bool open = CanSelect(i);
                float y = row.y;
                Fill(row,i==selected ? Cyan : Edge,11);
                Fill(new Rect(23,y+1,344,49),open ? Panel : Ink,10);
                Center(new Rect(28,y,38,50),$"{i+1:00}",open?Cyan:Edge,button);
                Label(new Rect(74,y,177,49),chambers[i].Name,open ? Pale : Muted,text);
                if (!open) Right(new Rect(249,y,100,49),"LOCKED",Muted,small);
                else
                {
                    if (records[i].Stars == 0) Right(new Rect(236,y,94,49),"PLAY",Sun,small);
                    else
                    {
                        Stars(270,y+6,16,records[i].Stars);
                        Right(new Rect(235,y+22,85,22),$"{records[i].Points:N0} pts",Muted,small);
                    }
                    Arrow(348,y+24,Cyan);
                    if (GUI.Button(row,GUIContent.none,GUIStyle.none)) { SelectChamber(i); return; }
                }
            }
            if (ActionButton(new Rect(23,677,344,45),"Back",Pale)) choosing = false;
        }
    }
}
