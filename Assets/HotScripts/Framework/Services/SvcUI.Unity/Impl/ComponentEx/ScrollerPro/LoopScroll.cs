using EnhancedUI.EnhancedScroller;
using LitMotion;
using System;
using System.Collections.Generic;
using UnityEngine;
using static EnhancedUI.EnhancedScroller.EnhancedScroller;

namespace Xease.UI
{
    /// <summary>列表项使用的数据、选择和尺寸接口，索引均指向数据项。</summary>
    public interface ILoopScroll
    {
        /// <summary>当前选中项，未选中为 -1。</summary>
        int CurSelect { get; set; }

        /// <summary>选中并派发点击，传入 -1 仅取消选中。</summary>
        void SetSelect(int index);
        /// <summary>更新选中态并通知选择回调。</summary>
        void OnItemSelect(int index);
        /// <summary>仅派发点击。</summary>
        void OnItemClick(int index);
        /// <summary>设置指定项的布局尺寸。</summary>
        void SetSize(int index, Vector2 size);
        /// <summary>设置指定项的宽度。</summary>
        void SetSizeX(int index, int x);
        /// <summary>设置指定项的高度。</summary>
        void SetSizeY(int index, int y);
        /// <summary>获取数据总数。</summary>
        int GetDataCount();
    }

    /// <summary>管理单个列表的数据和节点缓存，交由 ScrollerPro 按组计算可见范围。</summary>
    public class LoopScroll<Data, View> : ILoopScroll, IDisposable where Data : new() where View : LoopScrollItem, IReference, new()
    {
        //////////////////////////////////////////////////////////////////////////
        /// ILoopScroll:

        /// <summary>当前选中的数据索引，未选中为 -1。</summary>
        public int CurSelect { get; set; } = -1;

        /// <summary>选中后派发点击。取消选择和选择回调中替换数据时均不派发点击。</summary>
        public void SetSelect(int index)
        {
            if (index != -1 && !ValidIndex(index))
                return;

            var version = _dataVersion;
            OnItemSelect(index);
            if (index >= 0 && version == _dataVersion && CurSelect == index)
                OnItemClick(index);
        }

        /// <summary>更新选中态，传入 -1 取消选中，不触发业务选择回调。</summary>
        public void OnItemSelect(int index)
        {
            if (index != -1 && !ValidIndex(index))
                return;

            CurSelect = index;
            if (index >= 0)
                _selectAction?.Invoke(index, _data[index]);

            // 选择回调可能已清空或替换数据，使用当前的选中值。
            var version = _dataVersion;
            foreach (var view in _visible.Values)
            {
                view.OnItemSelect(CurSelect);
                if (version != _dataVersion)
                    return;
            }
        }

        /// <summary>只派发仍属于当前数据范围的点击。</summary>
        public void OnItemClick(int index)
        {
            if (ValidIndex(index))
                _clickFunc?.Invoke(_data[index]);
        }

        /// <summary>记下实际变化的尺寸，在绑定完成后合并重排。</summary>
        public void SetSize(int index, Vector2 size)
        {
            if (!ValidIndex(index) || !ValidSize(size) || GetSize(index) == size)
                return;

            _sizes[index] = size;
            MarkSizeChanged(index);
        }

        /// <summary>只改宽度，保留已测量的高度。</summary>
        public void SetSizeX(int index, int x)
        {
            SetAxis(index, x, true, false);
        }

        /// <summary>只改高度，保留已测量的宽度。</summary>
        public void SetSizeY(int index, int y)
        {
            SetAxis(index, y, false, false);
        }

        /// <summary>返回实际数据项数量。</summary>
        public int GetDataCount()
        {
            return _data.Count;
        }

        //////////////////////////////////////////////////////////////////////////
        /// IDisposable:

        /// <summary>永久释放本列表持有的回调、模板副本、活动节点与缓存，可重复调用。</summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            ClearList();
            _disposed = true;
            _clickFunc = null;
            _selectAction = null;
            RemoveOnScrollerSnapped();
            RemoveOnScrollerScrolled();

