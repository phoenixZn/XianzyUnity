using System;

namespace ActKit.Sensing
{
    /// <summary>清版纵深过滤：双方纵深相差不超过容差才算接触，避免不同线上的角色互相命中。横版场景不需要注入。</summary>
    public sealed class DepthBandFilter : IContactFilter
    {
        //////////////////////////////////////////////////////////////////////////
        /// This:

        /// <summary>允许的纵深差上限，像素，含边界。</summary>
        public float Tolerance { get; }

        /// <summary>按像素设置能够命中的最大纵深差。</summary>
        public DepthBandFilter(float tolerance)
        {
            if (tolerance < 0f) throw new ArgumentOutOfRangeException(nameof(tolerance));
            Tolerance = tolerance;
        }

        //////////////////////////////////////////////////////////////////////////
        /// IContactFilter:

        /// <inheritdoc/>
        public bool Accept(in BoxContact contact) => Math.Abs(contact.SourceDepth - contact.TargetDepth) <= Tolerance;
    }
}
