using System;
using System.Collections.Generic;
using ActKit.Data;
#if CONSOLE_CLIENT
using System.IO;
#endif

namespace Xease.CoreGame
{
    /// <summary>读取角色主状态机黑板，加载并挂载序列帧主视图，就绪后进入首个动作状态。</summary>
    public sealed partial class FrameSequenceInit : MainStateBase
    {
        //////////////////////////////////////////////////////////////////////////
        /// MainStateBase:override

        /// <summary>在首次播放前完成装配。资源错误只回收当前角色。</summary>
        public override void Enter()
        {
            base.Enter();
            // 保持在 Init，直到主视图已准备好接收首个动作。
            ChooseNextState(StateID);
            if (_ownerEntity == null || _ownerEntity.hasComDeath)
                return;

            var location = GetVar<string>(CvKey.CV_FramePackLocation);
            try
            {
                var view = LoadView(location);
                view.Facing = GetVar(CvKey.CV_FrameFacing, 1);
                var contacts = GetVar<FrameSequenceContacts>(CvKey.CV_FrameContacts);
                view.BindContactClock(contacts?.Register(_ownerEntity, view, GetVar<float>(CvKey.CV_FramePixelsPerUnit)));
                ChooseNextState(DefaultNextStateID);
            }
            catch (Exception error)
            {
                this.LogError($"序列帧角色初始化失败（{location}）：{error.Message}");
                // 当前调用仍在 FSM.Update 内，交给同帧稍后的死亡系统销毁实体。
                _ownerEntity.AddComDeath(null);
            }
        }

        //////////////////////////////////////////////////////////////////////////
        /// This:

        // SetComView 会追加包装，FSM 重置时应复用已经挂在首位的序列帧 View。
        private FrameSequenceViewWrapper LoadView(string location)
        {
            if (_ownerEntity.hasComView && _ownerEntity.comView.Wrappers.Count > 0)
            {
                if (_ownerEntity.comView.Wrappers[0] is not FrameSequenceViewWrapper existing)
                    throw new InvalidOperationException("角色已有其他类型的主视图。");
                if (!existing.IsReady)
                    BindFrameSequenceSprites(existing);
                return existing;
            }

            var pack = FramePack.Parse(ReadFramePackText(location));
            ValidateActions(pack);
            var view = new FrameSequenceViewWrapper(pack);
            try
            {
                BindFrameSequenceSprites(view);
                _ownerEntity.SetComView(view);
                return view;
            }
            catch
            {
                // 完成挂载前，局部创建的精灵和图集句柄仍由 Init 负责回收。
                view.Dispose();
                throw;
            }
        }

        // 从本实体配置的主状态收集动作，使敌人可以使用只含站立和受击的帧包。
        private void ValidateActions(FramePack pack)
        {
            var states = new List<FrameSequenceMainStateBase>();
            GetRootLogic<EntityMainFSMLogic>().MainFsmNode.CollectInterfaceInChildren(ref states);
            foreach (var state in states)
                state.ValidateAction(pack);
        }

#if CONSOLE_CLIENT
        // 命令行宿主用黑板中的帧包地址定位仓库内的同名 JSON。
        private string ReadFramePackText(string location)
        {
            var assetsRoot = LocalizationDiskSource.FindAssetsRoot();
            if (assetsRoot == null)
                throw new DirectoryNotFoundException("找不到工程 Assets 目录。");
            var path = Path.Combine(assetsRoot, "HotAssets", "Demo", "Textures", "ActKitRes", location + ".json");
            return File.ReadAllText(path);
        }
#endif

        // Unity 宿主切出精灵并绑定显示资源，命令行宿主直接使用逻辑播放器。
        partial void BindFrameSequenceSprites(FrameSequenceViewWrapper view);
    }
}
