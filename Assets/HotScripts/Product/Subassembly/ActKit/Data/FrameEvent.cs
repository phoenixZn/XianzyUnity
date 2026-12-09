namespace ActKit.Data
{
    /// <summary>进入某帧时派发的自定义事件。名称与参数含义由使用方约定，底层只负责按顺序送达。</summary>
    public sealed class FrameEvent
    {
        public string Name { get; }

        public PropertyBag Args { get; }

        internal FrameEvent(string name, PropertyBag args)
        {
            Name = name;
            Args = args;
        }
    }
}