            // Unity 可能先销毁原生组件，托管委托仍应解绑。
            _scroller.GetObjectHandler -= GetObject;
            _scroller.RecycleItemHandler -= ReturnObject;
            _scroller.GetDataCountHandler -= GetLayoutCount;
            _scroller.GetGroupSizeHandler -= GetGroupSize;
            _scroller.LayoutHandler -= UpdateLayout;
            _scroller.DisabledHandler -= CancelJump;
            if (_scroller != null)
                _scroller.ReleaseGroups();
            while (_pool.Count > 0)
                _pool.Pop().Release();
            if (_groupPrefab != null)
                UnityEngine.Object.Destroy(_groupPrefab.gameObject);
            _owner = null;
        }

        //////////////////////////////////////////////////////////////////////////
        /// This:

        private readonly ScrollerPro _scroller; // 底层按组滚动和复用
        private readonly RectTransform _viewport; // 与滚动组件同节点，布局检查时直接读取实际尺寸
        private UIBase _owner; // 显示时交给项的所属界面
        private RectTransform _itemPrefab; // 原有 item 节点，仅用于测量和克隆
        private GroupBase _groupPrefab; // 本列表创建的组模板
        private readonly List<Data> _data = new List<Data>(); // 与调用方列表隔离的当前数据
        private readonly Stack<View> _pool = new Stack<View>(); // 只复用本实例创建的节点
        // 循环开启时同一数据可以同时出现在多个物理组，取还必须区分各个副本。
        private readonly Dictionary<(int cell, int index), View> _visible = new Dictionary<(int, int), View>();
        private readonly Dictionary<int, Vector2> _sizes = new Dictionary<int, Vector2>(); // 仅保存显式指定的尺寸
        private Action<object> _clickFunc; // 业务点击回调
        private Action<int, Data> _selectAction; // 业务选择回调
        private ScrollerSnappedDelegate _snapped; // 本列表注册的吸附回调
        private ScrollerScrolledDelegate _scrolled; // 本列表注册的滚动回调
        private int _dataVersion; // 派发选择事件时识别回调内发生的数据替换
        private bool _disposed; // 最终释放后不再接受填充和布局请求
        private bool _binding; // 避免绑定中跳转导致底层再次遍历活动组
        private bool _layoutReady; // 实际视口和模板均可测量时才向底层提供数据
        private bool _layoutDirty; // 主动刷新或替换数据时需要重新分组
        private int _firstResized = int.MaxValue; // 本轮已测量变化的首项，空区间不触发重排
        private int _lastResized = -1; // 本轮已测量变化的末项，包含该项
        private int _firstPreloaded = int.MaxValue; // 尚未应用的最早预设索引，判断追加能否沿用旧组
        private Vector2 _viewportSize; // 最近一次排版使用的实际视口尺寸
        private Vector2 _itemSize; // 最近一次排版使用的模板尺寸
        private int _itemsPerGroup = 1; // 分组后固定至下一次重排，尺寸回调无需反查底层
        private int _defaultGroupSize; // 模板主轴向上取整后的组尺寸，不含间距
        // 容量或对齐规则变化后，旧尾组及其之前的组都可能需要重新定位。
        private (ScrollDirectionEnum direction, bool grid, PivotHorizontal horizontal, PivotVerticle vertical) _groupSettings;
        private float _crossSize; // 组内可用的交叉轴长度，已扣除内边距
        private float _spacing; // 最近一次排版的项间距
        private MotionHandle _motion; // 当前由 LitMotion 驱动的跳转
        private Action _pendingJump; // 初始布局未就绪或绑定进行中时保留最后一次跳转

        /// <summary>首个可见组的首项索引，无可见项时为 -1。</summary>
        public int StartIndex => _visible.Count == 0 ? -1 : _scroller.GetFirstItemIndex(_scroller.StartDataIndex);

