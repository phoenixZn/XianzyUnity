using System;

namespace ActKit.Sensing
{
    /// <summary>按顺序组合多条接触规则，全部接受才算数；任一拒绝即短路。</summary>
    public sealed class CompositeContactFilter : IContactFilter
    {
        //////////////////////////////////////////////////////////////////////////
        /// This:

        // 构造时复制的规则列表，按顺序检查。
        private readonly IContactFilter[] filters;

        /// <summary>按传入顺序保存接触规则，后续修改调用方的数组不会影响规则顺序。</summary>
        public CompositeContactFilter(params IContactFilter[] filters)
        {
            if (filters == null) throw new ArgumentNullException(nameof(filters));
            if (Array.IndexOf(filters, null) >= 0) throw new ArgumentException("过滤器不能为 null", nameof(filters));
            this.filters = (IContactFilter[])filters.Clone();
        }

        //////////////////////////////////////////////////////////////////////////
        /// IContactFilter:

        /// <inheritdoc/>
        public bool Accept(in BoxContact contact)
        {
            foreach (var filter in filters)
                if (!filter.Accept(in contact)) return false;
            return true;
        }
    }
}
