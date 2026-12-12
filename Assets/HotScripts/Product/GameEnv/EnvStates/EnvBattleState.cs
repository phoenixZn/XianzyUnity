using Xease.CoreGame;

namespace Xease
{
    /// <summary>战斗态负责世界与战斗面板的创建、激活和释放。</summary>
    public class EnvBattleState : EnvStateBase, IEnvUpdate
    {
        //////////////////////////////////////////////////////////////////////////
        /// EnvStateBase:override

        /// <summary>创建完成后才激活世界并显示面板，失败时由提交方在切换结束后恢复主页。</summary>
        public override void Enter(EnvStateBase fromState)
        {
            base.Enter(fromState);

            var modMainWorld = G.Module<ModuleWorlds>();
            if (modMainWorld.MainWorld != null)
            {
                G.LogError("EnvBattleState.Enter modMainWorld.MainWorld != null");
                modMainWorld.DestroyGameWorld();
            }
            
            //worldInfo 静态配置部分
            var worldInfo = modMainWorld.WorldsConfig.Get("MainWorldTest");
            if (worldInfo == null)
            {
                G.LogError("EnvBattleState.Enter WorldsConfig Get worldInfo == null");
                return;
            }
            //TODO：worldInfo 动态的部分加入
            if (worldInfo is MainWorldCreationInfo mainWorldCreationInfo)
            {
                mainWorldCreationInfo.LocalPlayer = new InGamePlayerInfo();
            }
            modMainWorld.CreateGameWorld(worldInfo);
            // 无效的世界类型会让 CreateGameWorld 直接返回。
            if (modMainWorld.MainWorld == null)
                return;

            modMainWorld.SetActive(true);

#if !CONSOLE_CLIENT
            // 命令行宿主不注册 UI 服务
            G.UI.Show(UIPanelName.UIBattle);
#endif
        }
        
        /// <summary>离开战斗时也清理未完成初始化的世界。</summary>
        public override void Leave(EnvStateBase toState)
        {
            var modMainWorld = G.Module<ModuleWorlds>();
            modMainWorld?.SetActive(false);
            modMainWorld?.DestroyGameWorld();

#if !CONSOLE_CLIENT
            G.UI.Hide(UIPanelName.UIBattle);
#endif
            base.Leave(toState);
        }
        
        public override string CheckTransitions()
        {
            return null;
        }

        //////////////////////////////////////////////////////////////////////////
        /// IEnvUpdate:

        public void EnvUpdate(float dt, float dt_unscaled)
        {
            //G.Log($"EnvUpdate[{StateID}]: dt={dt}, dt_unscaled={dt_unscaled}");
        }
    }
}