        /// <summary>最后一个可见组的实际末项索引，无可见项时为 -1。</summary>
        public int EndIndex => _visible.Count == 0 ? -1 : _scroller.GetLastItemIndex(_scroller.EndDataIndex);

        /// <summary>底层滚动组件，其索引以组为单位。</summary>
        public ScrollerPro ScrollerPro => _scroller;

        /// <summary>模板当前的实际宽高，支持拉伸锚点。</summary>
        public Vector2 ItemSize => _itemPrefab.rect.size;

        /// <summary>兼容原有读取入口，返回数据快照。更新请调用 Refill 或 Append。</summary>
        public List<Data> dataList => GetDataList();

        /// <summary>兼容原有读取入口，按数据索引返回可见项快照。</summary>
        public Dictionary<int, View> dict => GetItemDict();

        /// <summary>绑定包含 item 子节点的滚动组件，选择回调接收数据索引和对应数据。</summary>
        public LoopScroll(ScrollerPro scrollerPro, UIBase uiBase, Action<int, Data> selectAction = null)
        {
            _scroller = scrollerPro;
            _viewport = (RectTransform)scrollerPro.transform;
            _owner = uiBase;
            _selectAction = selectAction;
            _scroller.Initialize();
            _scroller.GetObjectHandler = GetObject;
            _scroller.RecycleItemHandler = ReturnObject;
            _scroller.GetDataCountHandler = GetLayoutCount;
            _scroller.GetGroupSizeHandler = GetGroupSize;
            _scroller.LayoutHandler = UpdateLayout;
            _scroller.DisabledHandler = CancelJump;
            InitGroup(_scroller.transform.Find("item").gameObject);
        }

        /// <summary>隐藏原模板并创建供底层复用的组模板。重复初始化沿用现有组。</summary>
        public void InitGroup(GameObject itemPrefab)
        {
            if (_disposed)
                return;

            itemPrefab.SetActive(false);
            _itemPrefab = (RectTransform)itemPrefab.transform;
            if (_groupPrefab == null)
            {
                var group = new GameObject("groupPrefab", typeof(RectTransform));
                group.SetActive(false);
                group.transform.SetParent(_scroller.transform, false);
                _groupPrefab = group.AddComponent<GroupBase>();
                _scroller.groupPrefab = _groupPrefab;
            }
            RefreshGroup();
        }

        /// <summary>动态切换网格或对齐方式后，按当前可用空间重新分组。</summary>
        public void RefreshGroup()
        {
            if (_disposed)
                return;

            _layoutDirty = true;
            if (!_binding)
                RefreshLayout();
        }

        /// <summary>注册吸附完成回调，覆盖上次注册。</summary>
        public void AddOnScrollerSnapped(ScrollerSnappedDelegate callback)
        {
            if (!_disposed)
                _scroller.scrollerSnapped = _snapped = callback;
        }

        /// <summary>移除本列表注册的吸附完成回调。</summary>
        public void RemoveOnScrollerSnapped()
        {
            _scroller.scrollerSnapped -= _snapped;
            _snapped = null;
        }

        /// <summary>注册滚动回调，覆盖上次注册。</summary>
        public void AddOnScrollerScrolled(ScrollerScrolledDelegate callback)
        {
            if (!_disposed)
                _scroller.scrollerScrolled = _scrolled = callback;
        }

        /// <summary>移除本列表注册的滚动回调。</summary>
        public void RemoveOnScrollerScrolled()
        {
            _scroller.scrollerScrolled -= _scrolled;
            _scrolled = null;
        }

        /// <summary>设置业务点击回调，参数为对应数据。</summary>
        public void SetClickFunc(Action<object> func)
        {
            if (!_disposed)
                _clickFunc = func;
        }

        /// <summary>返回当前数据的浅拷贝，可以直接修改后回填。</summary>
        public List<Data> GetDataList()
        {
            return new List<Data>(_data);
        }

