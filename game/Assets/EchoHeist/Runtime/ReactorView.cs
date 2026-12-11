using UnityEngine;

namespace EchoHeist.Prototype
{
    public sealed partial class ReactorView : MonoBehaviour
    {
        private const float Width = 390, Height = 740;
        private static readonly Color Ink = new Color32(8, 15, 25, 255);
        private static readonly Color Pale = new Color32(229, 244, 249, 255);
        private static readonly Color Muted = new Color32(154, 186, 201, 255);
        private static readonly Color Cyan = new Color32(97, 232, 244, 255);
        private static readonly Color Violet = new Color32(201, 161, 255, 255);
        private static readonly Color Lime = new Color32(186, 255, 131, 255);
        private static readonly Color Danger = new Color32(255, 110, 113, 255);

        private static readonly Rect StickZone = new Rect(10, 580, 180, 148);
        private static readonly Rect DashButton = new Rect(239, 653, 128, 60);
        private static readonly Rect LockButton = new Rect(239, 592, 128, 49);
        private static readonly Rect PauseButton = new Rect(319, 14, 49, 45);
        private static readonly Vector2 StickCenter = new Vector2(83, 649);

        private readonly TickClock clock = new TickClock();
        private ExampleRoute route;
        private ReactorStage stage;
        private Camera gameCamera;
        private Chamber[] chambers;
        private Record[] records;
        private int selected, unlocked;
        private bool choosing, newBest;
        private Replay lastReplay, playback;
        private int playbackSegment;
        private float hitFlash;
        private bool Watching => example || playback != null;
        private Chamber Current => chambers[selected];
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
        private Point previousPlayer;

        private void Awake()
        {
            gameCamera = gameObject.AddComponent<Camera>();
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            gameCamera.backgroundColor = Ink;
            QualitySettings.antiAliasing = 4;
            gameCamera.allowMSAA = true;
            gameObject.AddComponent<AudioListener>();
            Application.targetFrameRate = 60;
            if (Application.platform != RuntimePlatform.WebGLPlayer)
                Screen.orientation = ScreenOrientation.Portrait;
            TextAsset level = Resources.Load<TextAsset>("ReactorZero");
            chambers = Campaign.Create(JsonUtility.FromJson<Level>(level.text));
            records = new Record[chambers.Length];
            for (int i = 0; i < records.Length; i++)
            {
                string saved = PlayerPrefs.GetString(RecordKey(i), "");
                records[i] = string.IsNullOrEmpty(saved) ? new Record() : JsonUtility.FromJson<Record>(saved);
                if (i == unlocked && records[i].Stars > 0 && i + 1 < chambers.Length) unlocked++;
            }
            SelectChamber(unlocked);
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
            stage?.Dispose();
            Destroy(star);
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
            // WebKit can expose a zero-length clip when Web Audio is unavailable.
            // A blocked feedback sound must never interrupt scene initialization.
            if (clip == null || clip.samples == 0 || !clip.SetData(samples, 0))
            {
                if (clip != null) Destroy(clip);
                return null;
            }
            return clip;
        }

