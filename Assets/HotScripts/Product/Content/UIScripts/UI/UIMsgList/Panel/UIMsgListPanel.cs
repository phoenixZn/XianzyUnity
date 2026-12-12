
using System.Collections.Generic;
using System.Collections;
using UnityEngine.UI;
using System;
using TMPro;
using UnityEngine;
using Xease.UI;


namespace Xease.UI
{
    /// <summary>消息面板在同一实例的多次显示之间复用列表。</summary>
    [UIBaseHandler(UIPanelName.UIMsgList)]
    public partial class UIMsgListPanel : UIPanelBase
    {
        //////////////////////////////////////////////////////////////////////////
        /// UIPanelBase:override

        public override void InitializeParams(UIParams uiParam)
        {
            base.InitializeParams(uiParam);
            layerId = UILayerId.Pop;
            // TODO ： 如果没有view，下面这行删除
            ViewNameList ??= new List<string>();
        }
        
        public override IEnumerator Prepare()
        {
            yield break;
        }
        
        /// <summary>控件绑定后创建一次列表并注册点击。</summary>
        public override void onCreate()
        {
            base.onCreate();
            _mailLoop = new LoopScroll<MsgData, UIMsgItem>(Scroller, this);
            _mailLoop.SetClickFunc(OnMailClick);
        }

        /// <summary>首次显示和遮挡恢复时重新填充消息。</summary>
        public override void onShow(object[] objs)
        {
            base.onShow(objs);

            noDataTipsTxt.gameObject.SetActive(false);
            confirmBtnBtn.gameObject.SetActive(false);

            RefreshMailList();
        }

        /// <summary>隐藏时归还可见项，保留列表供恢复时使用。</summary>
        public override void onHide()
        {
            base.onHide();
            _mailLoop.ClearList();
        }

        /// <summary>关闭面板时释放列表持有的节点和回调。</summary>
        public override void OnDestroy()
        {
            _mailLoop?.Dispose();
            _mailLoop = null;
            base.OnDestroy();
        }

        //////////////////////////////////////////////////////////////////////////
        /// This:

        private LoopScroll<MsgData, UIMsgItem> _mailLoop; // 生命周期跟随当前面板实例

        public void OnClickbreakBtnBtn(GameObject obj)
        {
            Hide();
        }
        
        
        public void OnClickcloseBtnBtn(GameObject obj)
        {
            Hide();
        }
        
        
        public void OnClickconfirmBtnBtn(GameObject obj)
        {
            Hide();
        }
        
        
        private void OnMailClick(object obj)
        {
            var data = obj as MsgData;
            G.Log("OnMailClick");
        }
        
        private void RefreshMailList()
        {
            var list = new List<MsgData>(8);
            list.Add(new MsgData() {DisplayTitle = "AAAA", Timestamp = "2025-11-1", EndTime = "2025-11-10"});
            list.Add(new MsgData() {DisplayTitle = "BBBB", Timestamp = "2026-11-2", EndTime = "2026-12-15"});
            _mailLoop.Refill(list);
            noDataTipsTxt.gameObject.SetActive(list.Count <= 0);
            var hasCanReceiveMail = true;
            confirmBtnBtn.gameObject.SetActive(hasCanReceiveMail);
        }
        
    }
}
