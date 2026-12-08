using System;

namespace ShadowPartner
{
    public sealed class TickClock
    {
        private double pending;
        public double Fraction => Math.Max(0, pending);
        public void Clear() => pending = 0;

        public void Advance(double seconds, Func<bool> step)
        {
            pending += seconds * Mission.Rate;
            while (pending + 1e-9 >= 1)
            {
                pending -= 1;
                if (!step()) { Clear(); return; }
            }
        }
    }

    public sealed class ExampleRoute
    {
        private bool inPlateLane;

        public void Reset() => inPlateLane = false;

        public Frame Next(Mission mission)
        {
            Point p = mission.Player;
            bool dash = Math.Abs(p.Y - mission.Map.PatrolY) < 2550;
            ActionBits action = dash ? ActionBits.Dash : ActionBits.None;
            Point target;
            if (mission.Run < 3)
            {
                Point plate = mission.Map.Plates[mission.Run - 1];
                if (mission.CanLock) return new Frame(0, 0, ActionBits.Lock);
                if (Math.Abs(p.X - plate.X) < 410) inPlateLane = true;
                target = inPlateLane ? plate : new Point(plate.X, mission.Map.Entry.Y);
            }
            else
            {
                if (mission.Tick < 32) return default;
                target = mission.HasCore ? mission.Map.Entry : mission.Map.Core;
            }
            int dx = target.X - p.X, dy = target.Y - p.Y;
            int scale = Math.Max(410, Math.Max(Math.Abs(dx), Math.Abs(dy)));
            return new Frame(dx * 127 / scale, dy * 127 / scale, action);
        }
    }
}
