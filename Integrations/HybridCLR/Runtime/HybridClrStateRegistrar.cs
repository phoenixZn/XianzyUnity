using UnityEngine.Scripting;

namespace Launcher
{
    /// <summary>
    /// 供热更 Player 按程序集限定名创建，按依赖顺序接入元数据和业务代码加载流程。
    /// </summary>
    [Preserve]
    public sealed class HybridClrStateRegistrar : IHotUpdateStateRegistrar
    {
        //////////////////////////////////////////////////////////////////////////
        /// IHotUpdateStateRegistrar:

        /// <summary>
        /// 注册热更加载状态，资源包就绪后先补充 AOT 元数据。
        /// </summary>
        public string Register(LauncherFSM fsm)
        {
            const string firstStateID = "LS_LoadMetadataForAOTAssemblies";
            fsm.AddState(firstStateID, new LStateLoadMetadataForAOTAssemblies());
            fsm.AddState("LS_LoadHotUpdateAssemblies", new LStateLoadHotUpdateAssemblies());
            return firstStateID;
        }
    }
}
