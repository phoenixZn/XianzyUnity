using System;
using UnityEngine;

namespace Xease.CoreGame
{
    public partial class DemoModePlaying
    {
        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 从画面中心到各自脚底的水平世界距离，使站立身体分开而拳脚可及。
        private const float FrameActorOffsetX = 2f;
        // 暂停后按 ID 找回原角色和动作进度。
        private long _sequenceEntityID;
        private long _sequenceEnemyID;
        // 两名角色只在 Playing 期间共用这组碰撞与播放节拍。
        private FrameSequenceContacts _frameContacts;

        private void CreateFrameSequencePair()
        {
            _frameContacts ??= new FrameSequenceContacts();
            EnsureFrameSequenceActor(ref _sequenceEntityID, LogicConfig_EntityFSM.FrameSequenceDemoConfigId, -FrameActorOffsetX);
            EnsureFrameSequenceActor(ref _sequenceEnemyID, LogicConfig_EntityFSM.FrameSequenceEnemyConfigId, FrameActorOffsetX);
        }

        // 只销毁本节点创建的对练角色。世界已经回收实体时，ID 查询自然为空。
        private void ReleaseFrameSequencePair()
        {
            if (_sequenceEntityID != 0)
                this.GetLogicWorld()?.GetEntityWithComID(_sequenceEntityID)?.Destroy();
            if (_sequenceEnemyID != 0)
                this.GetLogicWorld()?.GetEntityWithComID(_sequenceEnemyID)?.Destroy();
            _sequenceEntityID = _sequenceEnemyID = 0;
            _frameContacts?.Dispose();
            _frameContacts = null;
        }

        // 按配置创建或复用序列帧角色，由 Init 状态装配表现与判定体。
        private void EnsureFrameSequenceActor(ref long entityID, int configId, float x)
        {
            var svc = G.CustomLogic;
            LogicEntity entity = null;
            MainFsmGenInfo genInfo = null;
            EntityMainFSMLogic logic = null;
            try
            {
                var world = this.GetLogicWorld();
                if (entityID != 0 && world.GetEntityWithComID(entityID) != null)
                    return;

                entity = world.CreateEntity();
                entity.AddComID(entity.ID);
                // 图集锚点在脚底，位置略低于中心，并在现有敌人之前。
                entity.SetPosition(new Vector3(x, -2.5f, -3f));

                genInfo = MainFsmGenInfo.New(svc, this.GetMetaWorld(), entity);
                genInfo.LogicConfigID = configId;
                genInfo.ConfigContainerName = LogicContainerKey.LogicConfigs_EntityFSM;
                logic = svc.CreateLogic<EntityMainFSMLogic>(genInfo);
                if (logic == null)
                    throw new InvalidOperationException($"无法创建序列帧角色主状态机 {genInfo.LogicConfigID}。");
                logic.SetVar(CvKey.CV_FrameContacts, _frameContacts);
                entity.AddComFSM(logic);
                entityID = entity.ID;
            }
            catch (Exception error)
            {
                // 装配失败时只回收尚未移交给状态机或实体的池对象。
                if (logic == null)
                    svc.DestroyGenInfo(genInfo);
                else if (!entity.hasComFSM || entity.comFSM.Logic != logic)
                    svc.DestroyLogic(logic);
                entity?.Destroy();
                this.LogError($"序列帧角色创建失败：{error.Message}");
            }
        }
    }
}
