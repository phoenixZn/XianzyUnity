using System;
using System.Collections.Generic;
using UnityEngine;
#if CONSOLE_CLIENT
using Newtonsoft.Json;
using JsonReadException = Newtonsoft.Json.JsonException;
#else
using JsonReadException = System.ArgumentException;
#endif

namespace ActKit.Data
{
    /// <summary>把帧包 JSON 转成运行时模型，并在转换过程中逐项校验。每次解析使用一个新实例。</summary>
    internal sealed class FramePackReader
    {
        // 当前帧包名称，只用于拼接错误消息。
        private string packName = "";

        internal FramePack Read(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new FramePackFormatException("帧包内容为空");
            PackJson root;
            try
            {
                // 命令行宿主没有原生 JsonUtility，两个宿主只在读取 DTO 时选择各自的解析器。
#if CONSOLE_CLIENT
                root = JsonConvert.DeserializeObject<PackJson>(json);
#else
                root = JsonUtility.FromJson<PackJson>(json);
#endif
            }
            catch (JsonReadException e)
            {
                throw new FramePackFormatException("帧包不是合法的 JSON：" + e.Message, e);
            }
            if (root == null) throw new FramePackFormatException("帧包内容为空");
            packName = root.name ?? "";
            if (root.format != FramePack.FormatTag)
                throw Fail("format 应为 " + FramePack.FormatTag + "，实际为 " + (root.format ?? "空"));
            if (root.version != FramePack.FormatVersion)
                throw Fail("不支持格式版本 " + root.version + "，当前只支持 " + FramePack.FormatVersion);

            var sprites = ReadSprites(root);
            var spriteIds = new HashSet<int>();
            foreach (var sprite in sprites) spriteIds.Add(sprite.Id);
            var animations = ReadAnimations(root.animations, spriteIds);
            return new FramePack(packName, ReadBag(root.ext, "根对象 ext"), animations, sprites);
        }

        private FrameSpriteDef[] ReadSprites(PackJson root)
        {
            var result = new List<FrameSpriteDef>();
            var ids = new HashSet<int>();
            void Add(int id, string atlas, RectInt area, Vector2 pivot, string where)
            {
                if (id < 0) throw Fail(where + "：精灵编号不能为负");
                if (!ids.Add(id)) throw Fail(where + "：精灵编号 " + id + " 重复");
                result.Add(new FrameSpriteDef(id, atlas, area, pivot));
            }

            var grids = root.grids ?? Array.Empty<GridJson>();
            for (int g = 0; g < grids.Length; g++)
            {
                var grid = grids[g];
                string where = "grids[" + g + "]";
                if (grid == null) throw Fail(where + " 为空");
                if (string.IsNullOrEmpty(grid.atlas)) throw Fail(where + " 缺少 atlas");
                if (grid.count <= 0 || grid.columns <= 0 || grid.cellWidth <= 0 || grid.cellHeight <= 0)
                    throw Fail(where + "：count、columns、cellWidth、cellHeight 必须为正");
                for (int k = 0; k < grid.count; k++)
                {
                    var area = new RectInt(grid.originX + k % grid.columns * grid.cellWidth,
                        grid.originY + k / grid.columns * grid.cellHeight, grid.cellWidth, grid.cellHeight);
                    Add(grid.firstId + k, grid.atlas, area, new Vector2(grid.pivotX, grid.pivotY), where);
                }
            }

            var singles = root.sprites ?? Array.Empty<SpriteJson>();
            for (int s = 0; s < singles.Length; s++)
            {
                var sprite = singles[s];
                string where = "sprites[" + s + "]";
                if (sprite == null) throw Fail(where + " 为空");
                if (string.IsNullOrEmpty(sprite.atlas)) throw Fail(where + " 缺少 atlas");
                if (sprite.w <= 0 || sprite.h <= 0) throw Fail(where + "：w、h 必须为正");
                Add(sprite.id, sprite.atlas, new RectInt(sprite.x, sprite.y, sprite.w, sprite.h),
                    new Vector2(sprite.pivotX, sprite.pivotY), where);
            }
            return result.ToArray();
        }

        private FrameAnimation[] ReadAnimations(AnimationJson[] items, HashSet<int> spriteIds)
        {
            items = items ?? Array.Empty<AnimationJson>();
            var result = new FrameAnimation[items.Length];
            var ids = new HashSet<int>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            for (int a = 0; a < items.Length; a++)
            {
                var item = items[a];
                if (item == null) throw Fail("animations[" + a + "] 为空");
                string name = item.name ?? "";
                string where = name.Length > 0 ? "动画 " + item.id + "（" + name + "）" : "动画 " + item.id;
                if (item.id < 0) throw Fail(where + "：id 不能为负");
                if (!ids.Add(item.id)) throw Fail(where + "：id 重复");
                if (name.Length > 0 && !names.Add(name)) throw Fail(where + "：名称重复");
                var frames = item.frames ?? Array.Empty<FrameJson>();
                if (frames.Length == 0) throw Fail(where + "：至少需要一帧");
                if (item.loopStart < FrameAnimation.NoLoop || item.loopStart >= frames.Length)
                    throw Fail(where + "：loopStart " + item.loopStart + " 越界，应为 -1 或 0～" + (frames.Length - 1));

                var defaults = ReadBoxes(item.defaultBoxes, where + " 的 defaultBoxes");
                var specs = new FrameSpec[frames.Length];
                for (int i = 0; i < frames.Length; i++)
                    specs[i] = ReadFrame(frames[i], i, i == frames.Length - 1, defaults, spriteIds, where + " 第 " + i + " 帧");
                result[a] = new FrameAnimation(item.id, name, item.loopStart, specs, ReadBag(item.ext, where + " 的 ext"));
            }
            return result;
        }

