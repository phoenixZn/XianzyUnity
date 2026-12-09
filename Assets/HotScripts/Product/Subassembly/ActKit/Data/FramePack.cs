using System.Collections.Generic;

namespace ActKit.Data
{
    /// <summary>
    /// 一个角色或物件的帧数据包：精灵切图表与全部动画。只负责格式、解析与查找，不持有纹理，也不关心数据如何被使用。
    /// 解析后不可变，多个播放器可共享同一实例。格式说明见 <c>FramePackJson.cs</c> 中各 DTO 的注释。
    /// </summary>
    public sealed class FramePack
    {
        /// <summary>JSON 根对象 <c>format</c> 字段的固定值。</summary>
        public const string FormatTag = "actkit.framepack";

        /// <summary>当前支持的 JSON 格式版本。</summary>
        public const int FormatVersion = 1;

        private readonly Dictionary<int, FrameAnimation> animationsById = new Dictionary<int, FrameAnimation>();
        private readonly Dictionary<string, FrameAnimation> animationsByName = new Dictionary<string, FrameAnimation>();
        private readonly Dictionary<int, FrameSpriteDef> spritesById = new Dictionary<int, FrameSpriteDef>();

        public string Name { get; }

        public PropertyBag Properties { get; }

        /// <summary>按数据中的声明顺序排列。</summary>
        public IReadOnlyList<FrameAnimation> Animations { get; }

        /// <summary>网格展开的精灵在前，单独声明的精灵在后。</summary>
        public IReadOnlyList<FrameSpriteDef> Sprites { get; }

        internal FramePack(string name, PropertyBag properties, FrameAnimation[] animations, FrameSpriteDef[] sprites)
        {
            Name = name;
            Properties = properties;
            Animations = animations;
            Sprites = sprites;
            foreach (var animation in animations)
            {
                animationsById.Add(animation.Id, animation);
                if (animation.Name.Length > 0) animationsByName.Add(animation.Name, animation);
            }
            foreach (var sprite in sprites) spritesById.Add(sprite.Id, sprite);
        }

        /// <summary>解析并校验帧包 JSON。数据不合法时抛出 <see cref="FramePackFormatException"/>，消息指明出错位置。</summary>
        public static FramePack Parse(string json) => new FramePackReader().Read(json);

        public bool TryGetAnimation(int id, out FrameAnimation animation) => animationsById.TryGetValue(id, out animation);

        public bool TryGetAnimation(string name, out FrameAnimation animation)
        {
            animation = null;
            return name != null && animationsByName.TryGetValue(name, out animation);
        }

        /// <summary>按编号查找动画，不存在时抛出 <see cref="KeyNotFoundException"/>。</summary>
        public FrameAnimation GetAnimation(int id)
        {
            if (animationsById.TryGetValue(id, out var animation)) return animation;
            throw new KeyNotFoundException("帧包 " + Name + " 中没有动画 " + id);
        }

        /// <summary>按名称查找动画，不存在时抛出 <see cref="KeyNotFoundException"/>。</summary>
        public FrameAnimation GetAnimation(string name)
        {
            if (TryGetAnimation(name, out var animation)) return animation;
            throw new KeyNotFoundException("帧包 " + Name + " 中没有名为 " + name + " 的动画");
        }

        public bool TryGetSprite(int id, out FrameSpriteDef sprite) => spritesById.TryGetValue(id, out sprite);
    }
}