        /// <summary>直接读取数据，无需分配集合。索引无效时返回 false 并写入默认值。</summary>
        public bool TryGetData(int index, out Data data)
        {
            if (!ValidIndex(index))
            {
                data = default;
                return false;
            }

            data = _data[index];
            return true;
        }

        /// <summary>清空目标并按索引复制数据，目标容量足够时复用原有存储。</summary>
        public void CopyDataTo(List<Data> destination)
        {
            if (destination == null)
                throw new ArgumentNullException(nameof(destination));

            destination.Clear();
            destination.AddRange(_data);
        }

        /// <summary>返回可见项快照，同一数据的多个循环副本取最靠前的一个。</summary>
        public Dictionary<int, View> GetItemDict()
        {
            var result = new Dictionary<int, View>(_visible.Count);
            CopyItemsTo(result);
            return result;
        }

        /// <summary>清空并复用目标字典，按数据索引写入最靠前的可见副本。滚动后节点可能被复用。</summary>
        public void CopyItemsTo(Dictionary<int, View> destination)
        {
            if (destination == null)
                throw new ArgumentNullException(nameof(destination));

            destination.Clear();
            foreach (var pair in _visible)
            {
                var index = pair.Key.index;
                if (!destination.TryGetValue(index, out var old) || pair.Key.cell < old.groupBase.BoundCellIndex)
                    destination[index] = pair.Value;
            }
        }

        /// <summary>按数据索引取可见项，未显示时返回 null。</summary>
        public View GetItem(int idx)
        {
            if (!ValidIndex(idx))
                return null;

            var group = _scroller.GetGroupIndex(idx);
            var cell = _scroller.Loop ? _scroller.GetCellViewAtDataIndex(group)?.cellIndex ?? -1 : group;
            return GetVisible(cell, idx);
        }

        /// <summary>取可见范围的第一项。</summary>
        public T GetStartView<T>() where T : LoopScrollItem
        {
            return GetVisible(_scroller.StartCellViewIndex, StartIndex) as T;
        }

        /// <summary>取可见范围的最后一项，包括未填满的尾组。</summary>
        public T GetEndView<T>() where T : LoopScrollItem
        {
            return GetVisible(_scroller.EndCellViewIndex, EndIndex) as T;
        }

        /// <summary>取滚动距离对应物理组的第一项，未显示时返回 null。</summary>
        public T GetViewByScrollPosition<T>(float scrollPosition) where T : LoopScrollItem
        {
            var count = _scroller.NumberOfCells;
            if (count == 0)
                return null;

            var cell = _scroller.GetCellViewIndexAtPosition(scrollPosition);
            return GetVisible(cell, _scroller.GetFirstItemIndex(cell % count)) as T;
        }

        private View GetVisible(int cell, int index)
        {
            _visible.TryGetValue((cell, index), out var view);
            return view;
        }

        private bool ValidIndex(int index)
        {
            return index >= 0 && index < _data.Count;
        }

        /// <summary>按数据顺序取出并绑定组内一项，同一物理组的内容刷新只更新数据。</summary>
        public void GetObject(GroupBase groupBase, int index, int currentLength)
        {
            if (!ValidIndex(index))
                return;

            _binding = true;
            try
            {
                var key = (groupBase.BoundCellIndex, index);
                if (!_visible.TryGetValue(key, out var view))
                {
                    view = RentView();
                    _visible.Add(key, view);
                    PositionItem((RectTransform)view.gameObject.transform, groupBase, index, currentLength);
                    view.Bind(this, _owner, groupBase, index);
                }
                view.UpdateData(_data[index]);
            }
            finally
            {
                _binding = false;
            }
        }

        private View RentView()
        {
            if (_pool.Count > 0)
                return _pool.Pop();

            var view = new View();
            var obj = UnityEngine.Object.Instantiate(_itemPrefab.gameObject, _scroller.transform, false);
            view.OnCreate();
            view.Init(this, obj, _owner);
            return view;
        }