        private FrameSpec ReadFrame(FrameJson frame, int index, bool isLast, FrameBox[] defaults,
            HashSet<int> spriteIds, string where)
        {
            if (frame == null) throw Fail(where + " 为空");
            if (frame.ticks == FrameSpec.InfiniteTicks)
            {
                if (!isLast) throw Fail(where + "：只有末帧可以无限停留（ticks = -1）");
            }
            else if (frame.ticks <= 0)
            {
                throw Fail(where + "：ticks 必须为正数，末帧可用 -1 表示无限停留");
            }
            if (frame.sprite != FrameSpec.HiddenSprite && !spriteIds.Contains(frame.sprite))
                throw Fail(where + "：引用了不存在的精灵 " + frame.sprite);

            var own = ReadBoxes(frame.boxes, where);
            var cleared = frame.clearChannels ?? Array.Empty<string>();
            foreach (string channel in cleared)
            {
                if (string.IsNullOrEmpty(channel)) throw Fail(where + "：clearChannels 含空通道名");
                if (HasChannel(own, channel)) throw Fail(where + "：通道 " + channel + " 既声明了框又被清空");
            }

            return new FrameSpec(index, frame.sprite, frame.ticks, new Vector2(frame.offsetX, frame.offsetY),
                frame.flipX, frame.flipY, MergeDefaults(own, defaults, cleared), ReadEvents(frame.events, where),
                ReadBag(frame.ext, where + " 的 ext"));
        }

        // 帧内声明了某通道就整体覆盖该通道的默认框；clearChannels 中的通道不继承。
        private static FrameBox[] MergeDefaults(FrameBox[] own, FrameBox[] defaults, string[] cleared)
        {
            if (defaults.Length == 0) return own;
            var merged = new List<FrameBox>(own);
            foreach (var box in defaults)
            {
                if (HasChannel(own, box.Channel) || Array.IndexOf(cleared, box.Channel) >= 0) continue;
                merged.Add(box);
            }
            return merged.Count == 0 ? Array.Empty<FrameBox>() : merged.ToArray();
        }

        private static bool HasChannel(FrameBox[] boxes, string channel)
        {
            foreach (var box in boxes)
                if (string.Equals(box.Channel, channel, StringComparison.Ordinal)) return true;
            return false;
        }

        private FrameBox[] ReadBoxes(BoxJson[] items, string where)
        {
            if (items == null || items.Length == 0) return Array.Empty<FrameBox>();
            var boxes = new FrameBox[items.Length];
            for (int k = 0; k < items.Length; k++)
            {
                var item = items[k];
                string boxWhere = where + " 的框 " + k;
                if (item == null) throw Fail(boxWhere + " 为空");
                if (string.IsNullOrEmpty(item.channel)) throw Fail(boxWhere + "：缺少 channel");
                if (!(item.w > 0f && item.h > 0f)) throw Fail(boxWhere + "：w、h 必须为正");
                // 通道名在包内大量重复，驻留后比较时多数能走引用相等的捷径。
                boxes[k] = new FrameBox(string.Intern(item.channel), new Rect(item.x, item.y, item.w, item.h),
                    ReadBag(item.ext, boxWhere + " 的 ext"));
            }
            return boxes;
        }

        private FrameEvent[] ReadEvents(EventJson[] items, string where)
        {
            if (items == null || items.Length == 0) return Array.Empty<FrameEvent>();
            var events = new FrameEvent[items.Length];
            for (int k = 0; k < items.Length; k++)
            {
                var item = items[k];
                string eventWhere = where + " 的事件 " + k;
                if (item == null || string.IsNullOrEmpty(item.name)) throw Fail(eventWhere + "：缺少 name");
                events[k] = new FrameEvent(item.name, ReadBag(item.args, eventWhere + " 的 args"));
            }
            return events;
        }

        private PropertyBag ReadBag(KeyValueJson[] items, string where)
        {
            if (items == null || items.Length == 0) return PropertyBag.Empty;
            var pairs = new List<KeyValuePair<string, string>>(items.Length);
            foreach (var item in items)
            {
                if (item == null || string.IsNullOrEmpty(item.key)) throw Fail(where + "：键不能为空");
                foreach (var pair in pairs)
                    if (pair.Key == item.key) throw Fail(where + "：键 " + item.key + " 重复");
                pairs.Add(new KeyValuePair<string, string>(item.key, item.value));
            }
            return new PropertyBag(pairs);
        }

        private FramePackFormatException Fail(string message) =>
            new FramePackFormatException(packName.Length > 0 ? "帧包 " + packName + "：" + message : message);
    }
}
