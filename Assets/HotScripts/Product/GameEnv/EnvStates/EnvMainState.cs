namespace Xease
{
    /// <summary>主页停留至玩家提交动作，由状态生命周期控制面板显隐。</summary>
    public class EnvMainState : EnvStateBase
    {
        //////////////////////////////////////////////////////////////////////////
        /// EnvStateBase:override

        /// <summary>进入主页时显示主面板。</summary>
        public override void Enter(EnvStateBase fromState)
        {
            base.Enter(fromState);
#if !CONSOLE_CLIENT
            // 命令行宿主不注册 UI 服务
            G.UI.Show(UIPanelName.UIMain);
#endif
        }
        
        /// <summary>离开主页时关闭主面板。</summary>
        public override void Leave(EnvStateBase toState)
        {
#if !CONSOLE_CLIENT
            G.UI.Hide(UIPanelName.UIMain);
#endif
            base.Leave(toState);
        }
    }
}