        private void ReturnObject(GroupBase group, int index)
        {
            var key = (group.BoundCellIndex, index);
            if (!_visible.TryGetValue(key, out var view))
                return;

            _visible.Remove(key);
            view.Recycle(_scroller.transform);
            _pool.Push(view);
        }

        private void PositionItem(RectTransform rect, GroupBase group, int index, int end)
        {
            var vertical = _scroller.scrollDirection == ScrollDirectionEnum.Vertical;
            float offset;
            if (index == group.groupStart)
            {
                offset = GetAlignmentOffset(index, end, vertical);
            }
            else
            {
                // 按前一项的实际边缘累加，交叉轴尺寸不一致时也只需线性排版。
                var previous = GetVisible(group.BoundCellIndex, index - 1);
                var other = (RectTransform)previous.gameObject.transform;
                offset = vertical ? other.anchoredPosition.x + other.sizeDelta.x : -other.anchoredPosition.y + other.sizeDelta.y;
                offset += _spacing;
            }

            rect.SetParent(group.transform, false);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = GetSize(index);
            rect.anchoredPosition3D = vertical ? new Vector3(offset, 0, 0) : new Vector3(0, -offset, 0);
        }

        private float GetAlignmentOffset(int start, int end, bool vertical)
        {
            var leading = vertical ? _scroller.pivotHorizontal == PivotHorizontal.Left : _scroller.pivotVertical == PivotVerticle.Top;
            if (leading)
                return 0;

            var used = (end - start) * _spacing;
            for (var i = start; i <= end; i++)
            {
                var size = GetSize(i);
                used += vertical ? size.x : size.y;
            }

            // Middle 对齐实际内容，Center 和末端对齐保留尾行中缺少的格子。
            var middle = vertical ? _scroller.pivotHorizontal == PivotHorizontal.Middle : _scroller.pivotVertical == PivotVerticle.Middle;
            if (!middle)
            {
                var empty = _scroller.NumberOfCellsPerRow - (end - start + 1);
                used += empty * ((vertical ? _itemSize.x : _itemSize.y) + _spacing);
            }
            var trailing = vertical ? _scroller.pivotHorizontal == PivotHorizontal.Right : _scroller.pivotVertical == PivotVerticle.Bottom;
            return trailing ? _crossSize - used : (_crossSize - used) * 0.5f;
        }

        private int GetLayoutCount()
        {
            return _layoutReady ? _data.Count : 0;
        }

        private int GetGroupSize(int group)
        {
            // 底层只遍历有效组。固定尺寸时无需换算数据区间或逐项查询字典。
            if (_sizes.Count == 0)
                return _defaultGroupSize;

            var start = group * _itemsPerGroup;
            var end = start + Math.Min(_itemsPerGroup, _data.Count - start);
            var vertical = _groupSettings.direction == ScrollDirectionEnum.Vertical;
            var max = 0f;
            for (var i = start; i < end; i++)
            {
                // 单轴测量可能只覆盖交叉轴。仅缺少主轴值的项使用模板，整组允许小于模板。
                _sizes.TryGetValue(i, out var size);
                var length = vertical ? size.y : size.x;
                if (length <= 0)
                    length = vertical ? _itemSize.y : _itemSize.x;
                max = Mathf.Max(max, length);
            }
            return Mathf.CeilToInt(max);
        }

        private Vector2 GetSize(int index)
        {
            return GetSize(index, out _);
        }

        // 同时返回原始覆盖值，修改单轴时无需再次查表，也不会把另一轴的模板尺寸固定下来。
        private Vector2 GetSize(int index, out Vector2 size)
        {
            if (!_sizes.TryGetValue(index, out size))
                return _itemSize;

            // 单轴测量时另一轴仍随拉伸模板变化，零值表示沿用当前模板。
            return new Vector2(size.x > 0 ? size.x : _itemSize.x, size.y > 0 ? size.y : _itemSize.y);
        }

