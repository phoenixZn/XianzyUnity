using System.Collections.Generic;

namespace ActKit.Data
{
    /// <summary>
    /// 一段逐帧动画的静态描述：帧序列、循环方式与扩展数据。加载后不可变，可被任意多个播放器共享。
    /// 运行时进度由播放内核维护；本类只提供按 tick 换算帧位置等纯查询，供预览工具和校验使用。
    /// </summary>
    public sealed class FrameAnimation
    {
        /// <summary><see cref="LoopStart"/> 取此值时动画只播放一次，播完停在末帧。</summary>
        public const int NoLoop = -1;

        // 每帧相对动画开头的起始 tick，最后多存一项一遍的总时长（末帧无限停留时为 -1）。
        private readonly int[] frameStarts;

        public int Id { get; }

        /// <summary>可选名称，为空字符串表示未命名。</summary>
        public string Name { get; }

        /// <summary>播完末帧后回到的帧下标；<see cref="NoLoop"/> 表示不循环。</summary>
        public int LoopStart { get; }

        public IReadOnlyList<FrameSpec> Frames { get; }

        public PropertyBag Properties { get; }

        public bool Loops => LoopStart != NoLoop;

        /// <summary>从首帧播到末帧结束的总 tick 数；末帧无限停留时为 <see cref="FrameSpec.InfiniteTicks"/>。</summary>
        public int TotalTicks => frameStarts[frameStarts.Length - 1];

        internal FrameAnimation(int id, string name, int loopStart, FrameSpec[] frames, PropertyBag properties)
        {
            Id = id;
            Name = name;
            LoopStart = loopStart;
            Frames = frames;
            Properties = properties;
            frameStarts = new int[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++)
            {
                frameStarts[i + 1] = frames[i].IsInfinite ? FrameSpec.InfiniteTicks : frameStarts[i] + frames[i].Ticks;
            }
        }

        /// <summary>第 <paramref name="index"/> 帧相对动画开头的起始 tick。</summary>
        public int FrameStartTick(int index) => frameStarts[index];

        /// <summary>
        /// 从首帧开始连续播放 <paramref name="tick"/> 个 tick 后所处的帧，与播放内核逐 tick 推进的结果一致。
        /// 不循环的动画越过末尾后停在末帧，<paramref name="frameTime"/> 继续累加。
        /// </summary>
        public int FrameIndexAt(int tick, out int frameTime)
        {
            int total = TotalTicks;
            int last = Frames.Count - 1;
            if (total != FrameSpec.InfiniteTicks && tick >= total)
            {
                if (!Loops)
                {
                    frameTime = tick - frameStarts[last];
                    return last;
                }
                int loopFrom = frameStarts[LoopStart];
                tick = loopFrom + (tick - total) % (total - loopFrom);
            }
            for (int i = 0; i < last; i++)
            {
                if (tick < frameStarts[i + 1])
                {
                    frameTime = tick - frameStarts[i];
                    return i;
                }
            }
            frameTime = tick - frameStarts[last];
            return last;
        }

        public override string ToString() => string.IsNullOrEmpty(Name) ? "动画 " + Id : "动画 " + Id + "（" + Name + "）";
    }
}
