using System;
using System.Collections.Generic;
using ActKit.Data;
using ActKit.Playback;
using UnityEngine;

namespace ActKit.Sensing
{
    /// <summary>
    /// 在 <see cref="ContactWorld"/> 中登记的一个参与者。框来自关联播放器的当前帧，或构造时给定的固定框（如投射物）。
    /// 拥有者每个 tick 在 <see cref="ContactWorld.Tick"/> 之前写入位置、纵深、朝向与启用状态；管理器在 Tick 开始时统一拉取。
    /// </summary>
    public sealed class BoxBody
    {
        // 固定判定体在整个登记期间使用的本地框。
        private readonly IReadOnlyList<FrameBox> fixedBoxes;

        /// <summary>框随播放器当前帧变化。</summary>
        public BoxBody(object owner, FrameAnimator animator)
        {
            Owner = owner;
            Animator = animator ?? throw new ArgumentNullException(nameof(animator));
        }

        /// <summary>使用一组固定框，不随动画变化。</summary>
        public BoxBody(object owner, IReadOnlyList<FrameBox> boxes)
        {
            Owner = owner;
            fixedBoxes = boxes ?? throw new ArgumentNullException(nameof(boxes));
        }

        /// <summary>拥有者对象，底层不解释，供过滤器和监听者映射回上层实体。</summary>
        public object Owner { get; }

        /// <summary>关联的播放器；使用固定框时为 null。</summary>
        public FrameAnimator Animator { get; }

        /// <summary>锚点在判定平面上的位置，像素。x 为横向，y 为竖直方向（清版中即离地高度）。</summary>
        public Vector2 Position { get; set; }

        /// <summary>清版场景的纵深坐标，像素。横版保持 0，配合 <see cref="DepthBandFilter"/> 使用。</summary>
        public float Depth { get; set; }

        /// <summary>大于等于 0 面朝右，小于 0 面朝左，框随之镜像。</summary>
        public int Facing { get; set; } = 1;

        /// <summary>为 false 时本 tick 不参与检测，也不被调试层绘制。</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>当前生效的框（未换算到平面坐标）。</summary>
        public IReadOnlyList<FrameBox> CurrentBoxes
        {
            get
            {
                if (Animator == null) return fixedBoxes;
                var frame = Animator.Frame;
                return frame != null ? frame.Boxes : Array.Empty<FrameBox>();
            }
        }

        /// <summary>把框换算到判定平面：按朝向镜像后平移到 <see cref="Position"/>。</summary>
        public Rect PlaneRect(FrameBox box)
        {
            var local = box.Oriented(Facing);
            return new Rect(local.x + Position.x, local.y + Position.y, local.width, local.height);
        }
    }
}
