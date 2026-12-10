namespace Xease.CoreGame
{
    public partial class LogicConfig_EntityFSM
    {
        // 序列帧演示角色的独立主状态配置。
        internal const int FrameSequenceDemoConfigId = 3900002;
        // 练习敌人的主状态机，只在站立与受击之间切换。
        internal const int FrameSequenceEnemyConfigId = 3900003;

        private void InitConfigs_FrameSequenceDemo()
        {
            const string init = "MST_Init";
            const string walk = "MST_Walk";
            const string run = "MST_Run";
            const string punch = "MST_Punch";
            const string kick = "MST_Kick";
            const string idle = "MST_Idle";
            const string hurt = "MST_Hurt";

            AddConfig(FrameSequenceDemoConfigId, new()
            {
                FSM(init, new()
                {
                    CustomState<FrameSequenceInit>(init, walk, null),
                    CustomState<FrameSequenceWalkState>(walk, run, null),
                    CustomState<FrameSequenceRunState>(run, punch, null),
                    CustomState<FrameSequencePunchState>(punch, kick, null),
                    CustomState<FrameSequenceKickState>(kick, walk, null),
                }),
            }).DefaultVar(env => ConfigureActor(env, "player-style", "player-poses", 1));

            AddConfig(FrameSequenceEnemyConfigId, new()
            {
                FSM(init, new()
                {
                    CustomState<FrameSequenceInit>(init, idle, null),
                    CustomState<FrameSequenceIdleState>(idle, hurt, null),
                    CustomState<FrameSequenceHurtState>(hurt, idle, null),
                }),
            }).DefaultVar(env => ConfigureActor(env, "partner-style", "partner-poses", -1));

            // 两张图集共用像素比例，朝向同时用于精灵和帧内判定框。
            void ConfigureActor(VarEnv env, string pack, string atlas, int facing)
            {
                env.WriteVar(CvKey.CV_FramePackLocation, pack);
                env.WriteVar(CvKey.CV_FrameBodyAtlasKey, "body");
                env.WriteVar(CvKey.CV_FrameBodyAtlasLocation, atlas);
                env.WriteVar(CvKey.CV_FrameFacing, facing);
                env.WriteVar(CvKey.CV_FramePixelsPerUnit, 6.4f);
                // 角色绘制在测试粒子前方，保证拳脚可见。
                env.WriteVar(CvKey.CV_FrameDisplaySortingOrder, 101);
            }
        }
    }
}
