namespace ActKit.Sensing
{
    /// <summary>
    /// 接收通过过滤的接触，由上层实现并注入 <see cref="ContactWorld"/>。
    /// 回调在 <see cref="ContactWorld.Tick"/> 内同步发生；回调里可以切换动画或注销参与者，几何判定仍以本 tick 开始时的快照为准。
    /// </summary>
    public interface IContactListener
    {
        /// <summary>接收本拍已通过过滤的框接触。</summary>
        void OnContact(in BoxContact contact);
    }
}
