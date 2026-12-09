using Xease;

namespace Xease.CoreGame
{

    /// <summary>管理测试玩法中的敌人、输入订阅与自动轮播的序列帧角色。</summary>
    public partial class DemoModePlaying : CustomBhvState
    {
        //////////////////////////////////////////////////////////////////////////
        /// CustomBhvState:override

        /// <summary>清理上次使用的演示状态，准备进入玩法。</summary>
        public override void InitializeNode(ICustomNodeCfg cfg, in CustomNodeContext context)
        {
            base.InitializeNode(cfg, context);
            StopFrameSequence();
        }

        /// <summary>状态被销毁时回收演示角色并解除输入订阅。</summary>
        public override void Destroy()
        {
            // Exit 未走到时也卸掉订阅，避免销毁后空格仍刷怪
            G.ValueEvent.RemoveHandler<EvtDemoSpacePressed>(OnEvtDemoSpacePressed);
            StopFrameSequence();
            base.Destroy();
        }

        /// <summary>创建现有测试敌人和序列帧角色，开始接收刷怪输入。</summary>
        public override void Enter()
        {
            base.Enter();
            CreateDemoEnemies(10);
            StartFrameSequence();
            G.ValueEvent.AddHandler<EvtDemoSpacePressed>(OnEvtDemoSpacePressed);
        }

        /// <summary>
        /// 离开 Playing 时停止动作轮播，并解除刷怪订阅。
        /// </summary>
        public override void Exit()
        {
            G.ValueEvent.RemoveHandler<EvtDemoSpacePressed>(OnEvtDemoSpacePressed);
            StopFrameSequence();
            base.Exit();
        }

        /// <summary>使用玩法时间推进序列帧角色。</summary>
        public override float Update(float dt)
        {
            _sequenceView?.Advance(dt);
            return base.Update(dt);
        }

        // 判断游戏胜利失败，要转到游戏结束状态
        public override string CheckTransitions()
        {
            var nextID = base.CheckTransitions();
            return nextID;
        }

        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 为 Demo 单位装配归属、血量、受击体与主状态机。
        private void CreateDemoEnemies(int count)
        {
            InGamePlayerInfo playerInfo = null;
            if (GetGenInfo<GameModeGenInfo>().WorldCreationInfo is MainWorldCreationInfo mainWorldCreationInfo)
                playerInfo = mainWorldCreationInfo.LocalPlayer;
            if (playerInfo == null)
                this.LogError("playerInfo == null");

            for (int i = 0; i < count; i++)
            {
                LogicEntity entity = this.GetLogicWorld().CreateEntity();
                entity.AddComOwnerPlayer(playerInfo);
                DemoSubobject.InitializeEntity(entity);

                var svc = G.CustomLogic;
                var genInfo = MainFsmGenInfo.New(svc,
                    metaWorld: this.GetMetaWorld(),
                    ownerEntity: entity);
                genInfo.LogicConfigID = 3900001;
                genInfo.ConfigContainerName = LogicContainerKey.LogicConfigs_EntityFSM;
                var logic = svc.CreateLogic<EntityMainFSMLogic>(genInfo);
                if (logic != null)
                    entity.AddComFSM(logic);
            }
        }

        // Playing 期间空格 → 补刷 1 个
        private void OnEvtDemoSpacePressed(EvtDemoSpacePressed evt)
        {
            CreateDemoEnemies(1);
        }
    }
}
