namespace Xease.CoreGame
{
    /// <summary>播放序列帧角色的行走动作。</summary>
    public sealed class FrameSequenceWalkState : FrameSequenceMainStateBase
    {
        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 角色帧包中的行走动作。
        internal const int AnimationId = 3;

        //////////////////////////////////////////////////////////////////////////
        /// FrameSequenceMainStateBase:override

        /// <inheritdoc/>
        protected override int ActionId => AnimationId;
    }

    /// <summary>播放序列帧角色的奔跑动作。</summary>
    public sealed class FrameSequenceRunState : FrameSequenceMainStateBase
    {
        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 角色帧包中的奔跑动作。
        internal const int AnimationId = 4;

        //////////////////////////////////////////////////////////////////////////
        /// FrameSequenceMainStateBase:override

        /// <inheritdoc/>
        protected override int ActionId => AnimationId;
    }

    /// <summary>播放序列帧角色的出拳动作。</summary>
    public sealed class FrameSequencePunchState : FrameSequenceMainStateBase
    {
        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 角色帧包中的出拳动作。
        internal const int AnimationId = 15;

        //////////////////////////////////////////////////////////////////////////
        /// FrameSequenceMainStateBase:override

        /// <inheritdoc/>
        protected override int ActionId => AnimationId;
    }

    /// <summary>播放序列帧角色的踢腿动作。</summary>
    public sealed class FrameSequenceKickState : FrameSequenceMainStateBase
    {
        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 角色帧包中的踢腿动作。
        internal const int AnimationId = 16;

        //////////////////////////////////////////////////////////////////////////
        /// FrameSequenceMainStateBase:override

        /// <inheritdoc/>
        protected override int ActionId => AnimationId;
    }

    /// <summary>保持站立，收到身体框的受击通知时进入配置的受击状态。</summary>
    public sealed class FrameSequenceIdleState : FrameSequenceMainStateBase
    {
        //////////////////////////////////////////////////////////////////////////
        /// FrameSequenceMainStateBase:override

        /// <inheritdoc/>
        protected override int ActionId => 0;

        /// <summary>站立动作可以一直循环。</summary>
        protected override int PlaysBeforeTransition => 0;

        /// <summary>消费碰撞发给本实体的受击通知。</summary>
        public override bool HandleEntityCommand(LogicEntity entity, EntityCommand cmd)
        {
            if (cmd.CmdType != EntityCmdType.Nt_OnHurt)
                return false;

            PlayNextState();
            return true;
        }
    }

    /// <summary>播放站立受击动作，播完一遍回到待机，新的一击可重新开始受击。</summary>
    public sealed class FrameSequenceHurtState : FrameSequenceMainStateBase
    {
        //////////////////////////////////////////////////////////////////////////
        /// FrameSequenceMainStateBase:override

        /// <inheritdoc/>
        protected override int ActionId => 26;

        /// <summary>受击动作首次到达末尾即恢复。</summary>
        protected override int PlaysBeforeTransition => 1;

        /// <summary>新的命中重新进入当前状态，从受击动作的首帧播放。</summary>
        public override bool HandleEntityCommand(LogicEntity entity, EntityCommand cmd)
        {
            if (cmd.CmdType != EntityCmdType.Nt_OnHurt)
                return false;

            GetRootLogic<EntityMainFSMLogic>().MainFsmNode.TransToState(StateID);
            return true;
        }
    }
}
