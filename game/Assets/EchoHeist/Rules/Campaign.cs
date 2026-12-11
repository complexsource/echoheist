using System;

namespace EchoHeist.Prototype
{
    public sealed class Chamber
    {
        public readonly string Name, Hint;
        public readonly Level Map;
        public readonly int ParSeconds;
        public readonly Point[][] Routes;
        public readonly int Departure;

        public Chamber(string name, string hint, Level map, int parSeconds, int departure = 0,
            params Point[][] routes)
        {
            Name = name;
            Hint = hint;
            Map = map;
            ParSeconds = parSeconds;
            Departure = departure;
            Routes = routes;
        }

        public int Stars(Mission mission)
        {
            if (mission.Phase != Phase.Extracted) return 0;
            return 1 + (mission.ActiveTicks <= ParSeconds * Mission.Rate ? 1 : 0) +
                (mission.Hits == 0 ? 1 : 0);
        }
    }

    [Serializable]
    public sealed class Record
    {
        public int Points, Stars, FastestTicks;

        public void Submit(Chamber chamber, Mission mission, bool assisted)
        {
            if (assisted || mission.Phase != Phase.Extracted || mission.Map != chamber.Map) return;
            Points = Math.Max(Points, mission.Points);
            Stars = Math.Max(Stars, chamber.Stars(mission));
            if (FastestTicks == 0 || mission.ActiveTicks < FastestTicks) FastestTicks = mission.ActiveTicks;
        }
    }

    public static class Campaign
    {
        // Authored in the same deck coordinates as ReactorZero.json, converted to integer simulation units.
        private static Point P(int x, int y) => new Point(x * Level.Unit, y * Level.Unit);
        private static Box Wall(int x, int y, int width, int height) =>
            new Box(x * 100, y * 100, (x + width) * 100, (y + height) * 100);

        private static Point[] Via(params int[] coordinates)
        {
            var path = new Point[coordinates.Length / 2];
            for (int i = 0; i < path.Length; i++) path[i] = P(coordinates[2 * i], coordinates[2 * i + 1]);
            return path;
        }

        private static Level Deck(string id, int start, int gate, int core, Point a, Point b,
            int patrol, int period, Box[] cover, int pulse = 0, int second = 0, bool ferry = false)
        {
            int top = ferry ? 225 : 243;
            int bottom = ferry ? 289 : 270;
            var opening = Wall(gate - 33, top, 66, bottom - top);
            var walls = new Box[cover.Length + 2];
            walls[0] = new Box(4000, opening.Y, opening.X - 1, opening.Bottom);
            walls[1] = new Box(opening.Right + 1, opening.Y, 35000, opening.Bottom);
            Array.Copy(cover, 0, walls, 2, cover.Length);
            return new Level
            {
                Id = id, Entry = P(start, 518), Core = P(core, 177), Plates = new[] { a, b },
                Bounds = Wall(40, 147, 310, 393), Gate = opening, Walls = walls,
                PatrolLeft = 6800, PatrolRight = 32200, PatrolY = patrol * 100, PatrolHalfPeriod = period,
                PulsePeriod = pulse, SecondPatrolY = second * 100, Ferry = ferry
            };
        }

