using System;
using ActKit.Data;
using ActKit.Playback;
using UnityEngine;
#if CONSOLE_CLIENT
using System.IO;
#endif

namespace Xease.CoreGame
{
    public partial class DemoModePlaying : IFramePlaybackListener
    {
        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 帧包资源地址与命令行文件名共用。
        private const string FramePackLocation = "player-style";
        // 源动作表的时间单位，每秒推进的逻辑拍数。
        private const int TicksPerSecond = 60;
        // 单次更新允许补跑的拍数，避免长帧阻塞当前玩法。
        private const int MaxCatchUpTicks = 8;
        // 每个循环动作完整展示的遍数。
        private const int LoopsPerAction = 3;
        // 行走、奔跑、出拳、踢腿在玩家帧包中的 ID，顺序即演示顺序。
        private readonly int[] _sequenceActions = { 3, 4, 15, 16 };
        // Playing 持有当前角色的引用，离开时解除 Retain，防止误操作被复用的实体。
        private LogicEntity _sequenceEntity;
        // 同一包装在两个宿主推进，Unity 额外绑定画面；由实体的 ViewComponent 释放。
        private FrameSequenceViewWrapper _sequenceView;
        // 当前动作在演示顺序中的位置。
        private int _sequenceIndex;

        // 只在进入 Playing 时创建角色。资源错误不影响原有刷怪和输入。
        private void StartFrameSequence()
        {
            StopFrameSequence();
            try
            {
                var pack = FramePack.Parse(ReadFramePackText());
                foreach (int id in _sequenceActions)
                {
                    var action = pack.GetAnimation(id);
                    if (!action.Loops || action.TotalTicks == FrameSpec.InfiniteTicks)
                        throw new InvalidOperationException($"演示动作 {id} 无法按完整循环切换。");
                }

                _sequenceView = new FrameSequenceViewWrapper(pack, TicksPerSecond, MaxCatchUpTicks, this);
                _sequenceEntity = this.GetLogicWorld().CreateEntity();
                _sequenceEntity.Retain(this);
                // 图集锚点在脚底，位置略低于中心，并在现有敌人之前。
                _sequenceEntity.SetPosition(new Vector3(0f, -2.5f, -3f));
                _sequenceEntity.SetComView(_sequenceView);
                BindFrameSequenceSprites();
                PlaySequenceAction(0, 0);
            }
            catch (Exception error)
            {
                StopFrameSequence();
                this.LogError($"序列帧演示启动失败（{FramePackLocation}）：{error.Message}");
            }
        }

        // 所有 ID 已在启动时校验。每次都从新动作的首帧开始。
        private void PlaySequenceAction(int previousLoops, int previousTicks)
        {
            int id = _sequenceActions[_sequenceIndex];
            _sequenceView.TryPlay(id);
#if CONSOLE_CLIENT
            ConsoleHostBridge.PostEvent($"[FrameSequenceDemo] action={id} previousLoops={previousLoops} previousTicks={previousTicks}");
#endif
        }

        // 先销毁实体及其运行时精灵，再释放图集句柄。也覆盖构造中途失败、尚未完成挂载的情况。
        private void StopFrameSequence()
        {
            if (_sequenceEntity != null)
            {
                if (_sequenceEntity.isEnabled)
                    _sequenceEntity.Destroy();
                _sequenceEntity.Release(this);
                _sequenceEntity = null;
            }
            _sequenceView?.Dispose();
            _sequenceView = null;
            _sequenceIndex = 0;
            ReleaseFrameSequenceAssets();
        }

#if CONSOLE_CLIENT
        // 命令行沿用配置服务的仓库布局，与 Unity 读取同一份数据；无需加载图集。
        private string ReadFramePackText()
        {
            var assetsRoot = LocalizationDiskSource.FindAssetsRoot();
            if (assetsRoot == null)
                throw new DirectoryNotFoundException("找不到工程 Assets 目录。");
            var path = Path.Combine(assetsRoot, "HotAssets", "Demo", "Textures", "ActKitRes", FramePackLocation + ".json");
            return File.ReadAllText(path);
        }
#endif

        // Unity 分部负责贴图与绘制资源；命令行没有这两个步骤。
        partial void BindFrameSequenceSprites();
        partial void ReleaseFrameSequenceAssets();

        //////////////////////////////////////////////////////////////////////////
        /// IFramePlaybackListener:

        /// <summary>本演示只播放画面，忽略动作附带的事件。</summary>
        void IFramePlaybackListener.OnFrameEvent(FrameAnimator animator, FrameEvent frameEvent)
        {
        }

        /// <summary>在完整循环的边界切换，使同一更新内的剩余拍数继续推进新动作。</summary>
        void IFramePlaybackListener.OnAnimationEnded(FrameAnimator animator, bool looped)
        {
            if (!looped || animator.LoopCount < LoopsPerAction)
                return;
            _sequenceIndex = (_sequenceIndex + 1) % _sequenceActions.Length;
            PlaySequenceAction(animator.LoopCount, animator.ElapsedTicks);
        }
    }
}
