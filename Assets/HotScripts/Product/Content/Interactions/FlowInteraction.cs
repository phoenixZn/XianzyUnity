using System;

namespace Xease
{
    /// <summary>跨宿主的动作标识，与按钮名称和输入文本无关。</summary>
    public enum FlowAction
    {
        StartBattle = 1,
        ExitBattle = 2
    }

    /// <summary>区分已完成切换、未通过校验和执行失败。</summary>
    public enum FlowStatus
    {
        Applied,
        Rejected,
        Failed
    }

    /// <summary>供宿主解释动作不可用或执行失败的稳定原因码。</summary>
    public enum FlowReason
    {
        None,
        UnknownAction,
        NotOnMain,
        NotInBattle,
        WorldNotReleased,
        WorldNotActive,
        StateNotChanged,
        TransitionException,
        RecoveryFailed
    }

    /// <summary>一次同步提交的执行结果。</summary>
    public readonly struct FlowResult
    {
        /// <summary>只有目标状态和世界均符合预期才算生效。</summary>
        public FlowStatus Status { get; }
        /// <summary>成功时为 None。</summary>
        public FlowReason Reason { get; }

        internal FlowResult(FlowStatus status, FlowReason reason)
        {
            Status = status;
            Reason = reason;
        }
    }

    /// <summary>读取时刻的动作信息，不持有执行回调。</summary>
    public readonly struct FlowActionInfo
    {
        /// <summary>可用于提交的动作标识。</summary>
        public FlowAction Id { get; }
        /// <summary>面向玩家的动作名称。</summary>
        public string DisplayName { get; }
        /// <summary>当前能否提交该动作。</summary>
        public bool IsAvailable => Reason == FlowReason.None;
        /// <summary>阻止提交的原因，可用时为 None。</summary>
        public FlowReason Reason { get; }

        internal FlowActionInfo(FlowAction id, string displayName, FlowReason reason)
        {
            Id = id;
            DisplayName = displayName;
            Reason = reason;
        }
    }

    /// <summary>主流程的只读快照。仅保留场景、世界状态和两个动作的值。</summary>
    public readonly struct FlowSnapshot
    {
        /// <summary>当前环境状态标识。</summary>
        public string StateId { get; }
        /// <summary>主世界是否存在。</summary>
        public bool HasWorld { get; }
        /// <summary>世界模块是否处于激活状态。</summary>
        public bool IsWorldActive { get; }
        /// <summary>开战动作及其可用性。</summary>
        public FlowActionInfo StartBattle { get; }
        /// <summary>返回主页动作及其可用性。</summary>
        public FlowActionInfo ExitBattle { get; }

        internal FlowSnapshot(string stateId, bool hasWorld, bool isWorldActive)
        {
            StateId = stateId;
            HasWorld = hasWorld;
            IsWorldActive = isWorldActive;

            // 切换中或初始化失败时，状态标识与世界生命周期可能暂时不一致。
            StartBattle = new FlowActionInfo(FlowAction.StartBattle, "开战",
                stateId != EnvStateID.ES_Main ? FlowReason.NotOnMain :
                hasWorld || isWorldActive ? FlowReason.WorldNotReleased : FlowReason.None);
            ExitBattle = new FlowActionInfo(FlowAction.ExitBattle, "返回主页",
                stateId != EnvStateID.ES_Battle ? FlowReason.NotInBattle :
                !hasWorld || !isWorldActive ? FlowReason.WorldNotActive : FlowReason.None);
        }
    }

    /// <summary>在当前游戏环境内查询和提交主流程动作，世界与面板仍由环境状态管理。</summary>
    public sealed class FlowInteraction
    {
        // 两个管理器与本交互对象属于同一游戏环境。
        readonly EnvStateManager _states;
        readonly ModuleWorlds _worlds;

        internal FlowInteraction(EnvStateManager states, ModuleWorlds worlds)
        {
            _states = states;
            _worlds = worlds;
        }

        /// <summary>读取当前状态和动作资格，不推进游戏或创建世界。</summary>
        public FlowSnapshot Read()
        {
            return new FlowSnapshot(_states.CurrentStateID, _worlds.MainWorld != null, _worlds.IsActive);
        }

        /// <summary>在游戏线程重新校验动作，执行切换并核对实际结果。</summary>
        public FlowResult Submit(FlowAction action)
        {
            var current = Read();
            var reason = action switch
            {
                FlowAction.StartBattle => current.StartBattle.Reason,
                FlowAction.ExitBattle => current.ExitBattle.Reason,
                _ => FlowReason.UnknownAction
            };
            if (reason != FlowReason.None)
                return new FlowResult(FlowStatus.Rejected, reason);

            var starting = action == FlowAction.StartBattle;
            reason = ChangeState(starting ? EnvStateID.ES_Battle : EnvStateID.ES_Main);
            if (reason == FlowReason.None)
                return new FlowResult(FlowStatus.Applied, reason);

            // Enter 已返回或抛错，才能再次切换。由战斗态 Leave 清理初始化到一半的世界。
            if (starting && _states.CurrentStateID == EnvStateID.ES_Battle &&
                ChangeState(EnvStateID.ES_Main) != FlowReason.None)
                return new FlowResult(FlowStatus.Failed, FlowReason.RecoveryFailed);

            return new FlowResult(FlowStatus.Failed, reason);
        }

        FlowReason ChangeState(string target)
        {
            try
            {
                _states.ChangeEnvState(target);
            }
            catch (Exception ex)
            {
                G.LogError($"切换到 {target} 时出现异常，{ex}");
                return FlowReason.TransitionException;
            }

            // 状态机可能静默拒绝切换。到达目标后，还需满足反向动作的世界条件。
            var actual = Read();
            if (actual.StateId != target)
                return FlowReason.StateNotChanged;

            return target == EnvStateID.ES_Battle ? actual.ExitBattle.Reason : actual.StartBattle.Reason;
        }
    }
}