        // Reference routes are input waypoints for the example player. They never override collision or timing.
        public static Chamber[] Create(Level first) => new[]
        {
            new Chamber("Reactor Zero", "Lock A, then B. Both echoes open the gate.", first, 18),
            new Chamber("Split Circuit", "Use the two lanes around the central divider.",
                Deck("split-circuit", 195, 130, 260, P(83, 325), P(308, 346), 446, 55,
                    new[] { Wall(168, 303, 54, 109), Wall(254, 468, 83, 19) }), 19, 18,
                Via(86, 516, 83, 325), Via(236, 515, 236, 370, 308, 346),
                Via(130, 510, 130, 203, 260, 177, 130, 202, 130, 505, 195, 518)),
            new Chamber("Switchback", "Turn through the gaps in the staggered walls.",
                Deck("switchback", 87, 276, 130, P(306, 385), P(90, 312), 423, 56,
                    new[] { Wall(40, 361, 183, 20), Wall(191, 458, 159, 18), Wall(177, 287, 23, 42) }), 23, 33,
                Via(121, 486, 150, 440, 303, 385), Via(148, 440, 255, 404, 255, 344, 90, 345, 90, 312),
                Via(145, 440, 276, 399, 276, 190, 130, 177, 276, 190, 276, 400, 143, 440, 87, 518)),
            new Chamber("Pulse Lock", "Cross while the gate is green. It cycles every 3s.",
                Deck("pulse-lock", 290, 195, 195, P(88, 342), P(302, 303), 404, 46,
                    new[] { Wall(129, 300, 24, 72), Wall(233, 330, 23, 62), Wall(80, 445, 153, 23) }, pulse: 90),
                22, 11, Via(264, 428, 87, 395, 88, 342), Via(300, 303),
                Via(279, 424, 195, 421, 195, 177, 195, 419, 290, 430, 290, 518)),
            new Chamber("Sky Ferry", "Once both plates light up, walk onto the shuttle.",
                Deck("sky-ferry", 195, 195, 118, P(83, 342), P(307, 343), 401, 54,
                    new[] { Wall(117, 381, 37, 13), Wall(233, 381, 37, 13), Wall(158, 440, 74, 21) }, ferry: true),
                23, 12, Via(92, 511, 83, 342), Via(304, 511, 307, 343),
                Via(122, 489, 122, 426, 195, 426, 195, 191, 118, 177, 195, 190, 195, 423, 122, 426, 122, 489, 195, 518)),
            new Chamber("Crossfire", "Time your dash through two patrol lanes.",
                Deck("crossfire", 192, 270, 305, P(82, 310), P(309, 374), 449, 41,
                    new[] { Wall(138, 355, 28, 59), Wall(215, 365, 26, 61), Wall(272, 482, 78, 15) }, second: 338),
                21, 33, Via(82, 515, 82, 310), Via(252, 516, 255, 438, 309, 374),
                Via(191, 322, 270, 309, 270, 208, 305, 177, 270, 205, 270, 301, 191, 320, 192, 518)),
            new Chamber("Sidewinder", "The far bridge pulses every 4s. Wait by its lights.",
                Deck("sidewinder", 307, 95, 298, P(86, 390), P(292, 303), 438, 42,
                    new[] { Wall(40, 339, 157, 17), Wall(245, 360, 105, 20), Wall(163, 473, 95, 20) }, pulse: 120),
                27, 19, Via(299, 452, 86, 390), Via(301, 450, 221, 409, 220, 315, 292, 303),
                Via(301, 443, 221, 401, 220, 306, 95, 304, 95, 190, 298, 177, 95, 190, 95, 305, 221, 310, 220, 408, 302, 455, 307, 518)),
            new Chamber("Deep Transfer", "Find the left dock and ride back with the core.",
                Deck("deep-transfer", 89, 111, 288, P(304, 325), P(190, 389), 454, 79,
                    new[] { Wall(40, 367, 101, 20), Wall(227, 356, 28, 70), Wall(135, 492, 123, 12) }, ferry: true),
                25, 12, Via(112, 463, 303, 451, 304, 325), Via(106, 465, 190, 389),
                Via(105, 454, 178, 412, 179, 329, 111, 326, 111, 185, 288, 177, 111, 188, 111, 329, 177, 329, 178, 411, 89, 518)),
            new Chamber("Double Shift", "Slip past both patrols and time the last turn.",
                Deck("double-shift", 195, 303, 91, P(180, 308), P(83, 395), 461, 39,
                    new[] { Wall(114, 366, 132, 22), Wall(47, 483, 88, 19), Wall(235, 281, 20, 46) },
                    pulse: 96, second: 338), 27, 29,
                Via(82, 441, 82, 315, 180, 308), Via(150, 450, 83, 395),
                Via(300, 514, 303, 200, 91, 177, 303, 196, 303, 491, 195, 518)),
            new Chamber("Event Horizon", "Hold both ends of the station. Ride the final ferry.",
                Deck("event-horizon", 195, 268, 90, P(80, 320), P(312, 402), 453, 31,
                    new[] { Wall(152, 382, 116, 20), Wall(40, 410, 55, 15), Wall(143, 297, 20, 48),
                        Wall(222, 487, 128, 14) }, second: 359, ferry: true), 29, 62,
                Via(117, 489, 118, 392, 80, 320), Via(194, 470, 306, 447, 312, 402),
                Via(190, 468, 305, 446, 305, 332, 268, 329, 268, 185, 90, 177, 268, 190, 268, 326,
                    305, 333, 305, 440, 190, 465, 195, 518))
        };
    }
}
