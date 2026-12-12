using System;
using EnhancedUI.EnhancedScroller;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;
using static EnhancedUI.EnhancedScroller.EnhancedScroller;

namespace Xease.UI
{
    /// <summary>
    /// 垂直列表一行内的水平对齐。
    /// </summary>
    public enum PivotHorizontal
    {
        [LabelText("左对齐")]
        Left,
        [LabelText("单个item居中对齐")]
        Center, // 按每组固定个数居中
        [LabelText("居中对齐")]
        Middle, // 按当前真实个数居中
        [LabelText("右对齐")]
        Right,
    }

    /// <summary>
    /// 水平列表一列内的垂直对齐。
    /// </summary>
    public enum PivotVerticle
    {
        [LabelText("上对齐")]
        Top,
        [LabelText("单个item居中对齐")]
        Center,
        [LabelText("居中对齐")]
        Middle,
        [LabelText("下对齐")]
        Bottom,
    }

    /// <summary>
    /// EnhancedScroller 的格子封装：一组 cell 对应若干数据项，并转发对象池回调。
    /// </summary>
    public class ScrollerPro : EnhancedScroller, IEnhancedScrollerDelegate
    {
        //////////////////////////////////////////////////////////////////////////
        /// IEnhancedScrollerDelegate:

        /// <summary>复用物理组时重新写入当前模板和有效数据区间。</summary>
        public EnhancedScrollerCellView GetCellView(EnhancedScroller scroller, int dataIndex, int cellIndex)
        {
            var group = (GroupBase)scroller.GetCellView(groupPrefab);
            group.scrollerPro = this;
            group.gridCount = NumberOfCellsPerRow;
            group.groupSize = groupPrefab.groupSize;
            group.BoundCellIndex = cellIndex;
            GetGroupRange(dataIndex, group.gridCount, out var start, out var end);
            group.SetGroup(dataIndex, start, end);
            group.name = "Group " + group.groupStart + " to " + group.groupEnd;
            return group;
        }

        /// <summary>返回给定数据组在滚动方向上所需的尺寸。</summary>
        public float GetCellViewSize(EnhancedScroller scroller, int dataIndex)
        {
            return GetGroupSizeHandler?.Invoke(dataIndex) ?? 0;
        }

        /// <summary>包含未填满的最后一组。</summary>
        public int GetNumberOfCells(EnhancedScroller scroller)
        {
            var count = GetDataCountHandler?.Invoke() ?? 0;
            return count > 0 ? GetGroupIndex(count - 1) + 1 : 0;
        }

        //////////////////////////////////////////////////////////////////////////
        /// EnhancedScroller:override

        /// <summary>滚动和绑定回调退出后再统一处理布局变化，保留基类的速度限制。</summary>
        protected override void LateUpdate()
        {
            base.LateUpdate();
            LayoutHandler?.Invoke();
        }

        /// <summary>节点被直接禁用或销毁时同时取消列表层的动画和待执行跳转。</summary>
        protected override void OnDisable()
        {
            base.OnDisable();
            DisabledHandler?.Invoke();
        }

        //////////////////////////////////////////////////////////////////////////
        /// This:

        public Action<GroupBase, int, int> GetObjectHandler; // 显示一组中的某一项
        public Action<int> ReturnObjectHandler; // 回收数据索引
        public Action<int> ProvideDataHandler; // 刷新数据索引
        public Func<int, int> GetGroupSizeHandler; // 按组索引返回主轴尺寸
        public Func<int> GetDataCountHandler; // 数据总数
        internal Action<GroupBase, int> RecycleItemHandler; // 带物理组的归还通知，区分循环中的多个副本
        internal Action LayoutHandler; // 由当前列表合并测量和视口变化
        internal Action DisabledHandler; // 禁用时通知列表取消独立动画

        [ShowIf("@this.scrollDirection == ScrollDirectionEnum.Vertical")]
        public PivotHorizontal pivotHorizontal; // 垂直列表的行内水平对齐

        [ShowIf("@this.scrollDirection == ScrollDirectionEnum.Horizontal")]
        public PivotVerticle pivotVertical; // 水平列表的列内垂直对齐

        [LabelText("是否需要滚动")]
        public bool needScroller = true; // 为假时关掉 ScrollRect 的双向滚动

