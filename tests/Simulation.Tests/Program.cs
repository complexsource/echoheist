using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using EchoHeist.Prototype;

static class Checks
{
    static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true };
    static readonly string Data = AppContext.BaseDirectory;

    static void Equal(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    static Level LoadLevel() =>
        JsonSerializer.Deserialize<Level>(File.ReadAllText(Path.Combine(Data, "ReactorZero.json")), Json);

    static Mission PlayExample(Level map, int fps, Chamber chamber = null)
    {
        var mission = new Mission(map);
        var route = new ExampleRoute(chamber);
        var clock = new TickClock();
        var traces = new List<List<Point>>();
        bool gateOpened = false, coreCollected = false, rodeOut = false, rodeBack = false;
        bool waitedForPulse = false;
        for (int run = 0; run < 3; run++)
        {
            mission.StartSegment();
            clock.Clear();
            route.Reset();
            var trace = new List<Point> { mission.Player };
            if (run < 2) traces.Add(trace);
            for (int i = 0; mission.Phase == Phase.Playing && i <= 21 * fps; i++)
                clock.Advance(1.0 / fps, () =>
                {
                    for (int e = 0; e < run; e++)
                    {
                        List<Point> expected = traces[e];
                        Equal(mission.EchoAt(e, mission.Tick).Equals(expected[Math.Min(expected.Count - 1, mission.Tick)]),
                            $"Echo {e + 1} differed at tick {mission.Tick}.");
                        Equal(mission.EchoAt(e, Mission.Limit).Equals(expected[^1]), "Final pose was not held.");
                    }
                    bool before = mission.GateOpen;
                    mission.Step(route.Next(mission));
                    if (mission.Riding)
                    {
                        Equal(mission.Player.Equals(mission.FerryPosition), "Player left the moving platform.");
                        if (mission.HasCore) rodeBack = true;
                        else rodeOut = true;
                    }
                    if (map.PulsePeriod != 0 && run == 2 && !mission.PulseOpen &&
                        mission.PlateActive(0) && mission.PlateActive(1) && !map.Gate.Contains(mission.Player))
                    {
                        Equal(!mission.GateOpen, "An inactive timed gate remained open.");
                        waitedForPulse = true;
                    }
                    trace.Add(mission.Player);
                    if (!before && mission.GateOpen && run == 2)
                    {
                        Equal(mission.PlateActive(0) && mission.PlateActive(1), "Gate opened without overlap.");
                        Equal(!map.Gate.Contains(mission.Player), "Movement used the newly opened gate too soon.");
                        gateOpened = true;
                    }
                    coreCollected |= mission.HasCore;
                    return mission.Phase == Phase.Playing;
                });

            Equal(mission.Hits == 0, $"Drone collision in run {run + 1}.");
            Equal(mission.Phase == (run < 2 ? Phase.Next : Phase.Extracted),
                $"Example run {run + 1} ended in {mission.Phase}, hits {mission.Hits}, at {mission.Player.X},{mission.Player.Y}.");
            Equal(mission.Tick < Mission.Limit, "Unexpected timeout lock.");
        }
        Equal(gateOpened && coreCollected && mission.Hits == 0, "Expected clean extraction.");
        Equal(!map.Ferry || (rodeOut && rodeBack), "Ferry crossing missed a direction.");
        Equal(map.PulsePeriod == 0 || waitedForPulse, "Timed gate never cycled.");
        return mission;
    }

    static void Failures(Level map)
    {
        var mission = new Mission(map);
        mission.StartSegment();
        mission.Step(new Frame(0, 0, ActionBits.Lock));
        Equal(mission.Phase == Phase.Playing && mission.EchoCount == 0, "Invalid lock accepted.");
        for (int i = 1; i < Mission.Limit; i++) mission.Step(default);
        Equal(mission.Phase == Phase.Timeout && mission.Tick == 600, "Timeout boundary differed.");
        mission.StartSegment();
        var route = new ExampleRoute();
        while (mission.Phase == Phase.Playing) mission.Step(route.Next(mission));
        Equal(mission.Phase == Phase.Next && mission.EchoCount == 1, "First echo failed.");
        mission.StartSegment();
        Point echo = mission.EchoAt(0, 30);
        mission.Step(default);
        mission.StartSegment();
        Equal(mission.Tick == 0 && mission.EchoCount == 1 && mission.EchoAt(0, 30).Equals(echo),
            "Retry changed the locked echo.");

        map.PatrolLeft = map.PatrolRight = map.Entry.X;
        map.PatrolY = map.Entry.Y;
        mission.Step(default);
        Equal(mission.Hits == 1 && mission.Player.Equals(map.Entry) && !mission.HasCore,
            "Drone contact did not reset the runner.");
        mission.RestartMission();
        Equal(mission.Phase == Phase.Briefing && mission.EchoCount == 0 && mission.Hits == 0 && mission.ActiveTicks == 0,
            "Restart did not clear the mission.");
        mission.StartSegment();
        mission.Step(new Frame(0, 0, ActionBits.Dash));
        Equal(mission.Cooldown == 54 && mission.Hits == 0, "Dash did not avoid contact.");

        map = LoadLevel();
        mission = new Mission(map);
        mission.StartSegment();
        route.Reset();
        while (!mission.CanLock) mission.Step(route.Next(mission));
        while (mission.Phase == Phase.Playing) mission.Step(default);
        Equal(mission.Phase == Phase.Next && mission.Tick == 600, "Final-tick automatic lock failed.");

        map = LoadLevel();
        map.Core = map.Entry;
        Equal(map.ContentHash != LoadLevel().ContentHash, "Level hash ignored the core.");
    }

    static void VerifyWithRetry()
    {
        var map = LoadLevel();
        var route = new ExampleRoute();
        var mission = new Mission(map);
        mission.StartSegment();
        for (int i = 0; i < Mission.Limit; i++) mission.Step(default);
        for (int run = 0; run < 3; run++)
        {
            mission.StartSegment();
            route.Reset();
            if (run == 1)
            {
                mission.Step(default);
                mission.StartSegment();
            }
            while (mission.Phase == Phase.Playing) mission.Step(route.Next(mission));
            Equal(mission.Phase == (run < 2 ? Phase.Next : Phase.Extracted), "Retry replay route failed.");
        }

        Replay replay = mission.Export();
        Equal(replay.Runs.Length == 5 && replay.Runs[0].Retried && replay.Runs[2].Retried,
            "Retry boundaries were not exported.");
        Mission verified = Mission.Verify(replay, map);
        Equal(verified.Phase == Phase.Extracted && verified.ActiveTicks == 901 &&
            verified.Digest() == mission.Digest(), "Replay did not reproduce the retries.");
        Equal(verified.Points == 3399, "Retry time must reduce the time bonus.");
        Chamber first = Campaign.Create(map)[0];
        var record = new Record();
        record.Submit(first, verified, false);
        Equal(record.Stars == 2, "Slow extraction should miss the par star.");
        record.Submit(first, PlayExample(map,30), false);
        record.Submit(first, verified, false);
        Equal(record.Points == 4000 && record.FastestTicks == 300 && record.Stars == 3,
            "A slower clear overwrote a personal best.");
    }

    static void GateSafety()
    {
        Level map = LoadLevel();
        map.Entry = new Point(10000, 10000);
        map.Plates = new[] { new Point(7000, 10000), new Point(11600, 10000) };
        map.Bounds = new Box(0, 0, 30000, 30000);
        map.Gate = new Box(12400, 8000, 15400, 12000);
        map.Walls = Array.Empty<Box>();
        map.PatrolY = 27000;
        var mission = new Mission(map);
        mission.StartSegment();
        for (int i = 0; i < 7; i++) mission.Step(new Frame(-127, 0));
        mission.Step(new Frame(0, 0, ActionBits.Lock));
        mission.StartSegment();
        for (int i = 0; i < 2; i++) mission.Step(new Frame(127, 0));
        Equal(!mission.GateOpen, "Gate opened before Echo 1 reached A.");
        for (int i = 0; i < 6; i++) mission.Step(new Frame(127, 0));
        Equal(mission.GateOpen && map.Gate.Contains(mission.Player), "Gate did not open on overlap.");
        while (mission.Player.X < 14700) mission.Step(new Frame(127, 0));
        Equal(!mission.PlateActive(1) && mission.GateOpen && map.Gate.Contains(mission.Player),
            "Gate did not stay open while the threshold was occupied.");
        while (map.Gate.Contains(mission.Player)) mission.Step(new Frame(127, 0));
        Equal(!mission.GateOpen, "Gate did not close after the runner left.");
        mission.Step(new Frame(-127, 0, ActionBits.Dash));
        Equal(mission.Player.X > map.Gate.Right, "Dash crossed a closed gate.");
    }

    public static void Main(string[] args)
    {
        Level map = LoadLevel();
        Mission baseline = PlayExample(map, 30);
        Replay replay = baseline.Export();
        string digest = baseline.Digest();
        foreach (int fps in new[] { 17, 60, 144 })
            Equal(PlayExample(map, fps).Digest() == digest, $"Digest diverged at {fps} fps.");
        if (args.Length == 2 && args[0] == "--write-fixture")
            File.WriteAllText(args[1], JsonSerializer.Serialize(replay, Json));
        else
        {
            Replay golden = JsonSerializer.Deserialize<Replay>(File.ReadAllText(Path.Combine(Data, "golden.json")), Json);
            Mission verified = Mission.Verify(golden, map);
            Equal(verified.Phase == Phase.Extracted && verified.ActiveTicks == baseline.ActiveTicks &&
                verified.Hits == baseline.Hits && verified.Digest() == digest, "Golden replay differed.");
        }
        Failures(LoadLevel());
        GateSafety();
        VerifyWithRetry();
        var campaign = Campaign.Create(map);
        Equal(campaign.Length == 10, "Missing levels.");
        var ids = new HashSet<string>();
        foreach (Chamber level in campaign)
        {
            Equal(ids.Add(level.Map.Id), "Duplicate chamber id.");
            Mission clear = PlayExample(level.Map, 30, level);
            Mission replayed = Mission.Verify(clear.Export(), level.Map);
            foreach (int fps in new[] { 17, 60, 144 })
                Equal(PlayExample(level.Map, fps, level).Digest() == clear.Digest(), level.Name);
            var record = new Record();
            record.Submit(level, clear, true);
            Equal(record.Points == 0 && record.Stars == 0, "An example earned rewards.");
            record.Submit(level, clear, false);
            record.Submit(level, replayed, false);
            Equal(replayed.Points == clear.Points && record.Points == clear.Points &&
                  record.FastestTicks == clear.ActiveTicks && record.Stars == 3, "Record mismatch in " + level.Name);
            Console.WriteLine($"PASS  {level.Name}: {clear.ActiveTicks} ticks, {clear.Points} pts, 3 stars.");
        }
        Console.WriteLine($"PASS  Both echo traces, final holds, gate safety, failures, retry and restart.");
        Console.WriteLine($"PASS  17/30/60/144 FPS schedules: extracted at {baseline.ActiveTicks} ticks ({baseline.ActiveTicks / 30.0:0.00}s), {baseline.Hits} hits.");
        Console.WriteLine($"      SHA-256 {digest}");
    }
}
