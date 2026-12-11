using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace EchoHeist.Prototype
{
    [Serializable]
    public struct Point : IEquatable<Point>
    {
        public int X, Y;
        public Point(int x, int y) { X = x; Y = y; }
        public bool Equals(Point other) => X == other.X && Y == other.Y;
        public bool Near(Point other, int radius)
        {
            long x = X - other.X, y = Y - other.Y;
            return x * x + y * y < (long)radius * radius;
        }
    }

    [Serializable]
    public struct Box
    {
        public int X, Y, Right, Bottom;
        public Box(int x, int y, int right, int bottom)
        {
            X = x; Y = y; Right = right; Bottom = bottom;
        }
        public bool Contains(Point p) => p.X >= X && p.X <= Right && p.Y >= Y && p.Y <= Bottom;
    }

    [Serializable]
    public sealed class Level
    {
        public const int Unit = 100;
        public string Id;
        public Point Entry, Core;
        public Point[] Plates;
        public Box Bounds, Gate;
        public Box[] Walls;
        public int PatrolLeft, PatrolRight, PatrolY, PatrolHalfPeriod;
        public int SecondPatrolY, PulsePeriod;
        public bool Ferry;
        public string ContentHash => Hash(writer =>
        {
            writer.Write(Id);
            WritePoint(writer, Entry); WritePoint(writer, Core);
            writer.Write(Plates.Length);
            foreach (Point p in Plates) WritePoint(writer, p);
            WriteBox(writer, Bounds); WriteBox(writer, Gate);
            writer.Write(Walls.Length);
            foreach (Box wall in Walls) WriteBox(writer, wall);
            writer.Write(PatrolLeft); writer.Write(PatrolRight);
            writer.Write(PatrolY); writer.Write(PatrolHalfPeriod);
            if (SecondPatrolY != 0 || PulsePeriod != 0 || Ferry)
            {
                writer.Write(SecondPatrolY);
                writer.Write(PulsePeriod);
                writer.Write(Ferry);
            }
        });

        private static void WritePoint(System.IO.BinaryWriter writer, Point p)
        {
            writer.Write(p.X); writer.Write(p.Y);
        }

        private static void WriteBox(System.IO.BinaryWriter writer, Box box)
        {
            writer.Write(box.X); writer.Write(box.Y); writer.Write(box.Right); writer.Write(box.Bottom);
        }

        internal static string Hash(Action<System.IO.BinaryWriter> write)
        {
            using (var stream = new System.IO.MemoryStream())
            using (var writer = new System.IO.BinaryWriter(stream, Encoding.UTF8))
            using (var hash = SHA256.Create())
            {
                write(writer);
                writer.Flush();
                return BitConverter.ToString(hash.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }
        public bool Walkable(Point p, bool gate)
        {
            if (!Bounds.Contains(p) || ((!gate || Ferry) && Gate.Contains(p))) return false;
            foreach (Box wall in Walls)
                if (wall.Contains(p)) return false;
            return true;
        }
    }

    [Flags]
    public enum ActionBits : byte { None = 0, Dash = 1, Lock = 2 }
    public enum Phase { Briefing, Playing, Next, Timeout, Extracted }

    [Serializable]
    public struct Frame
    {
        public sbyte X, Y;
        public ActionBits Actions;
        public Frame(int x, int y, ActionBits actions = ActionBits.None)
        {
            X = (sbyte)Math.Max(-127, Math.Min(127, x));
            Y = (sbyte)Math.Max(-127, Math.Min(127, y));
            Actions = actions;
        }
    }

    [Serializable]
    public sealed class Segment
    {
        public Frame[] Frames;
        public bool Retried;
    }

    [Serializable]
    public sealed class Replay
    {
        public string LevelId, ContentHash, EndDigest;
        public int RulesVersion = 1, InputFormatVersion = 1, Seed;
        public Segment[] Runs;
    }

    public sealed class Mission
    {
        public const int Rate = 30, Limit = 600, DefaultSeed = 25, PlateRadius = 1900;
        public Level Map { get; }
        public int Seed { get; }
        public Phase Phase { get; private set; }
        public Point Player { get; private set; }
        public int Run => echoes.Count + (Phase == Phase.Next ? 0 : 1);
        public int Tick { get; private set; }
        public int ActiveTicks { get; private set; }
        public int Hits { get; private set; }
        public int Cooldown { get; private set; }
        public bool GateOpen { get; private set; }
        public bool HasCore { get; private set; }
        public const int CrossingTicks = 36;
        public int FerryTravel { get; private set; }
        public bool Riding => FerryTravel > 0 && FerryTravel < CrossingTicks;
        public Point FerryPosition => new Point((Map.Gate.X + Map.Gate.Right) / 2,
            Map.Gate.Bottom + 1300 - (Map.Gate.Bottom - Map.Gate.Y + 2600) * FerryTravel / CrossingTicks);
        public bool PulseOpen => Map.PulsePeriod == 0 || Tick % Map.PulsePeriod < Map.PulsePeriod / 2;
        public int Points => EchoCount * 500 + (Phase == Phase.Extracted ? 1000 + TimeBonus + CleanBonus : 0);
        public int TimeBonus => Math.Max(0, 3 * Limit - ActiveTicks);
        public int CleanBonus => Hits == 0 ? 500 : 0;
        public int EchoCount => echoes.Count;
        public bool CanLock => Phase == Phase.Playing && EchoCount < 2 &&
            Player.Near(Map.Plates[EchoCount], PlateRadius);

        private int dashTicks, immunity;
        private readonly List<Frame> input = new List<Frame>(Limit);
        private readonly List<Point> trace = new List<Point>(Limit + 1);
        private readonly List<Point[]> echoes = new List<Point[]>(2);
        private readonly List<Segment> history = new List<Segment>();
        private readonly List<int> resetTicks = new List<int>();
        private readonly int[] attemptHits = new int[3];

        public Mission(Level map, int seed = DefaultSeed)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            Seed = seed;
            RestartMission();
        }

        public void RestartMission()
        {
            echoes.Clear();
            history.Clear();
            resetTicks.Clear();
            Array.Clear(attemptHits, 0, attemptHits.Length);
            ActiveTicks = Hits = 0;
            ResetSegment(Phase.Briefing);
        }

        public void StartSegment()
        {
            if (Phase == Phase.Extracted) return;
            if (Phase == Phase.Playing || Phase == Phase.Timeout)
            {
                history.Add(new Segment { Frames = input.ToArray(), Retried = true });
                resetTicks.Add(Tick);
            }
            ResetSegment(Phase.Playing);
        }

        private void ResetSegment(Phase phase)
        {
            Phase = phase;
            Tick = Cooldown = dashTicks = immunity = FerryTravel = 0;
            GateOpen = HasCore = false;
            Player = Map.Entry;
            input.Clear();
            trace.Clear();
            trace.Add(Player);
        }

        public Point EchoAt(int index, int tick)
        {
            Point[] path = echoes[index];
            return path[Math.Min(Math.Max(0, tick), path.Length - 1)];
        }

        public bool PlateActive(int index)
        {
            Point plate = Map.Plates[index];
            if (Player.Near(plate, PlateRadius)) return true;
            for (int i = 0; i < EchoCount; i++)
                if (EchoAt(i, Tick).Near(plate, PlateRadius)) return true;
            return false;
        }

        public Point DroneAt(int tick, bool second = false)
        {
            int half = Map.PatrolHalfPeriod + (second ? 13 : 0);
            int period = half * 2;
            int phase = ((Seed % period + tick + (second ? half : 0)) % period + period) % period;
            int leg = Math.Min(phase, period - phase);
            int x = Map.PatrolLeft + (Map.PatrolRight - Map.PatrolLeft) * leg / half;
            return new Point(x, second ? Map.SecondPatrolY : Map.PatrolY);
        }

        public void Step(Frame frame)
        {
            if (Phase != Phase.Playing) return;
            if (Cooldown > 0) Cooldown--;
            if (immunity > 0) immunity--;
            if ((frame.Actions & ActionBits.Dash) != 0 && Cooldown == 0)
            {
                dashTicks = 7;
                Cooldown = 54;
            }

            bool dashing = dashTicks > 0;
            if (dashing) dashTicks--;
            input.Add(frame);
            bool locking = CanLock && (frame.Actions & ActionBits.Lock) != 0;
            if (!locking && !RideFerry(frame)) Move(frame, dashing ? 817 : 410);
            Tick++;
            ActiveTicks++;
            if (!dashing && immunity == 0 && (Player.Near(DroneAt(Tick), 1900) ||
                (Map.SecondPatrolY != 0 && Player.Near(DroneAt(Tick, true), 1900))))
            {
                Player = Map.Entry;
                HasCore = false;
                FerryTravel = 0;
                immunity = 15;
                Hits++;
                attemptHits[EchoCount]++;
            }

            trace.Add(Player);
            GateOpen = (PlateActive(0) && PlateActive(1) && PulseOpen) ||
                (GateOpen && Map.Gate.Contains(Player));
            if (EchoCount == 2)
            {
                HasCore |= Player.Near(Map.Core, 2000);
                if (HasCore && Player.Near(Map.Entry, 2000))
                {
                    SaveSegment();
                    Phase = Phase.Extracted;
                    return;
                }
            }

            if (CanLock && ((frame.Actions & ActionBits.Lock) != 0 || Tick == Limit))
            {
                echoes.Add(trace.ToArray());
                SaveSegment();
                Phase = Phase.Next;
            }
            else if (Tick == Limit) Phase = Phase.Timeout;
        }

        private void SaveSegment() => history.Add(new Segment { Frames = input.ToArray() });

        private bool RideFerry(Frame frame)
        {
            if (!Map.Ferry || EchoCount < 2 || !GateOpen) return false;
            if (!Riding)
            {
                bool returning = FerryTravel == CrossingTicks;
                if (returning != HasCore || (returning ? frame.Y <= 0 : frame.Y >= 0)) return false;
                if (!Player.Near(FerryPosition, 1900)) return false;
            }
            FerryTravel += HasCore ? -1 : 1;
            Player = FerryPosition;
            return true;
        }

        private void Move(Frame frame, int speed)
        {
            int x = frame.X, y = frame.Y;
            int square = x * x + y * y;
            int divisor = 127;
            while (divisor * divisor < square) divisor++;
            int dx = speed * x / divisor, dy = speed * y / divisor;
            // Subdivide displacement, using the same prior gate state for each sweep.
            int pieces = Math.Max(1, (Math.Max(Math.Abs(dx), Math.Abs(dy)) + 199) / 200);
            for (int i = 1; i <= pieces; i++)
            {
                Point p = new Point(Player.X + dx * i / pieces - dx * (i - 1) / pieces, Player.Y);
                if (Map.Walkable(p, GateOpen)) Player = p;
                p = new Point(Player.X, Player.Y + dy * i / pieces - dy * (i - 1) / pieces);
                if (Map.Walkable(p, GateOpen)) Player = p;
            }
        }

        public Replay Export()
        {
            if (Phase != Phase.Extracted) throw new InvalidOperationException("Complete the mission first.");
            return new Replay {
                LevelId = Map.Id, ContentHash = Map.ContentHash, Seed = Seed,
                Runs = history.ToArray(), EndDigest = Digest()
            };
        }

        public string Digest()
        {
            // Canonical binary format keeps the digest independent of locale and runtime.
            return Level.Hash(writer =>
            {
                writer.Write(Seed); writer.Write((int)Phase); writer.Write(Tick);
                writer.Write(ActiveTicks); writer.Write(Hits); writer.Write(Player.X); writer.Write(Player.Y);
                writer.Write(GateOpen); writer.Write(HasCore); writer.Write(Cooldown);
                writer.Write(dashTicks); writer.Write(immunity);
                if (Map.Ferry) writer.Write(FerryTravel);
                writer.Write(resetTicks.Count);
                foreach (int resetTick in resetTicks) writer.Write(resetTick);
                foreach (int count in attemptHits) writer.Write(count);
                writer.Write(echoes.Count);
                foreach (Point[] path in echoes)
                {
                    writer.Write(path.Length);
                    foreach (Point p in path) { writer.Write(p.X); writer.Write(p.Y); }
                }
            });
        }

        public static Mission Verify(Replay replay, Level map)
        {
            var mission = new Mission(map, replay.Seed);
            if (replay.LevelId != mission.Map.Id || replay.ContentHash != mission.Map.ContentHash ||
                replay.RulesVersion != 1 || replay.InputFormatVersion != 1 || replay.Runs == null)
                throw new ArgumentException("Replay version mismatch.");

            mission.StartSegment();
            for (int index = 0; index < replay.Runs.Length; index++)
            {
                Segment segment = replay.Runs[index];
                if (segment?.Frames == null || segment.Frames.Length > Limit || mission.Phase != Phase.Playing)
                    throw new ArgumentException("Bad segment.");
                foreach (Frame frame in segment.Frames)
                {
                    if (mission.Phase != Phase.Playing || frame.X == -128 || frame.Y == -128 ||
                        (frame.Actions & ~(ActionBits.Dash | ActionBits.Lock)) != 0)
                        throw new ArgumentException("Bad input frame.");
                    mission.Step(frame);
                }
                if (segment.Retried)
                {
                    if (mission.Phase != Phase.Timeout && mission.Phase != Phase.Playing)
                        throw new ArgumentException("Invalid retry.");
                    mission.StartSegment();
                }
                else if (mission.Phase == Phase.Next) mission.StartSegment();
                else if (mission.Phase != Phase.Extracted || index != replay.Runs.Length - 1)
                    throw new ArgumentException("Invalid segment boundary.");
            }

            if (replay.EndDigest != null && replay.EndDigest != mission.Digest())
                throw new ArgumentException("State digest mismatch.");
            return mission;
        }
    }
}
