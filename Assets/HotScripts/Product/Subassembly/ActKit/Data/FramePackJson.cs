using System;

// 字段由 JSON 反序列化器赋值，编译器看不到写入。
#pragma warning disable CS0649

namespace ActKit.Data
{
    // 本文件的类型承载 Unity 和命令行宿主的反序列化结果，字段名就是 JSON 键名。
    // FramePack.Parse 读完后立即校验并转换成不可变的运行时模型，DTO 不向外暴露。
    // 缺省字段沿用 CLR 的默认值，各字段的缺省语义按这一点设计。

    /// <summary>
    /// 帧包根对象。<c>format</c> 固定为 <see cref="FramePack.FormatTag"/>，<c>version</c> 为 <see cref="FramePack.FormatVersion"/>。
    /// 单位统一为像素。图集矩形与锚点从 PNG 左上角量取；框、帧偏移以角色脚底锚点为原点，x 指向面朝方向，y 向上。
    /// </summary>
    [Serializable]
    internal sealed class PackJson
    {
        public string format;
        public int version;
        public string name;
        public GridJson[] grids;
        public SpriteJson[] sprites;
        public AnimationJson[] animations;
        public KeyValueJson[] ext;
    }

    /// <summary>
    /// 等尺寸网格切图。从 (<c>originX</c>, <c>originY</c>) 起按 <c>columns</c> 列从左到右、从上到下排列，
    /// 依次生成编号 <c>firstId</c> 起的 <c>count</c> 个精灵。<c>pivotX</c>/<c>pivotY</c> 是锚点在单格内距左上角的像素位置。
    /// </summary>
    [Serializable]
    internal sealed class GridJson
    {
        public string atlas;
        public int firstId;
        public int count;
        public int columns;
        public int cellWidth;
        public int cellHeight;
        public int originX;
        public int originY;
        public float pivotX;
        public float pivotY;
    }

    /// <summary>单个精灵。<c>x</c>/<c>y</c>/<c>w</c>/<c>h</c> 是图集内的矩形，锚点同样相对矩形左上角。</summary>
    [Serializable]
    internal sealed class SpriteJson
    {
        public int id;
        public string atlas;
        public int x;
        public int y;
        public int w;
        public int h;
        public float pivotX;
        public float pivotY;
    }

    /// <summary>
    /// 一段动画。<c>id</c> 必须非负且在包内唯一；<c>name</c> 可省略，填写时同样唯一。
    /// <c>loopStart</c> 缺省为 0，表示播完末帧后回到首帧；设为 -1 表示只播一次并停在末帧。
    /// <c>defaultBoxes</c> 按通道继承给每一帧，帧内声明了同通道的框即整体覆盖该通道。
    /// </summary>
    [Serializable]
    internal sealed class AnimationJson
    {
        public int id;
        public string name;
        public int loopStart;
        public KeyValueJson[] ext;
        public BoxJson[] defaultBoxes;
        public FrameJson[] frames;
    }

    /// <summary>
    /// 一帧画面。<c>sprite</c> 为 -1 时不显示；<c>ticks</c> 为停留的 tick 数，末帧可写 -1 表示无限停留。
    /// <c>offsetX</c>/<c>offsetY</c> 与 <c>flipX</c>/<c>flipY</c> 只作用于画面，不移动、不翻转框。
    /// <c>clearChannels</c> 列出本帧不继承默认框的通道。<c>events</c> 在进入本帧时按顺序派发。
    /// </summary>
    [Serializable]
    internal sealed class FrameJson
    {
        public int sprite;
        public int ticks;
        public float offsetX;
        public float offsetY;
        public bool flipX;
        public bool flipY;
        public BoxJson[] boxes;
        public string[] clearChannels;
        public EventJson[] events;
        public KeyValueJson[] ext;
    }

    /// <summary>框。(<c>x</c>, <c>y</c>) 是面朝右时的左下角，<c>w</c>/<c>h</c> 必须为正。<c>channel</c> 由使用方约定，例如攻击、受击。</summary>
    [Serializable]
    internal sealed class BoxJson
    {
        public string channel;
        public float x;
        public float y;
        public float w;
        public float h;
        public KeyValueJson[] ext;
    }

    /// <summary>帧事件。<c>name</c> 必填，<c>args</c> 为可选的键值参数。</summary>
    [Serializable]
    internal sealed class EventJson
    {
        public string name;
        public KeyValueJson[] args;
    }

    /// <summary>扩展数据的一项。值一律按字符串保存，由读取方用 <see cref="PropertyBag"/> 转换类型。</summary>
    [Serializable]
    internal sealed class KeyValueJson
    {
        public string key;
        public string value;
    }
}
