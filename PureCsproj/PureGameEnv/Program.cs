using System;
using System.IO;
using System.Text;
using Xease;

namespace PureGameEnv
{
    internal static class Program
    {
        static int Main(string[] args)
        {
            // 日志按 UTF-8 写出，便于 Windows Terminal 与管道读取
            TryUseUtf8Stdout();

            if (!HostModeSelector.TryResolve(args, out var mode, out var error))
            {
                Console.Error.WriteLine(error);
                return 1;
            }

            var smokeFlow = Array.Exists(args, arg => string.Equals(arg, "--smoke-flow", StringComparison.OrdinalIgnoreCase));
            if (smokeFlow && mode != HostMode.Cli)
            {
                Console.Error.WriteLine("请使用 --cli --smoke-flow 运行主流程验收。");
                return 1;
            }

            // 初始化和销毁同样属于验收，清理成功后才报告通过。
            var smoke = smokeFlow ? new FlowSmokeSession() : null;
            try
            {
                Run(mode, smoke);
            }
            catch (Exception ex) when (smoke != null)
            {
                Console.Error.WriteLine($"FLOW_SMOKE FAIL {smoke.FailureContext} error={ex}");
                return 1;
            }
            if (smokeFlow)
                Console.WriteLine("FLOW_SMOKE PASS");
            return 0;
        }

        static void Run(HostMode mode, FlowSmokeSession smoke)
        {
            GameEntry entry = null;
            try
            {
                if (mode == HostMode.Cli)
                {
                    var cli = new CliSession();
                    cli.Install(smoke != null);
                    entry = GameEntry.GameEntryInit();
                    if (smoke != null)
                        smoke.Run(entry);
                    else
                        cli.Run(entry);
                }
                else
                {
                    var tui = new TuiSession();
                    tui.Install();
                    entry = GameEntry.GameEntryInit();
                    tui.Run(entry);
                }
            }
            finally
            {
                entry?.DestroyEntry();
            }
        }

        static void TryUseUtf8Stdout()
        {
            try
            {
                Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            }
            catch (IOException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }
    }
}
