using System;

namespace ActKit.Data
{
    /// <summary>帧包 JSON 格式错误或数据不合法。消息中带有出错的动画编号与帧序号，便于定位数据源。</summary>
    public sealed class FramePackFormatException : FormatException
    {
        public FramePackFormatException(string message) : base(message) { }

        public FramePackFormatException(string message, Exception inner) : base(message, inner) { }
    }
}