        // 多个项在同一轮绑定中改变尺寸，只记录一次合并后的数据区间。
        private void MarkSizeChanged(int index)
        {
            _firstResized = Math.Min(_firstResized, index);
            _lastResized = Math.Max(_lastResized, index);
        }

        private void ResetSizeChanges()
        {
            _firstResized = _firstPreloaded = int.MaxValue;
            _lastResized = -1;
        }

        private void SetAxis(int index, int value, bool width, bool preload)
        {
            if (_disposed || index < 0 || value <= 0 || (!preload && !ValidIndex(index)))
                return;

            var current = GetSize(index, out var size);
            if ((width ? current.x : current.y) == value)
                return;

            if (width)
                size.x = value;
            else
                size.y = value;
            _sizes[index] = size;
            if (preload)
                _firstPreloaded = Math.Min(_firstPreloaded, index);
            else
                MarkSizeChanged(index);
        }

        private bool ValidSize(Vector2 size)
        {
            return size.x > 0 && size.y > 0 && !float.IsInfinity(size.x) && !float.IsInfinity(size.y);
        }

        /// <summary>预设某项尺寸，下一次填充或主动刷新时一并使用。</summary>
        public void PreloadSize(int index, Vector2 size)
        {
            if (_disposed || index < 0 || !ValidSize(size) || GetSize(index) == size)
                return;

            _sizes[index] = size;
            _firstPreloaded = Math.Min(_firstPreloaded, index);
        }

        /// <summary>预设宽度，保留当前高度。</summary>
        public void PreloadSizeX(int index, int x)
        {
            SetAxis(index, x, true, true);
        }

        /// <summary>预设高度，保留当前宽度。</summary>
        public void PreloadSizeY(int index, int y)
        {
            SetAxis(index, y, false, true);
        }

        /// <summary>清空数据和选择，保留本实例的组和项缓存供后续填充。</summary>
        public void ClearList()
        {
            if (_disposed)
                return;

            CancelJump();
            _dataVersion++;
            _data.Clear();
            _sizes.Clear();
            ResetSizeChanges();
            _layoutDirty = false;
            CurSelect = -1;
            if (_scroller != null && _scroller.Container != null)
            {
                _scroller.ReloadAt(0, 0);
                return;
            }

            // 场景卸载可能先销毁整个节点树，底层此时无法再发送可见性变化。
            foreach (var view in _visible.Values)
            {
                view.Recycle(null);
                _pool.Push(view);
            }
            _visible.Clear();
        }

        /// <summary>替换数据。数量和布局不变时只更新可见项，指定起始项时按数据索引定位。</summary>
        public void Refill(List<Data> datas, int startItem = -1, LoopJumpDirectionEnum loopJumpDirectionEnum = LoopJumpDirectionEnum.Closest)
        {
            if (_disposed)
                return;
            if (datas == null || datas.Count == 0)
            {
                ClearList();
                return;
            }

            CancelJump();
            _dataVersion++;
            var sameCount = _data.Count == datas.Count;
            _data.Clear();
            _data.AddRange(datas);
            if (!ValidIndex(CurSelect))
                CurSelect = -1;

            // 移除已不存在的尺寸，包括超出本次填充范围的预设。
            var preloaded = _firstPreloaded != int.MaxValue;
            if (_sizes.Count > 0 && (!sameCount || preloaded))
            {
                foreach (var index in new List<int>(_sizes.Keys))
                {
                    if (!ValidIndex(index))
                        _sizes.Remove(index);
                }
            }

            // 即使数量相同，替换数据时也要让全部可见项拿到新内容。
            _layoutDirty |= !sameCount || preloaded || _lastResized >= 0;
            if (!RefreshLayout(sameCount) && _layoutReady)
                _scroller.RefreshActiveCellViews();

            if (startItem >= 0)
                JumpToDataIndex(startItem, loopJumpDirectionEnum: loopJumpDirectionEnum);
        }

