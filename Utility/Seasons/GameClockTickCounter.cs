using System;
using UnityEngine;

namespace OutwardGameSettings.Utility.Seasons
{
    /// <summary>
    /// Counts forward game-clock progress as discrete ticks. Unlike EnvironmentConditions.GameTimeF,
    /// this reacts to TOD hour/minute changes (including debug/cheat direct time sets and TimeJump),
    /// so repeated 05:59->06:00 checks can trigger. Rewinds re-anchor without awarding ticks.
    /// </summary>
    public sealed class GameClockTickCounter
    {
        private bool _hasAnchor;
        private long _lastHourIndex;
        private long _lastTotalMinutes;
        private int _minuteAccumulator;
        private int _pendingTicks;

        public int PendingTicks => _pendingTicks;
        public bool HasAnchor => _hasAnchor;

        public void Reset()
        {
            _hasAnchor = false;
            _lastHourIndex = 0;
            _lastTotalMinutes = 0;
            _minuteAccumulator = 0;
            _pendingTicks = 0;
        }

        /// <summary>
        /// Observes the current game clock and accumulates ticks.
        /// </summary>
        /// <param name="intervalMinutes">Game minutes per tick (1-240).</param>
        /// <param name="maxPendingTicks">Safety cap for sleep/time jumps.</param>
        /// <returns>Number of newly queued ticks.</returns>
        public int Observe(int intervalMinutes, int maxPendingTicks = 24)
        {
            TOD_Sky sky = TOD_Sky.Instance;
            if (sky == null || sky.Cycle == null)
                return 0;

            intervalMinutes = Mathf.Clamp(intervalMinutes, 1, 240);
            maxPendingTicks = Mathf.Max(1, maxPendingTicks);

            long totalMinutes;
            long hourIndex;
            if (!TryGetClockIndices(sky.Cycle, out totalMinutes, out hourIndex))
                return 0;

            if (!_hasAnchor)
            {
                Anchor(totalMinutes, hourIndex);
                return 0;
            }

            long forwardMinutes = totalMinutes - _lastTotalMinutes;
            long hourCrossings = hourIndex - _lastHourIndex;

            // Rewind/manual back-step: re-anchor, do not award ticks, but keep boundary armed.
            if (forwardMinutes < 0 || hourCrossings < 0)
            {
                Anchor(totalMinutes, hourIndex);
                return 0;
            }

            // No movement.
            if (forwardMinutes == 0 && hourCrossings == 0)
                return 0;

            _minuteAccumulator += (int)Mathf.Min(forwardMinutes, 100000);

            int ticks = 0;
            while (_minuteAccumulator >= intervalMinutes)
            {
                ticks++;
                _minuteAccumulator -= intervalMinutes;
            }

            // Direct clock sets (e.g. 05:59 -> 06:00) may cross an hour boundary with only 1 minute delta.
            // For hourly-or-longer intervals, guarantee a tick per crossed hour interval.
            if (intervalMinutes >= 60 && hourCrossings > 0)
            {
                int expectedFromHours = Mathf.FloorToInt((hourCrossings * 60f) / intervalMinutes);
                if (expectedFromHours > ticks)
                {
                    ticks = expectedFromHours;
                    _minuteAccumulator = 0;
                }
            }

            if (ticks > 0)
                _pendingTicks = Mathf.Min(maxPendingTicks, _pendingTicks + ticks);

            _lastHourIndex = hourIndex;
            _lastTotalMinutes = totalMinutes;

            return ticks;
        }

        public int ConsumeAll(int max = 24)
        {
            max = Mathf.Max(0, max);
            int take = Mathf.Clamp(_pendingTicks, 0, max);
            _pendingTicks -= take;
            if (_pendingTicks < 0)
                _pendingTicks = 0;
            return take;
        }

        private void Anchor(long totalMinutes, long hourIndex)
        {
            _hasAnchor = true;
            _lastTotalMinutes = totalMinutes;
            _lastHourIndex = hourIndex;
            _minuteAccumulator = 0;
        }

        private static bool TryGetClockIndices(TOD_CycleParameters cycle, out long totalMinutes, out long hourIndex)
        {
            totalMinutes = 0;
            hourIndex = 0;
            try
            {
                // Use Cycle.Hour/Day as the source of truth. Direct debug/cheat time sets update Hour
                // but may not update DateTime, and the reported repro is exactly that case.
                int day = Mathf.Max(0, cycle.Day);
                float hourFloat = cycle.Hour;
                if (float.IsNaN(hourFloat) || float.IsInfinity(hourFloat))
                    return false;

                // Normalize defensively (Hour can momentarily be outside 0..24 during transitions).
                while (hourFloat >= 24f)
                {
                    day++;
                    hourFloat -= 24f;
                }
                while (hourFloat < 0f)
                {
                    day = Mathf.Max(0, day - 1);
                    hourFloat += 24f;
                }

                int hour = Mathf.Clamp(Mathf.FloorToInt(hourFloat), 0, 23);
                int minute = Mathf.Clamp(Mathf.FloorToInt((hourFloat - hour) * 60f), 0, 59);
                totalMinutes = day * 1440L + hour * 60L + minute;
                hourIndex = day * 24L + hour;
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
