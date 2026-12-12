using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Xease.UI
{
    /// <summary>
    /// 列表项的控件和点击只绑定一次，组、数据索引及所属界面随每次显示更新。
    /// </summary>
    public class LoopScrollItem : IReference
    {
        //////////////////////////////////////////////////////////////////////////
        /// IReference:

        /// <summary>归还当前列表的缓存时，供子类清理本次绑定的临时状态。</summary>
        public virtual void OnRecycle()
        {
        }

        //////////////////////////////////////////////////////////////////////////
        /// This:

        public int index = -1; // 数据索引，未绑定为 -1
        public GroupBase groupBase; // 显示期间的实际组实例
        /// <summary>当前数据组号，未绑定时为 -1。</summary>
        public int groupIndex => groupBase == null ? -1 : groupBase.groupIndex;
        /// <summary>组首项数据索引，未绑定时为 -1。</summary>
        public int groupStart => groupBase == null ? -1 : groupBase.groupStart;
        public GameObject gameObject; // 随此项一起复用的节点
        public ILoopScroll loopScroll; // 绑定中的列表，回收后清空
        public GameObject selectGo; // 选中态节点，名字需与字段一致以便自动绑定
        public GameObject normalGo; // 未选中态节点

        protected UIBase OwnerUI; // 初始化和每次显示时写入，回收时清空
        private bool _shown; // 隐藏回调开始前即停止接收点击

        /// <summary>
        /// 绑定列表、节点和所属 UI，并注册点击。
        /// </summary>
        public void Init(ILoopScroll loopScroll, GameObject gameObject, UIBase uiBase)
        {
            this.loopScroll = loopScroll;
            this.gameObject = gameObject;
            OwnerUI = uiBase;
            AutoReference(gameObject.transform, this);
            UIEventListener.OnClick(gameObject).AddListener(DispatchClick);
            OnInit();
        }

        // 节点已完成排版，再开放点击和显示回调，避免观察到上一次绑定。
        internal void Bind(ILoopScroll owner, UIBase ui, GroupBase group, int dataIndex)
        {
            loopScroll = owner;
            OwnerUI = ui;
            groupBase = group;
            index = dataIndex;
            gameObject.name = dataIndex.ToString();
            _shown = true;
            gameObject.SetActive(true);
            OnShow();
        }

        // 归还职责由列表统一执行，子类无需调用基类清理方法。
        internal void Recycle(Transform parent)
        {
            _shown = false;
            OnHide();
            OnRecycle();
            if (gameObject != null)
            {
                gameObject.SetActive(false);
                if (parent != null)
                    gameObject.transform.SetParent(parent, false);
            }

            index = -1;
            groupBase = null;
            OwnerUI = null;
            loopScroll = null;
        }

        // 最终释放时才解绑一次性事件，并允许子类在销毁节点前清理子控件。
        internal void Release()
        {
            if (gameObject != null)
                UIEventListener.OnClick(gameObject).RemoveListener(DispatchClick);
            Dispose();
            if (gameObject != null)
                Object.Destroy(gameObject);
            gameObject = null;
        }

        private void DispatchClick(GameObject obj)
        {
            if (_shown)
                OnItemClick(obj);
        }

        /// <summary>
        /// 按字段名（忽略大小写）把同名子节点写进 UnityEngine.Object 字段。
        /// </summary>
        public void AutoReference(Transform transform, object obj)
        {
            var fieldInfoDict = new Dictionary<string, FieldInfo>();
            var fieldInfos = obj.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var objectType = typeof(Object);
            foreach (var item in fieldInfos)
            {
                if (item.FieldType.IsSubclassOf(objectType))
                    fieldInfoDict[item.Name.ToLower()] = item;
            }

            if (fieldInfoDict.Count == 0)
                return;

            BindNamedTransforms(transform, obj, fieldInfoDict);
        }

        /// <summary>
        /// 创建后的扩展点。
        /// </summary>
        public virtual void OnInit()
        {
        }

        /// <summary>
        /// 主动销毁扩展点。
        /// </summary>
        public virtual void Dispose()
        {
        }

        /// <summary>
        /// 项显示时的扩展点。
        /// </summary>
        public virtual void OnShow()
        {
        }

        /// <summary>
        /// 项隐藏时的扩展点。
        /// </summary>
        public virtual void OnHide()
        {
        }

        /// <summary>
        /// 写入数据后按当前选中索引刷新选中态。
        /// </summary>
        public virtual void UpdateData(object obj)
        {
            OnItemSelect(loopScroll.CurSelect);
        }

        /// <summary>
        /// 点击：先选中再派发点击。
        /// </summary>
        public virtual void OnItemClick(GameObject obj)
        {
            if (_shown)
                loopScroll.SetSelect(index);
        }

        /// <summary>
        /// 选中索引变化时刷新本项显隐。
        /// </summary>
        public virtual void OnItemSelect(int index)
        {
            UpdateSelectSpriteVisible(this.index == index);
        }

        /// <summary>
        /// 切换 selectGo / normalGo。
        /// </summary>
        public virtual void UpdateSelectSpriteVisible(bool visible)
        {
            if (selectGo != null && selectGo.activeSelf != visible)
                selectGo.SetActive(visible);

            if (normalGo != null && normalGo.activeSelf == visible)
                normalGo.SetActive(!visible);
        }

        /// <summary>
        /// 改本项尺寸并让列表重排。
        /// </summary>
        public void SetSize(Vector2 size)
        {
            loopScroll?.SetSize(index, size);
        }

        /// <summary>
        /// 只改宽度。
        /// </summary>
        public void SetSizeX(int x)
        {
            loopScroll?.SetSizeX(index, x);
        }

        /// <summary>
        /// 只改高度。
        /// </summary>
        public void SetSizeY(int y)
        {
            loopScroll?.SetSizeY(index, y);
        }

        /// <summary>
        /// 创建扩展点，当前无额外工作。
        /// </summary>
        public void OnCreate()
        {
        }

        /// <summary>
        /// 销毁并清空一个子 View。
        /// </summary>
        protected void DestroyWidget<T>(ref T widget) where T : UIViewBase
        {
            UIUtil.DestroyWidget(ref widget);
        }

        /// <summary>
        /// 在 root 下按节点名绑定子 View。
        /// </summary>
        protected void CreateWidget<T>(GameObject root, string widgetPrefabName, ref T widget)
            where T : UIViewBase, new()
        {
            UIUtil.CreateWidget(root, widgetPrefabName, ref widget);
        }

        /// <summary>
        /// 重新显示已有子 View。
        /// </summary>
        protected void ShowWidget(UIViewBase widget, object[] objs = null)
        {
            UIUtil.ShowWidget(widget, objs);
        }

        static void BindNamedTransforms(Transform transform, object obj, Dictionary<string, FieldInfo> fieldInfoDict)
        {
            AssignField(transform, obj, fieldInfoDict);
            var children = transform.GetComponentsInChildren<Transform>(true);
            foreach (var item in children)
                AssignField(item, obj, fieldInfoDict);
        }

        static void AssignField(Transform transform, object obj, Dictionary<string, FieldInfo> fieldInfoDict)
        {
            var name = transform.name.ToLower();
            if (!fieldInfoDict.TryGetValue(name, out var field))
                return;

            if (field.FieldType == typeof(GameObject))
                field.SetValue(obj, transform.gameObject);
            else if (field.FieldType == typeof(Transform))
                field.SetValue(obj, transform);
            else
                field.SetValue(obj, transform.GetComponent(field.FieldType));
        }
    }
}
