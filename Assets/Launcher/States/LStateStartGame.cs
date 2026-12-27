using System;
using System.Linq;
using System.Reflection;

namespace Launcher
{
    /// <summary>
    /// 从 Unity 内置或热更流程已加载的业务程序集中调用共用游戏入口。
    /// </summary>
    public class LStateStartGame : LauncherState
    {
        //////////////////////////////////////////////////////////////////////////
        /// LauncherState:override

        /// <summary>
        /// 确认业务程序集唯一后，按原顺序执行演示步骤和正式游戏入口。
        /// </summary>
        public override void Enter()
        {
            base.Enter();
            
            PatchEventDefine.PatchStepsChange.SendEventMessage("启动游戏！");
            // 同名程序集可能来自不同代码版本，不能任意选取其中一个作为业务入口。
            var assemblies = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name == "HotUpdate").ToArray();
            if (assemblies.Length != 1)
            {
                var error = assemblies.Length == 0
                    ? "未找到 HotUpdate 程序集，请检查主包或热更程序集加载结果。"
                    : $"发现 {assemblies.Length} 个 HotUpdate 程序集，请检查是否重复加载。";
                _contextRef.LogError(error);
                PatchEventDefine.PatchStepsChange.SendEventMessage(error);
                return;
            }

            var assembly = assemblies[0];
            CallAssemblyStaticMethod(assembly, "Xease.DemoStatic", "DemoStart");
            CallAssemblyStaticMethod(assembly, "Xease.DemoStatic", "DemoStep1");
            CallAssemblyStaticMethod(assembly, "Xease.DemoStatic", "DemoStep2");

            // PatchWindow 收到此事件即关闭，入口缺失时保留启动界面和错误信息。
            if (TryCallAssemblyStaticMethod(assembly, "Xease.GameEntry", "GameEntryInit"))
                PatchEventDefine.StartGame.SendEventMessage();
            else
                PatchEventDefine.PatchStepsChange.SendEventMessage("未找到 GameEntryInit，请检查业务程序集。");
        }

        public override void Leave()
        {
            base.Leave();
        }

        public override void Update(float dt)
        {
            base.Update(dt);
        }

        public override string CheckTransitions()
        {
            return _stateID; // 保持当前状态，不再转换
        }

        //////////////////////////////////////////////////////////////////////////
        /// This:

        /// <summary>调用业务程序集中的静态方法，未找到时记录诊断信息。</summary>
        public void CallAssemblyStaticMethod(Assembly assembly, string typeName, string methodName)
        {
            TryCallAssemblyStaticMethod(assembly, typeName, methodName);
        }

        private bool TryCallAssemblyStaticMethod(Assembly assembly, string typeName, string methodName)
        {
            var type = assembly.GetType(typeName);
            if (type == null)
            {
                _contextRef.LogError($"CallAssemblyStaticMethod assembly.GetType({typeName}) == null");
                return false;
            }
            var methodInfo = type.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static);
            if (methodInfo == null)
            {
                _contextRef.LogError($"CallAssemblyStaticMethod methodInfo == null, typeName={typeName}, methodName={methodName}");
                return false;
            }
            var param = new object[methodInfo.GetParameters().Length];
            methodInfo.Invoke(null, param);
            return true;
        }

    }
}
