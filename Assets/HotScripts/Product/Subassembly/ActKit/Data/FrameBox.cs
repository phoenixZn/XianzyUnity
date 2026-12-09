using System;
using UnityEngine;

namespace ActKit.Data
{
    /// <summary>
    /// 帧上的一个判定框，按角色面朝右的姿态描述，原点为角色脚底锚点，y 向上，单位为像素。
    /// 底层只关心通道与几何，通道含义（攻击、受击、推挤等）及扩展数据由使用方约定。
    /// </summary>
    public sealed class FrameBox
    {
        /// <summary>通道名，按序号比较（区分大小写）。</summary>
        public string Channel { get; }

        /// <summary>面朝右时的局部矩形，(xMin, yMin) 为左下角。</summary>
        public Rect Local { get; }

        public PropertyBag Properties { get; }

        /// <summary>代码中构造框，例如投射物的固定框。宽高必须为正。</summary>
        public FrameBox(string channel, Rect local, PropertyBag properties = null)
        {
            if (string.IsNullOrEmpty(channel)) throw new ArgumentException("框的通道不能为空", nameof(channel));
            if (!(local.width > 0f && local.height > 0f)) throw new ArgumentException("框的宽高必须为正", nameof(local));
            Channel = channel;
            Local = local;
            Properties = properties ?? PropertyBag.Empty;
        }

        /// <summary>按朝向换算到局部空间：<paramref name="facing"/> 小于 0 时沿锚点竖线镜像。</summary>
        public Rect Oriented(int facing)
        {
            if (facing >= 0) return Local;
            return new Rect(-Local.xMax, Local.yMin, Local.width, Local.height);
        }
    }
}
