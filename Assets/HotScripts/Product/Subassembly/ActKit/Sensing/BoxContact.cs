using ActKit.Data;
using UnityEngine;

namespace ActKit.Sensing
{
    /// <summary>
    /// 一次框接触：<see cref="Source"/> 的某个框与 <see cref="Target"/> 的某个框在判定平面上相交。
    /// 只陈述几何事实，是否构成命中、如何结算由注入的过滤器与监听者决定。矩形与纵深取自本 tick 开始时的快照。
    /// </summary>
    public readonly struct BoxContact
    {
        /// <summary>记录一对相交框及检测时的坐标快照，供过滤和反馈共同使用。</summary>
        public BoxContact(BoxBody source, BoxBody target, FrameBox sourceBox, FrameBox targetBox,
            Rect sourceRect, Rect targetRect, Rect overlap, float sourceDepth, float targetDepth)
        {
            Source = source;
            Target = target;
            SourceBox = sourceBox;
            TargetBox = targetBox;
            SourceRect = sourceRect;
            TargetRect = targetRect;
            Overlap = overlap;
            SourceDepth = sourceDepth;
            TargetDepth = targetDepth;
        }

        /// <summary>通道对中前一个通道（如攻击）所属的参与者。</summary>
        public BoxBody Source { get; }

        /// <summary>通道对中后一个通道（如受击）所属的参与者。</summary>
        public BoxBody Target { get; }

        /// <summary>源参与者当前帧上产生接触的框。</summary>
        public FrameBox SourceBox { get; }

        /// <summary>目标参与者当前帧上产生接触的框。</summary>
        public FrameBox TargetBox { get; }

        /// <summary>源框在判定平面上的矩形，像素。</summary>
        public Rect SourceRect { get; }

        /// <summary>目标框在判定平面上的矩形，单位为像素。</summary>
        public Rect TargetRect { get; }

        /// <summary>两框的相交部分，可用于定位命中特效。</summary>
        public Rect Overlap { get; }

        /// <summary>检测时源参与者的纵深，单位为像素。</summary>
        public float SourceDepth { get; }

        /// <summary>检测时目标参与者的纵深，单位为像素。</summary>
        public float TargetDepth { get; }
    }
}