        public GroupBase groupPrefab; // 作为 cell 模板的组
        public bool isGrid; // 为真时一组内排多个 item
        bool _delegateBound; // Delegate 与滚动开关是否已绑定

        /// <summary>底层滚动接口。</summary>
        public EnhancedScroller Scroller => this;

        /// <summary>模板未就绪或视口过窄时至少保留一个位置，保证索引换算有效。</summary>
        public int NumberOfCellsPerRow => groupPrefab == null ? 1 : Math.Max(1, groupPrefab.gridCount);

        // 容器的交叉轴按视口拉伸，组内坐标从布局内边距之后算起。
        internal float GetCrossAxisSize(Vector2 viewport)
        {
            var size = scrollDirection == ScrollDirectionEnum.Vertical
                ? viewport.x - (padding?.horizontal ?? 0)
                : viewport.y - (padding?.vertical ?? 0);
            return Mathf.Max(0, size);
        }

        /// <summary>把数据项索引换算为数据组号。</summary>
        public int GetGroupIndex(int itemIndex)
        {
            return itemIndex < 0 ? -1 : itemIndex / NumberOfCellsPerRow;
        }

        /// <summary>返回有效数据组的首项索引，空组返回 -1。</summary>
        public int GetFirstItemIndex(int groupIndex)
        {
            GetGroupRange(groupIndex, NumberOfCellsPerRow, out var start, out _);
            return start;
        }

        /// <summary>返回有效数据组的末项索引，尾组只算实际存在的数据。</summary>
        public int GetLastItemIndex(int groupIndex)
        {
            GetGroupRange(groupIndex, NumberOfCellsPerRow, out _, out var end);
            return end;
        }

        // 首尾索引共用同一次数据计数。先校验组号，避免无效输入乘容量时溢出。
        private void GetGroupRange(int group, int capacity, out int start, out int end)
        {
            var count = GetDataCountHandler?.Invoke() ?? 0;
            if (group < 0 || count <= 0 || group > (count - 1) / capacity)
            {
                start = end = -1;
                return;
            }

            start = group * capacity;
            end = start + Math.Min(capacity, count - start) - 1;
        }

        /// <summary>
        /// 绑定委托，并按 needScroller 开关滚动。不可做成 Awake：会挡住基类 private Awake，Instantiate 时 OnEnable 空引用。
        /// </summary>
        public void Initialize()
        {
            if (_delegateBound)
                return;

            _delegateBound = true;
            Delegate = this;
            cellViewVisibilityChanged = CellViewVisibilityChanged;
            cellViewInstantiated = CellViewInstantiated;
            SetScroll(needScroller);
        }

        /// <summary>
        /// 开关滚动。开启时方向跟 scrollDirection 走。
        /// </summary>
        public void SetScroll(bool enable)
        {
            needScroller = enable;
            var scrollRect = GetComponent<ScrollRect>();
            if (scrollRect == null)
                return;

            if (enable)
            {
                scrollRect.horizontal = scrollDirection == ScrollDirectionEnum.Horizontal;
                scrollRect.vertical = scrollDirection == ScrollDirectionEnum.Vertical;
            }
            else
            {
                scrollRect.horizontal = false;
                scrollRect.vertical = false;
            }
        }

        // 仅在列表最终释放时销毁组。临时隐藏和数据更新由 ReloadData 保留缓存。
        internal void ReleaseGroups()
        {
            ClearAll();
            groupPrefab = null;
            Delegate = null;
            cellViewVisibilityChanged -= CellViewVisibilityChanged;
            cellViewInstantiated -= CellViewInstantiated;
            _delegateBound = false;
        }

        /// <summary>
        /// cell 可见性变化时刷新组内 item。
        /// </summary>
        public void CellViewVisibilityChanged(EnhancedScrollerCellView cellView)
        {
            var group = cellView as GroupBase;
            group.RefreshCellView();
        }

        /// <summary>
        /// 实例化 cell 后激活节点。
        /// </summary>
        public void CellViewInstantiated(EnhancedScroller scroller, EnhancedScrollerCellView cellView)
        {
            cellView.gameObject.SetActive(true);
        }
    }
}