        private void Feedback(AudioClip clip, bool vibrate = false)
        {
            if (sound && clip != null) speaker.PlayOneShot(clip);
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

#if UNITY_WEBGL && !UNITY_EDITOR
        // The browser can rotate or hide the page without a Unity focus event.
        [UnityEngine.Scripting.Preserve]
        public void SuspendBrowserGame() => Suspend();
#endif

        private string RecordKey(int index) => "campaign.v1." + chambers[index].Map.Id;

        private bool CanSelect(int index) => index >= 0 && index < chambers.Length &&
            (index <= unlocked || Application.platform == RuntimePlatform.WebGLPlayer);

        private void SelectChamber(int next)
        {
            if (!CanSelect(next)) return;
            selected = next;
            choosing = false;
            lastReplay = null;
            stage?.Dispose();
            stage = new ReactorStage(gameCamera, Current.Map, selected);
            mission = new Mission(Current.Map);
            route = new ExampleRoute(Current);
            Restart(false);
        }

        private void Complete()
        {
            if (Watching) return;
            lastReplay = mission.Export();
            var record = records[selected];
            newBest = mission.Points > record.Points;
            record.Submit(Current, mission, false);
            PlayerPrefs.SetString(RecordKey(selected), JsonUtility.ToJson(record));
            PlayerPrefs.Save();
            unlocked = Mathf.Max(unlocked, Mathf.Min(selected + 1, chambers.Length - 1));
        }

        private void WatchReplay()
        {
            if (lastReplay == null) return;
            Restart(false);
            playback = lastReplay;
            StartRun();
        }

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
            playback = null;
            playbackSegment = 0;
            hitFlash = 0;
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
        }

        private void LateUpdate()
        {
            stage.FrameCamera(Viewport());
            float fraction = mission.Phase == Phase.Playing && !paused ? (float)clock.Fraction : 1;
            stage.Draw(mission, fraction, paused || choosing, previousPlayer);
            hitFlash = Mathf.Max(0, hitFlash - Time.unscaledDeltaTime);
        }

        private void Advance()
        {
            if (paused) { paused = false; return; }
            if (mission.Phase == Phase.Extracted)
            {
                if (Watching) Restart(false);
                else if (selected + 1 < chambers.Length) SelectChamber(selected + 1);
                else { Restart(false); choosing = true; }
                return;
            }
            if (playback != null) playbackSegment++;
            StartRun();
        }

        private void Update()
        {
            if (choosing)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) choosing = false;
                return;
            }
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
                    Advance();
                    return;
                }
                if (Watching && (mission.Phase == Phase.Next || mission.Phase == Phase.Timeout))
                {
                    demoDelay += Time.unscaledDeltaTime;
                    if (demoDelay >= 0.95f) Advance();
                }
                return;
            }

            if (!Watching)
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
                Frame frame;
                if (playback != null)
                {
                    Segment segment = playback.Runs[playbackSegment];
                    if (segment.Retried && segment.Frames.Length == mission.Tick)
                    {
                        Advance();
                        return false;
                    }
                    frame = segment.Frames[mission.Tick];
                }
                else if (example) frame = route.Next(mission);
                else frame = new Frame(Mathf.RoundToInt(direction.x * 127), Mathf.RoundToInt(direction.y * 127), queued);
                queued = ActionBits.None;
                bool gate = mission.GateOpen, core = mission.HasCore;
                bool a = mission.PlateActive(0), b = mission.PlateActive(1);
                int hits = mission.Hits;
                CapturePoses();
                mission.Step(frame);
                if (mission.Hits > hits)
                {
                    previousPlayer = mission.Player;
                    hitFlash = .55f;
                    Feedback(hitTone, true);
                }
                else if (mission.Phase == Phase.Extracted)
                {
                    Complete();
                    Feedback(clearTone, true);
                    Debug.Log($"{Current.Name} extracted: {mission.ActiveTicks} ticks, {mission.Hits} hits, digest {mission.Digest()}.");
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
            if (!Application.isMobilePlatform && Input.touchCount == 0)
            {
                Vector2 mouse = new Vector2(Input.mousePosition.x - viewport.x, Screen.height - Input.mousePosition.y - viewport.y) / (viewport.width / Width);
                if (Input.GetMouseButtonDown(0) && StickZone.Contains(mouse))
                {
                    touchOwner = -1;
                    stickOrigin = mouse;
                }
                if (touchOwner == -1)
                {
                    if (Input.GetMouseButton(0)) stick = Vector2.ClampMagnitude((mouse - stickOrigin) / 35, 1);
                    else { touchOwner = null; stick = Vector2.zero; }
                }
            }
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
                    if (!touchOwner.HasValue && StickZone.Contains(p))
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
    }
}
