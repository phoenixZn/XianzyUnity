using System;
using ActKit.Data;
using ActKit.Playback;

namespace Xease.CoreGame
{
    /// <summary>
    /// 实体的序列帧 View，按帧包中的动作编号播放。由玩法推进时间，Unity 分部负责将当前帧显示在实体位置。
    /// </summary>
    public sealed partial class FrameSequenceViewWrapper : ViewWrapperBase
    {
        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 帧包可与其他实体共享，每个 View 独立记录播放进度和未凑满一拍的时间。
        private readonly FramePack _pack;
        private readonly FrameAnimator _animator;
        private readonly FixedTickClock _clock;

        /// <summary>为实体创建播放器，使用玩法传入的时间推进。</summary>
        /// <param name="pack">按动作编号查询的共享帧包。</param>
        /// <param name="ticksPerSecond">帧包每秒使用的节拍数。</param>
        /// <param name="maxCatchUpTicks">一次更新可补跑的节拍上限。</param>
        /// <param name="listener">可选的动作和帧事件监听者，可在动作结束回调中切换动作。</param>
        public FrameSequenceViewWrapper(FramePack pack, int ticksPerSecond, int maxCatchUpTicks,
            IFramePlaybackListener listener = null)
        {
            _pack = pack ?? throw new ArgumentNullException(nameof(pack));
            _clock = new FixedTickClock(ticksPerSecond, maxCatchUpTicks);
            _animator = new FrameAnimator(listener);
        }

        /// <summary>从首帧播放指定动作。编号不存在或 View 已释放时返回 false，保留原播放进度。</summary>
        public bool TryPlay(int actionId)
        {
            if (IsDisposed || !_pack.TryGetAnimation(actionId, out var animation))
                return false;

            _animator.Play(animation);
            SyncFrame();
            return true;
        }

        /// <summary>按玩法传入的秒数推进固定节拍，并在本次更新结束时同步画面。</summary>
        public void Advance(float dt)
        {
            if (IsDisposed || !_animator.IsPlaying)
                return;

            int ticks = _clock.Advance(dt);
            // 监听者可在回调中销毁实体，后续节拍应停止派发。
            for (int i = 0; i < ticks && !IsDisposed; i++)
                _animator.Tick();
            SyncFrame();
        }

        // 命令行宿主只推进播放器，未编入 Unity 分部时省略画面同步。
        partial void SyncFrame();
    }
}
