using ActKit.Data;
using ActKit.Playback;

namespace Xease.CoreGame
{
    /// <summary>绑定所属角色的动作与播放回调，由当前主状态决定何时进入配置的后继。</summary>
    public abstract class FrameSequenceMainStateBase : MainStateBase, IFramePlaybackListener
    {
        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 当前动作需要完整播放的遍数。
        private const int LoopsPerAction = 3;
        // 只在本状态活动期间持有，退出时直接从原 View 解绑。
        private FrameSequenceViewWrapper _view;

        /// <summary>该主状态在角色帧包中的动作编号。</summary>
        protected abstract int ActionId { get; }

        /// <summary>进入后继前需要播完的遍数。零表示保持本状态，等待外部通知。</summary>
        protected virtual int PlaysBeforeTransition => LoopsPerAction;

        // 初始化时按实际配置的状态校验帧包，避免角色依赖其他角色的动作。
        internal void ValidateAction(FramePack pack)
        {
            var action = pack.GetAnimation(ActionId);
            if (PlaysBeforeTransition > 0 && (action.TotalTicks == FrameSpec.InfiniteTicks ||
                                               PlaysBeforeTransition > 1 && !action.Loops))
                throw new System.InvalidOperationException($"演示动作 {ActionId} 无法播完状态要求的遍数。");
        }

        /// <summary>同步进入配置的后继，本次更新剩余的节拍归新动作使用。</summary>
        protected void PlayNextState() =>
            GetRootLogic<EntityMainFSMLogic>().MainFsmNode.TransToState(DefaultNextStateID);

        // 解除本状态自己的监听，允许角色销毁时 View 或 FSM 先被释放。
        private void DetachPlaybackListener()
        {
            _view?.ClearPlaybackListener(this);
            _view = null;
        }

        //////////////////////////////////////////////////////////////////////////
        /// MainStateBase:override

        /// <summary>重置池化节点的绑定；只有活动状态才能订阅本实体的帧事件。</summary>
        public override void InitializeNode(ICustomNodeCfg cfg, in CustomNodeContext context)
        {
            DetachPlaybackListener();
            base.InitializeNode(cfg, context);
        }

        /// <summary>释放对本实体播放器的引用，随后将节点还池。</summary>
        public override void Destroy()
        {
            DetachPlaybackListener();
            base.Destroy();
        }

        /// <summary>从本实体取得播放包装，先绑定当前状态，再派发动作的首帧事件。</summary>
        public override void Enter()
        {
            base.Enter();
            if (_ownerEntity == null || !_ownerEntity.hasComView || _ownerEntity.comView.Wrappers.Count == 0 ||
                _ownerEntity.comView.Wrappers[0] is not FrameSequenceViewWrapper view)
            {
                this.LogError($"序列帧角色缺少主视图，state={StateID}");
                return;
            }

            _view = view;
#if CONSOLE_CLIENT
            int previousLoops = view.LoopCount;
            int previousTicks = view.ElapsedTicks;
#endif
            view.SetPlaybackListener(this);
            if (!view.TryPlay(ActionId))
            {
                DetachPlaybackListener();
                this.LogError($"序列帧角色无法播放动作，state={StateID} action={ActionId}");
                return;
            }
#if CONSOLE_CLIENT
            ConsoleHostBridge.PostEvent($"[FrameSequenceDemo] action={ActionId} previousLoops={previousLoops} previousTicks={previousTicks}");
#endif
        }

        /// <summary>推进独立角色的节拍。加入接触检测的角色由本场的公共时钟推进。</summary>
        public override float Update(float dt)
        {
            var result = base.Update(dt);
            _view?.Advance(dt);
            return result;
        }

        /// <summary>解除本次播放监听，使后续动作只通知新状态。</summary>
        public override void Exit()
        {
            DetachPlaybackListener();
            base.Exit();
        }

        /// <summary>每帧常规检查保持当前状态，配置的后继由动作结束回调同步触发。</summary>
        public override string CheckTransitions() => StateID;

        /// <summary>普通动作忽略实体命令，接受受击的状态自行处理。</summary>
        public override bool HandleEntityCommand(LogicEntity entity, EntityCommand cmd) => false;

        //////////////////////////////////////////////////////////////////////////
        /// IFramePlaybackListener:

        /// <summary>演示动作的帧事件由当前主状态接收；具体动作可按需覆盖处理。</summary>
        public virtual void OnFrameEvent(FrameAnimator animator, FrameEvent frameEvent)
        {
        }

        /// <summary>播完要求的遍数即切换主状态，让本次更新的余下节拍推进新动作。</summary>
        public void OnAnimationEnded(FrameAnimator animator, bool looped)
        {
            if (_view == null || PlaysBeforeTransition == 0 || (looped ? animator.LoopCount : 1) < PlaysBeforeTransition)
                return;

            PlayNextState();
        }
    }
}
