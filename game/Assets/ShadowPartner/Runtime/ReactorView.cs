using UnityEngine;

namespace ShadowPartner
{
    public sealed class ReactorView : MonoBehaviour
    {
        private const float Width = 390, Height = 740;
        private static readonly Color Ink = new Color32(8, 15, 25, 255);
        private static readonly Color Deck = new Color32(17, 34, 49, 255);
        private static readonly Color Rail = new Color32(50, 76, 95, 255);
        private static readonly Color Pale = new Color32(229, 244, 249, 255);
        private static readonly Color Muted = new Color32(154, 186, 201, 255);
        private static readonly Color Amber = new Color32(255, 184, 103, 255);
        private static readonly Color Cyan = new Color32(97, 232, 244, 255);
        private static readonly Color Violet = new Color32(201, 161, 255, 255);
        private static readonly Color Lime = new Color32(186, 255, 131, 255);
        private static readonly Color Danger = new Color32(255, 110, 113, 255);

        private static readonly Rect DashButton = new Rect(242, 650, 118, 55);
        private static readonly Rect LockButton = new Rect(242, 590, 118, 48);
        private static readonly Rect PauseButton = new Rect(313, 26, 54, 39);
        private static readonly Vector2 StickCenter = new Vector2(83, 649);

        private readonly TickClock clock = new TickClock();
        private readonly ExampleRoute route = new ExampleRoute();
        private Mission mission;
        private AudioSource speaker;
        private AudioClip plateTone, gateTone, clearTone, hitTone, lockTone;
        private Texture2D disc;
        private bool paused, example, sound, haptics;
        private ActionBits queued;
        private int? touchOwner;
        private Vector2 stick, stickOrigin;
        private GUIStyle heading, text, small, button;
        private float demoDelay;
        private Point previousPlayer, previousDrone, previousEchoA, previousEchoB;