        /// <summary>
        /// 追加数据并保留组内偏移。布局稳定时只刷新受影响的尾组和新增组。
        /// 已保留的可见项若依赖总条数，可调用 ScrollerPro.RefreshActiveCellViews 刷新内容。
        /// </summary>
        public void Append(List<Data> datas)
        {
            if (_disposed || datas == null || datas.Count == 0)
                return;

            CancelJump();
            var previousCount = _data.Count;
            _data.AddRange(datas);
            RefreshLayout(appendFrom: previousCount);
        }

        // 同一帧绑定中的测量共享一次重排，重排中新产生的变化留给后续帧。
        private void UpdateLayout()
        {
            if (_data.Count == 0 || _disposed)
                return;

            RefreshLayout();
            if (_layoutReady && _pendingJump != null)
            {
                var jump = _pendingJump;
                _pendingJump = null;
                jump();
            }
        }

        // 追加从原尾组开始，已测量的旧项可能让起点前移。预设修改旧数据时沿用完整刷新语义。
        private bool TryUpdateGroups(int appendFrom)
        {
            var previousCount = appendFrom < 0 ? _data.Count : appendFrom;
            if (previousCount == 0 || _firstPreloaded < previousCount || _scroller.NumberOfCellsPerRow != _itemsPerGroup)
                return false;

            var previousGroups = (previousCount - 1) / _itemsPerGroup + 1;
            var first = Math.Min(previousCount, _firstResized) / _itemsPerGroup;
            var last = (appendFrom < 0 ? _lastResized : _data.Count - 1) / _itemsPerGroup;
            // 绑定中可能再次测量，必须在进入底层之前消费旧标记。
            ResetSizeChanges();
            return _scroller.TryUpdateCells(previousGroups, first, last);
        }

        // 布局输入未变时复用已有分组，否则捕获旧锚点并按新容量恢复相同数据项。
        private bool RefreshLayout(bool keepPosition = true, int appendFrom = -1)
        {
            var viewport = _viewport.rect.size;
            var template = ItemSize;
            var cross = _scroller.GetCrossAxisSize(viewport);
            var settings = (_scroller.scrollDirection, _scroller.isGrid, _scroller.pivotHorizontal, _scroller.pivotVertical);
            if (!_layoutDirty && _layoutReady && viewport == _viewportSize && template == _itemSize &&
                cross == _crossSize && _spacing == _scroller.spacing && settings == _groupSettings)
            {
                if (appendFrom < 0 && _lastResized < 0)
                    return false;

                if (TryUpdateGroups(appendFrom))
                    return true;
            }

            var ready = _scroller.Container != null && ValidSize(viewport) && ValidSize(template);
            if (!ready && !_layoutReady && !_layoutDirty && _lastResized < 0 && appendFrom < 0)
                return false;

            var anchor = 0;
            var offset = 0f;
            if (keepPosition && _visible.Count > 0)
            {
                var position = _scroller.ScrollPosition;
                var cell = _scroller.GetCellViewIndexAtPosition(position);
                foreach (var pair in _visible)
                {
                    if (pair.Key.cell != cell)
                        continue;
                    anchor = pair.Value.groupStart;
                    offset = position - _scroller.GetScrollPositionForCellViewIndex(cell, CellViewPositionEnum.Before);
                    break;
                }
            }

            // 初次激活前已创建列表时，Awake 会覆盖滚动开关，在布局就绪后恢复。
            if (!_layoutReady && ready)
                _scroller.SetScroll(_scroller.needScroller);
            _layoutDirty = false;
            ResetSizeChanges();
            _layoutReady = ready;
            _viewportSize = viewport;
            _itemSize = template;
            _crossSize = cross;
            _spacing = _scroller.spacing;
            _groupSettings = settings;
            _defaultGroupSize = Mathf.CeilToInt(_groupSettings.direction == ScrollDirectionEnum.Vertical ? template.y : template.x);
            _groupPrefab.InitGroup(_scroller, template, cross);
            _itemsPerGroup = _groupPrefab.gridCount;
            if (_scroller.Container != null)
                _scroller.ReloadAt(_scroller.GetGroupIndex(anchor), offset);
            return true;
        }

