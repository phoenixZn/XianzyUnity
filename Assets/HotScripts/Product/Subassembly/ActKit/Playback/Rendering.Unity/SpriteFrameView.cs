using System;
using ActKit.Data;
using UnityEngine;

namespace ActKit.Playback
{
    /// <summary>
    /// 把 <see cref="FrameAnimator"/> 的当前帧画到同一物体的 <see cref="SpriteRenderer"/> 上，只做渲染适配，不含逻辑。
    /// 应挂在角色根节点下的子物体上：<see cref="Sync"/> 会按帧偏移覆盖本物体的局部 x、y。排序、颜色等仍由使用方控制。
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteFrameView : MonoBehaviour
    {
        private SpriteRenderer spriteRenderer;
        private FrameAnimator animator;
        private FrameSpriteLibrary sprites;

        /// <summary>角色朝向：大于等于 0 面朝右，小于 0 面朝左。与帧的 FlipX 叠加，并镜像帧偏移的 x。</summary>
        public int Facing { get; set; } = 1;

        public SpriteRenderer Renderer => spriteRenderer ? spriteRenderer : spriteRenderer = GetComponent<SpriteRenderer>();

        /// <summary>绑定播放器与精灵库。两者生命周期由调用方管理，本组件不会销毁它们。</summary>
        public void Bind(FrameAnimator animator, FrameSpriteLibrary sprites)
        {
            this.animator = animator ?? throw new ArgumentNullException(nameof(animator));
            this.sprites = sprites ?? throw new ArgumentNullException(nameof(sprites));
        }

        /// <summary>按当前帧刷新精灵、翻转与偏移。通常在当帧所有 tick 推进完之后调用一次。</summary>
        public void Sync()
        {
            var frame = animator?.Frame;
            var target = Renderer;
            if (frame == null)
            {
                target.sprite = null;
                return;
            }
            bool mirrored = Facing < 0;
            target.sprite = sprites.Get(frame.SpriteId);
            target.flipX = mirrored ^ frame.FlipX;
            target.flipY = frame.FlipY;
            float unit = 1f / sprites.PixelsPerUnit;
            var local = transform.localPosition;
            transform.localPosition = new Vector3(frame.Offset.x * (mirrored ? -unit : unit), frame.Offset.y * unit, local.z);
        }
    }
}