        private void Awake()
        {
            var camera = gameObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Ink;
            camera.orthographic = true;
            gameObject.AddComponent<AudioListener>();
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            TextAsset level = Resources.Load<TextAsset>("ReactorZero");
            mission = new Mission(JsonUtility.FromJson<Level>(level.text));
            sound = PlayerPrefs.GetInt("effects", 1) != 0;
            haptics = PlayerPrefs.GetInt("haptics", 1) != 0;
            speaker = gameObject.AddComponent<AudioSource>();
            plateTone = Tone(440, 0.09f);
            gateTone = Tone(580, 0.18f);
            clearTone = Tone(740, 0.32f);
            hitTone = Tone(120, 0.16f);
            lockTone = Tone(510, 0.14f);
            disc = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float distance = new Vector2(x - 31.5f, y - 31.5f).magnitude;
                disc.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(31.5f - distance)));
            }
            disc.Apply(false, true);
            CapturePoses();
        }

        private void OnDestroy()
        {
            Destroy(disc);
            Destroy(plateTone); Destroy(gateTone); Destroy(clearTone); Destroy(hitTone); Destroy(lockTone);
        }

        private static AudioClip Tone(float frequency, float duration)
        {
            const int rate = 22050;
            var samples = new float[Mathf.RoundToInt(rate * duration)];
            for (int i = 0; i < samples.Length; i++)
                samples[i] = Mathf.Sin(i * 2 * Mathf.PI * frequency / rate) *
                    Mathf.Min(1, i / 150f) * (1 - (float)i / samples.Length) * 0.22f;
            AudioClip clip = AudioClip.Create("Reactor feedback", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Feedback(AudioClip clip, bool vibrate = false)
        {
            if (sound) speaker.PlayOneShot(clip);
#if UNITY_ANDROID || UNITY_IOS
            if (vibrate && haptics && Application.isMobilePlatform) Handheld.Vibrate();
#endif
        }

        private void ClearInput()
        {
            touchOwner = null;
            stick = Vector2.zero;
            queued = ActionBits.None;
        }

        private void Suspend()
        {
            if (mission != null && mission.Phase == Phase.Playing) paused = true;
            clock.Clear();
            ClearInput();
        }

        private void OnApplicationFocus(bool focused) { if (!focused) Suspend(); }
        private void OnApplicationPause(bool suspended) { if (suspended) Suspend(); }

        private void StartRun()
        {
            mission.StartSegment();
            route.Reset();
            paused = false;
            demoDelay = 0;
            clock.Clear();
            ClearInput();
            CapturePoses();
        }

        private void Restart(bool watch)
        {
            mission.RestartMission();
            example = watch;
            paused = false;
            clock.Clear();
            ClearInput();
            CapturePoses();
            if (watch) StartRun();
        }

        private void CapturePoses()
        {
            previousPlayer = mission.Player;
            previousDrone = mission.DroneAt(mission.Tick);
            if (mission.EchoCount > 0) previousEchoA = mission.EchoAt(0, mission.Tick);
            if (mission.EchoCount > 1) previousEchoB = mission.EchoAt(1, mission.Tick);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && mission.Phase == Phase.Playing)
            {
                if (paused) paused = false;
                else Suspend();
            }
            if (paused) return;
            if (mission.Phase != Phase.Playing)
            {
                if (Input.GetKeyDown(KeyCode.Return))
                {
                    if (mission.Phase == Phase.Extracted) Restart(false);
                    else StartRun();
                }
                if (example && (mission.Phase == Phase.Next || mission.Phase == Phase.Timeout))
                {
                    demoDelay += Time.unscaledDeltaTime;
                    if (demoDelay >= 0.95f) StartRun();
                }
                return;
            }

            if (!example)
            {
                ReadTouch();
                if (paused) return;
                if (Input.GetKeyDown(KeyCode.Space)) queued |= ActionBits.Dash;
                if (Input.GetKeyDown(KeyCode.Return) && mission.CanLock) queued |= ActionBits.Lock;
            }

            Vector2 direction = stick;
            if (!touchOwner.HasValue)
            {
                direction.x = Axis(KeyCode.D, KeyCode.RightArrow, KeyCode.A, KeyCode.LeftArrow);
                direction.y = Axis(KeyCode.S, KeyCode.DownArrow, KeyCode.W, KeyCode.UpArrow);
            }

            clock.Advance(Time.unscaledDeltaTime, () =>
            {
                var frame = example ? route.Next(mission) : new Frame(
                    Mathf.RoundToInt(direction.x * 127), Mathf.RoundToInt(direction.y * 127), queued);
                queued = ActionBits.None;
                bool gate = mission.GateOpen, core = mission.HasCore;
                bool a = mission.PlateActive(0), b = mission.PlateActive(1);
                int hits = mission.Hits;
                CapturePoses();
                mission.Step(frame);
                if (mission.Hits > hits)
                {
                    previousPlayer = mission.Player;
                    Feedback(hitTone, true);
                }
                else if (mission.Phase == Phase.Extracted)
                {
                    Feedback(clearTone, true);
                    Debug.Log($"Reactor Zero extracted: {mission.ActiveTicks} ticks, {mission.Hits} hits, digest {mission.Digest()}.");
                }
                else if (mission.Phase == Phase.Next) Feedback(lockTone, true);
                else if ((!gate && mission.GateOpen) || (!core && mission.HasCore)) Feedback(gateTone, true);
                else if (a != mission.PlateActive(0) || b != mission.PlateActive(1)) Feedback(plateTone);
                if (mission.Phase == Phase.Playing) return true;
                ClearInput();
                return false;
            });
        }

        private static int Axis(KeyCode forward, KeyCode alternate, KeyCode back, KeyCode reverse)
        {
            return (Input.GetKey(forward) || Input.GetKey(alternate) ? 1 : 0) -
                   (Input.GetKey(back) || Input.GetKey(reverse) ? 1 : 0);
        }

        private Rect Viewport()
        {
            Rect safe = Screen.safeArea;
            float top = Screen.height - safe.yMax;
            float scale = Mathf.Min(safe.width / Width, safe.height / Height);
            return new Rect(safe.x + (safe.width - Width * scale) * 0.5f,
                top + (safe.height - Height * scale) * 0.5f, Width * scale, Height * scale);
        }

        private void ReadTouch()
        {
            Rect viewport = Viewport();
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                var p = new Vector2(touch.position.x - viewport.x,
                    Screen.height - touch.position.y - viewport.y) / (viewport.width / Width);
                if (touch.phase == TouchPhase.Began)
                {
                    if (PauseButton.Contains(p)) { Suspend(); return; }
                    if (DashButton.Contains(p)) queued |= ActionBits.Dash;
                    if (mission.CanLock && LockButton.Contains(p)) queued |= ActionBits.Lock;
                    if (!touchOwner.HasValue && new Rect(13, 581, 155, 145).Contains(p))
                    {
                        touchOwner = touch.fingerId;
                        stickOrigin = p;
                        stick = Vector2.zero;
                    }
                }
                if (touchOwner != touch.fingerId) continue;
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    touchOwner = null;
                    stick = Vector2.zero;
                }
                else stick = Vector2.ClampMagnitude((p - stickOrigin) / 35, 1);
            }
        }

        private void OnGUI()
        {
            InitializeStyles();
            Rect viewport = Viewport();
            float scale = viewport.width / Width;
            GUI.matrix = Matrix4x4.TRS(new Vector3(viewport.x, viewport.y, 0), Quaternion.identity,
                new Vector3(scale, scale, 1));
            Draw(new Rect(0, 0, Width, Height), Ink);
            DrawHud();
            DrawRoom();
            DrawControls();
            if (paused || mission.Phase != Phase.Playing) DrawOverlay();
        }

        private void InitializeStyles()
        {
            if (heading != null) return;
            heading = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
            text = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            small = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold };
            button = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            foreach (GUIStyle style in new[] { heading, text, small, button })
            {
                style.normal.textColor = Color.white;
                style.hover.textColor = Color.white;
                style.active.textColor = Color.white;
                style.focused.textColor = Color.white;
            }
        }

        private void DrawHud()
        {
            Label(new Rect(22, 15, 245, 21), "SHADOW PARTNER", Cyan, small);
            Label(new Rect(20, 35, 270, 39), "Reactor Zero", Pale, heading);
            Label(new Rect(22, 78, 280, 25), Objective(), Pale, text);
            float remaining = (Mission.Limit - mission.Tick) / (float)Mission.Limit;
            Label(new Rect(307, 78, 64, 24), $"{remaining * 20:00.0}s", remaining <= .2f ? Danger : Amber, text);
            Draw(new Rect(23, 106, 344, 3), Rail);
            Draw(new Rect(23, 106, 344 * remaining, 3), Amber);
            Label(new Rect(22, 115, 180, 21), EchoStatus(0), Cyan, small);
            Label(new Rect(190, 115, 180, 21), EchoStatus(1), Violet, small);
        }

        private string Objective()
        {
            if (mission.Run == 1) return "RUN 1 / Reach Plate A and lock";
            if (mission.Run == 2) return "RUN 2 / Reach Plate B and lock";
            return mission.HasCore ? "RUN 3 / Return to extraction" : "RUN 3 / Recover the reactor core";
        }

        private string EchoStatus(int index)
        {
            string status = mission.EchoCount <= index ? "unrecorded" :
                mission.EchoAt(index, mission.Tick).Near(mission.Map.Plates[index], Mission.PlateRadius)
                    ? $"holding {(index == 0 ? "A" : "B")}" : "replaying";
            return $"ECHO {index + 1} / {status}";
        }

        private void DrawRoom()
        {
            Draw(new Rect(24, 138, 342, 416), Rail);
            Draw(new Rect(27, 141, 336, 410), Deck);
            Box bounds = mission.Map.Bounds;
            for (int x = bounds.X; x <= bounds.Right; x += 2200)
                Draw(new Rect(x / (float)Level.Unit, 143, 1, 405), new Color32(24, 45, 61, 255));
            for (int y = bounds.Y; y <= bounds.Bottom; y += 2200)
                Draw(new Rect(28, y / (float)Level.Unit, 334, 1), new Color32(24, 45, 61, 255));

            foreach (Box wall in mission.Map.Walls)
            {
                Rect r = ToRect(wall);
                Draw(r, Ink);
                Draw(new Rect(r.x, r.y, r.width, 3), Rail);
                for (float x = r.x + 6; x + 12 < r.xMax; x += 16)
                    Draw(new Rect(x, r.center.y, 9, 2), Rail);
            }
            Rect gate = ToRect(mission.Map.Gate);
            Color gateColor = mission.GateOpen ? Lime : Danger;
            if (!mission.GateOpen) Draw(gate, new Color32(75, 36, 45, 255));
            Draw(new Rect(gate.x, gate.y, gate.width, 2), gateColor);
            Draw(new Rect(gate.x, gate.yMax - 2, gate.width, 2), gateColor);
            Label(new Rect(gate.x + 8, gate.y + 4, gate.width - 8, 19),
                mission.GateOpen ? "GATE OPEN" : "GATE LOCKED", gateColor, small);

            Marker(mission.Map.Entry, 25, Lime, "EXIT", false);
            if (!mission.HasCore) Marker(mission.Map.Core, 17, Lime, "CORE", true);
            Marker(mission.Map.Plates[0], 22, Cyan, "A", mission.PlateActive(0));
            Marker(mission.Map.Plates[1], 22, Violet, "B", mission.PlateActive(1));
            Draw(new Rect(mission.Map.PatrolLeft / (float)Level.Unit, mission.Map.PatrolY / (float)Level.Unit,
                (mission.Map.PatrolRight - mission.Map.PatrolLeft) / (float)Level.Unit, 1), Danger * .65f);

            float blend = mission.Phase == Phase.Playing && !paused ? (float)clock.Fraction : 1;
            Actor(Vector2.Lerp(ToVector(previousDrone), ToVector(mission.DroneAt(mission.Tick)), blend), Danger, "!");
            if (mission.EchoCount > 0)
                Actor(Vector2.Lerp(ToVector(previousEchoA), ToVector(mission.EchoAt(0, mission.Tick)), blend), Cyan, "1");
            if (mission.EchoCount > 1)
                Actor(Vector2.Lerp(ToVector(previousEchoB), ToVector(mission.EchoAt(1, mission.Tick)), blend), Violet, "2");
            Actor(Vector2.Lerp(ToVector(previousPlayer), ToVector(mission.Player), blend), Amber, mission.HasCore ? "+" : "");
        }

        private void DrawControls()
        {
            if (paused || mission.Phase != Phase.Playing) return;
            if (example)
            {
                if (Button(new Rect(116, 620, 158, 50), "Stop example", Amber)) Restart(false);
                return;
            }

            // Active-play controls are claimed on touch-down. Suppress duplicate simulated mouse clicks.
            bool mobile = Application.isMobilePlatform;
            if (Button(PauseButton, "II", Muted, !mobile)) Suspend();
            if (Button(DashButton, mission.Cooldown > 0 ? $"Dash  {mission.Cooldown / 30f:0.0}s" : "Dash",
                mission.Cooldown > 0 ? Muted : Amber, !mobile)) queued |= ActionBits.Dash;
            if (mission.CanLock && Button(LockButton, "Lock run", mission.Run == 1 ? Cyan : Violet, !mobile))
                queued |= ActionBits.Lock;

            Vector2 origin = touchOwner.HasValue ? stickOrigin : StickCenter;
            Circle(origin, 48, Rail);
            Circle(origin, 45, Deck);
            Circle(origin + stick * 32, 15, Muted);
            Label(new Rect(54, 705, 100, 25), "MOVE", Muted, small);
        }

        private void DrawOverlay()
        {
            Draw(new Rect(0, 0, Width, Height), new Color(0, 0, 0, .66f));
            Draw(new Rect(24, 193, 342, 342), Rail);
            Draw(new Rect(25, 194, 340, 340), Ink);

            string title = "Mission briefing";
            string detail = "1. Reach Plate A and lock your route.\n2. Record a route to Plate B while Echo 1 repeats.\n3. Both echoes open the gate. Take the core and return to extraction.";
            string primary = "Start mission";
            if (paused) { title = "Paused"; detail = "The run timer is stopped."; primary = "Resume"; }
            else if (mission.Phase == Phase.Next)
            {
                title = $"Echo {mission.EchoCount} recorded";
                detail = mission.EchoCount == 1 ? "Reach Plate B on the next run. Echo 1 will hold Plate A."
                    : "Both echoes repeat from entry. Wait for the gate, recover the core, then return here.";
                primary = "Start next run";
            }
            else if (mission.Phase == Phase.Timeout)
            {
                title = "Run timed out";
                detail = "Retry this run. Previously locked echoes are still available.";
                primary = "Retry run";
            }
            else if (mission.Phase == Phase.Extracted)
            {
                title = example ? "Example extracted" : "Core extracted";
                detail = $"Active time   {mission.ActiveTicks / 30f:0.00}s\nDrone hits   {mission.Hits}";
                primary = "Play again";
            }

            Label(new Rect(43, 209, 302, 43), title, Pale, heading);
            Label(new Rect(45, 265, 301, 92), detail, Muted, text);
            if (Button(new Rect(45, 359, 300, 45), primary, Amber))
            {
                if (paused) paused = false;
                else if (mission.Phase == Phase.Extracted) Restart(false);
                else StartRun();
                return;
            }
            if (mission.Phase == Phase.Briefing)
            {
                if (Button(new Rect(45, 412, 300, 39), "Watch example", Cyan)) Restart(true);
            }
            else if (paused)
            {
                if (Button(new Rect(45, 412, 146, 39), "Retry run", Muted)) StartRun();
                if (Button(new Rect(199, 412, 146, 39), "Restart mission", Muted)) Restart(false);
            }
            else if (mission.Phase != Phase.Extracted)
            {
                if (Button(new Rect(45, 412, 300, 39), "Restart mission", Muted)) Restart(false);
            }
            if (Button(new Rect(45, 471, 146, 39), sound ? "Sound on" : "Sound off", Muted))
            {
                sound = !sound;
                PlayerPrefs.SetInt("effects", sound ? 1 : 0);
                PlayerPrefs.Save();
            }
            if (Button(new Rect(199, 471, 146, 39), haptics ? "Haptics on" : "Haptics off", Muted))
            {
                haptics = !haptics;
                PlayerPrefs.SetInt("haptics", haptics ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        private void Marker(Point p, float radius, Color color, string label, bool active)
        {
            Vector2 position = ToVector(p);
            Circle(position, radius, color);
            Circle(position, radius - 2, active ? Color.Lerp(Deck, color, .35f) : Deck);
            float width = label.Length > 1 ? 32 : 12;
            Label(new Rect(position.x - width / 2, position.y - 9, width + 8, 20), label, color, small);
        }

        private void Actor(Vector2 p, Color color, string label)
        {
            Circle(p, 13, Ink);
            Circle(p, 10, color);
            Label(new Rect(p.x - 6, p.y - 9, 18, 20), label, Ink, small);
        }

        private void Circle(Vector2 p, float r, Color color) =>
            Draw(new Rect(p.x - r, p.y - r, 2 * r, 2 * r), color, disc);

        private static Rect ToRect(Box b) =>
            new Rect(b.X / (float)Level.Unit, b.Y / (float)Level.Unit, (b.Right - b.X) / (float)Level.Unit, (b.Bottom - b.Y) / (float)Level.Unit);
        private static Vector2 ToVector(Point p) => new Vector2(p.X / (float)Level.Unit, p.Y / (float)Level.Unit);

        private static void Draw(Rect r, Color color, Texture texture = null)
        {
            GUI.color = color;
            GUI.DrawTexture(r, texture ?? Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private static void Label(Rect r, string message, Color color, GUIStyle style)
        {
            GUI.contentColor = color;
            GUI.Label(r, message, style);
            GUI.contentColor = Color.white;
        }

        private bool Button(Rect r, string message, Color color, bool interactive = true)
        {
            Draw(r, color);
            Draw(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), Deck);
            if (!interactive)
            {
                var centered = new Rect(r.x + 10, r.y + r.height / 2 - 10, r.width - 10, 24);
                Label(centered, message, color, small);
                return false;
            }
            GUI.contentColor = color;
            bool pressed = GUI.Button(r, message, button);
            GUI.contentColor = Color.white;
            return pressed;
        }
    }
}
