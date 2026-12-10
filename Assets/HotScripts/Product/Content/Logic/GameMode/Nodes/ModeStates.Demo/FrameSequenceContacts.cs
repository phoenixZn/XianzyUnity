using System;
using ActKit.Playback;
using ActKit.Sensing;
using UnityEngine;

namespace Xease.CoreGame
{
    /// <summary>在同一固定节拍推进演示双方的动作，用当拍的攻击框与身体框向目标主状态机派发受击。</summary>
    internal sealed partial class FrameSequenceContacts : IContactListener, IDisposable
    {
        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 帧包声明的源框、目标框通道。
        private const string AttackChannel = "attack";
        private const string HurtChannel = "hurt";
        // 本次 Playing 的碰撞世界和时钟，角色之间共用，跨显示帧保留余量。
        private readonly ContactWorld _world;
        private readonly FixedTickClock _clock = new(FrameSequenceViewWrapper.DefaultTicksPerSecond,
            FrameSequenceViewWrapper.DefaultMaxCatchUpTicks);

        internal FrameSequenceContacts()
        {
            _world = new ContactWorld(null, this);
            _world.AddChannelPair(AttackChannel, HurtChannel);
        }

        // 登记随当前 View 的播放帧变化的判定体，返回的登记由 View 负责释放。
        internal IDisposable Register(LogicEntity entity, FrameSequenceViewWrapper view, float pixelsPerUnit) =>
            new Actor(_world, entity, view, pixelsPerUnit);

        // 每一拍先推进双方，再检测这一拍的交集。单个显示帧内的短攻击窗口也能命中。
        internal void Advance(float dt)
        {
            SyncDebugOverlay();
            int ticks = _clock.Advance(dt);
            if (ticks == 0)
                return;

            var bodies = _world.Bodies;
            for (int tick = 0; tick < ticks; tick++)
            {
                for (int i = 0; i < bodies.Count; i++)
                    ((Actor)bodies[i].Owner).Tick();
                _world.Tick();
            }
            for (int i = 0; i < bodies.Count; i++)
                ((Actor)bodies[i].Owner).View.PresentContactFrame();
        }

        // Unity 分部将调试层绑定到当前检测世界，并在模式销毁时回收显示对象。
        partial void SyncDebugOverlay();
        partial void ReleaseDebugOverlay();

        /// <summary>登记期间持有实体和显示包装，按角色的像素比例将实体脚底位置换算到判定平面。</summary>
        private sealed class Actor : IDisposable
        {
            //////////////////////////////////////////////////////////////////////////
            /// This:

            // 随此角色 View 一起注销的判定体。
            private readonly ContactWorld _world;
            private readonly BoxBody _body;
            // 本场对练只有一个对手，同一段连续攻击有效帧最多向其派发一次受击。
            internal bool HitDuringAttack;

            internal LogicEntity Entity { get; }
            internal FrameSequenceViewWrapper View { get; }
            /// <summary>判定平面与调试绘制共用的图集比例，单位为像素每世界单位。</summary>
            internal float PixelsPerUnit { get; }

            internal Actor(ContactWorld world, LogicEntity entity, FrameSequenceViewWrapper view, float pixelsPerUnit)
            {
                _world = world;
                Entity = entity;
                View = view;
                PixelsPerUnit = pixelsPerUnit;
                _body = new BoxBody(this, view.Animator) { Facing = view.Facing };
                _world.Register(_body);
            }

            internal void Tick()
            {
                _body.Enabled = Entity.hasComFSM && Entity.hasComTransform && !Entity.hasComDeath;
                if (!_body.Enabled)
                    return;

                _body.Animator.Tick();
                _body.Position = (Vector2)Entity.position * PixelsPerUnit;
                _body.Facing = View.Facing;
                if (!HitDuringAttack)
                    return;

                var boxes = _body.CurrentBoxes;
                for (int i = 0; i < boxes.Count; i++)
                    if (boxes[i].Channel == AttackChannel)
                        return;
                HitDuringAttack = false;
            }

            //////////////////////////////////////////////////////////////////////////
            /// IDisposable:

            /// <summary>随 View 换绑或销毁而退出本场检测。</summary>
            public void Dispose() => _world.Unregister(_body);
        }

        //////////////////////////////////////////////////////////////////////////
        /// IContactListener:

        /// <summary>将几何命中同步交给目标的活动状态，下一拍开始推进受击动作。</summary>
        public void OnContact(in BoxContact contact)
        {
            var attacker = (Actor)contact.Source.Owner;
            if (attacker.HitDuringAttack)
                return;

            var target = ((Actor)contact.Target.Owner).Entity;
            attacker.HitDuringAttack = target.comFSM.HandleEntityCommand(target,
                new EntityCommand { CmdType = EntityCmdType.Nt_OnHurt, EntityID = target.ID });
        }

        //////////////////////////////////////////////////////////////////////////
        /// IDisposable:

        /// <summary>角色随各自的 View 注销后，释放本场共用的调试显示。</summary>
        public void Dispose() => ReleaseDebugOverlay();
    }
}
