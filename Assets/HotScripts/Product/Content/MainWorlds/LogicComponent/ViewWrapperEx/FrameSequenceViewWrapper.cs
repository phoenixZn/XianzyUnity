using System;
using ActKit.Data;
using ActKit.Playback;

namespace Xease.CoreGame
{
    /// <summary>
    /// 实体的序列帧 View，按主状态选择的动作播放。支持独立节拍与对练公共节拍，Unity 分部在实体位置显示当前帧。
    /// </summary>
    public sealed partial class FrameSequenceViewWrapper : ViewWrapperBase
    {
        //////////////////////////////////////////////////////////////////////////
        /// ViewWrapperBase:override

        /// <summary>实体释放 View 时注销判定体并解除主状态监听。</summary>
        protected override void OnDisposed()
        {
            BindContactClock(null);
            _animator.SetPlaybackListener(null);
            base.OnDisposed();
        }

        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 源动作表默认每秒推进的逻辑拍数。
        internal const int DefaultTicksPerSecond = 60;
        // 单次更新最多补跑的拍数，限制长帧后的追帧开销。
        internal const int DefaultMaxCatchUpTicks = 8;

        // 帧包可与其他实体共享，每个 View 独立记录播放进度和未凑满一拍的时间。
        private readonly FramePack _pack;
        private readonly FrameAnimator _animator;
        private readonly FixedTickClock _clock;
        // 参加公共节拍时持有自己的判定体登记，换绑或释放 View 时注销。
        private IDisposable _contactRegistration;

        /// <summary>帧包按朝右绘制，负值将角色与判定框一起镜像。</summary>
        internal int Facing { get; set; } = 1;

        /// <summary>供同场判定体读取当前帧并按公共节拍推进。</summary>
        internal FrameAnimator Animator => _animator;

        // 交接独立时钟与公共时钟时丢弃旧时钟的零头，避免重入时补跑旧节拍。
        internal void BindContactClock(IDisposable registration)
        {
            _contactRegistration?.Dispose();
            _contactRegistration = registration;
            _clock.Reset();
        }

        /// <summary>当前动作已完成的循环次数，播放新动作时归零。</summary>
        public int LoopCount => _animator.LoopCount;

        /// <summary>当前动作已推进的节拍数，播放新动作时归零。</summary>
        public int ElapsedTicks => _animator.ElapsedTicks;

        /// <summary>为实体创建播放器，使用玩法传入的时间推进。</summary>
        /// <param name="pack">按动作编号查询的共享帧包。</param>
        /// <param name="ticksPerSecond">帧包每秒使用的节拍数。</param>
        /// <param name="maxCatchUpTicks">一次更新可补跑的节拍上限。</param>
        /// <param name="listener">可选的动作和帧事件监听者，可在动作结束回调中切换动作。</param>
        public FrameSequenceViewWrapper(FramePack pack, int ticksPerSecond = DefaultTicksPerSecond,
            int maxCatchUpTicks = DefaultMaxCatchUpTicks,
            IFramePlaybackListener listener = null)
        {
            _pack = pack ?? throw new ArgumentNullException(nameof(pack));
            _clock = new FixedTickClock(ticksPerSecond, maxCatchUpTicks);
            _animator = new FrameAnimator(listener);
        }

        /// <summary>绑定当前角色主状态的播放监听，View 已释放时忽略绑定。</summary>
        public void SetPlaybackListener(IFramePlaybackListener listener)
        {
            if (!IsDisposed)
                _animator.SetPlaybackListener(listener);
        }

        /// <summary>解除指定主状态的播放监听，仅对当前绑定生效。</summary>
        public void ClearPlaybackListener(IFramePlaybackListener listener)
        {
            _animator.ClearPlaybackListener(listener);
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

        /// <summary>按秒数推进独立播放并刷新画面。登记判定体后，节拍与画面由碰撞世界一起推进。</summary>
        public void Advance(float dt)
        {
            if (IsDisposed || !_animator.IsPlaying || _contactRegistration != null)
                return;

            int ticks = _clock.Advance(dt);
            // 监听者可在回调中销毁实体，后续节拍应停止派发。
            for (int i = 0; i < ticks && !IsDisposed; i++)
                _animator.Tick();
            SyncFrame();
        }

        // 公共节拍跑完后只刷新一次画面。
        internal void PresentContactFrame() => SyncFrame();

        // 命令行宿主只推进播放器，未编入 Unity 分部时省略画面同步。
        partial void SyncFrame();
    }
}
