using System;
using Xease;
using Xease.CoreGame;

namespace PureGameEnv
{
    /// <summary>通过真实终端命令和逻辑帧验证主流程，独立核对状态机和世界实例。</summary>
    internal sealed class FlowSmokeSession
    {
        // 等待进入目标状态的逻辑帧上限。
        const int MaxWaitFrames = 120;
        // 查询或离场后连续观察的逻辑帧数，用于识别延迟跳转。
        const int StableFrames = 4;

        // 仅在本次验收期间持有当前环境及其帧入口。
        GameEntry _entry;
        GEnvProduct _env;
        ModuleWorlds _worlds;
        // 记录执行位置，异常和超时均能报告最后一次操作。
        int _frame;
        string _step = "initialize";
        string _expected = "游戏环境已就绪";

        /// <summary>覆盖入口初始化、命令执行和最终清理，失败现场在销毁环境前保存。</summary>
        public string FailureContext { get; private set; } = "step=initialize expected=游戏入口已就绪 actual=初始化中断";

        /// <summary>执行有限序列。任何非预期结果都中止验收并向入口报告失败。</summary>
        public void Run(GameEntry entry)
        {
            try
            {
                _entry = entry;
                _env = (GEnvProduct)GEnv.Inst;
                _worlds = _env.Modules.GetModule<ModuleWorlds>();
                WaitFor("initialize", EnvStateID.ES_Login);
                QueryPage(EnvStateID.ES_Login);

                // 登入态在收到一行后的下一拍才切换，查询后必须先排除延迟登入。
                HostCommands.Submit("login");
                WaitFor("login", EnvStateID.ES_Main);
                QueryPage(EnvStateID.ES_Main);

                Command("battle.start", EnvStateID.ES_Battle, FlowStatus.Applied);
                var first = _worlds.MainWorld;
                Command("battle.start", EnvStateID.ES_Battle, FlowStatus.Rejected);
                Require(ReferenceEquals(first, _worlds.MainWorld), "重复开战替换了世界 A");
                Report("sameWorld=A");
                ExitBattle(first, "A");
                Command("battle.exit", EnvStateID.ES_Main, FlowStatus.Rejected);

                Command("battle.start", EnvStateID.ES_Battle, FlowStatus.Applied);
                var second = _worlds.MainWorld;
                Require(!ReferenceEquals(first, second), "世界 B 复用了实例 A");
                Report("freshWorld=B");
                ExitBattle(second, "B");
                FailureContext = "step=DestroyEntry expected=正常释放游戏环境 actual=清理中断";
            }
            catch
            {
                FailureContext = $"step={_step} expected={_expected} actual={Actual()}";
                throw;
            }
        }

        FlowCommandResult? Tick()
        {
            _frame++;
            return GameSession.Tick(_entry);
        }

        void WaitFor(string operation, string state)
        {
            _step = operation;
            _expected = $"在 {MaxWaitFrames} 帧内进入 {state}";
            for (int i = 0; i < MaxWaitFrames; i++)
            {
                Tick();
                if (_env.EnvStateMng.CurrentStateID != state)
                    continue;

                CheckState(_env.FlowInteraction.Read(), state);
                Report("ready");
                return;
            }
            throw new TimeoutException("等待状态超时");
        }

        void QueryPage(string state)
        {
            Command("show", state);
            Command("actions", state);
            StayOnPage(state);
        }

        void ExitBattle(ECWorlds previous, string name)
        {
            Command("battle.exit", EnvStateID.ES_Main, FlowStatus.Applied);
            Require(previous.CreationInfo == null && previous.LogicWorld == null && previous.MetaWorld == null,
                $"世界 {name} 已解绑但未完成销毁");
            Report($"released={name}");
            StayOnPage(EnvStateID.ES_Main);
        }

        void StayOnPage(string state)
        {
            _step = "wait";
            _expected = $"连续 {StableFrames} 帧停留在 {state}";
            for (int i = 0; i < StableFrames; i++)
            {
                Tick();
                CheckState(_env.FlowInteraction.Read(), state);
            }
            Report($"stableFrames={StableFrames}");
        }

        // 查询和提交都必须经由队列解析，不能另走一条验收专用的执行路径。
        void Command(string command, string state, FlowStatus? status = null)
        {
            _step = command;
            _expected = $"{status?.ToString() ?? "query"} {state}";
            HostCommands.Submit(command);
            var response = Tick() ?? throw new InvalidOperationException("缺少命令结果");
            var result = response.Submission;
            var outcome = result.HasValue ? $"{result.Value.Status} reason={result.Value.Reason}" : "query";
            Require(result?.Status == status, $"收到 {outcome}");
            if (result.HasValue)
                Require((status == FlowStatus.Applied) == (result.Value.Reason == FlowReason.None), $"原因码不符 {outcome}");

            // 同时核对命令返回时的快照和本拍更新后的真实状态。
            CheckState(response.Snapshot, state);
            Report(outcome);
        }

        void CheckState(FlowSnapshot snapshot, string state)
        {
            bool main = state == EnvStateID.ES_Main;
            bool battle = state == EnvStateID.ES_Battle;
            Require(_env.EnvStateMng.CurrentStateID == state && (_worlds.MainWorld != null) == battle &&
                    _worlds.IsActive == battle, $"应为 state={state} world={battle} active={battle}");
            Require(snapshot.StateId == state && snapshot.HasWorld == battle && snapshot.IsWorldActive == battle,
                $"命令快照为 {snapshot.StateId} world={snapshot.HasWorld} active={snapshot.IsWorldActive}");
            CheckAction(snapshot.StartBattle, FlowAction.StartBattle, main);
            CheckAction(snapshot.ExitBattle, FlowAction.ExitBattle, battle);
        }

        void CheckAction(FlowActionInfo info, FlowAction action, bool available)
        {
            Require(info.Id == action && !string.IsNullOrWhiteSpace(info.DisplayName) && info.IsAvailable == available &&
                    (info.Reason == FlowReason.None) == available,
                $"预期 {action} available={available}，实际 {info.Id} available={info.IsAvailable} reason={info.Reason}");
        }

        void Require(bool ok, string message)
        {
            if (!ok)
                throw new InvalidOperationException(message);
        }

        string Actual() => $"frame={_frame} state={_env?.EnvStateMng?.CurrentStateID} world={_worlds?.MainWorld != null} active={_worlds?.IsActive}";

        void Report(string outcome) => Console.WriteLine($"FLOW step={_step} result={outcome} {Actual()}");
    }
}