        /// <summary>按数据索引跳转，偏移分别相对于视口和目标组的主轴长度。</summary>
        public void JumpToDataIndex(int startItem, Action jumpComplete = null, TweenType tweenType = TweenType.immediate,
            float tweenTime = 0, LoopJumpDirectionEnum loopJumpDirectionEnum = LoopJumpDirectionEnum.Closest,
            float scrollerOffset = 0, float cellOffset = 0)
        {
            if (!ValidIndex(startItem))
                return;

            if (!PrepareJump())
            {
                _pendingJump = () => JumpToDataIndex(startItem, jumpComplete, tweenType, tweenTime, loopJumpDirectionEnum, scrollerOffset, cellOffset);
                return;
            }

            _scroller.JumpToDataIndex(_scroller.GetGroupIndex(startItem), scrollerOffset, cellOffset, false,
                tweenType, tweenTime, jumpComplete, loopJumpDirectionEnum, true);
        }

        /// <summary>以 LitMotion 缓动到目标组。isForceSetCenter 为真时贴近起始边，否则居中。</summary>
        public void JumpToIndex(int index, float duration = 0, Ease ease = Ease.Linear, Action jumpComplete = null, bool isForceSetCenter = false)
        {
            if (!ValidIndex(index))
                return;

            if (!PrepareJump())
            {
                _pendingJump = () => JumpToIndex(index, duration, ease, jumpComplete, isForceSetCenter);
                return;
            }

            var offset = isForceSetCenter ? 0f : 0.5f;
            var target = _scroller.GetJumpPosition(_scroller.GetGroupIndex(index), offset, offset, false, LoopJumpDirectionEnum.Closest);
            if (duration <= 0 || target == _scroller.ScrollPosition)
            {
                _scroller.SetScrollPositionImmediately(target);
                jumpComplete?.Invoke();
                return;
            }

            // 两个方向使用相同的非负滚动距离，由 ScrollRect 转成各自主轴的锚点坐标。
            _motion = LMotion.Create(_scroller.ScrollPosition, target, duration)
                .WithEase(ease)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() => jumpComplete?.Invoke())
                .Bind(_scroller, (value, scroller) => scroller.SetScrollPositionImmediately(value));
        }

        // 跳转前应用已合并的尺寸。绑定中或尚未激活的组件等到布局更新后再定位。
        private bool PrepareJump()
        {
            CancelJump();
            if (_binding || !_scroller.isActiveAndEnabled)
                return false;

            RefreshLayout();
            return _layoutReady;
        }

        private void CancelJump()
        {
            _pendingJump = null;
            _motion.TryCancel();
            if (_scroller == null)
                return;

            _scroller.CancelTween();
            if (_scroller.ScrollRect != null)
                _scroller.ScrollRect.StopMovement();
        }

        /// <summary>立即应用以像素表示的非负滚动距离。</summary>
        public void SetScrollPositionImmediately(float scrollPosition)
        {
            if (!_layoutReady || _disposed)
                return;

            CancelJump();
            _scroller.SetScrollPositionImmediately(Mathf.Clamp(scrollPosition, 0, _scroller.ScrollSize));
        }

        /// <summary>获取当前滚动距离。</summary>
        public float GetCurScrollPosition()
        {
            return _scroller.ScrollPosition;
        }

        /// <summary>按配置方向开启或关闭用户滚动。</summary>
        public void SetScroll(bool enable)
        {
            if (!_disposed)
                _scroller.SetScroll(enable);
        }
    }
}
