using System.Collections.Generic;
using UnityEngine;

namespace ActKit.Data
{
    /// <summary>动画中的一帧：显示哪个精灵、停留多久、带哪些框和事件。加载后不可变。</summary>
    public sealed class FrameSpec
    {
        /// <summary>表示该帧不显示任何精灵的编号。</summary>
        public const int HiddenSprite = -1;

        /// <summary>表示无限停留的时长，只会出现在末帧。</summary>
        public const int InfiniteTicks = -1;

        /// <summary>在所属动画中的下标，从 0 起。</summary>
        public int Index { get; }

        /// <summary>精灵编号，<see cref="HiddenSprite"/> 表示不显示。</summary>
        public int SpriteId { get; }

        /// <summary>停留的 tick 数，<see cref="InfiniteTicks"/> 表示无限停留。</summary>
        public int Ticks { get; }

        /// <summary>画面偏移，像素，x 指向面朝方向、y 向上。不影响框。</summary>
        public Vector2 Offset { get; }

        /// <summary>画面翻转，与角色朝向叠加后作用于精灵。不影响框。</summary>
        public bool FlipX { get; }

        public bool FlipY { get; }

        /// <summary>本帧生效的全部框：自身声明的框在前，按通道继承的默认框在后，同通道内保持声明顺序。</summary>
        public IReadOnlyList<FrameBox> Boxes { get; }

        /// <summary>进入本帧时按顺序派发的事件。</summary>
        public IReadOnlyList<FrameEvent> Events { get; }

        public PropertyBag Properties { get; }

        public bool IsHidden => SpriteId == HiddenSprite;

        public bool IsInfinite => Ticks == InfiniteTicks;

        internal FrameSpec(int index, int spriteId, int ticks, Vector2 offset, bool flipX, bool flipY,
            IReadOnlyList<FrameBox> boxes, IReadOnlyList<FrameEvent> events, PropertyBag properties)
        {
            Index = index;
            SpriteId = spriteId;
            Ticks = ticks;
            Offset = offset;
            FlipX = flipX;
            FlipY = flipY;
            Boxes = boxes;
            Events = events;
            Properties = properties;
        }
    }
}
