using UnityEngine;

namespace ActKit.Data
{
    /// <summary>精灵在图集中的位置与锚点。只描述切图方式，纹理由 <see cref="FrameSpriteLibrary"/> 的调用方提供。</summary>
    public sealed class FrameSpriteDef
    {
        public int Id { get; }

        /// <summary>图集键，与帧包外部提供的纹理对应。</summary>
        public string Atlas { get; }

        /// <summary>图集内的矩形，像素，从 PNG 左上角量取，y 向下。</summary>
        public RectInt Area { get; }

        /// <summary>锚点在矩形内距左上角的像素位置，y 向下。</summary>
        public Vector2 Pivot { get; }

        internal FrameSpriteDef(int id, string atlas, RectInt area, Vector2 pivot)
        {
            Id = id;
            Atlas = atlas;
            Area = area;
            Pivot = pivot;
        }
    }
}
