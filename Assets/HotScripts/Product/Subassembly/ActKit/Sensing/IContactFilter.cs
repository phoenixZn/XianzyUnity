namespace ActKit.Sensing
{
    /// <summary>
    /// 由上层注入的接触规则，决定一次几何相交是否算数，例如纵深是否对齐、是否同队、招式是否已命中过。
    /// 返回 false 时管理器继续尝试这对参与者的下一对框。
    /// </summary>
    public interface IContactFilter
    {
        /// <summary>返回是否接受这一对框的接触。</summary>
        bool Accept(in BoxContact contact);
    }
}
