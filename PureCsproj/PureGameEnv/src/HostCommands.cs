using System;
using System.Collections.Generic;
using Xease;

namespace PureGameEnv
{
    /// <summary>宿主执行查询或动作时实际输出的业务数据，供命令调用方直接核对。</summary>
    internal readonly struct FlowCommandResult
    {
        /// <summary>命令执行后的即时快照，早于本帧的逻辑更新。</summary>
        public FlowSnapshot Snapshot { get; }
        /// <summary>仅动作命令含提交结果，查询不产生动作。</summary>
        public FlowResult? Submission { get; }

        internal FlowCommandResult(FlowSnapshot snapshot, FlowResult? submission)
        {
            Snapshot = snapshot;
            Submission = submission;
        }
    }

    /// <summary>CLI、TUI 和验收共用的逐行命令解析与结果输出。</summary>
    internal static class HostCommands
    {
        // 文本只在宿主映射，重定向演示也通过相同命令开战。
        internal const string StartBattle = "battle.start";
        const string ExitBattle = "battle.exit";
        const string HelpText = "help  显示指令\nquit  退出\nlogin 登入\nshow  当前状态\nactions  可用动作及限制\n" +
                                StartBattle + "  开战\n" + ExitBattle + "  返回主页\nspace 刷一个敌人（与空格键相同）";

        // 回车提交的行；每拍最多消化一行，避免空行把后续行一起判掉
        static readonly Queue<string> sPending = new Queue<string>();

        /// <summary>排入一行，由 PumpOne 每拍取出一行解析。</summary>
        public static void Submit(string line)
        {
            sPending.Enqueue(line ?? "");
        }

        /// <summary>消费队首一行，仅主流程命令返回结构化结果。</summary>
        public static FlowCommandResult? PumpOne()
        {
            if (sPending.Count == 0)
                return null;

            var cmd = sPending.Dequeue().Trim();
            GameSession.NoteCommand(cmd);
            var key = cmd.ToLowerInvariant();
            switch (key)
            {
                case "help":
                    ConsoleHostBridge.Write(HelpText);
                    break;
                case "quit":
                    GameSession.RequestQuit();
                    break;
                case "space":
                    ConsoleHostBridge.MarkKeyDown(ConsoleKey.Spacebar);
                    break;
                case "show":
                case "actions":
                case StartBattle:
                case ExitBattle:
                    return ExecuteFlow(key);
                case "login":
                default:
                    // 保留登入态原来的自由输入，已识别的宿主命令不能流入这里。
                    ConsoleHostBridge.OfferCommand(cmd);
                    break;
            }
            return null;
        }

        static FlowCommandResult ExecuteFlow(string key)
        {
            var flow = ((GEnvProduct)GEnv.Inst).FlowInteraction;
            FlowResult? result = key switch
            {
                StartBattle => flow.Submit(FlowAction.StartBattle),
                ExitBattle => flow.Submit(FlowAction.ExitBattle),
                _ => null
            };
            var snapshot = flow.Read();
            if (key == "actions")
            {
                WriteAction(StartBattle, snapshot.StartBattle);
                WriteAction(ExitBattle, snapshot.ExitBattle);
            }
            else
            {
                var outcome = result.HasValue ? $" {result.Value.Status} reason={result.Value.Reason}" : "";
                ConsoleHostBridge.Write($"{key}{outcome} state={snapshot.StateId} world={snapshot.HasWorld} active={snapshot.IsWorldActive}");
            }
            return new FlowCommandResult(snapshot, result);
        }

        static void WriteAction(string command, FlowActionInfo info)
        {
            var availability = info.IsAvailable ? "可用" : $"不可用 reason={info.Reason}";
            ConsoleHostBridge.Write($"{command} {info.DisplayName} {availability}");
        }
    }
}
