using System;
using ActKit.Data;

namespace ActKit.Playback
{
    /// <summary>
    /// 逐帧动画的播放内核：保存当前动画与进度，按整数 tick 推进并派发帧事件。
    /// 不依赖 Unity 生命周期，由使用方按固定步长调用 <see cref="Tick"/>；画面由 <see cref="SpriteFrameView"/> 等适配层读取当前帧绘制。
    /// 一个 tick 至多前进一帧（数据不允许 0 时长帧），因此帧事件不会被跳过。
    /// </summary>
    public sealed class FrameAnimator
    {
        // 当前接收播放通知的对象，随实体的主状态切换。
        private IFramePlaybackListener listener;
        // 换绑时中止当前帧的事件派发，动画仍可正常回到循环起点。
        private int listenerVersion;
        private FrameAnimation animation;
        private int frameIndex, frameTime, elapsedTicks, loopCount;
        private bool finished;
        // 每次 Play 加一。派发回调后若代数变化，说明回调里切换了动画，旧流程不再继续。
        private int generation;

        /// <summary><paramref name="listener"/> 可为 null，此时只推进进度、不派发通知。</summary>
        public FrameAnimator(IFramePlaybackListener listener = null)
        {
            this.listener = listener;
        }

        /// <summary>更换播放通知接收者；传入 null 时解除监听。保留当前动画和进度。</summary>
        public void SetPlaybackListener(IFramePlaybackListener listener)
        {
            if (ReferenceEquals(this.listener, listener)) return;
            this.listener = listener;
            listenerVersion++;
        }

        /// <summary>仅在指定对象仍是当前监听者时解除绑定，供离开状态时调用。</summary>
        public void ClearPlaybackListener(IFramePlaybackListener listener)
        {
            if (ReferenceEquals(this.listener, listener))
                SetPlaybackListener(null);
        }

        /// <summary>当前动画；尚未播放时为 null。</summary>
        public FrameAnimation Animation => animation;

        public bool IsPlaying => animation != null;

        /// <summary>当前帧；尚未播放时为 null。</summary>
        public FrameSpec Frame => animation?.Frames[frameIndex];

        /// <summary>当前帧下标，从 0 起。对应 MUGEN 的 AnimElem（其从 1 起）。</summary>
        public int FrameIndex => frameIndex;

        /// <summary>进入当前帧后经过的 tick 数，进入当帧为 0。对应 MUGEN 的 AnimElemTime。不循环的动画结束后继续累加。</summary>
        public int FrameTime => frameTime;

        /// <summary>自本次 <see cref="Play"/> 起经过的 tick 数，循环与结束后仍持续累加。</summary>
        public int ElapsedTicks => elapsedTicks;

        /// <summary>本次播放已回到循环起点的次数。</summary>
        public int LoopCount => loopCount;

        /// <summary>不循环的动画已播完并停在末帧。</summary>
        public bool IsFinished => finished;

        /// <summary>
        /// 距离本遍播到末帧结束还剩的 tick 数，结束后为 0。对应 MUGEN AnimTime 的相反数。
        /// 当前或后续帧无限停留时为 <see cref="FrameSpec.InfiniteTicks"/>。
        /// </summary>
        public int RemainingTicks
        {
            get
            {
                if (animation == null || finished) return 0;
                int total = animation.TotalTicks;
                if (total == FrameSpec.InfiniteTicks) return FrameSpec.InfiniteTicks;
                return total - animation.FrameStartTick(frameIndex) - frameTime;
            }
        }

        /// <summary>
        /// 从 <paramref name="startFrame"/> 开始播放动画并清零进度，同一动画也会重新开始。
        /// 调用内立即进入起始帧并派发该帧事件。
        /// </summary>
        public void Play(FrameAnimation animation, int startFrame = 0)
        {
            if (animation == null) throw new ArgumentNullException(nameof(animation));
            if (startFrame < 0 || startFrame >= animation.Frames.Count)
                throw new ArgumentOutOfRangeException(nameof(startFrame), animation + " 没有第 " + startFrame + " 帧");
            generation++;
            this.animation = animation;
            elapsedTicks = 0;
            loopCount = 0;
            finished = false;
            Enter(startFrame);
        }

        /// <summary>推进一个 tick。帧时长走完时进入下一帧；越过末帧时按动画设置回绕或停在末帧，并通知监听者。</summary>
        public void Tick()
        {
            if (animation == null) return;
            elapsedTicks++;
            frameTime++;
            var frame = animation.Frames[frameIndex];
            if (finished || frame.IsInfinite || frameTime < frame.Ticks) return;

            if (frameIndex + 1 < animation.Frames.Count)
            {
                Enter(frameIndex + 1);
                return;
            }
            if (!animation.Loops)
            {
                finished = true;
                listener?.OnAnimationEnded(this, false);
                return;
            }
            loopCount++;
            int current = generation;
            listener?.OnAnimationEnded(this, true);
            if (current != generation) return;
            Enter(animation.LoopStart);
        }

        private void Enter(int index)
        {
            frameIndex = index;
            frameTime = 0;
            if (listener == null) return;
            var events = animation.Frames[index].Events;
            int current = generation;
            int currentListenerVersion = listenerVersion;
            for (int i = 0; i < events.Count; i++)
            {
                listener.OnFrameEvent(this, events[i]);
                if (current != generation || currentListenerVersion != listenerVersion) return;
            }
        }
    }
}
