using System.Collections;

namespace Launcher
{
    public delegate void LauncherLogAction(string info);

    /// <summary>
    /// 由可选的热更程序集实现，启动器只依赖此注册契约。
    /// </summary>
    public interface IHotUpdateStateRegistrar
    {
        /// <summary>
        /// 向启动状态机注册代码加载步骤，返回全部资源包就绪后要进入的首个状态 ID。
        /// </summary>
        string Register(LauncherFSM fsm);
    }
    
    //////////////////////////////////////////////////////////////////////////
    // Launcher状态共享上下文
    public interface ILauncherContext
    {
        void SetBlackboardValue(string key, object value);
        object GetBlackboardValue(string key, object defaultValue = null);

        LauncherLogAction LogError { get; }
        LauncherLogAction LogInfo { get;  }

        //////////////////////////////////////////////////////////////////////////
        //UnityEngine 依赖
        UnityEngine.Coroutine StartCoroutine(IEnumerator routine);
    }
}
