using EnhancedUI.EnhancedScroller;
using UnityEngine;
using static EnhancedUI.EnhancedScroller.EnhancedScroller;

namespace Xease.UI
{
    /// <summary>一行或一列的可复用容器，保存本次显示时分配的完整数据范围。</summary>
    public class GroupBase : EnhancedScrollerCellView
    {
        //////////////////////////////////////////////////////////////////////////
        /// EnhancedScrollerCellView:override

        /// <summary>显示时按顺序绑定各项，回收时沿用旧范围，避免缩短列表后漏掉尾项。</summary>
        public override void RefreshCellView()
        {
            for (var index = groupStart; index <= groupEnd; index++)
            {
                if (!active)
                {
                    scrollerPro.RecycleItemHandler?.Invoke(this, index);
                    scrollerPro.ReturnObjectHandler?.Invoke(index);
                    continue;
                }

                scrollerPro.GetObjectHandler?.Invoke(this, index, groupEnd);
                scrollerPro.ProvideDataHandler?.Invoke(index);
            }
        }

        //////////////////////////////////////////////////////////////////////////
        /// This:

        public int groupIndex; // 数据组号，循环模式下同一组可有多个副本
        public int groupStart; // 组内第一个数据索引
        public int groupEnd; // 组内最后一个有效数据索引（含）
        public int gridCount; // 每组容量，尾组可能未填满
        public Vector3 groupSize; // 组矩形尺寸
        public ScrollerPro scrollerPro; // 持有当前组的列表
        internal int BoundCellIndex; // 底层回收前会清零 cellIndex，另存物理组号用于归还对应副本

        /// <summary>按视口扣除内边距后的有效尺寸配置模板，项之间才计入间距。</summary>
        public void InitGroup(ScrollerPro scrollerPro, Transform itemPrefab)
        {
            var viewport = ((RectTransform)scrollerPro.transform).rect.size;
            InitGroup(scrollerPro, SizeDelta((RectTransform)itemPrefab), scrollerPro.GetCrossAxisSize(viewport));
        }

        // 使用本轮布局已经测量的尺寸，分组与项定位共享同一份模板和可用空间。
        internal void InitGroup(ScrollerPro scrollerPro, Vector2 itemSize, float available)
        {
            this.scrollerPro = scrollerPro;
            var vertical = scrollerPro.scrollDirection == ScrollDirectionEnum.Vertical;
            var item = vertical ? itemSize.x : itemSize.y;
            var stride = item + scrollerPro.spacing;
            gridCount = 1;
            if (scrollerPro.isGrid && item > 0 && stride > 0 && available > item)
                gridCount += Mathf.FloorToInt((available - item) / stride);

            groupSize = vertical ? new Vector2(available, itemSize.y) : new Vector2(itemSize.x, available);
            ((RectTransform)transform).sizeDelta = groupSize;
            cellIdentifier = "GroupBase";
        }

        /// <summary>写入本次显示的数据组号和首尾数据索引。</summary>
        public void SetGroup(int groupIndex, int groupStart, int groupEnd)
        {
            this.groupIndex = groupIndex;
            this.groupStart = groupStart;
            this.groupEnd = groupEnd;
        }

        /// <summary>读取布局计算后的实际尺寸，兼容拉伸锚点。</summary>
        public static Vector2 SizeDelta(RectTransform rectTransform)
        {
            return rectTransform.rect.size;
        }
    }
}
