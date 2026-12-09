using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ActKit.Data
{
    /// <summary>
    /// 按帧包的切图表从图集纹理切出 <see cref="Sprite"/>。纹理由调用方按图集键提供，加载方式（Resources、Addressables 等）与本类无关。
    /// 本类拥有切出的 Sprite，<see cref="Dispose"/> 时销毁；纹理仍归调用方所有。
    /// </summary>
    public sealed class FrameSpriteLibrary : IDisposable
    {
        private readonly Dictionary<int, Sprite> sprites = new Dictionary<int, Sprite>();
        private bool disposed;

        /// <summary>每个 Unity 单位对应的像素数，切图与画面偏移换算共用。</summary>
        public float PixelsPerUnit { get; }

        /// <summary>
        /// 立即切出帧包中的全部精灵。<paramref name="resolveAtlas"/> 每个图集键只调用一次，返回 null 或矩形越出纹理时抛出 <see cref="InvalidOperationException"/>。
        /// </summary>
        public FrameSpriteLibrary(FramePack pack, Func<string, Texture2D> resolveAtlas, float pixelsPerUnit = 1f)
        {
            if (pack == null) throw new ArgumentNullException(nameof(pack));
            if (resolveAtlas == null) throw new ArgumentNullException(nameof(resolveAtlas));
            if (!(pixelsPerUnit > 0f)) throw new ArgumentOutOfRangeException(nameof(pixelsPerUnit));
            PixelsPerUnit = pixelsPerUnit;

            var atlases = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
            try
            {
                foreach (var def in pack.Sprites)
                {
                    if (!atlases.TryGetValue(def.Atlas, out var texture))
                    {
                        texture = resolveAtlas(def.Atlas);
                        if (!texture) throw new InvalidOperationException("帧包 " + pack.Name + " 缺少图集 " + def.Atlas);
                        atlases.Add(def.Atlas, texture);
                    }
                    sprites.Add(def.Id, Cut(texture, def, pack.Name));
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        /// <summary>取精灵。<see cref="FrameSpec.HiddenSprite"/> 或未知编号返回 null。</summary>
        public Sprite Get(int spriteId) => sprites.TryGetValue(spriteId, out var sprite) ? sprite : null;

        public bool TryGet(int spriteId, out Sprite sprite) => sprites.TryGetValue(spriteId, out sprite);

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var sprite in sprites.Values)
            {
                if (!sprite) continue;
                // 编辑器非播放状态下不允许 Destroy，批处理检查和编辑器工具会走这一分支。
                if (Application.isPlaying) Object.Destroy(sprite);
                else Object.DestroyImmediate(sprite);
            }
            sprites.Clear();
        }

        // 帧包按 PNG 左上角量取矩形和锚点，Unity 的纹理坐标从左下角起，这里统一翻转 y。
        private Sprite Cut(Texture2D texture, FrameSpriteDef def, string packName)
        {
            var area = def.Area;
            if (area.xMin < 0 || area.yMin < 0 || area.xMax > texture.width || area.yMax > texture.height)
                throw new InvalidOperationException("帧包 " + packName + " 的精灵 " + def.Id + " 越出图集 " + def.Atlas +
                    "（" + texture.width + "×" + texture.height + "）");
            var rect = new Rect(area.x, texture.height - area.yMax, area.width, area.height);
            var pivot = new Vector2(def.Pivot.x / area.width, 1f - def.Pivot.y / area.height);
            var sprite = Sprite.Create(texture, rect, pivot, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = packName + "#" + def.Id;
            return sprite;
        }
    }
}
