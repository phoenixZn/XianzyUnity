using System;

namespace ActKit.Playback
{
    /// <summary>
    /// 把可变的帧间隔换算成固定频率的 tick 数，使模拟结果与显示帧率无关。
    /// 余量以 tick 为单位用 double 累计；单帧超过上限的积压会被丢弃，避免卡顿后连续追帧。
    /// </summary>
    public sealed class FixedTickClock
    {
        // 抵消 float 帧间隔累加的舍入误差，使理论上恰好凑满一拍的时刻不被推迟到下一帧。
        private const double Tolerance = 1e-6;

        // 尚未凑满一个 tick 的累计量，单位为 tick。
        private double pending;

        public int TicksPerSecond { get; }

        /// <summary>单次 <see cref="Advance"/> 最多返回的 tick 数。</summary>
        public int MaxTicksPerAdvance { get; }

        public FixedTickClock(int ticksPerSecond, int maxTicksPerAdvance)
        {
            if (ticksPerSecond <= 0) throw new ArgumentOutOfRangeException(nameof(ticksPerSecond));
            if (maxTicksPerAdvance <= 0) throw new ArgumentOutOfRangeException(nameof(maxTicksPerAdvance));
            TicksPerSecond = ticksPerSecond;
            MaxTicksPerAdvance = maxTicksPerAdvance;
        }

        /// <summary>累计 <paramref name="deltaSeconds"/> 秒，返回本次应推进的 tick 数。负值按 0 处理。</summary>
        public int Advance(float deltaSeconds)
        {
            if (deltaSeconds > 0f) pending += deltaSeconds * (double)TicksPerSecond;
            int ticks = (int)Math.Floor(pending + Tolerance);
            if (ticks <= 0) return 0;
            pending = Math.Max(0.0, pending - ticks);
            if (ticks <= MaxTicksPerAdvance) return ticks;
            return MaxTicksPerAdvance;
        }

        /// <summary>清除未凑满一拍的余量，例如暂停恢复或场景重置时。</summary>
        public void Reset() => pending = 0.0;
    }
}
